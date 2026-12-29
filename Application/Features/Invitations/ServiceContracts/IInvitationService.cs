using Application.Features.Authentication.Dtos;
using Application.Features.Invitations.Dtos;
using System;
using System.Collections.Generic;
using System.Text;
namespace Application.Features.Invitations.ServiceContracts
{
    public interface IInvitationService
    {
        Task InviteUserAsync(Guid invitedByUserId, InviteUserRequestDto dto);
        Task<AuthResponseDto> AcceptInvitationAsync(AcceptInvitationRequestDto dto);
    }
}
