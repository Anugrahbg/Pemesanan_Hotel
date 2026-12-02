using System.ComponentModel.DataAnnotations;

namespace Hotel.PembayaranService.Models;

/// <summary>Pesan JSON yang dikirim Pemesanan Service.</summary>
public record PembayaranRequest(
    [Required] string KodePemesanan,
    [Range(1, double.MaxValue)] decimal Nominal,
    [Required] string MetodePembayaran);

/// <summary>Pesan JSON balasan ke Pemesanan Service.</summary>
public record PembayaranResponse(
    string PembayaranId, string KodePemesanan, decimal Nominal, string MetodePembayaran, string Status, DateTime DiprosesPada);
