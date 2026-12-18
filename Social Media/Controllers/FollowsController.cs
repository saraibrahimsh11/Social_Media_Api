using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Social_Media.DataAccess;
using Social_Media.Enums;
using Social_Media.Models;
using SocialApi.Dtos.Responses;

namespace SocialApi.Controllers;

[ApiController]
[Route("api/users/{userId}")]
public class FollowsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public FollowsController(ApplicationDbContext db) => _db = db;

    private static bool IsLocked(ApplicationUser u) =>
        u.LockoutEnd.HasValue && u.LockoutEnd.Value > DateTimeOffset.UtcNow;

    private static FollowResponse ToDto(Follow f) =>
        new(f.FollowerId, f.FollowingId, f.Status.ToString(), f.CreatedAt);

    /// <summary>
    /// {userId} follows {targetId}. Public account => Accepted immediately,
    /// private account => Pending until the target accepts.
    /// </summary>
    [HttpPost("follow/{targetId}")]
    public async Task<ActionResult<FollowResponse>> Follow(string userId, string targetId)
    {
        if (userId == targetId) return BadRequest("You cannot follow yourself.");

        var follower = await _db.Users.FindAsync(userId);
        var target = await _db.Users.FindAsync(targetId);
        if (follower is null || target is null) return NotFound("User not found.");
        if (IsLocked(follower)) return StatusCode(StatusCodes.Status403Forbidden, "Locked users cannot follow.");
        if (IsLocked(target)) return StatusCode(StatusCodes.Status403Forbidden, "Target user is locked.");

        if (await _db.Follows.AnyAsync(f => f.FollowerId == userId && f.FollowingId == targetId))
            return Conflict("Already following (or request already sent).");

        var follow = new Follow
        {
            FollowerId = userId,
            FollowingId = targetId,
            Status = target.IsPrivate ? FollowStatus.Pending : FollowStatus.Accepted
        };
        _db.Follows.Add(follow);
        await _db.SaveChangesAsync();
        return Ok(ToDto(follow));
    }

    /// <summary>Unfollow, or cancel a pending request.</summary>
    [HttpDelete("follow/{targetId}")]
    public async Task<IActionResult> Unfollow(string userId, string targetId)
    {
        var f = await _db.Follows.FirstOrDefaultAsync(x => x.FollowerId == userId && x.FollowingId == targetId);
        if (f is null) return NotFound("Not following.");

        _db.Follows.Remove(f);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Pending follow requests received by {userId} (private accounts).</summary>
    [HttpGet("follow-requests")]
    public async Task<ActionResult<IEnumerable<FollowUserResponse>>> Requests(string userId)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId)) return NotFound("User not found.");

        var list = await _db.Follows.AsNoTracking()
            .Include(f => f.Follower)
            .Where(f => f.FollowingId == userId && f.Status == FollowStatus.Pending)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();

        return Ok(list.Select(f => new FollowUserResponse(
            f.Follower.Id, f.Follower.UserName ?? "", f.Follower.FullName,
            f.Follower.ProfileImageUrl, f.Status.ToString(), f.CreatedAt)));
    }

    /// <summary>{userId} accepts the pending request from {followerId}.</summary>
    [HttpPost("follow-requests/{followerId}/accept")]
    public async Task<ActionResult<FollowResponse>> Accept(string userId, string followerId)
    {
        var f = await _db.Follows.FirstOrDefaultAsync(x =>
            x.FollowerId == followerId && x.FollowingId == userId && x.Status == FollowStatus.Pending);
        if (f is null) return NotFound("No pending request from this user.");

        f.Status = FollowStatus.Accepted;
        await _db.SaveChangesAsync();
        return Ok(ToDto(f));
    }

    /// <summary>{userId} rejects (deletes) the pending request from {followerId}.</summary>
    [HttpPost("follow-requests/{followerId}/reject")]
    public async Task<IActionResult> Reject(string userId, string followerId)
    {
        var f = await _db.Follows.FirstOrDefaultAsync(x =>
            x.FollowerId == followerId && x.FollowingId == userId && x.Status == FollowStatus.Pending);
        if (f is null) return NotFound("No pending request from this user.");

        _db.Follows.Remove(f);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Accepted followers of {userId}.</summary>
    [HttpGet("followers")]
    public async Task<ActionResult<IEnumerable<FollowUserResponse>>> Followers(string userId)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId)) return NotFound("User not found.");

        var list = await _db.Follows.AsNoTracking()
            .Include(f => f.Follower)
            .Where(f => f.FollowingId == userId && f.Status == FollowStatus.Accepted)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();

        return Ok(list.Select(f => new FollowUserResponse(
            f.Follower.Id, f.Follower.UserName ?? "", f.Follower.FullName,
            f.Follower.ProfileImageUrl, f.Status.ToString(), f.CreatedAt)));
    }

    /// <summary>Users that {userId} follows (accepted only).</summary>
    [HttpGet("following")]
    public async Task<ActionResult<IEnumerable<FollowUserResponse>>> Following(string userId)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId)) return NotFound("User not found.");

        var list = await _db.Follows.AsNoTracking()
            .Include(f => f.Following)
            .Where(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();

        return Ok(list.Select(f => new FollowUserResponse(
            f.Following.Id, f.Following.UserName ?? "", f.Following.FullName,
            f.Following.ProfileImageUrl, f.Status.ToString(), f.CreatedAt)));
    }

    [HttpGet("follow-stats")]
    public async Task<ActionResult<FollowStatsResponse>> Stats(string userId)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId)) return NotFound("User not found.");

        var followers = await _db.Follows.CountAsync(f => f.FollowingId == userId && f.Status == FollowStatus.Accepted);
        var following = await _db.Follows.CountAsync(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted);
        var pending = await _db.Follows.CountAsync(f => f.FollowingId == userId && f.Status == FollowStatus.Pending);
        return Ok(new FollowStatsResponse(userId, followers, following, pending));
    }

    /// <summary>Is {userId} following {targetId} (accepted)?</summary>
    [HttpGet("is-following/{targetId}")]
    public async Task<ActionResult<bool>> IsFollowing(string userId, string targetId) =>
        Ok(await _db.Follows.AnyAsync(f =>
            f.FollowerId == userId && f.FollowingId == targetId && f.Status == FollowStatus.Accepted));
}
