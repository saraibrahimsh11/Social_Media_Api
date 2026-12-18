using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Social_Media.DataAccess;
using Social_Media.Enums;
using Social_Media.Models;
using SocialApi.Dtos.Requests;
using SocialApi.Dtos.Responses;

namespace SocialApi.Controllers;

[ApiController]
[Route("api/stories")]
public class StoriesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public StoriesController(ApplicationDbContext db) => _db = db;

    private static bool IsLocked(ApplicationUser u) =>
        u.LockoutEnd.HasValue && u.LockoutEnd.Value > DateTimeOffset.UtcNow;

    private static IQueryable<StoryResponse> Project(IQueryable<Story> q, DateTime now) =>
        q.Select(s => new StoryResponse(
            s.Id, s.UserId, s.User.UserName ?? "", s.MediaUrl, s.Caption,
            s.CreatedAt, s.ExpiresAt, s.ExpiresAt <= now, s.Views.Count));

    private Task<StoryResponse?> GetResponse(int id) =>
        Project(_db.Stories.AsNoTracking().Where(s => s.Id == id), DateTime.UtcNow).FirstOrDefaultAsync();

    /// <summary>List stories. By default only active (non-expired) ones.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<StoryResponse>>> GetAll(
        [FromQuery] string? userId, [FromQuery] bool includeExpired = false)
    {
        var now = DateTime.UtcNow;
        var q = _db.Stories.AsNoTracking().AsQueryable();
        if (!string.IsNullOrEmpty(userId)) q = q.Where(s => s.UserId == userId);
        if (!includeExpired) q = q.Where(s => s.ExpiresAt > now);

        var list = await Project(q.OrderByDescending(s => s.CreatedAt), now).ToListAsync();
        return Ok(list);
    }

    /// <summary>Active stories from the users that {userId} follows (accepted follows only).</summary>
    [HttpGet("feed/{userId}")]
    public async Task<ActionResult<IEnumerable<StoryResponse>>> Feed(string userId)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId)) return NotFound("User not found.");

        var now = DateTime.UtcNow;
        var nowOffset = DateTimeOffset.UtcNow;

        var followedIds = _db.Follows
            .Where(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted)
            .Select(f => f.FollowingId);

        var q = _db.Stories.AsNoTracking()
            .Where(s => s.ExpiresAt > now
                     && followedIds.Contains(s.UserId)
                     && (s.User.LockoutEnd == null || s.User.LockoutEnd <= nowOffset))
            .OrderByDescending(s => s.CreatedAt);

        return Ok(await Project(q, now).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StoryResponse>> GetById(int id)
    {
        var s = await GetResponse(id);
        return s is null ? NotFound() : Ok(s);
    }

    [HttpPost]
    public async Task<ActionResult<StoryResponse>> Create(CreateStoryRequest dto)
    {
        if (string.IsNullOrWhiteSpace(dto.MediaUrl)) return BadRequest("MediaUrl is required.");

        var user = await _db.Users.FindAsync(dto.UserId);
        if (user is null) return NotFound("User not found.");
        if (IsLocked(user)) return StatusCode(StatusCodes.Status403Forbidden, "Locked users cannot post stories.");

        var now = DateTime.UtcNow;
        var story = new Story
        {
            UserId = dto.UserId,
            MediaUrl = dto.MediaUrl,
            Caption = dto.Caption,
            CreatedAt = now,
            ExpiresAt = now.AddHours(dto.DurationHours ?? 24)
        };
        _db.Stories.Add(story);
        await _db.SaveChangesAsync();

        var response = await GetResponse(story.Id);
        return CreatedAtAction(nameof(GetById), new { id = story.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<StoryResponse>> Update(int id, UpdateStoryRequest dto)
    {
        var story = await _db.Stories.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (story is null) return NotFound();
        if (IsLocked(story.User)) return StatusCode(StatusCodes.Status403Forbidden, "User is locked.");

        if (dto.MediaUrl is not null)
        {
            if (string.IsNullOrWhiteSpace(dto.MediaUrl)) return BadRequest("MediaUrl cannot be empty.");
            story.MediaUrl = dto.MediaUrl;
        }
        if (dto.Caption is not null) story.Caption = dto.Caption;

        await _db.SaveChangesAsync();
        return Ok(await GetResponse(id));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var story = await _db.Stories.Include(s => s.Views).FirstOrDefaultAsync(s => s.Id == id);
        if (story is null) return NotFound();

        _db.RemoveRange(story.Views); // views reference the story
        _db.Stories.Remove(story);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Housekeeping: delete all expired stories.</summary>
    [HttpDelete("expired")]
    public async Task<ActionResult<object>> PurgeExpired()
    {
        var now = DateTime.UtcNow;
        var expired = await _db.Stories.Include(s => s.Views).Where(s => s.ExpiresAt <= now).ToListAsync();

        foreach (var s in expired) _db.RemoveRange(s.Views); // views reference the story
        _db.Stories.RemoveRange(expired);
        await _db.SaveChangesAsync();
        var count = expired.Count;
        return Ok(new { deleted = count });
    }
}
