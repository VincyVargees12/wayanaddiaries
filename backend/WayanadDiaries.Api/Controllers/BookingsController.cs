using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WayanadDiaries.Api.Data;
using WayanadDiaries.Api.Dtos;
using WayanadDiaries.Api.Models;
using WayanadDiaries.Api.Services;

namespace WayanadDiaries.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAvailabilityService _availability;
    private readonly IPricingCalculator _pricing;
    private readonly IPaymentGateway _paymentGateway;

    public BookingsController(AppDbContext db, IAvailabilityService availability, IPricingCalculator pricing, IPaymentGateway paymentGateway)
    {
        _db = db;
        _availability = availability;
        _pricing = pricing;
        _paymentGateway = paymentGateway;
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static BookingResponse ToResponse(Booking b) => new(
        b.Id, b.PropertyId, b.Property.Name, b.RoomId, b.Room?.Name, b.GuestUserId, b.Guest.FullName,
        b.CheckIn, b.CheckOut, b.GuestCount, b.Status, b.TotalAmount, b.PlatformFeeAmount, b.OwnerDirectAmount,
        b.FeePaid, b.FeeRefunded, b.RequestedAtUtc, b.RespondedAtUtc, b.CancelledAtUtc, b.DecisionReason);

    private IQueryable<Booking> WithIncludes() =>
        _db.Bookings.Include(b => b.Property).ThenInclude(p => p.Owner).Include(b => b.Room).Include(b => b.Guest);

    [HttpGet("properties/{propertyId:guid}/availability")]
    [AllowAnonymous]
    public async Task<ActionResult<AvailabilityResponse>> GetAvailability(Guid propertyId, [FromQuery] AvailabilityQuery query)
    {
        var property = await _db.Properties.Include(p => p.Rooms).FirstOrDefaultAsync(p => p.Id == propertyId);
        if (property is null) return NotFound();

        var wholeOk = await _availability.IsWholePropertyAvailableAsync(propertyId, query.CheckIn, query.CheckOut);
        var rooms = new List<RoomAvailability>();
        foreach (var room in property.Rooms.Where(r => r.IsActive))
        {
            var ok = await _availability.IsRoomAvailableAsync(propertyId, room.Id, query.CheckIn, query.CheckOut);
            rooms.Add(new RoomAvailability(room.Id, ok));
        }

        return Ok(new AvailabilityResponse(wholeOk, rooms));
    }

    [HttpPost("bookings")]
    [Authorize(Roles = Roles.Guest)]
    public async Task<ActionResult<BookingResponse>> Create(CreateBookingRequest request)
    {
        if (request.CheckOut <= request.CheckIn)
            return BadRequest("Check-out must be after check-in.");

        var property = await _db.Properties.Include(p => p.Rooms).FirstOrDefaultAsync(p => p.Id == request.PropertyId);
        if (property is null || property.Status != PropertyStatus.Approved)
            return NotFound("Listing not found or not currently bookable.");

        Room? room = null;
        decimal weekdayPrice, weekendPrice;

        if (request.RoomId is null)
        {
            var available = await _availability.IsWholePropertyAvailableAsync(property.Id, request.CheckIn, request.CheckOut);
            if (!available) return Conflict("The whole property isn't available for those dates — a room is already booked.");
            weekdayPrice = property.WeekdayPrice;
            weekendPrice = property.WeekendPrice;
        }
        else
        {
            room = property.Rooms.FirstOrDefault(r => r.Id == request.RoomId && r.IsActive);
            if (room is null) return NotFound("Room not found.");
            var available = await _availability.IsRoomAvailableAsync(property.Id, room.Id, request.CheckIn, request.CheckOut);
            if (!available) return Conflict("This room isn't available for those dates.");
            weekdayPrice = room.WeekdayPrice;
            weekendPrice = room.WeekendPrice;
        }

        var total = _pricing.CalculateTotal(weekdayPrice, weekendPrice, request.CheckIn, request.CheckOut);
        var fee = _pricing.CalculatePlatformFee(total);

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            PropertyId = property.Id,
            RoomId = room?.Id,
            GuestUserId = CurrentUserId,
            CheckIn = request.CheckIn,
            CheckOut = request.CheckOut,
            GuestCount = request.GuestCount,
            Status = BookingStatus.Pending,
            TotalAmount = total,
            PlatformFeeAmount = fee,
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        var saved = await WithIncludes().FirstAsync(b => b.Id == booking.Id);
        return Ok(ToResponse(saved));
    }

    [HttpPost("bookings/{id:guid}/decide")]
    [Authorize(Roles = Roles.StayOwner)]
    public async Task<ActionResult<BookingResponse>> Decide(Guid id, DecideBookingRequest request)
    {
        var booking = await WithIncludes().FirstOrDefaultAsync(b => b.Id == id);
        if (booking is null) return NotFound();
        if (booking.Property.Owner.UserId != CurrentUserId) return Forbid();
        if (booking.Status != BookingStatus.Pending) return BadRequest("This request has already been responded to.");

        if (request.Accept)
        {
            var stillAvailable = booking.RoomId is null
                ? await _availability.IsWholePropertyAvailableAsync(booking.PropertyId, booking.CheckIn, booking.CheckOut, booking.Id)
                : await _availability.IsRoomAvailableAsync(booking.PropertyId, booking.RoomId.Value, booking.CheckIn, booking.CheckOut, booking.Id);

            if (!stillAvailable)
                return Conflict("Those dates were just taken by another confirmed booking.");

            booking.Status = BookingStatus.Confirmed;
            booking.FeePaid = await _paymentGateway.CaptureFeeAsync(booking.Id, booking.PlatformFeeAmount);

            // Any other pending request for the now-unavailable dates on this property gets auto-declined.
            var otherPending = await _db.Bookings
                .Where(b => b.PropertyId == booking.PropertyId && b.Id != booking.Id && b.Status == BookingStatus.Pending)
                .Where(b => b.RoomId == booking.RoomId || booking.RoomId == null || b.RoomId == null)
                .Where(b => b.CheckIn < booking.CheckOut && booking.CheckIn < b.CheckOut)
                .ToListAsync();

            foreach (var other in otherPending)
            {
                other.Status = BookingStatus.DeclinedByOwner;
                other.RespondedAtUtc = DateTime.UtcNow;
                other.DecisionReason = "Dates were booked by another confirmed reservation.";
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
                return BadRequest("A reason helps the guest understand why — please include one.");
            booking.Status = BookingStatus.DeclinedByOwner;
            booking.DecisionReason = request.Reason;
        }

        booking.RespondedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ToResponse(booking));
    }

    [HttpPost("bookings/{id:guid}/cancel")]
    public async Task<ActionResult<BookingResponse>> Cancel(Guid id, CancelBookingRequest request)
    {
        var booking = await WithIncludes().FirstOrDefaultAsync(b => b.Id == id);
        if (booking is null) return NotFound();

        var isGuest = booking.GuestUserId == CurrentUserId;
        var isOwner = booking.Property.Owner.UserId == CurrentUserId;
        if (!isGuest && !isOwner) return Forbid();

        if (booking.Status is not (BookingStatus.Pending or BookingStatus.Confirmed))
            return BadRequest("This booking can no longer be cancelled.");

        if (isOwner)
        {
            if (booking.Status != BookingStatus.Confirmed)
                return BadRequest("Only confirmed bookings can be cancelled by the owner — decline a pending request instead.");

            booking.Status = BookingStatus.CancelledByOwner;
            if (booking.FeePaid)
            {
                booking.FeeRefunded = await _paymentGateway.RefundFeeAsync(booking.Id, booking.PlatformFeeAmount);
            }
        }
        else
        {
            // Guest cancellation forfeits the platform fee if it was already captured — no refund call.
            booking.Status = BookingStatus.CancelledByGuest;
        }

        booking.CancelledAtUtc = DateTime.UtcNow;
        booking.DecisionReason = request.Reason;

        await _db.SaveChangesAsync();
        return Ok(ToResponse(booking));
    }

    [HttpGet("bookings/mine")]
    [Authorize(Roles = Roles.Guest)]
    public async Task<ActionResult<List<BookingResponse>>> GetMine()
    {
        var bookings = await WithIncludes().Where(b => b.GuestUserId == CurrentUserId).OrderByDescending(b => b.RequestedAtUtc).ToListAsync();
        return Ok(bookings.Select(ToResponse).ToList());
    }

    [HttpGet("bookings/owner")]
    [Authorize(Roles = Roles.StayOwner)]
    public async Task<ActionResult<List<BookingResponse>>> GetForOwner()
    {
        var bookings = await WithIncludes().Where(b => b.Property.Owner.UserId == CurrentUserId).OrderByDescending(b => b.RequestedAtUtc).ToListAsync();
        return Ok(bookings.Select(ToResponse).ToList());
    }

    [HttpGet("bookings/admin/all")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<List<BookingResponse>>> GetAllForAdmin()
    {
        var bookings = await WithIncludes().OrderByDescending(b => b.RequestedAtUtc).ToListAsync();
        return Ok(bookings.Select(ToResponse).ToList());
    }

    [HttpGet("bookings/{id:guid}")]
    public async Task<ActionResult<BookingResponse>> GetById(Guid id)
    {
        var booking = await WithIncludes().FirstOrDefaultAsync(b => b.Id == id);
        if (booking is null) return NotFound();

        var isGuest = booking.GuestUserId == CurrentUserId;
        var isOwner = booking.Property.Owner.UserId == CurrentUserId;
        var isAdmin = User.IsInRole(Roles.Admin);
        if (!isGuest && !isOwner && !isAdmin) return Forbid();

        return Ok(ToResponse(booking));
    }
}
