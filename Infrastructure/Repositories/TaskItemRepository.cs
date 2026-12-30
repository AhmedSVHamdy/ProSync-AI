using Domain.Sprints;
using Domain.Tasks;
using Infrastructure.ApplicationDbContext;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using TaskStatus = Domain.Tasks.TaskStatus;

namespace Infrastructure.Repositories
{
    public class TaskItemRepository : GenericRepository<TaskItem>, ITaskItemRepository
    {
        public TaskItemRepository(ProSyncContext context) : base(context) { }

        public async Task<TaskItem?> GetByIdWithAssigneeAsync(Guid id)
        {
            return await _dbSet
                .Include(t => t.Assignee)
                .FirstOrDefaultAsync(t => t.Id == id);
        }

       

        public async Task<List<TaskItem>> GetBySprintIdAsync(Guid sprintId)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(t => t.SprintId == sprintId)
                .ToListAsync();
        }
        public async Task<List<TaskItem>> GetOverdueCriticalTasksAsync(int hoursThreshold)
        {
            var cutoffTime = DateTime.UtcNow.AddHours(-hoursThreshold);

            return await _dbSet
                .IgnoreQueryFilters()   // ← الإضافة المهمة
                .AsNoTracking()
                .Where(t =>
                    t.Priority == TaskPriority.Critical &&
                    t.Status != Domain.Tasks.TaskStatus.Done &&
                    t.LastActivityAt < cutoffTime)
                .ToListAsync();
        }

        public async Task<TaskItem?> GetByPullRequestUrlAsync(string pullRequestUrl)
        {
            return await _dbSet
                .IgnoreQueryFilters()   // ← فاكر ليه؟ نفس السبب بالظبط — الـ Webhook مش HTTP Request عادي فيه JWT، فمفيش Tenant Context
                .FirstOrDefaultAsync(t => t.PullRequestUrl == pullRequestUrl);
        }

        public Task<(List<TaskItem> Items, int TotalCount)> GetByProjectIdWithAssigneeAsync(
     Guid projectId, int page, int pageSize, CancellationToken ct = default)
     => _context.TaskItems
         .Include(t => t.Assignee)
         .AsNoTracking()
         .Where(t => t.ProjectId == projectId)
         .OrderBy(t => t.Id)
         .ToPagedAsync(page, pageSize, ct);


        public async Task<List<TaskItem>> GetOverdueUnremindedTasksAsync(DateTime nowUtc, CancellationToken ct = default)
    => await _dbSet
        .IgnoreQueryFilters()                     // الـ Job مفيهوش مستخدم، فنتخطى فلتر الـ Tenant
        .AsNoTracking()                           // قراءة بس
        .Where(t => t.DueDate != null             // مهمة ليها موعد
                 && t.DueDate < nowUtc            // الموعد عدّى
                 && t.Status != TaskStatus.Done   // لسه ما خلصتش
                 && t.DueReminderSentAt == null)  // التذكير ما اتبعتش قبل كده
        .ToListAsync(ct);

        public async Task MarkDueReminderSentAsync(Guid taskId, DateTime sentAtUtc)
            => await _dbSet
                .IgnoreQueryFilters()
                .Where(t => t.Id == taskId)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.DueReminderSentAt, sentAtUtc));   // تحديث مباشر من غير تتبع

        public async Task<bool> AnyByAssigneeIdAsync(Guid assigneeId, CancellationToken ct = default)
        {
            return await _context.TaskItems
                .IgnoreQueryFilters()
                .AnyAsync(t => t.AssigneeId == assigneeId, ct);
        }
        public Task<bool> AnyByProjectIdAsync(Guid projectId, CancellationToken ct = default)
    => _dbSet.IgnoreQueryFilters().AnyAsync(t => t.ProjectId == projectId, ct);


    }
}
