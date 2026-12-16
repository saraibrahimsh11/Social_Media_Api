using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Social_Media.DataAccess;
using Social_Media.DTO.Admin;

namespace Social_Media.Areas.Admin.Controllers
{
    [Area(CD.AREA_ADMIN)]
    [ApiController]
    [Route("api/admin/dashboard")]
    [Authorize(Roles = CD.ROLE_ADMIN)]
    public class DashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        public DashboardController(ApplicationDbContext db) => _db = db;

        // GET api/admin/dashboard  -> everything in one call
        [HttpGet]
        public async Task<ActionResult<DashboardDto>> Get([FromQuery] int months = 6, [FromQuery] int days = 14, CancellationToken ct = default)
        {
            return new DashboardDto(
                await BuildStats(ct),
                await BuildUsersGrowth(months, ct),
                await BuildPostsVsStories(ct),
                await BuildPostsActivity(days, ct),
                await BuildLatestUsers(5, ct),
                await BuildLatestPosts(5, ct));
        }

        [HttpGet("stats")]
        public async Task<ActionResult<DashboardStatsDto>> Stats(CancellationToken ct) => await BuildStats(ct);

        // Bar chart: users registered per month
        [HttpGet("users-growth")]
        public async Task<ActionResult<List<ChartPointDto>>> UsersGrowth([FromQuery] int months = 6, CancellationToken ct = default)
            => await BuildUsersGrowth(months, ct);

        // Pie chart: posts vs stories
        [HttpGet("posts-vs-stories")]
        public async Task<ActionResult<PostsVsStoriesDto>> PostsVsStories(CancellationToken ct) => await BuildPostsVsStories(ct);

        // Line chart: posts per day
        [HttpGet("posts-activity")]
        public async Task<ActionResult<List<ChartPointDto>>> PostsActivity([FromQuery] int days = 14, CancellationToken ct = default)
            => await BuildPostsActivity(days, ct);

        [HttpGet("latest-users")]
        public async Task<ActionResult<List<LatestUserDto>>> LatestUsers([FromQuery] int count = 5, CancellationToken ct = default)
            => await BuildLatestUsers(count, ct);

        [HttpGet("latest-posts")]
        public async Task<ActionResult<List<LatestPostDto>>> LatestPosts([FromQuery] int count = 5, CancellationToken ct = default)
            => await BuildLatestPosts(count, ct);

        // ---------- helpers ----------
        private async Task<DashboardStatsDto> BuildStats(CancellationToken ct)
        {
            var users = await _db.Users.CountAsync(ct);
            return new DashboardStatsDto(
                TotalUsers: users,
                TotalProfiles: users, // profile data is stored on AspNetUsers (Profiles table was dropped in a migration)
                TotalPosts: await _db.Posts.CountAsync(ct),
                TotalComments: await _db.Comments.CountAsync(ct),
                TotalLikes: await _db.Likes.CountAsync(ct),
                TotalFollows: await _db.Follows.CountAsync(ct),
                TotalStories: await _db.Stories.CountAsync(ct),
                TotalStoryViews: await _db.StoryViews.CountAsync(ct),
                TotalMessages: await _db.Messages.CountAsync(ct));
        }

        private async Task<List<ChartPointDto>> BuildUsersGrowth(int months, CancellationToken ct)
        {
            months = Math.Clamp(months, 1, 24);
            var now = DateTime.UtcNow;
            var start = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-(months - 1));

            var raw = await _db.Users.AsNoTracking()
                .Where(u => u.CreatedAt >= start)
                .GroupBy(u => new { u.CreatedAt.Year, u.CreatedAt.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
                .ToListAsync(ct);

            return Enumerable.Range(0, months).Select(i =>
            {
                var m = start.AddMonths(i);
                var c = raw.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Count ?? 0;
                return new ChartPointDto(m.ToString("MMM yyyy"), c);
            }).ToList();
        }

        private async Task<PostsVsStoriesDto> BuildPostsVsStories(CancellationToken ct)
            => new(await _db.Posts.CountAsync(ct), await _db.Stories.CountAsync(ct));

        private async Task<List<ChartPointDto>> BuildPostsActivity(int days, CancellationToken ct)
        {
            days = Math.Clamp(days, 1, 90);
            var start = DateTime.UtcNow.Date.AddDays(-(days - 1));

            var raw = await _db.Posts.AsNoTracking()
                .Where(p => p.CreatedAt >= start)
                .GroupBy(p => p.CreatedAt.Date)
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            return Enumerable.Range(0, days).Select(i =>
            {
                var d = start.AddDays(i);
                var c = raw.FirstOrDefault(x => x.Day == d)?.Count ?? 0;
                return new ChartPointDto(d.ToString("MM-dd"), c);
            }).ToList();
        }

        private Task<List<LatestUserDto>> BuildLatestUsers(int count, CancellationToken ct)
            => _db.Users.AsNoTracking()
                .OrderByDescending(u => u.CreatedAt)
                .Take(Math.Clamp(count, 1, 50))
                .Select(u => new LatestUserDto(u.Id, u.UserName!, u.FullName, u.Email, u.ProfileImageUrl, u.CreatedAt))
                .ToListAsync(ct);

        private Task<List<LatestPostDto>> BuildLatestPosts(int count, CancellationToken ct)
            => _db.Posts.AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .Take(Math.Clamp(count, 1, 50))
                .Select(p => new LatestPostDto(p.Id, p.Caption, p.IamgeUrl, p.UserId, p.User.UserName!,
                    p.Likes.Count, p.Comments.Count, p.CreatedAt))
                .ToListAsync(ct);
    }
}
