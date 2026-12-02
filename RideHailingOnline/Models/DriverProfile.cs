namespace RideHailingOnline.Models;

public class DriverProfile
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string VehicleType { get; set; } = "Motor"; // "Motor" atau "Mobil"
    public string PlateNumber { get; set; } = string.Empty;
    public bool IsAvailable { get; set; } = true;
}