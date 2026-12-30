using Application.Common.Model;
using Application.Features.Admin.ServiceContracts;
using Application.Features.Authentication.Dtos;
using Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/admin/users")]
    [Authorize(Roles = "Owner,Admin")]
    [EnableRateLimiting("auth")]
    public class AdminController : BaseApiController
    {
        private readonly IAdminUserService _adminUserService;

        public AdminController(IAdminUserService adminUserService)
        {
            _adminUserService = adminUserService;
        }

        /// <summary>
        /// Lists all users in the tenant. Only users with the "Owner" or "Admin" role can access this endpoint.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<UserProfileResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllUsers()
        {
            var adminUserId = GetCurrentUserId();
            var result = await _adminUserService.GetAllUsersInTenantAsync(adminUserId);
            return Ok(result);
        }

        /// <summary>
        /// Deactivates the specified user account on behalf of the currently authenticated admin.
        /// </summary>
        [HttpPut("{userId}/deactivate")]
        [ProducesResponseType(typeof(MessageResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeactivateUser(Guid userId)
        {
            var adminUserId = GetCurrentUserId();
            await _adminUserService.DeactivateUserAsync(adminUserId, userId);
            return Ok(new MessageResponseDto { Message = "تم تعطيل الحساب بنجاح." });
        }

        /// <summary>
        /// Activates a user account. Only users with the "Owner" or "Admin" role can access this endpoint.
        /// </summary>
        [HttpPut("{userId}/activate")]
        [ProducesResponseType(typeof(MessageResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> ActivateUser(Guid userId)
        {
            var adminUserId = GetCurrentUserId();
            await _adminUserService.ActivateUserAsync(adminUserId, userId);
            return Ok(new MessageResponseDto { Message = "تم تفعيل الحساب بنجاح." });
        }

        /// <summary>
        /// Changes a user's role. Only users with the "Owner" or "Admin" role can access this endpoint.
        /// </summary>
        [HttpPut("{userId}/role")]
        [ProducesResponseType(typeof(MessageResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> ChangeUserRole(Guid userId, [FromQuery] UserRole newRole)
        {
            var adminUserId = GetCurrentUserId();
            await _adminUserService.ChangeUserRoleAsync(adminUserId, userId, newRole);
            return Ok(new MessageResponseDto { Message = "تم تغيير دور المستخدم بنجاح." });
        }

        private Guid GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
                throw new UnauthorizedAccessException("لم يتم التعرف على المستخدم.");

            return userId;
        }
        /// <summary>
        /// Permanently deletes a user account from the database. Only Owner or Admin can perform this action.
        /// </summary>
        [HttpDelete("{userId:guid}")]
        [ProducesResponseType(typeof(MessageResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(MessageResponseDto), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> DeleteUser(Guid userId)
        {
            var adminUserId = GetCurrentUserId();
            if (userId == adminUserId)
                return BadRequest(new MessageResponseDto { Message = "لا يمكنك حذف حسابك الحالي." });

            try
            {
                await _adminUserService.DeleteUserPermanentlyAsync(adminUserId, userId);
                return Ok(new MessageResponseDto { Message = "تم حذف المستخدم نهائياً بنجاح." });
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("مهام"))
            {
                return Conflict(new MessageResponseDto { Message = ex.Message });
            }
        }


    }
}
