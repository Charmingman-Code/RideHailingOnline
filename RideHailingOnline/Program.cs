using Microsoft.EntityFrameworkCore;
using RideHailingOnline.Data;
using RideHailingOnline.Models;

var builder = WebApplication.CreateBuilder(args);

// 1. Daftarkan DbContext SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Tambahkan Controllers
builder.Services.AddControllers();

// 3. Tambahkan Swagger untuk dokumentasi API
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();