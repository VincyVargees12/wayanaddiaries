namespace WayanadDiaries.Api.Dtos;

public record DashboardSummaryResponse(
    int PendingOwnerApprovals,
    int PendingListingApprovals,
    int ApprovedListings,
    int TotalOwners,
    int TotalGuests,
    int PendingBookings,
    int ConfirmedBookings,
    decimal TotalPlatformFeesCaptured,
    decimal TotalPlatformFeesRefunded);
