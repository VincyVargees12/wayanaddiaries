using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WayanadDiaries.Api.Data;
using WayanadDiaries.Api.Dtos;
using WayanadDiaries.Api.Models;

namespace WayanadDiaries.Api.Controllers;

[ApiController]
[Route("api/owners")]
[Authorize]
public class OwnersController : ControllerBase
{
    private readonly AppDbContext _db;

    public OwnersController(AppDbContext db) => _db = db;

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static OwnerProfileResponse ToResponse(StayOwnerProfile o) => new(
        o.Id, o.UserId, o.User.FullName, o.BusinessName, o.ContactPhone, o.IdDocumentUrl,
        o.ApprovalStatus, o.RejectionReason, o.SubmittedAtUtc, o.DecidedAtUtc);

    [HttpPost("profile")]
    [Authorize(Roles = Roles.StayOwner)]
    public async Task<ActionResult<OwnerProfileResponse>> SubmitProfile(SubmitOwnerProfileRequest request)
    {
        var alreadyExists = await _db.StayOwnerProfiles.AnyAsync(o => o.UserId == CurrentUserId);
        if (alreadyExists)
            return Conflict("You've already submitted an owner profile.");

        var profile = new StayOwnerProfile
        {
            Id = Guid.NewGuid(),
            UserId = CurrentUserId,
            BusinessName = request.BusinessName,
            ContactPhone = request.ContactPhone,
            IdDocumentUrl = request.IdDocumentUrl,
            ApprovalStatus = ApprovalStatus.Pending,
        };

        _db.StayOwnerProfiles.Add(profile);
        await _db.SaveChangesAsync();

        await _db.Entry(profile).Reference(p => p.User).LoadAsync();
        return Ok(ToResponse(profile));
    }

    [HttpGet("profile/me")]
    [Authorize(Roles = Roles.StayOwner)]
    public async Task<ActionResult<OwnerProfileResponse>> GetMyProfile()
    {
        var profile = await _db.StayOwnerProfiles.Include(o => o.User).FirstOrDefaultAsync(o => o.UserId == CurrentUserId);
        if (profile is null) return NotFound();
        return Ok(ToResponse(profile));
    }

    [HttpGet("pending")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<List<OwnerProfileResponse>>> GetPending()
    {
        var pending = await _db.StayOwnerProfiles
            .Include(o => o.User)
            .Where(o => o.ApprovalStatus == ApprovalStatus.Pending)
            .OrderBy(o => o.SubmittedAtUtc)
            .ToListAsync();

        return Ok(pending.Select(ToResponse).ToList());
    }

    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<List<OwnerProfileResponse>>> GetAll()
    {
        var all = await _db.StayOwnerProfiles.Include(o => o.User).OrderByDescending(o => o.SubmittedAtUtc).ToListAsync();
        return Ok(all.Select(ToResponse).ToList());
    }

    [HttpPost("{id:guid}/decide")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<OwnerProfileResponse>> Decide(Guid id, DecideOwnerRequest request)
    {
        var profile = await _db.StayOwnerProfiles.Include(o => o.User).FirstOrDefaultAsync(o => o.Id == id);
        if (profile is null) return NotFound();

        if (!request.Approve && string.IsNullOrWhiteSpace(request.RejectionReason))
            return BadRequest("A rejection reason is required so the owner knows what to fix.");

        profile.ApprovalStatus = request.Approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        profile.RejectionReason = request.Approve ? null : request.RejectionReason;
        profile.DecidedAtUtc = DateTime.UtcNow;
        profile.DecidedByUserId = CurrentUserId;

        await _db.SaveChangesAsync();
        return Ok(ToResponse(profile));
    }
}
