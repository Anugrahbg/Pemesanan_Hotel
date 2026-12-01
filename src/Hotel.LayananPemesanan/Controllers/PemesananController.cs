using Hotel.LayananPemesanan.Data;
using Hotel.LayananPemesanan.Dtos;
using Hotel.LayananPemesanan.Models;
using Hotel.LayananPemesanan.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.LayananPemesanan.Controllers;

[ApiController]
[Route("api/pemesanan")]
public class PemesananController(HotelDbContext db, PengelolaPemesanan pengelola) : ControllerBase
{
    /// <summary>Daftar semua pemesanan.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ResponsPemesanan>>> AmbilSemua()
    {
        var daftar = await db.DaftarPemesanan.AsNoTracking().Include(p => p.Kamar)
            .OrderByDescending(p => p.DibuatPada).ToListAsync();
        return daftar.Select(ResponsPemesanan.Dari).ToList();
    }

    /// <summary>Detail pemesanan berdasarkan kode pemesanan.</summary>
    [HttpGet("{kode}")]
    public async Task<ActionResult<ResponsPemesanan>> AmbilBerdasarkanKode(string kode)
    {
        var p = await db.DaftarPemesanan.AsNoTracking().Include(x => x.Kamar)
            .FirstOrDefaultAsync(x => x.KodePemesanan == kode);
        return p is null
            ? NotFound(new ResponsKesalahan("Pemesanan tidak ditemukan."))
            : ResponsPemesanan.Dari(p);
    }

    /// <summary>Membuat pemesanan (AMAN dari race condition).</summary>
    [HttpPost]
    [ProducesResponseType<ResponsPemesanan>(StatusCodes.Status201Created)]
    [ProducesResponseType<ResponsKesalahan>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Buat(PermintaanPemesanan permintaan, CancellationToken ct) =>
        KeHasilAksi(await pengelola.BuatAmanAsync(permintaan, ct));

    /// <summary>Membuat pemesanan TANPA sinkronisasi - hanya untuk demo race condition.</summary>
    [HttpPost("tidak-aman")]
    public async Task<IActionResult> BuatTidakAman(PermintaanPemesanan permintaan, CancellationToken ct) =>
        KeHasilAksi(await pengelola.BuatTidakAmanAsync(permintaan, ct));

    /// <summary>Membayar pemesanan (memanggil Layanan Pembayaran).</summary>
    [HttpPost("{kode}/bayar")]
    public async Task<IActionResult> Bayar(string kode, PermintaanBayar permintaan, CancellationToken ct) =>
        KeHasilAksi(await pengelola.BayarAsync(kode, permintaan.Metode, ct));

    /// <summary>Membatalkan pemesanan.</summary>
    [HttpPost("{kode}/batal")]
    public async Task<IActionResult> Batal(string kode, CancellationToken ct) =>
        KeHasilAksi(await pengelola.BatalkanAsync(kode, ct));

    /// <summary>Jumlah seluruh pemesanan aktif (tidak dibatalkan).</summary>
    [HttpGet("jumlah")]
    public async Task<ActionResult<int>> Jumlah() =>
        await db.DaftarPemesanan.CountAsync(p => p.Status != StatusPemesanan.Dibatalkan);

    private IActionResult KeHasilAksi(HasilPemesanan hasil)
    {
        if (!hasil.Berhasil) return StatusCode(hasil.KodeStatus, new ResponsKesalahan(hasil.Kesalahan!));
        var isi = ResponsPemesanan.Dari(hasil.Pemesanan!);
        return hasil.KodeStatus == 201
            ? CreatedAtAction(nameof(AmbilBerdasarkanKode), new { kode = isi.KodePemesanan }, isi)
            : Ok(isi);
    }
}
