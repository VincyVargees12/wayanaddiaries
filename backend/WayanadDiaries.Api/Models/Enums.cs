namespace WayanadDiaries.Api.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string StayOwner = "StayOwner";
    public const string Guest = "Guest";
}

public enum ApprovalStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
}

public enum PropertyCategory
{
    Homestay = 0,
    Resort = 1,
    Villa = 2,
    Treehouse = 3,
    Farmstay = 4,
    Cottage = 5,
    HouseBoat = 6,
    Other = 7,
}

public enum PropertyStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Suspended = 4,
}

public enum BookingStatus
{
    Pending = 0,
    Confirmed = 1,
    DeclinedByOwner = 2,
    CancelledByGuest = 3,
    CancelledByOwner = 4,
    Completed = 5,
}
