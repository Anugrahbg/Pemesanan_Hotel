<<<<<<< HEAD
<<<<<<< HEAD
# Sistem Pemesanan Kamar Hotel (UTS Sistem Terdistribusi)

Studi kasus no. 8: **Sistem Pemesanan Kamar Hotel**. ASP.NET Core Web API (.NET 8) + Entity Framework Core + SQL Server LocalDB + Swagger.

## Struktur solusi

| Proyek | Peran | Port |
|---|---|---|
| `src/Hotel.LayananPemesanan` | Layanan utama: kamar, pemesanan, pembatalan, sinkronisasi | 5001 (instance 1), 5003 (instance 2) |
| `src/Hotel.LayananPembayaran` | Layanan pembayaran (simulasi payment gateway) | 5002 |
| `tests/Hotel.UjiBeban` | Program uji beban pembuktian race condition | - |

Arsitektur: **Microservices** (2 layanan) dengan komunikasi **REST API + JSON**; Layanan Pemesanan memanggil Layanan Pembayaran lewat `KlienPembayaran`.

## Paket NuGet (Layanan Pemesanan)
- Microsoft.EntityFrameworkCore.SqlServer
- Microsoft.EntityFrameworkCore.Tools
- Swashbuckle.AspNetCore

## Cara menjalankan
1. Buka `PemesananHotel.slnx` di Visual Studio.
2. Buka **Tools > NuGet Package Manager > Package Manager Console**, pilih Default project `Hotel.LayananPemesanan`, lalu jalankan:
   ```
   Add-Migration AwalBuat
   Update-Database
   ```
   Database `PemesananHotelDb` beserta tabel `Kamar`, `Pemesanan`, `KamarTerpakai` akan dibuat di LocalDB (5 kamar contoh ikut terisi).
3. Pilih startup profile **Pemesanan + Pembayaran** (multiple startup), lalu Start. Swagger terbuka di:
   - http://localhost:5001/swagger
   - http://localhost:5002/swagger

## Daftar endpoint

**Layanan Pemesanan (5001)**
| Method | Endpoint | Fungsi |
|---|---|---|
| GET | /api/kamar | Daftar kamar |
| GET | /api/kamar/{id} | Detail kamar |
| GET | /api/kamar/tersedia?tanggalMasuk=&tanggalKeluar= | Kamar yang kosong pada rentang tanggal |
| GET | /api/kamar/jumlah | Jumlah kamar |
| GET | /api/pemesanan | Daftar pemesanan |
| GET | /api/pemesanan/{kode} | Detail pemesanan |
| GET | /api/pemesanan/jumlah | Jumlah pemesanan aktif |
| POST | /api/pemesanan | Buat pemesanan (AMAN: mutex + transaction + distributed lock + unique index) |
| POST | /api/pemesanan/tidak-aman | Buat pemesanan TANPA sinkronisasi (demo race condition) |
| POST | /api/pemesanan/{kode}/bayar | Bayar (memanggil Layanan Pembayaran) |
| POST | /api/pemesanan/{kode}/batal | Batalkan pemesanan |
| POST | /api/admin/reset | Hapus semua pemesanan (sebelum uji) |
| GET | /api/admin/konflik | Deteksi double booking |
| GET | /health | Health check + nama instance |

**Layanan Pembayaran (5002)**: `POST /api/pembayaran`, `GET /api/pembayaran`, `GET /api/pembayaran/{kodePemesanan}`, `GET /health`.

## Pemetaan ke soal UTS (CPMK09001)
| Soal | Lokasi di kode |
|---|---|
| 1. Arsitektur terdistribusi | Dua layanan terpisah (Microservices), database SQL Server bersama untuk Layanan Pemesanan |
| 2. IPC (REST API, JSON) | `Services/KlienPembayaran.cs` ke `Controllers/PembayaranController.cs`; kontrak pesan `PermintaanPembayaran` / `ResponsPembayaran` |
| 3A. Analisis race condition | `PengelolaPemesanan.BuatTidakAmanAsync` (check-then-act) |
| 3B. Solusi sinkronisasi | `PengelolaPemesanan.BuatAmanAsync`: Mutex (`PenyediaKunciKamar`), Transaction, Distributed Lock (`sp_getapplock`), Unique Index (`KamarTerpakai`) |

## Pengujian race condition
1. Jalankan kedua layanan (opsional: jalankan juga profil `LayananPemesanan-2` di port 5003).
2. `dotnet run --project tests/Hotel.UjiBeban -- keduanya 20`
   Untuk dua instance: `dotnet run --project tests/Hotel.UjiBeban -- aman 30 http://localhost:5001,http://localhost:5003`
3. Hasil yang diharapkan: mode `tidak-aman` menghasilkan banyak HTTP 201 dan `jumlahDoubleBooking` > 0; mode `aman` hanya 1 HTTP 201, sisanya 409, `jumlahDoubleBooking` = 0.
=======
# PemesananHotel
>>>>>>> 21b7d54c8691555d35ab6f8950969b9f474ce205
=======
# PemesananHotel

Aplikasi pemesanan hotel berbasis ASP.NET Core
dengan arsitektur Microservices.

## Services
- Hotel.LayananPemesanan
- Hotel.LayananPembayaran
- Hotel.ApiGateway

## Teknologi
- C#
- ASP.NET Core
- Entity Framework Core
- SQL Server
- REST API
- Swagger
>>>>>>> cb7d637f3becbf3b2d9af05baef68a69ace12631
