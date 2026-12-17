namespace WayanadDiaries.Api.Dtos;

// Self-registration is only for Guest or StayOwner — Admin accounts are seeded, never self-registered.
public record RegisterRequest(string Email, string Password, string FullName, string Role);

public record LoginRequest(string Email, string Password);

public record AuthResponse(string Token, Guid UserId, string FullName, string Email, List<string> Roles);
