namespace WayanadDiaries.Api.Models;

public class PropertyPhoto
{
    public Guid Id { get; set; }

    public Guid PropertyId { get; set; }
    public Property Property { get; set; } = null!;

    // Null when the photo belongs to the property itself rather than a specific room.
    public Guid? RoomId { get; set; }
    public Room? Room { get; set; }

    public string Url { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}
