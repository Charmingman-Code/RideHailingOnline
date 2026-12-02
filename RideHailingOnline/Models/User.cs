using RideHailingOnline.Models;

namespace RideHailingOnline.Models;

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Customer";

    public DriverProfile? DriverProfile { get; set; }
}