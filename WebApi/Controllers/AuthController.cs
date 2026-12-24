using Application.Features.Authentication.Dtos;
using Application.Features.Authentication.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [EnableRateLimiting("auth")]
    public class AuthController : BaseApiController
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>
        /// Registers a new user and workspace, then queues an OTP email for verification.
        /// </summary>
        /// <param name="dto">Registration details including workspace name.</param>
        /// <returns>200 OK with <see cref="RegisterResponseDto"/> (no tokens issued yet).</returns>
        [HttpPost("register")]
        [ProducesResponseType(typeof(RegisterResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto dto)
        {
            var result = await _authService.RegisterAsync(dto);
            return Ok(result);
        }

        /// <summary>
        /// Verifies the OTP sent to the user's email during registration.
        /// </summary>
        /// <param name="dto">Email and OTP code.</param>
        /// <returns>200 OK with <see cref="AuthActionResponseDto"/>.</returns>
        [HttpPost("verify-otp")]
        [ProducesResponseType(typeof(AuthActionResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequestDto dto)
        {
            await _authService.VerifyOtpAsync(dto);
            return Ok(new AuthActionResponseDto { Message = "تم تفعيل بريدك الإلكتروني بنجاح." });
        }

        /// <summary>
        /// Resends the OTP to the user's email if not yet verified.
        /// </summary>
        /// <param name="dto">User email address.</param>
        /// <returns>200 OK with <see cref="AuthActionResponseDto"/>.</returns>
        [HttpPost("resend-otp")]
        [ProducesResponseType(typeof(AuthActionResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> ResendOtp([FromBody] ResendOtpRequestDto dto)
        {
            await _authService.ResendOtpAsync(dto);
            return Ok(new AuthActionResponseDto
            {
                Message = "إذا كان بريدك الإلكتروني مسجلاً، فسيصلك كود تحقق جديد."
            });
        }

        /// <summary>
        /// Authenticates a user and issues access and refresh tokens.
        /// </summary>
        /// <param name="dto">Login credentials.</param>
        /// <returns>200 OK with <see cref="AuthResponseDto"/>.</returns>
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
        {
            var result = await _authService.LoginAsync(dto);
            return Ok(result);
        }

        /// <summary>
        /// Rotates and issues a new token pair using an expired access token and valid refresh token.
        /// </summary>
        /// <param name="dto">Current access token and refresh token.</param>
        /// <returns>200 OK with <see cref="AuthResponseDto"/>.</returns>
        [HttpPost("refresh-token")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto dto)
        {
            var result = await _authService.RefreshTokenAsync(dto);
            return Ok(result);
        }

        /// <summary>
        /// Logs out the current user by revoking the provided refresh token.
        /// </summary>
        /// <param name="dto">Refresh token to revoke.</param>
        /// <returns>200 OK with <see cref="AuthActionResponseDto"/>.</returns>
        [HttpPost("logout")]
        [Authorize]
        [ProducesResponseType(typeof(AuthActionResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDto dto)
        {
            var userId = GetCurrentUserId();
            await _authService.LogoutAsync(userId, dto.RefreshToken);
            return Ok(new AuthActionResponseDto { Message = "تم تسجيل الخروج بنجاح." });
        }

        /// <summary>
        /// Queues a password-reset OTP if the email belongs to an existing account.
        /// </summary>
        /// <param name="dto">Target email address.</param>
        /// <returns>200 OK with <see cref="AuthActionResponseDto"/>.</returns>
        [HttpPost("forgot-password")]
        [ProducesResponseType(typeof(AuthActionResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto dto)
        {
            await _authService.ForgotPasswordAsync(dto);
            return Ok(new AuthActionResponseDto
            {
                Message = "إذا كان بريدك الإلكتروني مسجلاً، فسيصلك كود إعادة تعيين كلمة المرور."
            });
        }

        /// <summary>
        /// Resets the user's password after validating the OTP and revokes active refresh tokens.
        /// </summary>
        /// <param name="dto">Email, OTP code, and new password.</param>
        /// <returns>200 OK with <see cref="AuthActionResponseDto"/>.</returns>
        [HttpPost("reset-password")]
        [ProducesResponseType(typeof(AuthActionResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto dto)
        {
            await _authService.ResetPasswordAsync(dto);
            return Ok(new AuthActionResponseDto { Message = "تم إعادة تعيين كلمة المرور بنجاح." });
        }

        /// <summary>
        /// Changes the authenticated user's password and revokes all active refresh tokens.
        /// </summary>
        /// <param name="dto">Current and new password values.</param>
        /// <returns>200 OK with <see cref="AuthActionResponseDto"/>.</returns>
        [HttpPost("change-password")]
        [Authorize]
        [ProducesResponseType(typeof(AuthActionResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto dto)
        {
            var userId = GetCurrentUserId();
            await _authService.ChangePasswordAsync(userId, dto);
            return Ok(new AuthActionResponseDto { Message = "تم تغيير كلمة المرور بنجاح." });
        }

        /// <summary>
        /// Retrieves the profile of the currently authenticated user.
        /// </summary>
        /// <returns>200 OK with <see cref="UserProfileResponseDto"/>.</returns>
        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(typeof(UserProfileResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMe()
        {
            var userId = GetCurrentUserId();
            var result = await _authService.GetMeAsync(userId);
            return Ok(result);
        }

        /// <summary>
        /// Soft-deletes and anonymizes the authenticated user's account after password verification.
        /// </summary>
        /// <param name="dto">Password confirmation.</param>
        /// <returns>200 OK with <see cref="AuthActionResponseDto"/>.</returns>
        [HttpDelete("delete-account")]
        [Authorize]
        [ProducesResponseType(typeof(AuthActionResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeleteAccount([FromBody] DeleteAccountRequestDto dto)
        {
            var userId = GetCurrentUserId();
            await _authService.DeleteAccountAsync(userId, dto);
            return Ok(new AuthActionResponseDto { Message = "تم حذف الحساب بنجاح." });
        }

        /// <summary>
        /// Authenticates or provisions a user via Google ID token and issues tokens.
        /// </summary>
        /// <param name="dto">Google authentication payload.</param>
        /// <returns>200 OK with <see cref="AuthResponseDto"/>.</returns>
        [HttpPost("google-login")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequestDto dto)
        {
            var result = await _authService.GoogleLoginAsync(dto);
            return Ok(result);
        }

        private Guid GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
                throw new UnauthorizedAccessException("لم يتم التعرف على المستخدم.");

            return userId;
        }
    }
}
