using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Social_Media.DataAccess;
using Social_Media.Models;
using SocialApi.Dtos.Requests;
using SocialApi.Dtos.Responses;

namespace SocialApi.Controllers;

[ApiController]
[Route("api/messages")]
public class MessagesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public MessagesController(ApplicationDbContext db) => _db = db;

    private static MessageResponse ToDto(Message m) =>
        new(m.Id, m.SenderId, m.ReceiverId, m.Content, m.SentAt, m.IsRead);

    /// <summary>A user is "locked" when Identity lockout is active.</summary>
    private static bool IsLocked(ApplicationUser u) =>
        u.LockoutEnd.HasValue && u.LockoutEnd.Value > DateTimeOffset.UtcNow;

    /// <summary>Send a message.</summary>
    [HttpPost]
    public async Task<ActionResult<MessageResponse>> Send(SendMessageRequest dto)
    {
        if (dto.SenderId == dto.ReceiverId) return BadRequest("You cannot message yourself.");

        var sender = await _db.Users.FindAsync(dto.SenderId);
        var receiver = await _db.Users.FindAsync(dto.ReceiverId);
        if (sender is null || receiver is null) return NotFound("User not found.");
        if (IsLocked(sender)) return StatusCode(StatusCodes.Status403Forbidden, "Locked users cannot send messages.");
        if (IsLocked(receiver)) return StatusCode(StatusCodes.Status403Forbidden, "Recipient is locked.");

        var msg = new Message
        {
            SenderId = dto.SenderId,
            ReceiverId = dto.ReceiverId,
            Content = dto.Content.Trim()
        };
        _db.Messages.Add(msg);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = msg.Id }, ToDto(msg));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MessageResponse>> GetById(int id)
    {
        var m = await _db.Messages.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return m is null ? NotFound() : Ok(ToDto(m));
    }

    /// <summary>Conversation between two users (oldest first), paged.</summary>
    [HttpGet("conversation")]
    public async Task<ActionResult<IEnumerable<MessageResponse>>> Conversation(
        [FromQuery] string userId, [FromQuery] string otherUserId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var q = _db.Messages.AsNoTracking().Where(m =>
            (m.SenderId == userId && m.ReceiverId == otherUserId) ||
            (m.SenderId == otherUserId && m.ReceiverId == userId));

        Response.Headers["X-Total-Count"] = (await q.CountAsync()).ToString();

        var items = await q.OrderByDescending(m => m.SentAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
        items.Reverse();
        return Ok(items.Select(ToDto));
    }

    /// <summary>Inbox: one row per conversation partner with last message and unread count.</summary>
    [HttpGet("inbox/{userId}")]
    public async Task<ActionResult<IEnumerable<ConversationResponse>>> Inbox(string userId)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId)) return NotFound("User not found.");

        var msgs = await _db.Messages.AsNoTracking()
            .Where(m => m.SenderId == userId || m.ReceiverId == userId)
            .ToListAsync();

        var partnerIds = msgs.Select(m => m.SenderId == userId ? m.ReceiverId : m.SenderId).Distinct().ToList();
        var names = await _db.Users.AsNoTracking()
            .Where(u => partnerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.UserName ?? "unknown");

        var result = msgs
            .GroupBy(m => m.SenderId == userId ? m.ReceiverId : m.SenderId)
            .Select(g =>
            {
                var last = g.OrderByDescending(m => m.SentAt).First();
                return new ConversationResponse(
                    g.Key,
                    names.GetValueOrDefault(g.Key, "unknown"),
                    last.Content,
                    last.SentAt,
                    g.Count(m => m.ReceiverId == userId && !m.IsRead));
            })
            .OrderByDescending(c => c.LastMessageAt)
            .ToList();

        return Ok(result);
    }

    /// <summary>Edit a message (sender only, and only while unread).</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<MessageResponse>> Update(int id, UpdateMessageRequest dto)
    {
        var m = await _db.Messages.FindAsync(id);
        if (m is null) return NotFound();
        if (m.SenderId != dto.SenderId) return StatusCode(StatusCodes.Status403Forbidden, "Only the sender can edit.");
        if (m.IsRead) return Conflict("Cannot edit a message that was already read.");

        m.Content = dto.Content.Trim();
        await _db.SaveChangesAsync();
        return Ok(ToDto(m));
    }

    /// <summary>Mark one message as read (receiver only).</summary>
    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, [FromQuery] string userId)
    {
        var m = await _db.Messages.FindAsync(id);
        if (m is null) return NotFound();
        if (m.ReceiverId != userId) return StatusCode(StatusCodes.Status403Forbidden, "Only the receiver can mark as read.");
        if (!m.IsRead)
        {
            m.IsRead = true;
            await _db.SaveChangesAsync();
        }
        return NoContent();
    }

    /// <summary>Mark all messages from {otherUserId} to {userId} as read.</summary>
    [HttpPost("read-conversation")]
    public async Task<ActionResult<object>> MarkConversationRead([FromQuery] string userId, [FromQuery] string otherUserId)
    {
        var count = await _db.Messages
            .Where(m => m.ReceiverId == userId && m.SenderId == otherUserId && !m.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));
        return Ok(new { updated = count });
    }

    [HttpGet("unread-count/{userId}")]
    public async Task<ActionResult<int>> UnreadCount(string userId) =>
        Ok(await _db.Messages.CountAsync(m => m.ReceiverId == userId && !m.IsRead));

    /// <summary>Delete a message (sender only). The message is removed for both users.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, [FromQuery] string userId)
    {
        var m = await _db.Messages.FindAsync(id);
        if (m is null) return NotFound();
        if (m.SenderId != userId) return StatusCode(StatusCodes.Status403Forbidden, "Only the sender can delete.");

        _db.Messages.Remove(m);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Delete all messages that {userId} sent to {otherUserId}.</summary>
    [HttpDelete("conversation")]
    public async Task<IActionResult> DeleteConversation([FromQuery] string userId, [FromQuery] string otherUserId)
    {
        await _db.Messages
            .Where(m => m.SenderId == userId && m.ReceiverId == otherUserId)
            .ExecuteDeleteAsync();
        return NoContent();
    }
}
