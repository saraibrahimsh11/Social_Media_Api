using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Social_Media.DataAccess;
using Social_Media.DTO.Admin;

namespace Social_Media.Areas.Admin.Controllers
{
    [Area(CD.AREA_ADMIN)]
    [ApiController]
    [Route("api/admin/comments")]
    [Authorize(Roles = CD.ROLE_ADMIN)]
    public class AdminCommentsController : ControllerBase
    {
        private readonly IRepository<Comment> _comments;
        private readonly ApplicationDbContext _db;

        public AdminCommentsController(IRepository<Comment> comments, ApplicationDbContext db)
        {
            _comments = comments;
            _db = db;
        }

        // GET api/admin/comments?postId=&search=&page=1&pageSize=10
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? postId, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        {
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _db.Comments.AsNoTracking().AsQueryable();
            if (postId.HasValue) query = query.Where(c => c.PostId == postId);
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(c => c.Content.Contains(search) || c.User.UserName!.Contains(search));

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(c => c.CreatedAt)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(c => new CommentDto(c.Id, c.Content, c.PostId, c.UserId, c.User.UserName!, c.ParentCommentId, c.Replies.Count, c.CreatedAt))
                .ToListAsync(ct);

            return Ok(new { total, page, pageSize, items });
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<CommentDto>> GetById(int id, CancellationToken ct)
        {
            var c = await _db.Comments.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new CommentDto(x.Id, x.Content, x.PostId, x.UserId, x.User.UserName!, x.ParentCommentId, x.Replies.Count, x.CreatedAt))
                .FirstOrDefaultAsync(ct);

            return c is null ? NotFound() : c;
        }

        [HttpPost]
        public async Task<IActionResult> Create(CommentCreateDto dto, CancellationToken ct)
        {
            if (!await _db.Users.AnyAsync(u => u.Id == dto.UserId, ct)) return BadRequest("User not found");
            if (!await _db.Posts.AnyAsync(p => p.Id == dto.PostId, ct)) return BadRequest("Post not found");
            if (dto.ParentCommentId.HasValue &&
                !await _db.Comments.AnyAsync(c => c.Id == dto.ParentCommentId && c.PostId == dto.PostId, ct))
                return BadRequest("Parent comment not found on this post");

            var comment = new Comment
            {
                UserId = dto.UserId,
                PostId = dto.PostId,
                Content = dto.Content,
                ParentCommentId = dto.ParentCommentId
            };
            await _comments.AddAsync(comment, ct);
            await _comments.CommitAsync(ct);

            return CreatedAtAction(nameof(GetById), new { id = comment.Id }, new { comment.Id });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, CommentUpdateDto dto, CancellationToken ct)
        {
            var comment = await _comments.GetOneAsync(c => c.Id == id, cancellationToken: ct);
            if (comment is null) return NotFound();

            comment.Content = dto.Content;
            await _comments.CommitAsync(ct);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var comment = await _comments.GetOneAsync(c => c.Id == id, cancellationToken: ct);
            if (comment is null) return NotFound();

            // delete the whole reply tree (children first)
            var all = await _db.Comments.Where(c => c.PostId == comment.PostId).ToListAsync(ct);
            var toDelete = new List<Comment>();
            void Collect(int parentId)
            {
                foreach (var child in all.Where(c => c.ParentCommentId == parentId))
                {
                    Collect(child.Id);
                    toDelete.Add(child);
                }
            }
            Collect(comment.Id);
            toDelete.Add(comment);

            // remove level by level so the self-FK is never violated
            foreach (var c in toDelete)
            {
                _db.Comments.Remove(c);
                await _db.SaveChangesAsync(ct);
            }
            return NoContent();
        }
    }
}
