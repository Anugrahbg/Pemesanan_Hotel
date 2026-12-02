using System.Collections.Concurrent;

namespace Hotel.PemesananService.Services;

/// <summary>
/// MUTEX per kamar (in-process). Request untuk kamar yang SAMA akan antre satu per satu,
/// sedangkan kamar yang BERBEDA tetap bisa diproses paralel.
/// Catatan: mutex ini hanya berlaku di dalam SATU proses/instance.
/// Untuk banyak instance, perlindungan dilakukan di database
/// (distributed lock sp_getapplock + transaction + unique index).
/// </summary>
public class KamarLockProvider
{
    private readonly ConcurrentDictionary<int, SemaphoreSlim> _locks = new();

    public SemaphoreSlim For(int kamarId) => _locks.GetOrAdd(kamarId, _ => new SemaphoreSlim(1, 1));
}
