using Hotel.PemesananService.Data;
using Hotel.PemesananService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.PemesananService.Controllers;

/// <summary>Endpoint bantu untuk pengujian dan demo (bukan untuk produksi).</summary>
[ApiController]
[Route("api/admin")]
public class AdminController(HotelDbContext db, IConfiguration config) : ControllerBase
{
    /// <summary>Menghapus semua data pemesanan (reset sebelum pengujian).</summary>
    [HttpPost("reset")]
    public async Task<IActionResult> Reset()
    {
        await db.RoomNights.ExecuteDeleteAsync();
        var deleted = await db.DaftarPemesanan.ExecuteDeleteAsync();
        return Ok(new { message = "Data pemesanan dihapus.", deleted });
    }

    /// <summary>Mendeteksi DOUBLE BOOKING (dua pemesanan aktif yang bertabrakan di kamar yang sama).</summary>
    [HttpGet("conflicts")]
    public async Task<IActionResult> Conflicts()
    {
        var active = await db.DaftarPemesanan.AsNoTracking()
            .Where(p => p.Status != StatusPemesanan.Dibatalkan)
            .OrderBy(p => p.KamarId).ThenBy(p => p.DibuatPada).ToListAsync();

        var conflicts =
            from a in active
            from b in active
            where a.Id < b.Id && a.KamarId == b.KamarId
                  && a.TanggalCheckIn < b.TanggalCheckOut && b.TanggalCheckIn < a.TanggalCheckOut
            select new
            {
                kamarId = a.KamarId,
                pemesananA = a.KodePemesanan,
                pemesananB = b.KodePemesanan,
                dibuatMelaluiA = a.DibuatMelalui,
                dibuatMelaluiB = b.DibuatMelalui
            };

        var list = conflicts.ToList();
        return Ok(new { pemesananAktif = active.Count, jumlahDoubleBooking = list.Count, details = list });
    }

    /// <summary>Health check + identitas instance (berguna saat menjalankan beberapa instance).</summary>
    [HttpGet("/health")]
    public IActionResult Health() =>
        Ok(new { service = "PemesananService", instance = config["InstanceName"], status = "UP", time = DateTime.UtcNow });
}
