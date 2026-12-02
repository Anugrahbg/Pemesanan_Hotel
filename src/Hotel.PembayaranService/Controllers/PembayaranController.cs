using System.Collections.Concurrent;
using Hotel.PembayaranService.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.PembayaranService.Controllers;

/// <summary>
/// Pembayaran Service (simulasi payment gateway).
/// Dipanggil oleh Pemesanan Service melalui REST API (JSON).
/// </summary>
[ApiController]
[Route("api/pembayaran")]
public class PembayaranController(IConfiguration config, ILogger<PembayaranController> log) : ControllerBase
{
    // Penyimpanan in-memory. Key = KodePemesanan (IDEMPOTENCY KEY).
    // ConcurrentDictionary aman diakses banyak thread sekaligus.
    private static readonly ConcurrentDictionary<string, Lazy<Task<PembayaranResponse>>> DaftarPembayaran = new();

    private static readonly string[] AllowedPaymentMethods = ["VA_BCA", "VA_BNI", "QRIS", "CREDIT_CARD", "EWALLET"];

    /// <summary>Memproses pembayaran. Request ganda dengan KodePemesanan sama tidak menagih dua kali.</summary>
    [HttpPost]
    public async Task<ActionResult<PembayaranResponse>> Pay(PembayaranRequest req)
    {
        // GetOrAdd + Lazy: walaupun 2 request datang bersamaan untuk pemesanan yang sama,
        // proses pembayaran HANYA dijalankan satu kali (idempotent).
        var lazy = DaftarPembayaran.GetOrAdd(req.KodePemesanan,
            _ => new Lazy<Task<PembayaranResponse>>(() => ProcessAsync(req)));
        var result = await lazy.Value;

        log.LogInformation("Pembayaran {PembayaranId} untuk {KodePemesanan}: {Status}",
            result.PembayaranId, result.KodePemesanan, result.Status);
        return Ok(result);
    }

    /// <summary>Melihat status pembayaran berdasarkan kode pemesanan.</summary>
    [HttpGet("{kodePemesanan}")]
    public async Task<ActionResult<PembayaranResponse>> Get(string kodePemesanan) =>
        DaftarPembayaran.TryGetValue(kodePemesanan, out var p)
            ? await p.Value
            : NotFound(new { message = "Pembayaran tidak ditemukan." });

    /// <summary>Daftar semua pembayaran.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PembayaranResponse>>> GetAll() =>
        Ok(await Task.WhenAll(DaftarPembayaran.Values.Select(v => v.Value)));

    [HttpGet("/health")]
    public IActionResult Health() =>
        Ok(new { service = "PembayaranService", status = "UP", time = DateTime.UtcNow });

    private async Task<PembayaranResponse> ProcessAsync(PembayaranRequest req)
    {
        // Simulasi waktu proses bank / payment gateway
        await Task.Delay(config.GetValue("Payment:SimulatedDelayMs", 300));

        var maxAmount = config.GetValue<decimal>("Payment:MaxAmount", 50_000_000);
        var ok = AllowedPaymentMethods.Contains(req.MetodePembayaran.ToUpperInvariant()) && req.Nominal <= maxAmount;

        return new PembayaranResponse(
            PembayaranId: "PAY-" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(),
            KodePemesanan: req.KodePemesanan,
            Nominal: req.Nominal,
            MetodePembayaran: req.MetodePembayaran.ToUpperInvariant(),
            Status: ok ? "SUCCESS" : "FAILED",
            DiprosesPada: DateTime.UtcNow);
    }
}
