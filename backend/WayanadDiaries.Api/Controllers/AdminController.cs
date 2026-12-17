using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WayanadDiaries.Api.Data;
using WayanadDiaries.Api.Dtos;
using WayanadDiaries.Api.Models;

namespace WayanadDiaries.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = Roles.Admin)]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminController(AppDbContext db) => _db = db;

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardSummaryResponse>> GetDashboard()
    {
        var pendingOwners = await _db.StayOwnerProfiles.CountAsync(o => o.ApprovalStatus == ApprovalStatus.Pending);
        var pendingListings = await _db.Properties.CountAsync(p => p.Status == PropertyStatus.PendingApproval);
        var approvedListings = await _db.Properties.CountAsync(p => p.Status == PropertyStatus.Approved);
        var totalOwners = await _db.StayOwnerProfiles.CountAsync();
        var totalGuests = await _db.UserRoles.CountAsync(ur => _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Guest));
        var pendingBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Pending);
        var confirmedBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Confirmed);
        var feesCaptured = await _db.Bookings.Where(b => b.FeePaid).SumAsync(b => (decimal?)b.PlatformFeeAmount) ?? 0m;
        var feesRefunded = await _db.Bookings.Where(b => b.FeeRefunded).SumAsync(b => (decimal?)b.PlatformFeeAmount) ?? 0m;

        return Ok(new DashboardSummaryResponse(
            pendingOwners, pendingListings, approvedListings, totalOwners, totalGuests,
            pendingBookings, confirmedBookings, feesCaptured, feesRefunded));
    }
}
