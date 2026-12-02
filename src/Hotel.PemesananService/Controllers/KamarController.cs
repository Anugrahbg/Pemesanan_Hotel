using Hotel.PemesananService.Data;
using Hotel.PemesananService.Dtos;
using Hotel.PemesananService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.PemesananService.Controllers;

[ApiController]
[Route("api/kamar")]
public class KamarController(HotelDbContext db) : ControllerBase
{
    /// <summary>Daftar semua kamar.</summary>
    [HttpGet]
    public async Task<ActionResult<List<Kamar>>> GetAll() =>
        await db.DaftarKamar.AsNoTracking().OrderBy(k => k.Nomor).ToListAsync();

    /// <summary>Detail satu kamar.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Kamar>> GetById(int id) =>
        await db.DaftarKamar.FindAsync(id) is { } kamar
            ? kamar
            : NotFound(new ErrorResponse("Kamar tidak ditemukan."));

    /// <summary>Kamar yang tersedia pada rentang tanggal tertentu.</summary>
    /// <example>GET /api/kamar/available?tanggalCheckIn=2026-12-10&amp;tanggalCheckOut=2026-12-12</example>
    [HttpGet("available")]
    public async Task<ActionResult<List<Kamar>>> GetAvailable(
        [FromQuery] DateOnly tanggalCheckIn, [FromQuery] DateOnly tanggalCheckOut)
    {
        if (tanggalCheckOut <= tanggalCheckIn)
            return BadRequest(new ErrorResponse("Tanggal check-out harus setelah check-in."));

        return await db.DaftarKamar.AsNoTracking()
            .Where(k => !db.DaftarPemesanan.Any(p => p.KamarId == k.Id
                                                     && p.Status != StatusPemesanan.Dibatalkan
                                                     && p.TanggalCheckIn < tanggalCheckOut && tanggalCheckIn < p.TanggalCheckOut))
            .OrderBy(k => k.Nomor)
            .ToListAsync();
    }

    /// <summary>Jumlah seluruh kamar.</summary>
    [HttpGet("count")]
    public async Task<ActionResult<int>> Count() => await db.DaftarKamar.CountAsync();
}
