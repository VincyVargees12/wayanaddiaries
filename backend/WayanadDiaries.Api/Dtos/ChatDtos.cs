namespace WayanadDiaries.Api.Dtos;

// Provide ConversationId to reply to an existing thread, or PropertyId to start a new one
// (starting a new thread is Guest-only — owners can only reply to a conversation a guest started).
public record SendMessageRequest(Guid? ConversationId, Guid? PropertyId, string Body);

public record MessageResponse(Guid Id, Guid SenderUserId, string SenderName, string Body, DateTime SentAtUtc, bool IsMine);

public record ConversationSummaryResponse(Guid ConversationId, Guid PropertyId, string PropertyName, string OtherPartyName, DateTime? LastMessageAtUtc);
