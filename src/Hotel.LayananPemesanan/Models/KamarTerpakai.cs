namespace Hotel.LayananPemesanan.Models;

/// <summary>
/// Satu baris = satu kamar yang terpakai pada satu malam (tanggal tertentu).
/// Tabel ini memiliki UNIQUE INDEX (KamarId, Tanggal) sehingga database
/// MENOLAK dua pemesanan aktif pada kamar dan malam yang sama,
/// walaupun request datang bersamaan dari beberapa instance service.
/// </summary>
public class KamarTerpakai
{
    public int Id { get; set; }
    public int KamarId { get; set; }
    public DateOnly Tanggal { get; set; }
    public int PemesananId { get; set; }
    public Pemesanan? Pemesanan { get; set; }
}
