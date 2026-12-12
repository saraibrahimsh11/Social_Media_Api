using Microsoft.AspNetCore.Mvc;
using Social_Media.Services;

namespace Social_Media.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestController : Controller
    {
        private readonly IEmailService _emailService;

        public TestController(IEmailService emailService)
        {
            _emailService = emailService;
        }

        [HttpPost("send-email")]
        public async Task<IActionResult> SendEmail([FromQuery] string to)
        {
            await _emailService.SendEmailAsync(to, "Test", "<h3>EmailService is working</h3>");
            return Ok("Email sent");
        }
    }
}
