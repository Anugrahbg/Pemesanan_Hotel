using Hotel.LayananPemesanan.Data;
using Hotel.LayananPemesanan.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.LayananPemesanan.Controllers;

/// <summary>Endpoint bantu untuk pengujian dan demo (bukan untuk produksi).</summary>
[ApiController]
[Route("api/admin")]
public class AdminController(HotelDbContext db, IConfiguration config) : ControllerBase
{
    /// <summary>Menghapus semua data pemesanan (reset sebelum pengujian).</summary>
    [HttpPost("reset")]
    public async Task<IActionResult> Reset()
    {
        await db.DaftarKamarTerpakai.ExecuteDeleteAsync();
        var dihapus = await db.DaftarPemesanan.ExecuteDeleteAsync();
        return Ok(new { pesan = "Data pemesanan dihapus.", dihapus });
    }

    /// <summary>Mendeteksi DOUBLE BOOKING (dua pemesanan aktif yang bertabrakan di kamar yang sama).</summary>
    [HttpGet("konflik")]
    public async Task<IActionResult> Konflik()
    {
        var aktif = await db.DaftarPemesanan.AsNoTracking()
            .Where(p => p.Status != StatusPemesanan.Dibatalkan)
            .OrderBy(p => p.KamarId).ThenBy(p => p.DibuatPada).ToListAsync();

        var konflik =
            from a in aktif
            from b in aktif
            where a.Id < b.Id && a.KamarId == b.KamarId
                  && a.TanggalMasuk < b.TanggalKeluar && b.TanggalMasuk < a.TanggalKeluar
            select new
            {
                kamarId = a.KamarId,
                pemesananA = a.KodePemesanan,
                pemesananB = b.KodePemesanan,
                melaluiA = a.DibuatMelalui,
                melaluiB = b.DibuatMelalui
            };

        var daftar = konflik.ToList();
        return Ok(new { pemesananAktif = aktif.Count, jumlahDoubleBooking = daftar.Count, rincian = daftar });
    }

    /// <summary>Health check + identitas instance (berguna saat menjalankan beberapa instance).</summary>
    [HttpGet("/health")]
    public IActionResult Kesehatan() =>
        Ok(new { layanan = "LayananPemesanan", instance = config["NamaInstance"], status = "UP", waktu = DateTime.UtcNow });
}
