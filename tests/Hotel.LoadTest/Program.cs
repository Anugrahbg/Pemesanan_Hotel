using System.Net.Http.Json;

// Program load test: membuktikan RACE CONDITION dan solusi sinkronisasinya.
//
// Cara pakai:
//   dotnet run --project tests/Hotel.LoadTest                         (keduanya, 20 request, 1 instance)
//   dotnet run --project tests/Hotel.LoadTest -- unsafe 30
//   dotnet run --project tests/Hotel.LoadTest -- safe 30 http://localhost:5001,http://localhost:5003
//
// Argumen: [mode: safe | unsafe | both] [jumlah request] [daftar URL dipisah koma]

var mode = args.Length > 0 ? args[0] : "both";
var requestCount = args.Length > 1 ? int.Parse(args[1]) : 20;
var baseUrls = (args.Length > 2 ? args[2] : "http://localhost:5001").Split(',', StringSplitOptions.RemoveEmptyEntries);
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

if (mode is "unsafe" or "both") await RunAsync("unsafe");
if (mode is "safe" or "both") await RunAsync("safe");

async Task RunAsync(string variant)
{
    Console.WriteLine($"\n=== PENGUJIAN: pemesanan {variant.ToUpper()} | {requestCount} request bersamaan | {baseUrls.Length} instance ===");
    await http.PostAsync($"{baseUrls[0]}/api/admin/reset", null);

    var checkIn = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
    var checkOut = checkIn.AddDays(2);
    var route = variant == "safe" ? "api/pemesanan" : "api/pemesanan/unsafe";

    var gate = new TaskCompletionSource();   // semua request dilepas serentak
    var tasks = Enumerable.Range(1, requestCount).Select(async i =>
    {
        await gate.Task;
        var url = $"{baseUrls[i % baseUrls.Length]}/{route}";
        var payload = new
        {
            kamarId = 1,
            namaTamu = $"Tamu {i}",
            emailTamu = $"tamu{i}@example.com",
            tanggalCheckIn = checkIn,
            tanggalCheckOut = checkOut
        };
        using var response = await http.PostAsJsonAsync(url, payload);
        return (int)response.StatusCode;
    }).ToList();

    var stopwatch = System.Diagnostics.Stopwatch.StartNew();
    gate.SetResult();
    var results = await Task.WhenAll(tasks);
    stopwatch.Stop();

    foreach (var g in results.GroupBy(x => x).OrderBy(g => g.Key))
        Console.WriteLine($"  HTTP {g.Key}: {g.Count()} request");
    Console.WriteLine($"  Waktu total: {stopwatch.ElapsedMilliseconds} ms");

    var report = await http.GetStringAsync($"{baseUrls[0]}/api/admin/conflicts");
    Console.WriteLine($"  Laporan konflik: {report}");
    Console.WriteLine(variant == "safe"
        ? "  Harapan: tepat 1 request HTTP 201, sisanya 409, jumlahDoubleBooking = 0."
        : "  Harapan: banyak HTTP 201 sekaligus -> jumlahDoubleBooking > 0 (race condition terbukti).");
}
