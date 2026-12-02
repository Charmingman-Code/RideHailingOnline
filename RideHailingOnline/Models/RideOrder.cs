namespace RideHailingOnline.Models;

public class RideOrder
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int? DriverId { get; set; } // Kosong (null) saat status masih PENDING

    public string PickupLocation { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public double DistanceKm { get; set; }
    public decimal Fare { get; set; } // Total tarif (misal: DistanceKm * 3000)

    // Alur Status: PENDING -> ACCEPTED -> ONGOING -> COMPLETED / CANCELLED
    public string Status { get; set; } = "PENDING";
    public string PaymentMethod { get; set; } = "CASH"; // CASH / WALLET
    public bool IsPaid { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}