using System.Collections.Concurrent;

namespace Hotel.LayananPemesanan.Services;

/// <summary>
/// MUTEX per kamar (in-process). Request untuk kamar yang SAMA akan antre satu per satu,
/// sedangkan kamar yang BERBEDA tetap bisa diproses paralel.
/// Catatan: mutex ini hanya berlaku di dalam SATU proses/instance.
/// Untuk banyak instance, perlindungan dilakukan di database
/// (distributed lock sp_getapplock + transaction + unique index).
/// </summary>
public class PenyediaKunciKamar
{
    private readonly ConcurrentDictionary<int, SemaphoreSlim> _kunci = new();

    public SemaphoreSlim Untuk(int kamarId) => _kunci.GetOrAdd(kamarId, _ => new SemaphoreSlim(1, 1));
}
