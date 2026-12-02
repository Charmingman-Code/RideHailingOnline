using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RideHailingOnline.Data;
using RideHailingOnline.Models;

namespace RideHailingOnline.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DriversController : ControllerBase
{
    private readonly AppDbContext _context;
    public DriversController(AppDbContext context) => _context = context;

    private static readonly string[] VehicleTypes = { "Motor", "Mobil" };

    public class CreateDriverRequest
    {
        [Required] public int UserId { get; set; }
        [Required] public string VehicleType { get; set; } = "Motor";
        [Required] public string PlateNumber { get; set; } = string.Empty;
    }

    public class UpdateDriverRequest
    {
        [Required] public string VehicleType { get; set; } = "Motor";
        [Required] public string PlateNumber { get; set; } = string.Empty;
        public bool IsAvailable { get; set; } = true;
    }

    // GET: api/drivers?available=true
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DriverProfile>>> GetAll([FromQuery] bool? available)
    {
        var query = _context.DriverProfiles.AsQueryable();
        if (available.HasValue)
            query = query.Where(d => d.IsAvailable == available.Value);
        return await query.ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DriverProfile>> GetById(int id)
    {
        var driver = await _context.DriverProfiles.FindAsync(id);
        return driver is null ? NotFound(new { message = "Driver tidak ditemukan." }) : driver;
    }

    // POST: api/drivers  -> membuat profil driver untuk User yang sudah ada
    [HttpPost]
    public async Task<ActionResult<DriverProfile>> Create(CreateDriverRequest req)
    {
        var user = await _context.Users.FindAsync(req.UserId);
        if (user is null)
            return BadRequest(new { message = "User tidak ditemukan." });
        if (await _context.DriverProfiles.AnyAsync(d => d.UserId == req.UserId))
            return BadRequest(new { message = "User ini sudah memiliki profil driver." });
        if (!VehicleTypes.Contains(req.VehicleType))
            return BadRequest(new { message = "VehicleType harus Motor atau Mobil." });
        if (await _context.DriverProfiles.AnyAsync(d => d.PlateNumber == req.PlateNumber))
            return BadRequest(new { message = "Plat nomor sudah terdaftar." });

        var driver = new DriverProfile
        {
            UserId = req.UserId,
            VehicleType = req.VehicleType,
            PlateNumber = req.PlateNumber,
            IsAvailable = true
        };

        user.Role = "Driver";
        _context.DriverProfiles.Add(driver);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = driver.Id }, driver);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateDriverRequest req)
    {
        var driver = await _context.DriverProfiles.FindAsync(id);
        if (driver is null) return NotFound(new { message = "Driver tidak ditemukan." });
        if (!VehicleTypes.Contains(req.VehicleType))
            return BadRequest(new { message = "VehicleType harus Motor atau Mobil." });
        if (await _context.DriverProfiles.AnyAsync(d => d.PlateNumber == req.PlateNumber && d.Id != id))
            return BadRequest(new { message = "Plat nomor sudah dipakai driver lain." });

        // driver yang sedang menjalankan order tidak boleh ditandai tersedia manual
        bool sedangOrder = await _context.RideOrders.AnyAsync(o =>
            o.DriverId == id && (o.Status == "ACCEPTED" || o.Status == "ONGOING"));
        if (sedangOrder && req.IsAvailable)
            return BadRequest(new { message = "Driver sedang menjalankan order, tidak bisa diset tersedia." });

        driver.VehicleType = req.VehicleType;
        driver.PlateNumber = req.PlateNumber;
        driver.IsAvailable = req.IsAvailable;
        await _context.SaveChangesAsync();
        return Ok(driver);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var driver = await _context.DriverProfiles.FindAsync(id);
        if (driver is null) return NotFound(new { message = "Driver tidak ditemukan." });

        if (await _context.RideOrders.AnyAsync(o => o.DriverId == id))
            return BadRequest(new { message = "Driver memiliki riwayat order, tidak bisa dihapus." });

        _context.DriverProfiles.Remove(driver);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}