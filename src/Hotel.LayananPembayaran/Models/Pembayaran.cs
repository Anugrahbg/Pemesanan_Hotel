using System.ComponentModel.DataAnnotations;

namespace Hotel.LayananPembayaran.Models;

/// <summary>Pesan JSON yang dikirim Layanan Pemesanan.</summary>
public record PermintaanPembayaran(
    [Required] string KodePemesanan,
    [Range(1, double.MaxValue)] decimal Jumlah,
    [Required] string Metode);

/// <summary>Pesan JSON balasan ke Layanan Pemesanan.</summary>
public record ResponsPembayaran(
    string IdPembayaran, string KodePemesanan, decimal Jumlah, string Metode, string Status, DateTime DiprosesPada);
