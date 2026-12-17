using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WayanadDiaries.Api.Data;
using WayanadDiaries.Api.Dtos;
using WayanadDiaries.Api.Models;

namespace WayanadDiaries.Api.Controllers;

[ApiController]
[Route("api/properties/{propertyId:guid}/rooms")]
[Authorize(Roles = Roles.StayOwner)]
public class RoomsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RoomsController(AppDbContext db) => _db = db;

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static RoomSummary ToResponse(Room r) => new(
        r.Id, r.Name, r.MaxGuests, r.WeekdayPrice, r.WeekendPrice, r.IsActive,
        r.Photos.OrderBy(p => p.SortOrder).Select(p => p.Url).ToList());

    private async Task<Property?> GetOwnedPropertyAsync(Guid propertyId)
    {
        var property = await _db.Properties.Include(p => p.Owner).Include(p => p.Rooms).ThenInclude(r => r.Photos)
            .FirstOrDefaultAsync(p => p.Id == propertyId);
        return property is not null && property.Owner.UserId == CurrentUserId ? property : null;
    }

    [HttpPost]
    public async Task<ActionResult<RoomSummary>> Create(Guid propertyId, CreateRoomRequest request)
    {
        var property = await GetOwnedPropertyAsync(propertyId);
        if (property is null) return NotFound();

        var room = new Room
        {
            Id = Guid.NewGuid(),
            PropertyId = propertyId,
            Name = request.Name,
            MaxGuests = request.MaxGuests,
            WeekdayPrice = request.WeekdayPrice,
            WeekendPrice = request.WeekendPrice,
            Photos = request.PhotoUrls.Select((url, i) => new PropertyPhoto { Id = Guid.NewGuid(), PropertyId = propertyId, Url = url, SortOrder = i }).ToList(),
        };

        _db.Rooms.Add(room);
        await _db.SaveChangesAsync();
        return Ok(ToResponse(room));
    }

    [HttpPut("{roomId:guid}")]
    public async Task<ActionResult<RoomSummary>> Update(Guid propertyId, Guid roomId, UpdateRoomRequest request)
    {
        var property = await GetOwnedPropertyAsync(propertyId);
        if (property is null) return NotFound();

        var room = property.Rooms.FirstOrDefault(r => r.Id == roomId);
        if (room is null) return NotFound();

        room.Name = request.Name;
        room.MaxGuests = request.MaxGuests;
        room.WeekdayPrice = request.WeekdayPrice;
        room.WeekendPrice = request.WeekendPrice;
        room.IsActive = request.IsActive;

        await _db.SaveChangesAsync();
        return Ok(ToResponse(room));
    }

    [HttpDelete("{roomId:guid}")]
    public async Task<IActionResult> Deactivate(Guid propertyId, Guid roomId)
    {
        var property = await GetOwnedPropertyAsync(propertyId);
        if (property is null) return NotFound();

        var room = property.Rooms.FirstOrDefault(r => r.Id == roomId);
        if (room is null) return NotFound();

        // Soft-delete: bookings reference rooms, so we deactivate rather than remove the row.
        room.IsActive = false;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
