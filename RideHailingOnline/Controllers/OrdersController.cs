using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RideHailingOnline.Data;
using RideHailingOnline.Models;

namespace RideHailingOnline.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _context;
    public OrdersController(AppDbContext context) => _context = context;

    private const decimal TarifPerKm = 3000m;
    private static readonly string[] PaymentMethods = { "CASH", "WALLET" };

    public class CreateOrderRequest
    {
        [Required] public int CustomerId { get; set; }
        [Required] public string PickupLocation { get; set; } = string.Empty;
        [Required] public string Destination { get; set; } = string.Empty;
        [Range(0.1, 1000)] public double DistanceKm { get; set; }
        public string PaymentMethod { get; set; } = "CASH";
    }

    public class UpdateOrderRequest
    {
        [Required] public string PickupLocation { get; set; } = string.Empty;
        [Required] public string Destination { get; set; } = string.Empty;
        [Range(0.1, 1000)] public double DistanceKm { get; set; }
        public string PaymentMethod { get; set; } = "CASH";
    }

    public class AcceptOrderRequest
    {
        [Required] public int DriverId { get; set; } // Id dari tabel DriverProfiles
    }

    private static decimal HitungFare(double km) => Math.Round((decimal)km * TarifPerKm, 0);

    private async Task SetDriverAvailable(int? driverId, bool available)
    {
        if (driverId is null) return;
        var driver = await _context.DriverProfiles.FindAsync(driverId.Value);
        if (driver is not null) driver.IsAvailable = available;
    }

    // GET: api/orders?status=PENDING&customerId=1&driverId=2
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RideOrder>>> GetAll(
        [FromQuery] string? status, [FromQuery] int? customerId, [FromQuery] int? driverId)
    {
        var query = _context.RideOrders.AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(o => o.Status == status.ToUpper());
        if (customerId.HasValue) query = query.Where(o => o.CustomerId == customerId);
        if (driverId.HasValue) query = query.Where(o => o.DriverId == driverId);
        return await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
    }

    // GET: api/orders/5
    [HttpGet("{id}")]
    public async Task<ActionResult<RideOrder>> GetById(int id)
    {
        var order = await _context.RideOrders.FindAsync(id);
        return order is null ? NotFound(new { message = "Order tidak ditemukan." }) : order;
    }

    // POST: api/orders  -> status otomatis PENDING, fare dihitung otomatis
    [HttpPost]
    public async Task<ActionResult<RideOrder>> Create(CreateOrderRequest req)
    {
        var customer = await _context.Users.FindAsync(req.CustomerId);
        if (customer is null)
            return BadRequest(new { message = "Customer tidak ditemukan." });

        var payment = req.PaymentMethod.ToUpper();
        if (!PaymentMethods.Contains(payment))
            return BadRequest(new { message = "PaymentMethod harus CASH atau WALLET." });

        var order = new RideOrder
        {
            CustomerId = req.CustomerId,
            PickupLocation = req.PickupLocation,
            Destination = req.Destination,
            DistanceKm = req.DistanceKm,
            Fare = HitungFare(req.DistanceKm),
            PaymentMethod = payment,
            Status = "PENDING",
            IsPaid = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.RideOrders.Add(order);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    // PUT: api/orders/5  (hanya saat PENDING)
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateOrderRequest req)
    {
        var order = await _context.RideOrders.FindAsync(id);
        if (order is null) return NotFound(new { message = "Order tidak ditemukan." });
        if (order.Status != "PENDING")
            return BadRequest(new { message = "Order hanya bisa diubah saat berstatus PENDING." });

        var payment = req.PaymentMethod.ToUpper();
        if (!PaymentMethods.Contains(payment))
            return BadRequest(new { message = "PaymentMethod harus CASH atau WALLET." });

        order.PickupLocation = req.PickupLocation;
        order.Destination = req.Destination;
        order.DistanceKm = req.DistanceKm;
        order.Fare = HitungFare(req.DistanceKm);
        order.PaymentMethod = payment;
        await _context.SaveChangesAsync();
        return Ok(order);
    }

    // PUT: api/orders/5/accept   PENDING -> ACCEPTED
    [HttpPut("{id}/accept")]
    public async Task<IActionResult> Accept(int id, AcceptOrderRequest req)
    {
        var order = await _context.RideOrders.FindAsync(id);
        if (order is null) return NotFound(new { message = "Order tidak ditemukan." });
        if (order.Status != "PENDING")
            return BadRequest(new { message = "Hanya order PENDING yang bisa di-accept." });

        var driver = await _context.DriverProfiles.FindAsync(req.DriverId);
        if (driver is null) return BadRequest(new { message = "Driver tidak ditemukan." });
        if (driver.UserId == order.CustomerId)
            return BadRequest(new { message = "Driver tidak boleh menerima order miliknya sendiri." });
        if (!driver.IsAvailable)
            return BadRequest(new { message = "Driver sedang tidak tersedia." });

        order.DriverId = driver.Id;
        order.Status = "ACCEPTED";
        driver.IsAvailable = false;
        await _context.SaveChangesAsync();
        return Ok(order);
    }

    // PUT: api/orders/5/start   ACCEPTED -> ONGOING
    [HttpPut("{id}/start")]
    public async Task<IActionResult> Start(int id)
    {
        var order = await _context.RideOrders.FindAsync(id);
        if (order is null) return NotFound(new { message = "Order tidak ditemukan." });
        if (order.Status != "ACCEPTED")
            return BadRequest(new { message = "Hanya order ACCEPTED yang bisa dimulai." });

        order.Status = "ONGOING";
        await _context.SaveChangesAsync();
        return Ok(order);
    }

    // PUT: api/orders/5/complete   ONGOING -> COMPLETED
    [HttpPut("{id}/complete")]
    public async Task<IActionResult> Complete(int id)
    {
        var order = await _context.RideOrders.FindAsync(id);
        if (order is null) return NotFound(new { message = "Order tidak ditemukan." });
        if (order.Status != "ONGOING")
            return BadRequest(new { message = "Hanya order ONGOING yang bisa diselesaikan." });

        order.Status = "COMPLETED";
        order.IsPaid = true; // pembayaran dianggap lunas saat perjalanan selesai
        await SetDriverAvailable(order.DriverId, true);
        await _context.SaveChangesAsync();
        return Ok(order);
    }

    // PUT: api/orders/5/cancel   PENDING/ACCEPTED -> CANCELLED
    [HttpPut("{id}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var order = await _context.RideOrders.FindAsync(id);
        if (order is null) return NotFound(new { message = "Order tidak ditemukan." });
        if (order.Status != "PENDING" && order.Status != "ACCEPTED")
            return BadRequest(new { message = "Order hanya bisa dibatalkan saat PENDING atau ACCEPTED." });

        order.Status = "CANCELLED";
        await SetDriverAvailable(order.DriverId, true);
        await _context.SaveChangesAsync();
        return Ok(order);
    }

    // DELETE: api/orders/5  (hanya PENDING atau CANCELLED)
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await _context.RideOrders.FindAsync(id);
        if (order is null) return NotFound(new { message = "Order tidak ditemukan." });
        if (order.Status != "PENDING" && order.Status != "CANCELLED")
            return BadRequest(new { message = "Hanya order PENDING atau CANCELLED yang bisa dihapus." });

        _context.RideOrders.Remove(order);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}