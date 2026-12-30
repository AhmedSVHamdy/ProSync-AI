using Domain.Projects;
using Domain.Users;
using Infrastructure.ApplicationDbContext;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastructure.Repositories
{
    public class ProjectRepository : GenericRepository<Project>, IProjectRepository
    {
        public ProjectRepository(ProSyncContext context) : base(context) { }

        // الخطوة 1: فلترة المشاريع تشمل عضوية ProjectMembers أو مهام TaskItems
        public async Task<(List<Project> Items, int TotalCount)> GetPagedByTenantIdAsync(
            Guid tenantId,
            int page,
            int pageSize,
            CancellationToken ct = default,
            Guid? assigneeUserId = null)
        {
            var query = _context.Projects
                .Where(p => p.TenantId == tenantId);

            if (assigneeUserId.HasValue)
            {
                var userId = assigneeUserId.Value;
                query = query.Where(p =>
                    _context.ProjectMembers.Any(pm => pm.ProjectId == p.Id && pm.UserId == userId) ||
                    _context.TaskItems.Any(t => t.ProjectId == p.Id && t.AssigneeId == userId));
            }

            var totalCount = await query.CountAsync(ct);

            var items = await query
                .OrderByDescending(p => p.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return (items, totalCount);
        }

        // الخطوة 2: فحص هل المستخدم مرتبط بالمشروع (عضو في ProjectMembers أو له TaskItem)
        public async Task<bool> IsUserAssignedToProjectAsync(
            Guid projectId,
            Guid userId,
            CancellationToken ct = default)
        {
            return await _context.ProjectMembers
                       .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId, ct)
                   || await _context.TaskItems
                       .AnyAsync(t => t.ProjectId == projectId && t.AssigneeId == userId, ct);
        }

        // الخطوة 3: جلب أعضاء المشروع من ProjectMembers + TaskItems بدون تكرار
        public async Task<List<User>> GetProjectMembersAsync(
            Guid projectId,
            CancellationToken ct = default)
        {
            var memberIdsFromTable = await _context.ProjectMembers
                .AsNoTracking()
                .Where(pm => pm.ProjectId == projectId && pm.UserId != Guid.Empty)
                .Select(pm => pm.UserId)
                .ToListAsync(ct);

            var memberIdsFromTasks = await _context.TaskItems
                .AsNoTracking()
                .Where(t => t.ProjectId == projectId && t.AssigneeId != Guid.Empty)
                .Select(t => t.AssigneeId)
                .ToListAsync(ct);

            var memberIds = memberIdsFromTable
                .Union(memberIdsFromTasks)
                .Distinct()
                .ToList();

            if (memberIds.Count == 0)
                return new List<User>();

            return await _context.Users
                .AsNoTracking()
                .Where(u => memberIds.Contains(u.Id))
                .ToListAsync(ct);
        }

        // الخطوة 4: إضافة عضو رسمياً في جدول ProjectMembers (منع التكرار)
        public async Task AddMemberAsync(
            Guid projectId,
            Guid userId,
            Guid tenantId,
            CancellationToken ct = default)
        {
            var exists = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId, ct);

            if (exists)
                return;

            var projectMember = new ProjectMember
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProjectId = projectId,
                UserId = userId,
                JoinedAt = DateTime.UtcNow
            };

            await _context.ProjectMembers.AddAsync(projectMember, ct);
            await _context.SaveChangesAsync(ct);
        }
        public async Task DeleteByUserIdAsync(Guid userId, CancellationToken ct = default)
        {
            await _context.ProjectMembers
                .IgnoreQueryFilters()
                .Where(m => m.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }
        public async Task<bool> IsGitHubAppInstalledAsync(Guid tenantId, CancellationToken cancellationToken = default)
        {
            return await _context.Tenants
                .AsNoTracking()
                .Where(t => t.Id == tenantId)
                .Select(t => t.GitHubInstallationId.HasValue)
                .FirstOrDefaultAsync(cancellationToken);
        }


    }
}
