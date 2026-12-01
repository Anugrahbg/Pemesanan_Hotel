using Hotel.LayananPemesanan.Dtos;

namespace Hotel.LayananPemesanan.Services;

/// <summary>
/// Komunikasi antar-service (IPC) via REST API + JSON.
/// Layanan Pemesanan bertindak sebagai CLIENT terhadap Layanan Pembayaran.
/// </summary>
public class KlienPembayaran(HttpClient http)
{
    public async Task<ResponsPembayaran> BayarAsync(PermintaanPembayaran permintaan, CancellationToken ct = default)
    {
        // HTTP POST http://localhost:5002/api/pembayaran  (body JSON)
        using var respons = await http.PostAsJsonAsync("api/pembayaran", permintaan, ct);
        respons.EnsureSuccessStatusCode();
        return (await respons.Content.ReadFromJsonAsync<ResponsPembayaran>(ct))!;
    }
}
