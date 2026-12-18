using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Social_Media.DataAccess;
using Social_Media.Enums;
using Social_Media.Models;
using SocialApi.Dtos.Requests;
using SocialApi.Dtos.Responses;

namespace SocialApi.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    private static bool IsLocked(ApplicationUser u) =>
        u.LockoutEnd.HasValue && u.LockoutEnd.Value > DateTimeOffset.UtcNow;

    internal static UserResponse ToDto(ApplicationUser u) =>
        new(u.Id, u.UserName ?? "", u.Email ?? "", u.FullName, u.Bio, u.ProfileImageUrl,
            u.Gender, u.DateOfBirth, u.IsPrivate, IsLocked(u), u.LockoutEnd, u.CreatedAt);

    private ActionResult IdentityErrors(IdentityResult result)
    {
        foreach (var e in result.Errors) ModelState.AddModelError(e.Code, e.Description);
        return ValidationProblem(ModelState);
    }

    // ---------- CRUD ----------

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserResponse>>> GetAll(
        [FromQuery] string? search, [FromQuery] bool? isLocked,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var now = DateTimeOffset.UtcNow;

        var q = _db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(u => (u.UserName != null && u.UserName.Contains(search))
                          || (u.Email != null && u.Email.Contains(search))
                          || u.FullName.Contains(search));
        if (isLocked == true)
            q = q.Where(u => u.LockoutEnd != null && u.LockoutEnd > now);
        else if (isLocked == false)
            q = q.Where(u => u.LockoutEnd == null || u.LockoutEnd <= now);

        var total = await q.CountAsync();
        var users = await q.OrderBy(u => u.UserName)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(users.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UserResponse>> GetById(string id)
    {
        var u = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return u is null ? NotFound() : Ok(ToDto(u));
    }

    [HttpPost]
    public async Task<ActionResult<UserResponse>> Create(CreateUserRequest dto)
    {
        if (await _userManager.FindByNameAsync(dto.Username) is not null)
            return Conflict("Username already taken.");
        if (await _userManager.FindByEmailAsync(dto.Email) is not null)
            return Conflict("Email already registered.");

        var user = new ApplicationUser
        {
            UserName = dto.Username,
            Email = dto.Email,
            FullName = dto.FullName,
            Bio = dto.Bio,
            Gender = dto.Gender,
            DateOfBirth = dto.DateOfBirth,
            IsPrivate = dto.IsPrivate
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded) return IdentityErrors(result);

        return CreatedAtAction(nameof(GetById), new { id = user.Id }, ToDto(user));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<UserResponse>> Update(string id, UpdateUserRequest dto)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (dto.Username is not null && dto.Username != user.UserName)
        {
            var other = await _userManager.FindByNameAsync(dto.Username);
            if (other is not null && other.Id != id) return Conflict("Username already taken.");
            user.UserName = dto.Username;
        }
        if (dto.Email is not null && dto.Email != user.Email)
        {
            var other = await _userManager.FindByEmailAsync(dto.Email);
            if (other is not null && other.Id != id) return Conflict("Email already registered.");
            user.Email = dto.Email;
        }
        if (dto.FullName is not null) user.FullName = dto.FullName;
        if (dto.Bio is not null) user.Bio = dto.Bio;
        if (dto.ProfileImageUrl is not null) user.ProfileImageUrl = dto.ProfileImageUrl;
        if (dto.Gender.HasValue) user.Gender = dto.Gender.Value;
        if (dto.DateOfBirth.HasValue) user.DateOfBirth = dto.DateOfBirth.Value;
        if (dto.IsPrivate.HasValue) user.IsPrivate = dto.IsPrivate.Value;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded) return IdentityErrors(result);

        if (dto.Password is not null)
        {
            if (await _userManager.HasPasswordAsync(user))
            {
                var removed = await _userManager.RemovePasswordAsync(user);
                if (!removed.Succeeded) return IdentityErrors(removed);
            }
            var added = await _userManager.AddPasswordAsync(user, dto.Password);
            if (!added.Succeeded) return IdentityErrors(added);
        }

        return Ok(ToDto(user));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        // remove the user's messages and follow relations first (avoids FK / multiple-cascade-path errors)
        await _db.Messages.Where(m => m.SenderId == id || m.ReceiverId == id).ExecuteDeleteAsync();
        await _db.Follows.Where(f => f.FollowerId == id || f.FollowingId == id).ExecuteDeleteAsync();

        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded) return IdentityErrors(result);
        return NoContent();
    }

    // ---------- Lock / Unlock (Identity lockout) ----------

    [HttpPost("{id}/lock")]
    public async Task<ActionResult<UserResponse>> Lock(string id, [FromBody] LockUserRequest? dto)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (IsLocked(user)) return Conflict("User is already locked.");

        var until = dto?.Until ?? DateTimeOffset.MaxValue;
        if (until <= DateTimeOffset.UtcNow) return BadRequest("'Until' must be in the future.");

        var enabled = await _userManager.SetLockoutEnabledAsync(user, true);
        if (!enabled.Succeeded) return IdentityErrors(enabled);
        var result = await _userManager.SetLockoutEndDateAsync(user, until);
        if (!result.Succeeded) return IdentityErrors(result);

        return Ok(ToDto(user));
    }

    [HttpPost("{id}/unlock")]
    public async Task<ActionResult<UserResponse>> Unlock(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (!IsLocked(user)) return Conflict("User is not locked.");

        var result = await _userManager.SetLockoutEndDateAsync(user, null);
        if (!result.Succeeded) return IdentityErrors(result);
        await _userManager.ResetAccessFailedCountAsync(user);

        return Ok(ToDto(user));
    }
}
