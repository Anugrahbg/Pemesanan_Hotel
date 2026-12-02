using Hotel.PemesananService.Data;
using Hotel.PemesananService.Dtos;
using Hotel.PemesananService.Models;
using Hotel.PemesananService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.PemesananService.Controllers;

[ApiController]
[Route("api/pemesanan")]
public class PemesananController(HotelDbContext db, PemesananManager manager) : ControllerBase
{
    /// <summary>Daftar semua pemesanan.</summary>
    [HttpGet]
    public async Task<ActionResult<List<PemesananResponse>>> GetAll()
    {
        var list = await db.DaftarPemesanan.AsNoTracking().Include(p => p.Kamar)
            .OrderByDescending(p => p.DibuatPada).ToListAsync();
        return list.Select(PemesananResponse.From).ToList();
    }

    /// <summary>Detail pemesanan berdasarkan kode pemesanan.</summary>
    [HttpGet("{kode}")]
    public async Task<ActionResult<PemesananResponse>> GetByKode(string kode)
    {
        var p = await db.DaftarPemesanan.AsNoTracking().Include(x => x.Kamar)
            .FirstOrDefaultAsync(x => x.KodePemesanan == kode);
        return p is null
            ? NotFound(new ErrorResponse("Pemesanan tidak ditemukan."))
            : PemesananResponse.From(p);
    }

    /// <summary>Membuat pemesanan (SAFE dari race condition).</summary>
    [HttpPost]
    [ProducesResponseType<PemesananResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreatePemesananRequest request, CancellationToken ct) =>
        ToActionResult(await manager.CreateSafeAsync(request, ct));

    /// <summary>Membuat pemesanan TANPA sinkronisasi - hanya untuk demo race condition.</summary>
    [HttpPost("unsafe")]
    public async Task<IActionResult> CreateUnsafe(CreatePemesananRequest request, CancellationToken ct) =>
        ToActionResult(await manager.CreateUnsafeAsync(request, ct));

    /// <summary>Membayar pemesanan (memanggil Pembayaran Service).</summary>
    [HttpPost("{kode}/pay")]
    public async Task<IActionResult> Pay(string kode, PayPemesananRequest request, CancellationToken ct) =>
        ToActionResult(await manager.PayAsync(kode, request.MetodePembayaran, ct));

    /// <summary>Membatalkan pemesanan.</summary>
    [HttpPost("{kode}/cancel")]
    public async Task<IActionResult> Cancel(string kode, CancellationToken ct) =>
        ToActionResult(await manager.CancelAsync(kode, ct));

    /// <summary>Jumlah seluruh pemesanan aktif (tidak dibatalkan).</summary>
    [HttpGet("count")]
    public async Task<ActionResult<int>> Count() =>
        await db.DaftarPemesanan.CountAsync(p => p.Status != StatusPemesanan.Dibatalkan);

    private IActionResult ToActionResult(PemesananResult r)
    {
        if (!r.Ok) return StatusCode(r.StatusCode, new ErrorResponse(r.Error!));
        var body = PemesananResponse.From(r.Pemesanan!);
        return r.StatusCode == 201
            ? CreatedAtAction(nameof(GetByKode), new { kode = body.KodePemesanan }, body)
            : Ok(body);
    }
}
