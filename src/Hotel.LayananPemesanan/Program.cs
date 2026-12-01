using Hotel.LayananPemesanan.Data;
using Hotel.LayananPemesanan.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ==================================================
// 1. CONTROLLER DAN SWAGGER
// ==================================================
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ==================================================
// 2. DATABASE (Entity Framework Core + SQL Server LocalDB)
// ==================================================
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string DefaultConnection belum dikonfigurasi.");
}

builder.Services.AddDbContext<HotelDbContext>(options =>
    options.UseSqlServer(connectionString));

// ==================================================
// 3. LAYANAN PEMESANAN
// ==================================================

// Pengelola kunci (mutex) per kamar.
// Singleton agar mutex digunakan bersama oleh semua request dalam satu instance aplikasi.
builder.Services.AddSingleton<PenyediaKunciKamar>();

// Klien REST ke Layanan Pembayaran (IPC antar-service).
// Alamat dasar dibaca dari appsettings.json -> Layanan:Pembayaran
builder.Services.AddHttpClient<KlienPembayaran>(klien =>
{
    var alamat = builder.Configuration["Layanan:Pembayaran"] ?? "http://localhost:5002/";
    klien.BaseAddress = new Uri(alamat);
    klien.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddScoped<PengelolaPemesanan>();

// ==================================================
// 4. BUILD APPLICATION
// ==================================================
var app = builder.Build();

// ==================================================
// 5. MIDDLEWARE
// ==================================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
