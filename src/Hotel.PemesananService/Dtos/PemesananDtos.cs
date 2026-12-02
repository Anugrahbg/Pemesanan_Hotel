using System.ComponentModel.DataAnnotations;
using Hotel.PemesananService.Models;

namespace Hotel.PemesananService.Dtos;

public record CreatePemesananRequest(
    [Required] int KamarId,
    [Required, StringLength(100, MinimumLength = 2)] string NamaTamu,
    [Required, EmailAddress] string EmailTamu,
    [Required] DateOnly TanggalCheckIn,
    [Required] DateOnly TanggalCheckOut);

public record PayPemesananRequest([Required] string MetodePembayaran); // contoh: "VA_BCA", "QRIS", "CREDIT_CARD"

public record PemesananResponse(
    string KodePemesanan, int KamarId, string NomorKamar, string NamaTamu, string EmailTamu,
    DateOnly TanggalCheckIn, DateOnly TanggalCheckOut, int JumlahMalam, decimal TotalHarga,
    string Status, string? PembayaranId, DateTime DibuatPada)
{
    public static PemesananResponse From(Pemesanan p) => new(
        p.KodePemesanan, p.KamarId, p.Kamar?.Nomor ?? "", p.NamaTamu, p.EmailTamu,
        p.TanggalCheckIn, p.TanggalCheckOut, p.TanggalCheckOut.DayNumber - p.TanggalCheckIn.DayNumber, p.TotalHarga,
        p.Status.ToString(), p.PembayaranId, p.DibuatPada);
}

public record ErrorResponse(string Message);

/// <summary>Kontrak pesan ke Pembayaran Service (harus sama dengan sisi Pembayaran Service).</summary>
public record PembayaranRequest(string KodePemesanan, decimal Nominal, string MetodePembayaran);
public record PembayaranResponse(string PembayaranId, string KodePemesanan, decimal Nominal, string MetodePembayaran, string Status, DateTime DiprosesPada);
