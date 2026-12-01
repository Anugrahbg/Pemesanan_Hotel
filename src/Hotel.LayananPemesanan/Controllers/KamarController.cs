using Hotel.LayananPemesanan.Data;
using Hotel.LayananPemesanan.Dtos;
using Hotel.LayananPemesanan.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.LayananPemesanan.Controllers;

[ApiController]
[Route("api/kamar")]
public class KamarController(HotelDbContext db) : ControllerBase
{
    /// <summary>Daftar semua kamar.</summary>
    [HttpGet]
    public async Task<ActionResult<List<Kamar>>> AmbilSemua() =>
        await db.DaftarKamar.AsNoTracking().OrderBy(k => k.Nomor).ToListAsync();

    /// <summary>Detail satu kamar.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Kamar>> AmbilBerdasarkanId(int id) =>
        await db.DaftarKamar.FindAsync(id) is { } kamar
            ? kamar
            : NotFound(new ResponsKesalahan("Kamar tidak ditemukan."));

    /// <summary>Kamar yang tersedia pada rentang tanggal tertentu.</summary>
    /// <example>GET /api/kamar/tersedia?tanggalMasuk=2026-12-10&amp;tanggalKeluar=2026-12-12</example>
    [HttpGet("tersedia")]
    public async Task<ActionResult<List<Kamar>>> AmbilTersedia(
        [FromQuery] DateOnly tanggalMasuk, [FromQuery] DateOnly tanggalKeluar)
    {
        if (tanggalKeluar <= tanggalMasuk)
            return BadRequest(new ResponsKesalahan("Tanggal check-out harus setelah check-in."));

        return await db.DaftarKamar.AsNoTracking()
            .Where(k => !db.DaftarPemesanan.Any(p => p.KamarId == k.Id
                                                     && p.Status != StatusPemesanan.Dibatalkan
                                                     && p.TanggalMasuk < tanggalKeluar && tanggalMasuk < p.TanggalKeluar))
            .OrderBy(k => k.Nomor)
            .ToListAsync();
    }

    /// <summary>Jumlah seluruh kamar.</summary>
    [HttpGet("jumlah")]
    public async Task<ActionResult<int>> Jumlah() => await db.DaftarKamar.CountAsync();
}
