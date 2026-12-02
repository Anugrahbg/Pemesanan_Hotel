using Hotel.PemesananService.Data;
using Hotel.PemesananService.Services;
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
// 3. PEMESANAN SERVICES
// ==================================================

// Penyedia lock (mutex) per kamar.
// Singleton agar mutex digunakan bersama oleh semua request dalam satu instance aplikasi.
builder.Services.AddSingleton<KamarLockProvider>();

// REST client ke Pembayaran Service (IPC antar-service).
// Alamat dasar dibaca dari appsettings.json -> Services:PembayaranService
builder.Services.AddHttpClient<PembayaranClient>(client =>
{
    var address = builder.Configuration["Services:PembayaranService"] ?? "http://localhost:5002/";
    client.BaseAddress = new Uri(address);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddScoped<PemesananManager>();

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
