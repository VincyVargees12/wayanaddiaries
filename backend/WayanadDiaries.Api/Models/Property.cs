namespace WayanadDiaries.Api.Models;

public class Property
{
    public Guid Id { get; set; }

    public Guid OwnerId { get; set; }
    public StayOwnerProfile Owner { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public PropertyCategory Category { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Village { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    // Comma-separated tags, e.g. "wifi,parking,breakfast,mountain-view"
    public string AmenitiesCsv { get; set; } = string.Empty;

    public int MaxGuests { get; set; }

    // Price for booking the ENTIRE property for a night (independent of room prices,
    // so the owner can offer a whole-place rate that differs from summing rooms).
    public decimal WeekdayPrice { get; set; }
    public decimal WeekendPrice { get; set; }

    public PropertyStatus Status { get; set; } = PropertyStatus.Draft;
    public string? RejectionReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<Room> Rooms { get; set; } = new();
    public List<PropertyPhoto> Photos { get; set; } = new();
    public List<Booking> Bookings { get; set; } = new();
}
