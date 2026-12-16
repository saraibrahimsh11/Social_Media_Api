using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Social_Media.DTO;
using Social_Media.DTO.Request;
using Social_Media.Services;
using System.Net;


namespace Social_Media.Controllers
{
    [ApiController]
    [Route("api/[controller]")]

    public class AuthController : Controller
    {

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailService _emailService;
        private readonly ITokenService _tokenService;

        public AuthController(UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IEmailService emailService,
            ITokenService tokenService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
            _tokenService = tokenService;
        }
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            if (await _userManager.FindByEmailAsync(dto.Email) != null)
                return BadRequest("Email already registered");

            var user = new ApplicationUser
            {
                UserName = dto.UserName,
                Email = dto.Email,
                FullName = dto.FullName
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
                return BadRequest(result.Errors.Select(e => e.Description));

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = $"{Request.Scheme}://{Request.Host}/api/auth/confirm-email?userId={user.Id}&token={WebUtility.UrlEncode(token)}";

            await _emailService.SendEmailAsync(user.Email, "Confirm your email",
                $"<p>Click the link to confirm your email:</p><a href=\"{link}\">Confirm Email</a>");

            return Ok("Registered successfully. Please check your email to confirm your account");
        }
        [HttpGet("confirm-email")]
        public async Task<IActionResult> ConfirmEmail([FromQuery] string userId, [FromQuery] string token)
        {

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
                return BadRequest("Invalid confirmation link");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return BadRequest("Invalid confirmation link");

            if (user.EmailConfirmed)
                return Ok("Email already confirmed");

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (!result.Succeeded)
                return BadRequest("Confirmation failed. The link may be invalid or expired");

            return Ok("Email confirmed successfully");
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return Unauthorized("Invalid email or password");

            var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);

            if (result.IsLockedOut)
                return Unauthorized("Account locked. Try again later");

            if (!result.Succeeded)
                return Unauthorized("Invalid email or password");

            if (!await _userManager.IsEmailConfirmedAsync(user))
                return Unauthorized("Please confirm your email first");

            var roles = await _userManager.GetRolesAsync(user);
            var token = _tokenService.CreateToken(user, roles);
            return Ok(new { token });

        }

        [Authorize]
        [HttpPost("logout")]
        public IActionResult Logout()
        {
            // JWT is stateless: the client deletes the token
            return Ok("Logged out");
        }
    }
}
