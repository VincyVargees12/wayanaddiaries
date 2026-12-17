namespace WayanadDiaries.Api.Models;

// One conversation per (Property, Guest) pair — the owner side is resolved via Property.Owner.
public class Conversation
{
    public Guid Id { get; set; }

    public Guid PropertyId { get; set; }
    public Property Property { get; set; } = null!;

    public Guid GuestUserId { get; set; }
    public ApplicationUser Guest { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<Message> Messages { get; set; } = new();
}
