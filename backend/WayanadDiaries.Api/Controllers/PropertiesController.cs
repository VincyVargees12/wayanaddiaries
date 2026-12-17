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
[Route("api/properties")]
public class PropertiesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAvailabilityService _availability;

    public PropertiesController(AppDbContext db, IAvailabilityService availability)
    {
        _db = db;
        _availability = availability;
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static List<string> SplitAmenities(string csv) =>
        csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private static PropertyResponse ToResponse(Property p) => new(
        p.Id, p.OwnerId, p.Owner.BusinessName, p.Name, p.Category, p.Description, p.Village, p.Address,
        SplitAmenities(p.AmenitiesCsv), p.MaxGuests, p.WeekdayPrice, p.WeekendPrice, p.Status, p.RejectionReason,
        p.Photos.Where(ph => ph.RoomId == null).OrderBy(ph => ph.SortOrder).Select(ph => ph.Url).ToList(),
        p.Rooms.Select(r => new RoomSummary(
            r.Id, r.Name, r.MaxGuests, r.WeekdayPrice, r.WeekendPrice, r.IsActive,
            r.Photos.OrderBy(ph => ph.SortOrder).Select(ph => ph.Url).ToList())).ToList(),
        p.CreatedAtUtc);

    private IQueryable<Property> WithIncludes() =>
        _db.Properties.Include(p => p.Owner).Include(p => p.Photos).Include(p => p.Rooms).ThenInclude(r => r.Photos);

    [HttpPost]
    [Authorize(Roles = Roles.StayOwner)]
    public async Task<ActionResult<PropertyResponse>> Create(CreatePropertyRequest request)
    {
        var owner = await _db.StayOwnerProfiles.FirstOrDefaultAsync(o => o.UserId == CurrentUserId);
        if (owner is null) return BadRequest("Submit your owner profile before listing a property.");
        if (owner.ApprovalStatus != ApprovalStatus.Approved)
            return Forbid("Your owner profile must be approved before you can list a property.");

        var property = new Property
        {
            Id = Guid.NewGuid(),
            OwnerId = owner.Id,
            Name = request.Name,
            Category = request.Category,
            Description = request.Description,
            Village = request.Village,
            Address = request.Address,
            AmenitiesCsv = string.Join(",", request.Amenities),
            MaxGuests = request.MaxGuests,
            WeekdayPrice = request.WeekdayPrice,
            WeekendPrice = request.WeekendPrice,
            Status = PropertyStatus.PendingApproval,
            Photos = request.PhotoUrls.Select((url, i) => new PropertyPhoto { Id = Guid.NewGuid(), Url = url, SortOrder = i }).ToList(),
        };

        _db.Properties.Add(property);
        await _db.SaveChangesAsync();

        property.Owner = owner;
        return Ok(ToResponse(property));
    }

    [HttpGet("mine")]
    [Authorize(Roles = Roles.StayOwner)]
    public async Task<ActionResult<List<PropertyResponse>>> GetMine()
    {
        var owner = await _db.StayOwnerProfiles.FirstOrDefaultAsync(o => o.UserId == CurrentUserId);
        if (owner is null) return Ok(new List<PropertyResponse>());

        var properties = await WithIncludes().Where(p => p.OwnerId == owner.Id).ToListAsync();
        return Ok(properties.Select(ToResponse).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PropertyResponse>> GetById(Guid id)
    {
        var property = await WithIncludes().FirstOrDefaultAsync(p => p.Id == id);
        if (property is null) return NotFound();

        // Anyone can view an approved listing; only the owner/admin can view it pre-approval.
        if (property.Status != PropertyStatus.Approved)
        {
            if (!User.Identity?.IsAuthenticated ?? true) return NotFound();
            var isAdmin = User.IsInRole(Roles.Admin);
            var isOwner = User.IsInRole(Roles.StayOwner) && property.Owner.UserId == CurrentUserId;
            if (!isAdmin && !isOwner) return NotFound();
        }

        return Ok(ToResponse(property));
    }

    [HttpGet]
    public async Task<ActionResult<List<PropertyResponse>>> Search([FromQuery] PropertySearchQuery query)
    {
        var listings = WithIncludes().Where(p => p.Status == PropertyStatus.Approved).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Village))
            listings = listings.Where(p => p.Village.Contains(query.Village));
        if (query.Category is not null)
            listings = listings.Where(p => p.Category == query.Category);
        if (query.Guests is not null)
            listings = listings.Where(p => p.MaxGuests >= query.Guests);
        if (query.MinPrice is not null)
            listings = listings.Where(p => p.WeekdayPrice >= query.MinPrice);
        if (query.MaxPrice is not null)
            listings = listings.Where(p => p.WeekdayPrice <= query.MaxPrice);

        var results = await listings.ToListAsync();

        if (query.CheckIn is not null && query.CheckOut is not null)
        {
            var available = new List<Property>();
            foreach (var p in results)
            {
                var wholeOk = await _availability.IsWholePropertyAvailableAsync(p.Id, query.CheckIn.Value, query.CheckOut.Value);
                var anyRoomOk = false;
                foreach (var room in p.Rooms.Where(r => r.IsActive))
                {
                    if (await _availability.IsRoomAvailableAsync(p.Id, room.Id, query.CheckIn.Value, query.CheckOut.Value))
                    {
                        anyRoomOk = true;
                        break;
                    }
                }
                if (wholeOk || anyRoomOk) available.Add(p);
            }
            results = available;
        }

        return Ok(results.Select(ToResponse).ToList());
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.StayOwner)]
    public async Task<ActionResult<PropertyResponse>> Update(Guid id, CreatePropertyRequest request)
    {
        var property = await WithIncludes().FirstOrDefaultAsync(p => p.Id == id);
        if (property is null) return NotFound();
        if (property.Owner.UserId != CurrentUserId) return Forbid();

        property.Name = request.Name;
        property.Category = request.Category;
        property.Description = request.Description;
        property.Village = request.Village;
        property.Address = request.Address;
        property.AmenitiesCsv = string.Join(",", request.Amenities);
        property.MaxGuests = request.MaxGuests;
        property.WeekdayPrice = request.WeekdayPrice;
        property.WeekendPrice = request.WeekendPrice;

        await _db.SaveChangesAsync();
        return Ok(ToResponse(property));
    }

    [HttpGet("admin/pending")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<List<PropertyResponse>>> GetPending()
    {
        var pending = await WithIncludes().Where(p => p.Status == PropertyStatus.PendingApproval).OrderBy(p => p.CreatedAtUtc).ToListAsync();
        return Ok(pending.Select(ToResponse).ToList());
    }

    [HttpGet("admin/all")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<List<PropertyResponse>>> GetAll()
    {
        var all = await WithIncludes().OrderByDescending(p => p.CreatedAtUtc).ToListAsync();
        return Ok(all.Select(ToResponse).ToList());
    }

    [HttpPost("{id:guid}/decide")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<PropertyResponse>> Decide(Guid id, DecidePropertyRequest request)
    {
        var property = await WithIncludes().FirstOrDefaultAsync(p => p.Id == id);
        if (property is null) return NotFound();

        if (!request.Approve && string.IsNullOrWhiteSpace(request.RejectionReason))
            return BadRequest("A rejection reason is required so the owner knows what to fix.");

        property.Status = request.Approve ? PropertyStatus.Approved : PropertyStatus.Rejected;
        property.RejectionReason = request.Approve ? null : request.RejectionReason;

        await _db.SaveChangesAsync();
        return Ok(ToResponse(property));
    }

    [HttpPost("{id:guid}/suspend")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<PropertyResponse>> Suspend(Guid id)
    {
        var property = await WithIncludes().FirstOrDefaultAsync(p => p.Id == id);
        if (property is null) return NotFound();

        property.Status = PropertyStatus.Suspended;
        await _db.SaveChangesAsync();
        return Ok(ToResponse(property));
    }
}
