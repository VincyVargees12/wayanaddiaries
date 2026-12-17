using Microsoft.EntityFrameworkCore;
using WayanadDiaries.Api.Data;
using WayanadDiaries.Api.Models;

namespace WayanadDiaries.Api.Services;

public interface IAvailabilityService
{
    /// <summary>
    /// The whole property is bookable only if NO confirmed booking (whole-property OR any single room)
    /// overlaps the requested dates — booking one room blocks "book the whole place" for those nights.
    /// </summary>
    Task<bool> IsWholePropertyAvailableAsync(Guid propertyId, DateOnly checkIn, DateOnly checkOut, Guid? excludeBookingId = null);

    /// <summary>
    /// A room is bookable only if no confirmed booking for that specific room, AND no confirmed
    /// whole-property booking, overlaps the requested dates.
    /// </summary>
    Task<bool> IsRoomAvailableAsync(Guid propertyId, Guid roomId, DateOnly checkIn, DateOnly checkOut, Guid? excludeBookingId = null);
}

public class AvailabilityService : IAvailabilityService
{
    private readonly AppDbContext _db;

    public AvailabilityService(AppDbContext db) => _db = db;

    private static bool Overlaps(DateOnly existingCheckIn, DateOnly existingCheckOut, DateOnly checkIn, DateOnly checkOut)
        => existingCheckIn < checkOut && checkIn < existingCheckOut;

    public async Task<bool> IsWholePropertyAvailableAsync(Guid propertyId, DateOnly checkIn, DateOnly checkOut, Guid? excludeBookingId = null)
    {
        var confirmedBookings = await _db.Bookings
            .Where(b => b.PropertyId == propertyId && b.Status == BookingStatus.Confirmed)
            .Where(b => excludeBookingId == null || b.Id != excludeBookingId)
            .Select(b => new { b.CheckIn, b.CheckOut })
            .ToListAsync();

        return !confirmedBookings.Any(b => Overlaps(b.CheckIn, b.CheckOut, checkIn, checkOut));
    }

    public async Task<bool> IsRoomAvailableAsync(Guid propertyId, Guid roomId, DateOnly checkIn, DateOnly checkOut, Guid? excludeBookingId = null)
    {
        var relevantBookings = await _db.Bookings
            .Where(b => b.PropertyId == propertyId && b.Status == BookingStatus.Confirmed)
            .Where(b => b.RoomId == roomId || b.RoomId == null)
            .Where(b => excludeBookingId == null || b.Id != excludeBookingId)
            .Select(b => new { b.CheckIn, b.CheckOut })
            .ToListAsync();

        return !relevantBookings.Any(b => Overlaps(b.CheckIn, b.CheckOut, checkIn, checkOut));
    }
}
