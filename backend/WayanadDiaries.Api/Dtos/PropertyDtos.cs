using WayanadDiaries.Api.Models;

namespace WayanadDiaries.Api.Dtos;

public record CreatePropertyRequest(
    string Name,
    PropertyCategory Category,
    string Description,
    string Village,
    string Address,
    List<string> Amenities,
    int MaxGuests,
    decimal WeekdayPrice,
    decimal WeekendPrice,
    List<string> PhotoUrls);

public record RoomSummary(Guid Id, string Name, int MaxGuests, decimal WeekdayPrice, decimal WeekendPrice, bool IsActive, List<string> PhotoUrls);

public record PropertyResponse(
    Guid Id,
    Guid OwnerId,
    string OwnerBusinessName,
    string Name,
    PropertyCategory Category,
    string Description,
    string Village,
    string Address,
    List<string> Amenities,
    int MaxGuests,
    decimal WeekdayPrice,
    decimal WeekendPrice,
    PropertyStatus Status,
    string? RejectionReason,
    List<string> PhotoUrls,
    List<RoomSummary> Rooms,
    DateTime CreatedAtUtc);

public record PropertySearchQuery(
    string? Village,
    PropertyCategory? Category,
    DateOnly? CheckIn,
    DateOnly? CheckOut,
    int? Guests,
    decimal? MinPrice,
    decimal? MaxPrice);

public record DecidePropertyRequest(bool Approve, string? RejectionReason);
