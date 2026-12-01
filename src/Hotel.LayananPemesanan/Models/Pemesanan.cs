namespace Hotel.LayananPemesanan.Models;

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
    public DateOnly TanggalMasuk { get; set; }       // check-in
    public DateOnly TanggalKeluar { get; set; }      // check-out (eksklusif)
    public decimal TotalHarga { get; set; }
    public StatusPemesanan Status { get; set; } = StatusPemesanan.MenungguPembayaran;
    public string? IdPembayaran { get; set; }
    public DateTime DibuatPada { get; set; } = DateTime.UtcNow;
    public string DibuatMelalui { get; set; } = "aman";   // aman / tidak-aman (untuk demo race condition)
    public List<KamarTerpakai> DaftarKamarTerpakai { get; set; } = new();
}
