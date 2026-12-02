namespace Hotel.PemesananService.Models;

/// <summary>Data kamar hotel (master data).</summary>
public class Kamar
{
    public int Id { get; set; }
    public string Nomor { get; set; } = "";          // contoh: "101"
    public string Tipe { get; set; } = "";           // Standard / Deluxe / Suite
    public int Kapasitas { get; set; }
    public decimal HargaPerMalam { get; set; }
}
