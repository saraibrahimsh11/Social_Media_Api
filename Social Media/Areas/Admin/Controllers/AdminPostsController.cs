using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Social_Media.DataAccess;
using Social_Media.DTO.Admin;

namespace Social_Media.Areas.Admin.Controllers
{
    [Area(CD.AREA_ADMIN)]
    [ApiController]
    [Route("api/admin/posts")]
    [Authorize(Roles = CD.ROLE_ADMIN)]
    public class AdminPostsController : ControllerBase
    {
        private readonly IRepository<Post> _posts;
        private readonly ApplicationDbContext _db;

        public AdminPostsController(IRepository<Post> posts, ApplicationDbContext db)
        {
            _posts = posts;
            _db = db;
        }

        // GET api/admin/posts?search=&page=1&pageSize=10
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        {
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _db.Posts.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(p => (p.Caption != null && p.Caption.Contains(search)) || p.User.UserName!.Contains(search));

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(p => new PostDto(p.Id, p.Caption, p.IamgeUrl, p.UserId, p.User.UserName!, p.Likes.Count, p.Comments.Count, p.CreatedAt))
                .ToListAsync(ct);

            return Ok(new { total, page, pageSize, items });
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<PostDto>> GetById(int id, CancellationToken ct)
        {
            var post = await _db.Posts.AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new PostDto(p.Id, p.Caption, p.IamgeUrl, p.UserId, p.User.UserName!, p.Likes.Count, p.Comments.Count, p.CreatedAt))
                .FirstOrDefaultAsync(ct);

            return post is null ? NotFound() : post;
        }

        [HttpPost]
        public async Task<IActionResult> Create(PostCreateDto dto, CancellationToken ct)
        {
            if (!await _db.Users.AnyAsync(u => u.Id == dto.UserId, ct))
                return BadRequest("User not found");

            var post = new Post { UserId = dto.UserId, IamgeUrl = dto.ImageUrl, Caption = dto.Caption };
            await _posts.AddAsync(post, ct);
            await _posts.CommitAsync(ct);

            return CreatedAtAction(nameof(GetById), new { id = post.Id }, new { post.Id });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, PostUpdateDto dto, CancellationToken ct)
        {
            var post = await _posts.GetOneAsync(p => p.Id == id, cancellationToken: ct);
            if (post is null) return NotFound();

            post.IamgeUrl = dto.ImageUrl;
            post.Caption = dto.Caption;
            await _posts.CommitAsync(ct);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var post = await _posts.GetOneAsync(p => p.Id == id, cancellationToken: ct);
            if (post is null) return NotFound();

            // Likes & Comments reference the post: remove them first.
            // Replies are removed before their parents (self-reference is Restrict/NoAction).
            var comments = await _db.Comments.Where(c => c.PostId == id).ToListAsync(ct);
            _db.Comments.RemoveRange(comments.Where(c => c.ParentCommentId != null));
            await _db.SaveChangesAsync(ct);
            _db.Comments.RemoveRange(comments.Where(c => c.ParentCommentId == null));
            _db.Likes.RemoveRange(_db.Likes.Where(l => l.PostId == id));

            _posts.Delete(post);
            await _posts.CommitAsync(ct);
            return NoContent();
        }
    }
}
