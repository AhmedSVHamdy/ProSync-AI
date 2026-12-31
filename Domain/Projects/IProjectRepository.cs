using Domain.Common;
using Domain.Users;
using System;
using System.Collections.Generic;
using System.Text;
namespace Domain.Projects
{
    public interface IProjectRepository : IGenericRepository<Project>
    {
        Task<(List<Project> Items, int TotalCount)> GetPagedByTenantIdAsync(
            Guid tenantId,
            int page,
            int pageSize,
            CancellationToken ct = default,
            Guid? assigneeUserId = null);
        Task<bool> IsUserAssignedToProjectAsync(Guid projectId, Guid userId, CancellationToken ct = default);
        Task<List<User>> GetProjectMembersAsync(Guid projectId, CancellationToken ct = default);

        Task AddMemberAsync(Guid projectId, Guid userId, Guid tenantId, CancellationToken ct = default);
        Task DeleteByUserIdAsync(Guid userId, CancellationToken ct = default);
        Task<bool> IsGitHubAppInstalledAsync(Guid tenantId, CancellationToken cancellationToken = default);


    }
}
