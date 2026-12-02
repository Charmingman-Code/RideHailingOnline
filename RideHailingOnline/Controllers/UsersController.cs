using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RideHailingOnline.Data;
using RideHailingOnline.Models;

namespace RideHailingOnline.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _context;
    public UsersController(AppDbContext context) => _context = context;

    private static readonly string[] Roles = { "Customer", "Driver" };

    public class RegisterUserRequest
    {
        [Required] public string FullName { get; set; } = string.Empty;
        [Required, EmailAddress] public string Email { get; set; } = string.Empty;
        [Required, MinLength(6)] public string Password { get; set; } = string.Empty;
        public string Role { get; set; } = "Customer";
    }

    public class UpdateUserRequest
    {
        [Required] public string FullName { get; set; } = string.Empty;
        [Required, EmailAddress] public string Email { get; set; } = string.Empty;
        [MinLength(6)] public string? NewPassword { get; set; } // opsional
    }

    public record UserResponse(int Id, string FullName, string Email, string Role);

    private static UserResponse ToResponse(User u) => new(u.Id, u.FullName, u.Email, u.Role);

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserResponse>>> GetAll([FromQuery] string? role)
    {
        var query = _context.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(u => u.Role == role);
        return await query.Select(u => new UserResponse(u.Id, u.FullName, u.Email, u.Role)).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UserResponse>> GetById(int id)
    {
        var user = await _context.Users.FindAsync(id);
        return user is null ? NotFound(new { message = "User tidak ditemukan." }) : ToResponse(user);
    }

    [HttpPost]
    public async Task<ActionResult<UserResponse>> Register(RegisterUserRequest req)
    {
        if (!Roles.Contains(req.Role))
            return BadRequest(new { message = "Role harus Customer atau Driver." });
        if (await _context.Users.AnyAsync(u => u.Email == req.Email))
            return BadRequest(new { message = "Email sudah terdaftar." });

        var user = new User
        {
            FullName = req.FullName,
            Email = req.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Role = req.Role
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, ToResponse(user));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateUserRequest req)
    {
        var user = await _context.Users.FindAsync(id);
        if (user is null) return NotFound(new { message = "User tidak ditemukan." });

        if (await _context.Users.AnyAsync(u => u.Email == req.Email && u.Id != id))
            return BadRequest(new { message = "Email sudah dipakai user lain." });

        user.FullName = req.FullName;
        user.Email = req.Email;
        if (!string.IsNullOrEmpty(req.NewPassword))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);

        await _context.SaveChangesAsync();
        return Ok(ToResponse(user));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user is null) return NotFound(new { message = "User tidak ditemukan." });

        var profile = await _context.DriverProfiles.FirstOrDefaultAsync(d => d.UserId == id);

        bool punyaOrder = await _context.RideOrders.AnyAsync(o =>
            o.CustomerId == id || (profile != null && o.DriverId == profile.Id));
        if (punyaOrder)
            return BadRequest(new { message = "User masih memiliki riwayat order, tidak bisa dihapus." });

        if (profile is not null) _context.DriverProfiles.Remove(profile);
        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}