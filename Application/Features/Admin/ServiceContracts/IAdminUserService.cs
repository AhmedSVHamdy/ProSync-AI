using Application.Features.Authentication.Dtos;
using Domain.Users;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Admin.ServiceContracts
{
    public interface IAdminUserService
    {
        Task<List<UserProfileResponseDto>> GetAllUsersInTenantAsync(Guid adminUserId);
        Task DeactivateUserAsync(Guid adminUserId, Guid targetUserId);
        Task ActivateUserAsync(Guid adminUserId, Guid targetUserId);
        Task ChangeUserRoleAsync(Guid adminUserId, Guid targetUserId, UserRole newRole);
        Task DeleteUserPermanentlyAsync(Guid adminUserId, Guid userId);

    }
}
