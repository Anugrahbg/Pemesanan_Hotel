using Hotel.PemesananService.Data;
using Hotel.PemesananService.Dtos;
using Hotel.PemesananService.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hotel.PemesananService.Services;

public record PemesananResult(int StatusCode, Pemesanan? Pemesanan = null, string? Error = null)
{
    public bool Ok => StatusCode is >= 200 and < 300;
}

public class PemesananManager(
    HotelDbContext db,
    KamarLockProvider locks,
    PembayaranClient payment,
    IConfiguration config,
    ILogger<PemesananManager> log)
{
    // Jeda buatan untuk mensimulasikan latensi (validasi, pemanggilan service lain, dll.)
    // sehingga "jendela" race condition terlihat jelas saat pengujian.
    private int SimulatedDelayMs => config.GetValue("Concurrency:SimulatedDelayMs", 200);

    // ============================================================
    // 1) VERSI SAFE
    //    Lapis 1: Mutex per kamar (SemaphoreSlim, dalam 1 instance)
    //    Lapis 2: Transaction + Distributed Lock (sp_getapplock, lintas instance)
    //    Lapis 3: Unique Index (KamarId, Tanggal) sebagai jaring pengaman terakhir
    // ============================================================
    public async Task<PemesananResult> CreateSafeAsync(CreatePemesananRequest req, CancellationToken ct = default)
    {
        var invalid = await ValidateAsync(req, ct);
        if (invalid is not null) return invalid;

        var kamar = (await db.DaftarKamar.FindAsync([req.KamarId], ct))!;

        // Lapis 1: MUTEX per kamar
        var gate = locks.For(req.KamarId);
        await gate.WaitAsync(ct);
        try
        {
            // Lapis 2a: TRANSACTION - cek + simpan menjadi satu unit atomik
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            // Lapis 2b: DISTRIBUTED LOCK di SQL Server.
            // Semua instance Pemesanan Service memakai database yang sama, sehingga
            // lock bernama "kamar-{id}" ini berlaku untuk SELURUH instance.
            // Lock otomatis dilepas saat transaksi COMMIT / ROLLBACK.
            if (!await AcquireKamarLockAsync(req.KamarId, ct))
                return new PemesananResult(409, Error: "Sistem sedang sibuk memproses kamar ini. Silakan coba lagi.");

            if (await HasOverlapAsync(req.KamarId, req.TanggalCheckIn, req.TanggalCheckOut, ct))
                return new PemesananResult(409, Error: "Kamar sudah dipesan pada tanggal tersebut.");

            await Task.Delay(SimulatedDelayMs, ct);

            var pemesanan = NewPemesanan(req, kamar, "safe");
            // Satu baris RoomNight per malam menginap -> dijaga UNIQUE INDEX (KamarId, Tanggal)
            for (var d = req.TanggalCheckIn; d < req.TanggalCheckOut; d = d.AddDays(1))
                pemesanan.RoomNights.Add(new RoomNight { KamarId = req.KamarId, Tanggal = d });

            db.DaftarPemesanan.Add(pemesanan);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            log.LogInformation("Pemesanan {KodePemesanan} dibuat untuk kamar {NomorKamar}", pemesanan.KodePemesanan, kamar.Nomor);
            return new PemesananResult(201, pemesanan);
        }
        // Lapis 3: UNIQUE CONSTRAINT - error 2601/2627 = duplicate key.
        // Transaksi otomatis di-rollback (tidak di-commit).
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            log.LogWarning("Double booking dicegah oleh unique constraint (kamar {KamarId})", req.KamarId);
            return new PemesananResult(409, Error: "Kamar baru saja dipesan oleh pengguna lain.");
        }
        finally
        {
            gate.Release();
        }
    }

    // ============================================================
    // 2) VERSI UNSAFE - HANYA UNTUK DEMO RACE CONDITION
    //    (check-then-act tanpa lock & tanpa transaction)
    // ============================================================
    public async Task<PemesananResult> CreateUnsafeAsync(CreatePemesananRequest req, CancellationToken ct = default)
    {
        var invalid = await ValidateAsync(req, ct);
        if (invalid is not null) return invalid;
        var kamar = (await db.DaftarKamar.FindAsync([req.KamarId], ct))!;

        // CHECK: semua request yang datang bersamaan melihat "kamar masih kosong"
        if (await HasOverlapAsync(req.KamarId, req.TanggalCheckIn, req.TanggalCheckOut, ct))
            return new PemesananResult(409, Error: "Kamar sudah dipesan pada tanggal tersebut.");

        await Task.Delay(SimulatedDelayMs, ct); // <- jendela race condition

        // ACT: semuanya menyimpan pemesanan -> DOUBLE BOOKING
        var pemesanan = NewPemesanan(req, kamar, "unsafe");
        db.DaftarPemesanan.Add(pemesanan);
        await db.SaveChangesAsync(ct);
        return new PemesananResult(201, pemesanan);
    }

    // ============================================================
    // 3) PEMBAYARAN - memanggil Pembayaran Service (REST antar-service)
    // ============================================================
    public async Task<PemesananResult> PayAsync(string kode, string metodePembayaran, CancellationToken ct = default)
    {
        var pemesanan = await db.DaftarPemesanan.Include(p => p.Kamar)
            .FirstOrDefaultAsync(p => p.KodePemesanan == kode, ct);
        if (pemesanan is null) return new PemesananResult(404, Error: "Pemesanan tidak ditemukan.");
        if (pemesanan.Status != StatusPemesanan.MenungguPembayaran)
            return new PemesananResult(409, Error: $"Pemesanan berstatus {pemesanan.Status} sehingga tidak bisa dibayar.");

        PembayaranResponse result;
        try
        {
            // KodePemesanan dipakai sebagai idempotency key di Pembayaran Service,
            // sehingga request ganda tidak menyebabkan pembayaran ganda.
            result = await payment.PayAsync(
                new PembayaranRequest(pemesanan.KodePemesanan, pemesanan.TotalHarga, metodePembayaran), ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            log.LogError(ex, "Pembayaran Service tidak dapat dihubungi");
            return new PemesananResult(503, Error: "Layanan pembayaran sedang tidak tersedia. Silakan coba lagi nanti.");
        }

        if (result.Status != "SUCCESS")
            return new PemesananResult(402, Error: "Pembayaran ditolak. Periksa kembali metode pembayaran dan nominalnya.");

        // Update bersyarat (optimistic): hanya berhasil jika status MASIH MenungguPembayaran.
        var affected = await db.DaftarPemesanan
            .Where(p => p.Id == pemesanan.Id && p.Status == StatusPemesanan.MenungguPembayaran)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Status, StatusPemesanan.Dikonfirmasi)
                .SetProperty(p => p.PembayaranId, result.PembayaranId), ct);

        if (affected == 0)
            return new PemesananResult(409, Error: "Status pemesanan berubah saat pembayaran sedang diproses.");

        await db.Entry(pemesanan).ReloadAsync(ct);
        return new PemesananResult(200, pemesanan);
    }

    // ============================================================
    // 4) PEMBATALAN - membebaskan kembali malam-malam kamar
    // ============================================================
    public async Task<PemesananResult> CancelAsync(string kode, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var pemesanan = await db.DaftarPemesanan.Include(p => p.Kamar).Include(p => p.RoomNights)
            .FirstOrDefaultAsync(p => p.KodePemesanan == kode, ct);
        if (pemesanan is null) return new PemesananResult(404, Error: "Pemesanan tidak ditemukan.");
        if (pemesanan.Status == StatusPemesanan.Dibatalkan)
            return new PemesananResult(409, Error: "Pemesanan sudah dibatalkan.");

        pemesanan.Status = StatusPemesanan.Dibatalkan;
        db.RoomNights.RemoveRange(pemesanan.RoomNights);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new PemesananResult(200, pemesanan);
    }

    // ------------------------------------------------------------
    private async Task<bool> AcquireKamarLockAsync(int kamarId, CancellationToken ct)
    {
        var result = new SqlParameter("@result", System.Data.SqlDbType.Int)
        {
            Direction = System.Data.ParameterDirection.Output
        };
        await db.Database.ExecuteSqlRawAsync(
            "EXEC @result = sp_getapplock @Resource = @res, @LockMode = 'Exclusive', " +
            "@LockOwner = 'Transaction', @LockTimeout = 15000;",
            [result, new SqlParameter("@res", $"kamar-{kamarId}")], ct);
        return (int)result.Value >= 0; // 0 = langsung dapat, 1 = dapat setelah menunggu
    }

    private async Task<PemesananResult?> ValidateAsync(CreatePemesananRequest req, CancellationToken ct)
    {
        if (req.TanggalCheckOut <= req.TanggalCheckIn)
            return new PemesananResult(400, Error: "Tanggal check-out harus setelah check-in.");
        if (req.TanggalCheckIn < DateOnly.FromDateTime(DateTime.Today))
            return new PemesananResult(400, Error: "Tanggal check-in tidak boleh sebelum hari ini.");
        if (req.TanggalCheckOut.DayNumber - req.TanggalCheckIn.DayNumber > 30)
            return new PemesananResult(400, Error: "Lama menginap maksimal 30 malam.");
        if (!await db.DaftarKamar.AnyAsync(k => k.Id == req.KamarId, ct))
            return new PemesananResult(404, Error: "Kamar tidak ditemukan.");
        return null;
    }

    private Task<bool> HasOverlapAsync(int kamarId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct) =>
        // Dua rentang [a,b) dan [c,d) bertabrakan jika a < d && c < b
        db.DaftarPemesanan.AnyAsync(p => p.KamarId == kamarId
                                         && p.Status != StatusPemesanan.Dibatalkan
                                         && p.TanggalCheckIn < checkOut && checkIn < p.TanggalCheckOut, ct);

    private static Pemesanan NewPemesanan(CreatePemesananRequest req, Kamar kamar, string via) => new()
    {
        KodePemesanan = "HB-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
        KamarId = kamar.Id,
        Kamar = kamar,
        NamaTamu = req.NamaTamu,
        EmailTamu = req.EmailTamu,
        TanggalCheckIn = req.TanggalCheckIn,
        TanggalCheckOut = req.TanggalCheckOut,
        TotalHarga = kamar.HargaPerMalam * (req.TanggalCheckOut.DayNumber - req.TanggalCheckIn.DayNumber),
        DibuatMelalui = via
    };
}
