using System.Net.Http.Json;

// Program uji beban: membuktikan RACE CONDITION dan solusi sinkronisasinya.
//
// Cara pakai:
//   dotnet run --project tests/Hotel.UjiBeban                         (keduanya, 20 request, 1 instance)
//   dotnet run --project tests/Hotel.UjiBeban -- tidak-aman 30
//   dotnet run --project tests/Hotel.UjiBeban -- aman 30 http://localhost:5001,http://localhost:5003
//
// Argumen: [mode: aman | tidak-aman | keduanya] [jumlah request] [daftar URL dipisah koma]

var mode = args.Length > 0 ? args[0] : "keduanya";
var jumlah = args.Length > 1 ? int.Parse(args[1]) : 20;
var daftarUrl = (args.Length > 2 ? args[2] : "http://localhost:5001").Split(',', StringSplitOptions.RemoveEmptyEntries);

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

if (mode is "tidak-aman" or "keduanya") await Jalankan("tidak-aman");
if (mode is "aman" or "keduanya") await Jalankan("aman");

async Task Jalankan(string jenis)
{
    Console.WriteLine($"\n=== PENGUJIAN: pemesanan {jenis.ToUpper()} | {jumlah} request bersamaan | {daftarUrl.Length} instance ===");
    await http.PostAsync($"{daftarUrl[0]}/api/admin/reset", null);

    var masuk = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
    var keluar = masuk.AddDays(2);
    var jalur = jenis == "aman" ? "api/pemesanan" : "api/pemesanan/tidak-aman";

    var gerbang = new TaskCompletionSource();   // semua request dilepas serentak
    var tugas = Enumerable.Range(1, jumlah).Select(async i =>
    {
        await gerbang.Task;
        var url = $"{daftarUrl[i % daftarUrl.Length]}/{jalur}";
        var isi = new { kamarId = 1, namaTamu = $"Tamu {i}", emailTamu = $"tamu{i}@contoh.com", tanggalMasuk = masuk, tanggalKeluar = keluar };
        using var respons = await http.PostAsJsonAsync(url, isi);
        return (int)respons.StatusCode;
    }).ToList();

    var jam = System.Diagnostics.Stopwatch.StartNew();
    gerbang.SetResult();
    var hasil = await Task.WhenAll(tugas);
    jam.Stop();

    foreach (var g in hasil.GroupBy(x => x).OrderBy(g => g.Key))
        Console.WriteLine($"  HTTP {g.Key}: {g.Count()} request");
    Console.WriteLine($"  Waktu total: {jam.ElapsedMilliseconds} ms");

    var laporan = await http.GetStringAsync($"{daftarUrl[0]}/api/admin/konflik");
    Console.WriteLine($"  Laporan konflik: {laporan}");
    Console.WriteLine(jenis == "aman"
        ? "  Harapan: tepat 1 request HTTP 201, sisanya 409, jumlahDoubleBooking = 0."
        : "  Harapan: banyak HTTP 201 sekaligus -> jumlahDoubleBooking > 0 (race condition terbukti).");
}
