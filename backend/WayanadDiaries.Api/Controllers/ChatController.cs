using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WayanadDiaries.Api.Data;
using WayanadDiaries.Api.Dtos;
using WayanadDiaries.Api.Models;
using WayanadDiaries.Api.Services;

namespace WayanadDiaries.Api.Controllers;

[ApiController]
[Route("api/chat")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IContactInfoFilter _contactFilter;

    public ChatController(AppDbContext db, IContactInfoFilter contactFilter)
    {
        _db = db;
        _contactFilter = contactFilter;
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private async Task<bool> IsParticipantAsync(Conversation conversation)
    {
        if (conversation.GuestUserId == CurrentUserId) return true;
        var property = await _db.Properties.Include(p => p.Owner).FirstOrDefaultAsync(p => p.Id == conversation.PropertyId);
        return property is not null && property.Owner.UserId == CurrentUserId;
    }

    [HttpPost("messages")]
    public async Task<ActionResult<MessageResponse>> Send(SendMessageRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Body))
            return BadRequest("Message can't be empty.");

        if (_contactFilter.ContainsContactInfo(request.Body))
            return BadRequest("For everyone's safety, phone numbers and emails can't be shared in chat. Keep booking details on Wayanad Diaries.");

        Conversation? conversation;

        if (request.ConversationId is not null)
        {
            conversation = await _db.Conversations.FirstOrDefaultAsync(c => c.Id == request.ConversationId);
            if (conversation is null) return NotFound("Conversation not found.");
            if (!await IsParticipantAsync(conversation)) return Forbid();
        }
        else
        {
            if (request.PropertyId is null) return BadRequest("PropertyId is required to start a new conversation.");
            if (!User.IsInRole(Roles.Guest)) return BadRequest("Only a guest can start a new conversation about a listing.");

            var property = await _db.Properties.FirstOrDefaultAsync(p => p.Id == request.PropertyId && p.Status == PropertyStatus.Approved);
            if (property is null) return NotFound("Listing not found.");

            conversation = await _db.Conversations.FirstOrDefaultAsync(c => c.PropertyId == property.Id && c.GuestUserId == CurrentUserId);
            if (conversation is null)
            {
                conversation = new Conversation { Id = Guid.NewGuid(), PropertyId = property.Id, GuestUserId = CurrentUserId };
                _db.Conversations.Add(conversation);
            }
        }

        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            SenderUserId = CurrentUserId,
            Body = request.Body.Trim(),
        };
        // Explicitly Add rather than relying on conversation.Messages.Add() navigation fix-up alone:
        // with a client-generated Guid key, EF can mis-infer an Unchanged parent's new child as
        // already-existing and emit a no-op UPDATE instead of an INSERT.
        _db.Messages.Add(message);

        await _db.SaveChangesAsync();

        var sender = await _db.Users.FirstAsync(u => u.Id == CurrentUserId);
        return Ok(new MessageResponse(message.Id, message.SenderUserId, sender.FullName, message.Body, message.SentAtUtc, true));
    }

    [HttpGet("conversations")]
    public async Task<ActionResult<List<ConversationSummaryResponse>>> GetConversations()
    {
        var query = _db.Conversations.Include(c => c.Property).ThenInclude(p => p.Owner).ThenInclude(o => o.User)
            .Include(c => c.Guest).Include(c => c.Messages).AsQueryable();

        if (User.IsInRole(Roles.Guest))
            query = query.Where(c => c.GuestUserId == CurrentUserId);
        else if (User.IsInRole(Roles.StayOwner))
            query = query.Where(c => c.Property.Owner.UserId == CurrentUserId);
        else
            return Ok(new List<ConversationSummaryResponse>()); // Admin has no chat inbox of their own in v1.

        var conversations = await query.ToListAsync();

        var results = conversations.Select(c =>
        {
            var otherPartyName = User.IsInRole(Roles.Guest) ? c.Property.Owner.BusinessName : c.Guest.FullName;
            var lastMessageAt = c.Messages.OrderByDescending(m => m.SentAtUtc).FirstOrDefault()?.SentAtUtc;
            return new ConversationSummaryResponse(c.Id, c.PropertyId, c.Property.Name, otherPartyName, lastMessageAt);
        }).OrderByDescending(c => c.LastMessageAtUtc).ToList();

        return Ok(results);
    }

    [HttpGet("conversations/{conversationId:guid}/messages")]
    public async Task<ActionResult<List<MessageResponse>>> GetMessages(Guid conversationId)
    {
        var conversation = await _db.Conversations.Include(c => c.Messages).ThenInclude(m => m.Sender).FirstOrDefaultAsync(c => c.Id == conversationId);
        if (conversation is null) return NotFound();
        if (!await IsParticipantAsync(conversation)) return Forbid();

        var messages = conversation.Messages.OrderBy(m => m.SentAtUtc)
            .Select(m => new MessageResponse(m.Id, m.SenderUserId, m.Sender.FullName, m.Body, m.SentAtUtc, m.SenderUserId == CurrentUserId))
            .ToList();

        return Ok(messages);
    }
}
