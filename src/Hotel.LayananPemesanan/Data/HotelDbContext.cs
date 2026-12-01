using Hotel.LayananPemesanan.Models;
using Microsoft.EntityFrameworkCore;

namespace Hotel.LayananPemesanan.Data;

public class HotelDbContext(DbContextOptions<HotelDbContext> options) : DbContext(options)
{
    public DbSet<Kamar> DaftarKamar => Set<Kamar>();
    public DbSet<Pemesanan> DaftarPemesanan => Set<Pemesanan>();
    public DbSet<KamarTerpakai> DaftarKamarTerpakai => Set<KamarTerpakai>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Nama tabel dalam bahasa Indonesia
        b.Entity<Kamar>().ToTable("Kamar");
        b.Entity<Pemesanan>().ToTable("Pemesanan");
        b.Entity<KamarTerpakai>().ToTable("KamarTerpakai");

        b.Entity<Kamar>().Property(k => k.Nomor).HasMaxLength(10);
        b.Entity<Kamar>().Property(k => k.Tipe).HasMaxLength(20);
        b.Entity<Kamar>().Property(k => k.HargaPerMalam).HasPrecision(18, 2);
        b.Entity<Kamar>().HasIndex(k => k.Nomor).IsUnique();

        b.Entity<Pemesanan>().Property(p => p.KodePemesanan).HasMaxLength(20);
        b.Entity<Pemesanan>().Property(p => p.NamaTamu).HasMaxLength(100);
        b.Entity<Pemesanan>().Property(p => p.EmailTamu).HasMaxLength(150);
        b.Entity<Pemesanan>().Property(p => p.TotalHarga).HasPrecision(18, 2);
        b.Entity<Pemesanan>().Property(p => p.Status).HasConversion<string>().HasMaxLength(30);
        b.Entity<Pemesanan>().Property(p => p.DibuatMelalui).HasMaxLength(20);
        b.Entity<Pemesanan>().HasIndex(p => p.KodePemesanan).IsUnique();

        // KUNCI SINKRONISASI DI LEVEL DATABASE:
        // satu kamar hanya boleh dipakai satu pemesanan per malam.
        b.Entity<KamarTerpakai>().HasIndex(n => new { n.KamarId, n.Tanggal }).IsUnique();
        b.Entity<KamarTerpakai>()
            .HasOne(n => n.Pemesanan).WithMany(p => p.DaftarKamarTerpakai)
            .HasForeignKey(n => n.PemesananId).OnDelete(DeleteBehavior.Cascade);

        // Data awal (seed)
        b.Entity<Kamar>().HasData(
            new Kamar { Id = 1, Nomor = "101", Tipe = "Standar", Kapasitas = 2, HargaPerMalam = 350_000 },
            new Kamar { Id = 2, Nomor = "102", Tipe = "Standar", Kapasitas = 2, HargaPerMalam = 350_000 },
            new Kamar { Id = 3, Nomor = "201", Tipe = "Deluxe", Kapasitas = 3, HargaPerMalam = 550_000 },
            new Kamar { Id = 4, Nomor = "202", Tipe = "Deluxe", Kapasitas = 3, HargaPerMalam = 550_000 },
            new Kamar { Id = 5, Nomor = "301", Tipe = "Suite", Kapasitas = 4, HargaPerMalam = 1_200_000 });
    }
}
