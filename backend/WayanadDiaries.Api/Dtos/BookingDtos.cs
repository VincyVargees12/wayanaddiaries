using WayanadDiaries.Api.Models;

namespace WayanadDiaries.Api.Dtos;

// RoomId null = book the whole property.
public record CreateBookingRequest(Guid PropertyId, Guid? RoomId, DateOnly CheckIn, DateOnly CheckOut, int GuestCount);

public record AvailabilityQuery(DateOnly CheckIn, DateOnly CheckOut);

public record AvailabilityResponse(bool WholePropertyAvailable, List<RoomAvailability> Rooms);

public record RoomAvailability(Guid RoomId, bool Available);

public record BookingResponse(
    Guid Id,
    Guid PropertyId,
    string PropertyName,
    Guid? RoomId,
    string? RoomName,
    Guid GuestUserId,
    string GuestName,
    DateOnly CheckIn,
    DateOnly CheckOut,
    int GuestCount,
    BookingStatus Status,
    decimal TotalAmount,
    decimal PlatformFeeAmount,
    decimal OwnerDirectAmount,
    bool FeePaid,
    bool FeeRefunded,
    DateTime RequestedAtUtc,
    DateTime? RespondedAtUtc,
    DateTime? CancelledAtUtc,
    string? DecisionReason);

public record DecideBookingRequest(bool Accept, string? Reason);

public record CancelBookingRequest(string? Reason);
