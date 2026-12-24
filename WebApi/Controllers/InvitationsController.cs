using Application.Common.Model;
using Application.Features.Authentication.Dtos;
using Application.Features.Invitations.Dtos;
using Application.Features.Invitations.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/invitations")]
    [EnableRateLimiting("api")]
    public class InvitationsController : BaseApiController
    {
        private readonly IInvitationService _invitationService;

        public InvitationsController(IInvitationService invitationService)
        {
            _invitationService = invitationService;
        }

        /// <summary>
        /// Sends an invitation to a user to join the system. Only users with the "Owner" or "Admin" role can send invitations.
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Owner,Admin")]
        [ProducesResponseType(typeof(MessageResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> InviteUser([FromBody] InviteUserRequestDto dto)
        {
            var invitedByUserId = GetCurrentUserId();
            await _invitationService.InviteUserAsync(invitedByUserId, dto);
            return Ok(new MessageResponseDto { Message = "تم إرسال الدعوة بنجاح." });
        }

        /// <summary>
        /// Accepts an invitation using a token, allowing the invited user to join the system.
        /// </summary>
        [HttpPost("accept")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> AcceptInvitation([FromBody] AcceptInvitationRequestDto dto)
        {
            var result = await _invitationService.AcceptInvitationAsync(dto);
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
