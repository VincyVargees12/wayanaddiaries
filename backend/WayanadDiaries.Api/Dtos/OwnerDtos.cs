using WayanadDiaries.Api.Models;

namespace WayanadDiaries.Api.Dtos;

public record SubmitOwnerProfileRequest(string BusinessName, string ContactPhone, string IdDocumentUrl);

public record OwnerProfileResponse(
    Guid Id,
    Guid UserId,
    string OwnerName,
    string BusinessName,
    string ContactPhone,
    string IdDocumentUrl,
    ApprovalStatus ApprovalStatus,
    string? RejectionReason,
    DateTime SubmittedAtUtc,
    DateTime? DecidedAtUtc);

public record DecideOwnerRequest(bool Approve, string? RejectionReason);
