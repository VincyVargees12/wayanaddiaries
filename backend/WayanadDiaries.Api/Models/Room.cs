namespace WayanadDiaries.Api.Models;

public class Room
{
    public Guid Id { get; set; }

    public Guid PropertyId { get; set; }
    public Property Property { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public int MaxGuests { get; set; }

    public decimal WeekdayPrice { get; set; }
    public decimal WeekendPrice { get; set; }

    public bool IsActive { get; set; } = true;

    public List<PropertyPhoto> Photos { get; set; } = new();
}
