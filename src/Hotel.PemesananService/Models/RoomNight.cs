namespace Hotel.PemesananService.Models;

/// <summary>
/// Satu baris = satu kamar terpakai pada satu malam (room night).
/// Tabel ini memiliki UNIQUE INDEX (KamarId, Tanggal) sehingga database
/// MENOLAK dua pemesanan aktif pada kamar dan malam yang sama,
/// walaupun request datang bersamaan dari beberapa instance service.
/// </summary>
public class RoomNight
{
    public int Id { get; set; }
    public int KamarId { get; set; }
    public DateOnly Tanggal { get; set; }
    public int PemesananId { get; set; }
    public Pemesanan? Pemesanan { get; set; }
}
