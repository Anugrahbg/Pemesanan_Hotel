# Sistem Pemesanan Kamar Hotel (UTS Sistem Terdistribusi)

Studi kasus no. 8: **Sistem Pemesanan Kamar Hotel**. ASP.NET Core Web API (.NET 8) + Entity Framework Core + SQL Server LocalDB + Swagger.

## Struktur solusi

| Proyek | Peran | Port |
|---|---|---|
| `src/Hotel.PemesananService` | Service utama: kamar, pemesanan, pembatalan, sinkronisasi | 5001 (instance 1), 5003 (instance 2) |
| `src/Hotel.PembayaranService` | Service pembayaran (simulasi payment gateway) | 5002 |
| `tests/Hotel.LoadTest` | Program load test untuk membuktikan race condition | - |

Arsitektur: **Microservices** (2 service) dengan komunikasi **REST API + JSON**; Pemesanan Service memanggil Pembayaran Service lewat `PembayaranClient`.

## Konvensi penamaan

- Entitas dan istilah domain bisnis memakai bahasa Indonesia: `Pemesanan`, `Kamar`, `Pembayaran`, `TanggalCheckIn`, `TotalHarga`.
- Istilah teknis dan pola arsitektur tetap bahasa Inggris: `Service`, `Client`, `Manager`, `LockProvider`, `Safe/Unsafe`, `Async`, `LoadTest`.
- Nama endpoint: resource memakai nama domain (`/api/pemesanan`), aksi memakai kata kerja Inggris (`/pay`, `/cancel`, `/unsafe`).
- Pesan error untuk pengguna dan komentar logika bisnis memakai bahasa Indonesia.

## Paket NuGet (Pemesanan Service)
- Microsoft.EntityFrameworkCore.SqlServer
- Microsoft.EntityFrameworkCore.Tools
- Swashbuckle.AspNetCore

## Cara menjalankan
1. Buka `PemesananHotel.slnx` di Visual Studio.
2. Buka **Tools > NuGet Package Manager > Package Manager Console**, pilih Default project `Hotel.PemesananService`, lalu jalankan:
   ```
   Add-Migration InitialCreate
   Update-Database
   ```
   Database `PemesananHotelDb` beserta tabel `Kamar`, `Pemesanan`, `RoomNights` akan dibuat di LocalDB (5 kamar contoh ikut terisi).
3. Pilih startup profile **Pemesanan + Pembayaran** (multiple startup), lalu Start. Swagger terbuka di:
   - http://localhost:5001/swagger
   - http://localhost:5002/swagger

## Daftar endpoint

**Pemesanan Service (5001)**
| Method | Endpoint | Fungsi |
|---|---|---|
| GET | /api/kamar | Daftar kamar |
| GET | /api/kamar/{id} | Detail kamar |
| GET | /api/kamar/available?tanggalCheckIn=&tanggalCheckOut= | Kamar yang kosong pada rentang tanggal |
| GET | /api/kamar/count | Jumlah kamar |
| GET | /api/pemesanan | Daftar pemesanan |
| GET | /api/pemesanan/{kode} | Detail pemesanan |
| GET | /api/pemesanan/count | Jumlah pemesanan aktif |
| POST | /api/pemesanan | Buat pemesanan (SAFE: mutex + transaction + distributed lock + unique index) |
| POST | /api/pemesanan/unsafe | Buat pemesanan TANPA sinkronisasi (demo race condition) |
| POST | /api/pemesanan/{kode}/pay | Bayar (memanggil Pembayaran Service) |
| POST | /api/pemesanan/{kode}/cancel | Batalkan pemesanan |
| POST | /api/admin/reset | Hapus semua pemesanan (sebelum pengujian) |
| GET | /api/admin/conflicts | Deteksi double booking |
| GET | /health | Health check + nama instance |

**Pembayaran Service (5002)**: `POST /api/pembayaran`, `GET /api/pembayaran`, `GET /api/pembayaran/{kodePemesanan}`, `GET /health`.

## Pemetaan ke soal UTS (CPMK09001)
| Soal | Lokasi di kode |
|---|---|
| 1. Arsitektur terdistribusi | Dua service terpisah (Microservices), database SQL Server bersama untuk Pemesanan Service |
| 2. IPC (REST API, JSON) | `Services/PembayaranClient.cs` ke `Controllers/PembayaranController.cs`; kontrak pesan `PembayaranRequest` / `PembayaranResponse` |
| 3A. Analisis race condition | `PemesananManager.CreateUnsafeAsync` (check-then-act) |
| 3B. Solusi sinkronisasi | `PemesananManager.CreateSafeAsync`: Mutex (`KamarLockProvider`), Transaction, Distributed Lock (`sp_getapplock`), Unique Index (`RoomNight`) |

## Pengujian race condition
1. Jalankan kedua service (opsional: jalankan juga profil `PemesananService-2` di port 5003).
2. `dotnet run --project tests/Hotel.LoadTest -- both 20`
   Untuk dua instance: `dotnet run --project tests/Hotel.LoadTest -- safe 30 http://localhost:5001,http://localhost:5003`
3. Hasil yang diharapkan: mode `unsafe` menghasilkan banyak HTTP 201 dan `jumlahDoubleBooking` > 0; mode `safe` hanya 1 HTTP 201, sisanya 409, `jumlahDoubleBooking` = 0.
