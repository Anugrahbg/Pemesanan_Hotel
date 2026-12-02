# Dokumentasi Arsitektur Sistem Pemesanan Hotel

## 1. Gambaran Umum

Sistem Pemesanan Kamar Hotel merupakan aplikasi berbasis Web API yang dibuat menggunakan ASP.NET Core .NET 8.

Sistem ini menggunakan arsitektur Microservices yang terdiri dari dua layanan utama, yaitu Layanan Pemesanan dan Layanan Pembayaran.

Komunikasi antara kedua layanan menggunakan REST API dengan format pertukaran data JSON.

## 2. Komponen Sistem

### A. Layanan Pemesanan
Layanan ini bertanggung jawab untuk:
- Menampilkan daftar kamar hotel.
- Menampilkan detail kamar.
- Memeriksa ketersediaan kamar.
- Membuat pemesanan kamar.
- Melakukan pembatalan pemesanan.
- Mengelola proses pembayaran melalui layanan pembayaran.
- Mendeteksi konflik pemesanan kamar.

Port: 5001 (instance pertama) dan 5003 (instance kedua).

### B. Layanan Pembayaran
Layanan ini berfungsi sebagai simulasi payment gateway.

Tugasnya:
- Menerima permintaan pembayaran.
- Memproses simulasi pembayaran.
- Menyediakan informasi pembayaran.

Port: 5002.

### C. Database
Sistem menggunakan SQL Server LocalDB dengan Entity Framework Core.

Database bernama PemesananHotelDb dan memiliki tabel:
- Kamar
- Pemesanan
- KamarTerpakai

### D. Program Uji Beban
Program ini digunakan untuk menguji terjadinya race condition ketika beberapa permintaan pemesanan dilakukan secara bersamaan.

## 3. Diagram Arsitektur

```mermaid
flowchart TD
    A[Client / Pengguna] --> B[REST API]

    B --> C[Layanan Pemesanan]
    C --> D[SQL Server LocalDB]
    C --> E[Klien Pembayaran]
    E -->|REST API / JSON| F[Layanan Pembayaran]
    F --> G[Respons Pembayaran]

    H[Program Uji Beban] --> C
```

## 4. Alur Kerja Sistem

1. Pengguna mengakses API melalui Swagger atau aplikasi client.
2. Permintaan diterima oleh Layanan Pemesanan.
3. Layanan Pemesanan memeriksa data kamar dan ketersediaan kamar pada database.
4. Jika pengguna melakukan pembayaran, Layanan Pemesanan mengirim permintaan ke Layanan Pembayaran.
5. Layanan Pembayaran memproses simulasi pembayaran dan mengirimkan respons.
6. Layanan Pemesanan memberikan hasil proses kepada pengguna.

## 5. Mekanisme Pencegahan Race Condition

Sistem menyediakan dua metode pemesanan:

- Metode aman menggunakan mutex, transaction, distributed lock, dan unique index.
- Metode tidak aman digunakan sebagai simulasi untuk menunjukkan terjadinya race condition.

Pengujian dilakukan menggunakan program Hotel.UjiBeban.

## 6. Teknologi yang Digunakan

- ASP.NET Core Web API (.NET 8)
- C#
- Entity Framework Core
- SQL Server LocalDB
- REST API
- JSON
- Swagger
- Visual Studio

## 7. Kesimpulan

Sistem Pemesanan Kamar Hotel menggunakan arsitektur Microservices untuk memisahkan layanan pemesanan dan pembayaran.

Penerapan mekanisme sinkronisasi pada proses pemesanan bertujuan mencegah terjadinya double booking ketika beberapa pengguna melakukan pemesanan secara bersamaan.
```

