using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Social_Media.DTO.Request;
using Social_Media.DTOs.Request;
using Social_Media.DTOs.Response;
using Social_Media.Services;
using System.Net;
using System.Security.Cryptography;


namespace Social_Media.Controllers
{
    [ApiController]
    [Route("api/[controller]")]

    public class AuthController : Controller
    {

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IRepository<ApplicationUserOtp> _applicationUserOtpRepository;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher; // To Ceate Hash Password
        private readonly IEmailService _emailService;
        private readonly ITokenService _tokenService;

        public AuthController(UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IEmailService emailService,
            ITokenService tokenService,
            IRepository<ApplicationUserOtp> applicationUserOtpRepository,
            IPasswordHasher<ApplicationUser> passwordHasher)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
            _tokenService = tokenService;
            _applicationUserOtpRepository = applicationUserOtpRepository;
            _passwordHasher = passwordHasher;
        }
        [HttpPost("Register")]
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
            var link = $"{Request.Scheme}://{Request.Host}/api/auth/ConfirmEmail?userId={user.Id}&token={WebUtility.UrlEncode(token)}";

            await _emailService.SendEmailAsync(user.Email, "Confirm your email",
                $"<p>Click the link to confirm your email:</p><a href=\"{link}\">Confirm Email</a>");
            await _userManager.AddToRoleAsync(user, CD.ROLE_USER);

            return Ok("Registered successfully. Please check your email to confirm your account");
        }
        [HttpGet("ConfirmEmail")]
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
        [HttpPost("Login")]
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

            var token = _tokenService.CreateToken(user, roles); return Ok(new { token });

        }

        [HttpPost("ResendEmailConfirmation")]
        public async Task<IActionResult> ResendEmailConfirmation(ResendEmailConfirmationRequest resendEmailConfirmationRequest)
        {
            var user = await _userManager.FindByEmailAsync(resendEmailConfirmationRequest.UsernameOrEmail) ??
                      await _userManager.FindByNameAsync(resendEmailConfirmationRequest.UsernameOrEmail);

            if (user == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid Username or Email or Password"
                });
            }

            if (user.EmailConfirmed)
            {
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Email Address Already Confirmed"
                });
            }

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

            var link = Url.Action(nameof(ConfirmEmail), "Auth", new
            {
                userId = user.Id,
                token = token
            }, Request.Scheme);

            await _emailService.SendEmailAsync(
                user.Email,
                "Resend Confirm Your Email",
                "<h2>Welcome to Social Media!</h2>" +
                "<p>Please confirm your email by clicking the link below:</p>" +
                $"<a href=\"{link}\">Confirm Email</a>"
                );

            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Resend Email Confirmation Successfully"
            });
        }

        [HttpPost("ForgetPassword")]
        public async Task<IActionResult> ForgetPassword(ForgetPasswordRequest forgetPasswordRequest)
        {
            var user = await _userManager.FindByEmailAsync(forgetPasswordRequest.UsernameOrEmail) ??
                    await _userManager.FindByNameAsync(forgetPasswordRequest.UsernameOrEmail);
            if (user == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid Username or Email"
                });
            }

            var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var requestId = Guid.NewGuid();

            var otpHash = _passwordHasher.HashPassword(user, otp);

            var userOtp = new ApplicationUserOtp
            {
                Id = requestId,
                UserId = user.Id,
                OtpHash = otpHash,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                Attempts = 0,
                IsVerified = false,
                IsUsed = false
            };

            await _applicationUserOtpRepository.AddAsync(userOtp);
            await _applicationUserOtpRepository.CommitAsync();

            await _emailService.SendEmailAsync(user.Email, "Password Reset OTP",
               "<h2>Password Reset</h2>" +
               "<p>Your OTP code is:</p>" +
               "<h1>" + otp + "</h1>" +
               "<p>This code expires in 5 minutes.</p>");

            return Ok(new ApiResponse<Guid>()
            {
                IsSuccess = true,
                Message = "otp send successfully",
                Data = requestId
            });
        }

        [HttpPost("VerifyOtp")]
        public async Task<IActionResult> VerifyOtp(VerifyOtpRequest verifyOtpRequest)
        {
            var userOtp = await _applicationUserOtpRepository.GetOneAsync(x => x.Id == verifyOtpRequest.RequestId);

            if (userOtp == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Invalid OTP Rquest"
                });
            }

            var otps = await _applicationUserOtpRepository.GetAsync(x => x.UserId == userOtp.UserId);
            var latestOtp = otps.OrderByDescending(x => x.CreatedAt).FirstOrDefault();

            if (latestOtp == null || latestOtp.Id != userOtp.Id ||
                userOtp.IsUsed || userOtp.IsVerified ||
                userOtp.ExpiresAt <= DateTime.UtcNow || userOtp.Attempts >= 5)
            {
                return BadRequest(new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Invalid or expired OTP request"
                });
            }

            var user = await _userManager.FindByIdAsync(userOtp.UserId);
            if (user == null)
            {
                return NotFound(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "User not found"
                });
            }

            var result = _passwordHasher.VerifyHashedPassword(user, userOtp.OtpHash, verifyOtpRequest.Otp);

            if (result == PasswordVerificationResult.Failed)
            {
                userOtp.Attempts++;
                await _applicationUserOtpRepository.CommitAsync();
                return BadRequest(new ApiResponse<object>()
                {
                    IsSuccess = false,
                    Message = "Invalid OTP"
                });
            }

            userOtp.IsVerified = true;
            await _applicationUserOtpRepository.CommitAsync();
            return Ok(new ApiResponse<object>()
            {
                IsSuccess = true,
                Message = "Verified OTP successfully"
            });
        }

        [HttpPost("ResetPassword")]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest resetPasswordRequest)
        {
            var userOtp = await _applicationUserOtpRepository.GetOneAsync(x => x.Id == resetPasswordRequest.RequestId);
            if (userOtp == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Invalid OTP request"
                });
            }

            if (!userOtp.IsVerified || userOtp.IsUsed || userOtp.ExpiresAt <= DateTime.UtcNow)
            {
                return BadRequest(new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "Invalid or expired OTP request"
                });
            }

            var user = await _userManager.FindByIdAsync(userOtp.UserId);
            if (user == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "User not found"
                });
            }

            var otps = await _applicationUserOtpRepository.GetAsync(x => x.UserId == userOtp.UserId);

            var latestOtp = otps.OrderByDescending(x => x.CreatedAt).FirstOrDefault();

            if (latestOtp == null || latestOtp.Id != userOtp.Id)
            {
                return BadRequest(new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = "OTP is Old"
                });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            var result = await _userManager.ResetPasswordAsync(user, token, resetPasswordRequest.NewPassword);

            if (!result.Succeeded)
            {
                return BadRequest(new ApiResponse<object>
                {
                    IsSuccess = false,
                    Message = string.Join(", ", result.Errors.Select(e => e.Description))
                });
            }

            userOtp.IsUsed = true;
            await _applicationUserOtpRepository.CommitAsync();

            return Ok(new ApiResponse<object>
            {
                IsSuccess = true,
                Message = "Password reset Successfully"
            });
        }

        [Authorize]
        [HttpPost("Logout")]
        public IActionResult Logout()
        {
            // JWT is stateless: the client deletes the token
            return Ok("Logged out");
        }
    }
}
