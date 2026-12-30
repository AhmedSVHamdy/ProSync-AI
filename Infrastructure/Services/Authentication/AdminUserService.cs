using Application.Features.Admin.ServiceContracts;
using Application.Features.Authentication.Dtos;
using AutoMapper;
using Domain.Projects;
using Domain.Tasks;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Services.Authentication
{
    public class AdminUserService : IAdminUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly ITaskItemRepository _taskItemRepository;
        private readonly IProjectRepository _projectRepository;

        public AdminUserService(IUserRepository userRepository, IMapper mapper, ITaskItemRepository taskItemRepository, IProjectRepository projectRepository)
        {
            _userRepository = userRepository;
            _mapper = mapper;
            _taskItemRepository = taskItemRepository;
            _projectRepository = projectRepository;
        }

        public async Task<List<UserProfileResponseDto>> GetAllUsersInTenantAsync(Guid adminUserId)
        {
            var admin = await _userRepository.GetByIdAsync(adminUserId)
                ?? throw new InvalidOperationException("المستخدم غير موجود.");

            var users = await _userRepository.GetAllByTenantIdAsync(admin.TenantId);

            return _mapper.Map<List<UserProfileResponseDto>>(users);
        }

        public async Task DeactivateUserAsync(Guid adminUserId, Guid targetUserId)
        {
            var admin = await _userRepository.GetByIdAsync(adminUserId)
                ?? throw new InvalidOperationException("المستخدم غير موجود.");

            var targetUser = await GetTargetUserOrThrowAsync(admin.TenantId, targetUserId);

            if (targetUser.Id == admin.Id)
                throw new InvalidOperationException("لا يمكنك تعطيل حسابك الخاص.");

            if (targetUser.Role == UserRole.Owner.ToString())
                throw new InvalidOperationException("لا يمكن تعطيل حساب مالك الشركة.");

            targetUser.IsActive = false;
            await _userRepository.UpdateAsync(targetUser);
        }

        public async Task ActivateUserAsync(Guid adminUserId, Guid targetUserId)
        {
            var admin = await _userRepository.GetByIdAsync(adminUserId)
                ?? throw new InvalidOperationException("المستخدم غير موجود.");

            var targetUser = await GetTargetUserOrThrowAsync(admin.TenantId, targetUserId);

            targetUser.IsActive = true;
            await _userRepository.UpdateAsync(targetUser);
        }

        public async Task ChangeUserRoleAsync(Guid adminUserId, Guid targetUserId, UserRole newRole)
        {
            var admin = await _userRepository.GetByIdAsync(adminUserId)
                ?? throw new InvalidOperationException("المستخدم غير موجود.");

            var targetUser = await GetTargetUserOrThrowAsync(admin.TenantId, targetUserId);

            if (targetUser.Role == UserRole.Owner.ToString())
                throw new InvalidOperationException("لا يمكن تغيير دور مالك الشركة.");

            targetUser.Role = newRole.ToString();
            await _userRepository.UpdateAsync(targetUser);
        }

        // Method خاصة مشتركة بين الـ 3 Methods فوق، عشان منكررش نفس التحقق 3 مرات
        private async Task<User> GetTargetUserOrThrowAsync(Guid adminTenantId, Guid targetUserId)
        {
            var targetUser = await _userRepository.GetByIdAsync(targetUserId)
                ?? throw new InvalidOperationException("المستخدم المستهدف غير موجود.");

            if (targetUser.TenantId != adminTenantId)
                throw new UnauthorizedAccessException("لا يمكنك إدارة مستخدمين من شركة أخرى.");

            return targetUser;
        }
        public async Task DeleteUserPermanentlyAsync(Guid adminUserId, Guid targetUserId)
        {
            var admin = await _userRepository.GetByIdAsync(adminUserId)
                ?? throw new InvalidOperationException("المستخدم غير موجود.");

            var targetUser = await GetTargetUserOrThrowAsync(admin.TenantId, targetUserId);

            if (targetUser.Id == admin.Id)
                throw new InvalidOperationException("لا يمكنك حذف حسابك الخاص.");

            if (targetUser.Role == UserRole.Owner.ToString())
                throw new InvalidOperationException("لا يمكن حذف حساب مالك الشركة.");

            // 1. تحقق من وجود مهام مسندة للمستخدم
            var hasAssignedTasks = await _taskItemRepository.AnyByAssigneeIdAsync(targetUser.Id);
            if (hasAssignedTasks)
                throw new InvalidOperationException("لا يمكن حذف المستخدم لوجود مهام مسندة إليه. يرجى إعادة إسناد المهام أولاً.");

            // 2. فك/حذف عضوياته في المشاريع قبل الحذف النهائي
            await _projectRepository.DeleteByUserIdAsync(targetUser.Id);

            await _userRepository.DeleteAsync(targetUser);
        }

    }
}
