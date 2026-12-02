using Microsoft.EntityFrameworkCore;
using RideHailingOnline.Models;
using RideHailingOnline.Models;

namespace RideHailingOnline.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<DriverProfile> DriverProfiles { get; set; }
    public DbSet<RideOrder> RideOrders { get; set; }
}