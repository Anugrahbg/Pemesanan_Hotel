using System.Collections.Concurrent;
using Hotel.LayananPembayaran.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.LayananPembayaran.Controllers;

/// <summary>
/// Layanan Pembayaran (simulasi payment gateway).
/// Dipanggil oleh Layanan Pemesanan melalui REST API (JSON).
/// </summary>
[ApiController]
[Route("api/pembayaran")]
public class PembayaranController(IConfiguration config, ILogger<PembayaranController> log) : ControllerBase
{
    // Penyimpanan in-memory. Key = KodePemesanan (IDEMPOTENCY KEY).
    // ConcurrentDictionary aman diakses banyak thread sekaligus.
    private static readonly ConcurrentDictionary<string, Lazy<Task<ResponsPembayaran>>> DaftarPembayaran = new();

    private static readonly string[] MetodeDiizinkan = ["VA_BCA", "VA_BNI", "QRIS", "CREDIT_CARD", "EWALLET"];

    /// <summary>Memproses pembayaran. Request ganda dengan KodePemesanan sama tidak menagih dua kali.</summary>
    [HttpPost]
    public async Task<ActionResult<ResponsPembayaran>> Bayar(PermintaanPembayaran req)
    {
        // GetOrAdd + Lazy: walaupun 2 request datang bersamaan untuk pemesanan yang sama,
        // proses pembayaran HANYA dijalankan satu kali (idempotent).
        var malas = DaftarPembayaran.GetOrAdd(req.KodePemesanan,
            _ => new Lazy<Task<ResponsPembayaran>>(() => ProsesAsync(req)));
        var hasil = await malas.Value;

        log.LogInformation("Pembayaran {Id} untuk {Kode}: {Status}", hasil.IdPembayaran, hasil.KodePemesanan, hasil.Status);
        return Ok(hasil);
    }

    /// <summary>Melihat status pembayaran berdasarkan kode pemesanan.</summary>
    [HttpGet("{kodePemesanan}")]
    public async Task<ActionResult<ResponsPembayaran>> Ambil(string kodePemesanan) =>
        DaftarPembayaran.TryGetValue(kodePemesanan, out var p)
            ? await p.Value
            : NotFound(new { pesan = "Pembayaran tidak ditemukan." });

    /// <summary>Daftar semua pembayaran.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ResponsPembayaran>>> AmbilSemua() =>
        Ok(await Task.WhenAll(DaftarPembayaran.Values.Select(v => v.Value)));

    [HttpGet("/health")]
    public IActionResult Kesehatan() =>
        Ok(new { layanan = "LayananPembayaran", status = "UP", waktu = DateTime.UtcNow });

    private async Task<ResponsPembayaran> ProsesAsync(PermintaanPembayaran req)
    {
        // Simulasi waktu proses bank / payment gateway
        await Task.Delay(config.GetValue("Pembayaran:JedaSimulasiMs", 300));

        var batas = config.GetValue<decimal>("Pembayaran:BatasMaksimal", 50_000_000);
        var berhasil = MetodeDiizinkan.Contains(req.Metode.ToUpperInvariant()) && req.Jumlah <= batas;

        return new ResponsPembayaran(
            IdPembayaran: "PAY-" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(),
            KodePemesanan: req.KodePemesanan,
            Jumlah: req.Jumlah,
            Metode: req.Metode.ToUpperInvariant(),
            Status: berhasil ? "BERHASIL" : "GAGAL",
            DiprosesPada: DateTime.UtcNow);
    }
}
