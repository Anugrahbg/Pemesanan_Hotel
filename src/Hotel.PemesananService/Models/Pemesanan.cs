namespace Hotel.PemesananService.Models;

public enum StatusPemesanan
{
    MenungguPembayaran,   // sudah dipesan, menunggu pembayaran
    Dikonfirmasi,         // sudah dibayar
    Dibatalkan            // dibatalkan
}

/// <summary>Transaksi pemesanan kamar.</summary>
public class Pemesanan
{
    public int Id { get; set; }
    public string KodePemesanan { get; set; } = "";
    public int KamarId { get; set; }
    public Kamar? Kamar { get; set; }
    public string NamaTamu { get; set; } = "";
    public string EmailTamu { get; set; } = "";
    public DateOnly TanggalCheckIn { get; set; }
    public DateOnly TanggalCheckOut { get; set; }   // eksklusif (tanggal keluar)
    public decimal TotalHarga { get; set; }
    public StatusPemesanan Status { get; set; } = StatusPemesanan.MenungguPembayaran;
    public string? PembayaranId { get; set; }
    public DateTime DibuatPada { get; set; } = DateTime.UtcNow;
    public string DibuatMelalui { get; set; } = "safe"; // safe / unsafe (untuk demo race condition)
    public List<RoomNight> RoomNights { get; set; } = new();
}
