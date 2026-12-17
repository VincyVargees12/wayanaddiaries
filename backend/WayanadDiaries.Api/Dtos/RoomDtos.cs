namespace WayanadDiaries.Api.Dtos;

public record CreateRoomRequest(string Name, int MaxGuests, decimal WeekdayPrice, decimal WeekendPrice, List<string> PhotoUrls);

public record UpdateRoomRequest(string Name, int MaxGuests, decimal WeekdayPrice, decimal WeekendPrice, bool IsActive);
