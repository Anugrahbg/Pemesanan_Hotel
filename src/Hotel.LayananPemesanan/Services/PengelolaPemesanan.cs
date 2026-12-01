using Hotel.LayananPemesanan.Data;
using Hotel.LayananPemesanan.Dtos;
using Hotel.LayananPemesanan.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hotel.LayananPemesanan.Services;

public record HasilPemesanan(int KodeStatus, Pemesanan? Pemesanan = null, string? Kesalahan = null)
{
    public bool Berhasil => KodeStatus is >= 200 and < 300;
}

public class PengelolaPemesanan(
    HotelDbContext db,
    PenyediaKunciKamar kunci,
    KlienPembayaran pembayaran,
    IConfiguration config,
    ILogger<PengelolaPemesanan> log)
{
    // Jeda buatan untuk mensimulasikan latensi (validasi, pemanggilan service lain, dll.)
    // sehingga "jendela" race condition terlihat jelas saat pengujian.
    private int JedaSimulasiMs => config.GetValue("Konkurensi:JedaSimulasiMs", 200);

    // ============================================================
    // 1) VERSI AMAN
    //    Lapis 1: Mutex per kamar (SemaphoreSlim, dalam 1 instance)
    //    Lapis 2: Transaction + Distributed Lock (sp_getapplock, lintas instance)
    //    Lapis 3: Unique Index (KamarId, Tanggal) sebagai jaring pengaman terakhir
    // ============================================================
    public async Task<HasilPemesanan> BuatAmanAsync(PermintaanPemesanan req, CancellationToken ct = default)
    {
        var tidakValid = await ValidasiAsync(req, ct);
        if (tidakValid is not null) return tidakValid;

        var kamar = (await db.DaftarKamar.FindAsync([req.KamarId], ct))!;

        // Lapis 1: MUTEX per kamar
        var gerbang = kunci.Untuk(req.KamarId);
        await gerbang.WaitAsync(ct);
        try
        {
            // Lapis 2a: TRANSACTION - cek + simpan menjadi satu unit atomik
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            // Lapis 2b: DISTRIBUTED LOCK di SQL Server.
            // Semua instance Layanan Pemesanan memakai database yang sama, sehingga
            // lock bernama "kamar-{id}" ini berlaku untuk SELURUH instance.
            // Lock otomatis dilepas saat transaksi COMMIT / ROLLBACK.
            if (!await AmbilKunciKamarAsync(req.KamarId, ct))
                return new HasilPemesanan(409, Kesalahan: "Sistem sedang sibuk memproses kamar ini, coba lagi.");

            if (await AdaTumpangTindihAsync(req.KamarId, req.TanggalMasuk, req.TanggalKeluar, ct))
                return new HasilPemesanan(409, Kesalahan: "Kamar sudah dipesan pada tanggal tersebut.");

            await Task.Delay(JedaSimulasiMs, ct);

            var pemesanan = BuatPemesananBaru(req, kamar, "aman");
            // Satu baris KamarTerpakai per malam menginap -> dijaga UNIQUE INDEX (KamarId, Tanggal)
            for (var d = req.TanggalMasuk; d < req.TanggalKeluar; d = d.AddDays(1))
                pemesanan.DaftarKamarTerpakai.Add(new KamarTerpakai { KamarId = req.KamarId, Tanggal = d });

            db.DaftarPemesanan.Add(pemesanan);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            log.LogInformation("Pemesanan {Kode} dibuat untuk kamar {Kamar}", pemesanan.KodePemesanan, kamar.Nomor);
            return new HasilPemesanan(201, pemesanan);
        }
        // Lapis 3: UNIQUE CONSTRAINT - error 2601/2627 = duplicate key.
        // Transaksi otomatis di-rollback (tidak di-commit).
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            log.LogWarning("Double booking dicegah oleh unique constraint (kamar {Kamar})", req.KamarId);
            return new HasilPemesanan(409, Kesalahan: "Kamar baru saja dipesan oleh pengguna lain.");
        }
        finally
        {
            gerbang.Release();
        }
    }

    // ============================================================
    // 2) VERSI TIDAK AMAN - HANYA UNTUK DEMO RACE CONDITION
    //    (check-then-act tanpa lock & tanpa transaksi)
    // ============================================================
    public async Task<HasilPemesanan> BuatTidakAmanAsync(PermintaanPemesanan req, CancellationToken ct = default)
    {
        var tidakValid = await ValidasiAsync(req, ct);
        if (tidakValid is not null) return tidakValid;
        var kamar = (await db.DaftarKamar.FindAsync([req.KamarId], ct))!;

        // CHECK: semua request yang datang bersamaan melihat "kamar masih kosong"
        if (await AdaTumpangTindihAsync(req.KamarId, req.TanggalMasuk, req.TanggalKeluar, ct))
            return new HasilPemesanan(409, Kesalahan: "Kamar sudah dipesan pada tanggal tersebut.");

        await Task.Delay(JedaSimulasiMs, ct); // <- jendela race condition

        // ACT: semuanya menyimpan pemesanan -> DOUBLE BOOKING
        var pemesanan = BuatPemesananBaru(req, kamar, "tidak-aman");
        db.DaftarPemesanan.Add(pemesanan);
        await db.SaveChangesAsync(ct);
        return new HasilPemesanan(201, pemesanan);
    }

    // ============================================================
    // 3) PEMBAYARAN - memanggil Layanan Pembayaran (REST antar-service)
    // ============================================================
    public async Task<HasilPemesanan> BayarAsync(string kode, string metode, CancellationToken ct = default)
    {
        var pemesanan = await db.DaftarPemesanan.Include(p => p.Kamar)
            .FirstOrDefaultAsync(p => p.KodePemesanan == kode, ct);
        if (pemesanan is null) return new HasilPemesanan(404, Kesalahan: "Pemesanan tidak ditemukan.");
        if (pemesanan.Status != StatusPemesanan.MenungguPembayaran)
            return new HasilPemesanan(409, Kesalahan: $"Pemesanan berstatus {pemesanan.Status}, tidak bisa dibayar.");

        ResponsPembayaran hasil;
        try
        {
            // KodePemesanan dipakai sebagai idempotency key di Layanan Pembayaran,
            // sehingga request ganda tidak menyebabkan pembayaran ganda.
            hasil = await pembayaran.BayarAsync(
                new PermintaanPembayaran(pemesanan.KodePemesanan, pemesanan.TotalHarga, metode), ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            log.LogError(ex, "Layanan Pembayaran tidak dapat dihubungi");
            return new HasilPemesanan(503, Kesalahan: "Layanan Pembayaran sedang tidak tersedia. Coba lagi nanti.");
        }

        if (hasil.Status != "BERHASIL")
            return new HasilPemesanan(402, Kesalahan: "Pembayaran ditolak oleh Layanan Pembayaran.");

        // Update bersyarat (optimistic): hanya berhasil jika status MASIH MenungguPembayaran.
        var terubah = await db.DaftarPemesanan
            .Where(p => p.Id == pemesanan.Id && p.Status == StatusPemesanan.MenungguPembayaran)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Status, StatusPemesanan.Dikonfirmasi)
                .SetProperty(p => p.IdPembayaran, hasil.IdPembayaran), ct);

        if (terubah == 0)
            return new HasilPemesanan(409, Kesalahan: "Status pemesanan berubah saat pembayaran diproses.");

        await db.Entry(pemesanan).ReloadAsync(ct);
        return new HasilPemesanan(200, pemesanan);
    }

    // ============================================================
    // 4) PEMBATALAN - membebaskan kembali malam-malam kamar
    // ============================================================
    public async Task<HasilPemesanan> BatalkanAsync(string kode, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var pemesanan = await db.DaftarPemesanan.Include(p => p.Kamar).Include(p => p.DaftarKamarTerpakai)
            .FirstOrDefaultAsync(p => p.KodePemesanan == kode, ct);
        if (pemesanan is null) return new HasilPemesanan(404, Kesalahan: "Pemesanan tidak ditemukan.");
        if (pemesanan.Status == StatusPemesanan.Dibatalkan)
            return new HasilPemesanan(409, Kesalahan: "Pemesanan sudah dibatalkan.");

        pemesanan.Status = StatusPemesanan.Dibatalkan;
        db.DaftarKamarTerpakai.RemoveRange(pemesanan.DaftarKamarTerpakai);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new HasilPemesanan(200, pemesanan);
    }

    // ------------------------------------------------------------
    private async Task<bool> AmbilKunciKamarAsync(int kamarId, CancellationToken ct)
    {
        var hasil = new SqlParameter("@hasil", System.Data.SqlDbType.Int)
        {
            Direction = System.Data.ParameterDirection.Output
        };
        await db.Database.ExecuteSqlRawAsync(
            "EXEC @hasil = sp_getapplock @Resource = @res, @LockMode = 'Exclusive', " +
            "@LockOwner = 'Transaction', @LockTimeout = 15000;",
            [hasil, new SqlParameter("@res", $"kamar-{kamarId}")], ct);
        return (int)hasil.Value >= 0; // 0 = langsung dapat, 1 = dapat setelah menunggu
    }

    private async Task<HasilPemesanan?> ValidasiAsync(PermintaanPemesanan req, CancellationToken ct)
    {
        if (req.TanggalKeluar <= req.TanggalMasuk)
            return new HasilPemesanan(400, Kesalahan: "Tanggal check-out harus setelah check-in.");
        if (req.TanggalMasuk < DateOnly.FromDateTime(DateTime.Today))
            return new HasilPemesanan(400, Kesalahan: "Tanggal check-in tidak boleh di masa lalu.");
        if (req.TanggalKeluar.DayNumber - req.TanggalMasuk.DayNumber > 30)
            return new HasilPemesanan(400, Kesalahan: "Maksimal menginap 30 malam.");
        if (!await db.DaftarKamar.AnyAsync(k => k.Id == req.KamarId, ct))
            return new HasilPemesanan(404, Kesalahan: "Kamar tidak ditemukan.");
        return null;
    }

    private Task<bool> AdaTumpangTindihAsync(int kamarId, DateOnly masuk, DateOnly keluar, CancellationToken ct) =>
        // Dua rentang [a,b) dan [c,d) bertabrakan jika a < d && c < b
        db.DaftarPemesanan.AnyAsync(p => p.KamarId == kamarId
                                         && p.Status != StatusPemesanan.Dibatalkan
                                         && p.TanggalMasuk < keluar && masuk < p.TanggalKeluar, ct);

    private static Pemesanan BuatPemesananBaru(PermintaanPemesanan req, Kamar kamar, string melalui) => new()
    {
        KodePemesanan = "HB-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
        KamarId = kamar.Id,
        Kamar = kamar,
        NamaTamu = req.NamaTamu,
        EmailTamu = req.EmailTamu,
        TanggalMasuk = req.TanggalMasuk,
        TanggalKeluar = req.TanggalKeluar,
        TotalHarga = kamar.HargaPerMalam * (req.TanggalKeluar.DayNumber - req.TanggalMasuk.DayNumber),
        DibuatMelalui = melalui
    };
}
