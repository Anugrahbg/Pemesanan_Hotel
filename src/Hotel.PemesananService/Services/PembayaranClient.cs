using Hotel.PemesananService.Dtos;

namespace Hotel.PemesananService.Services;

/// <summary>
/// Komunikasi antar-service (IPC) via REST API + JSON.
/// Pemesanan Service bertindak sebagai CLIENT terhadap Pembayaran Service.
/// </summary>
public class PembayaranClient(HttpClient http)
{
    public async Task<PembayaranResponse> PayAsync(PembayaranRequest request, CancellationToken ct = default)
    {
        // HTTP POST http://localhost:5002/api/pembayaran  (body JSON)
        using var response = await http.PostAsJsonAsync("api/pembayaran", request, ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PembayaranResponse>(ct))!;
    }
}
