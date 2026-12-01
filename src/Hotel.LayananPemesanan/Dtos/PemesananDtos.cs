using System.ComponentModel.DataAnnotations;
using Hotel.LayananPemesanan.Models;

namespace Hotel.LayananPemesanan.Dtos;

public record PermintaanPemesanan(
    [Required] int KamarId,
    [Required, StringLength(100, MinimumLength = 2)] string NamaTamu,
    [Required, EmailAddress] string EmailTamu,
    [Required] DateOnly TanggalMasuk,
    [Required] DateOnly TanggalKeluar);

public record PermintaanBayar([Required] string Metode); // contoh: "VA_BCA", "QRIS", "CREDIT_CARD"

public record ResponsPemesanan(
    string KodePemesanan, int KamarId, string NomorKamar, string NamaTamu, string EmailTamu,
    DateOnly TanggalMasuk, DateOnly TanggalKeluar, int JumlahMalam, decimal TotalHarga,
    string Status, string? IdPembayaran, DateTime DibuatPada)
{
    public static ResponsPemesanan Dari(Pemesanan p) => new(
        p.KodePemesanan, p.KamarId, p.Kamar?.Nomor ?? "", p.NamaTamu, p.EmailTamu,
        p.TanggalMasuk, p.TanggalKeluar, p.TanggalKeluar.DayNumber - p.TanggalMasuk.DayNumber, p.TotalHarga,
        p.Status.ToString(), p.IdPembayaran, p.DibuatPada);
}

public record ResponsKesalahan(string Pesan);

/// <summary>Kontrak pesan ke Layanan Pembayaran (harus sama dengan sisi Layanan Pembayaran).</summary>
public record PermintaanPembayaran(string KodePemesanan, decimal Jumlah, string Metode);
public record ResponsPembayaran(string IdPembayaran, string KodePemesanan, decimal Jumlah, string Metode, string Status, DateTime DiprosesPada);
