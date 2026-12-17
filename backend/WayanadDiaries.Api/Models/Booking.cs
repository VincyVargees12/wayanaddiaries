namespace WayanadDiaries.Api.Models;

public class Booking
{
    public Guid Id { get; set; }

    public Guid PropertyId { get; set; }
    public Property Property { get; set; } = null!;

    // Null means this booking is for the WHOLE property, not one room.
    public Guid? RoomId { get; set; }
    public Room? Room { get; set; }

    public Guid GuestUserId { get; set; }
    public ApplicationUser Guest { get; set; } = null!;

    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; } // exclusive — last night is CheckOut - 1 day
    public int GuestCount { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    // Full stay price for the date range (what the guest and owner settle directly).
    public decimal TotalAmount { get; set; }

    // 10% of TotalAmount — this is the only amount the platform actually collects.
    public decimal PlatformFeeAmount { get; set; }

    public decimal OwnerDirectAmount => TotalAmount - PlatformFeeAmount;

    // Whether the guest's platform-fee payment has been captured.
    // Stubbed until a real payment gateway (Razorpay) is wired in.
    public bool FeePaid { get; set; }
    public bool FeeRefunded { get; set; }

    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? DecisionReason { get; set; } // decline reason or cancellation reason
}
