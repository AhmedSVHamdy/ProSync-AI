using Domain.Common;
using Domain.Sprints;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Tasks
{
    public interface ITaskItemRepository : IGenericRepository<TaskItem>
    {
        Task<TaskItem?> GetByIdWithAssigneeAsync(Guid id);
        Task<List<TaskItem>> GetBySprintIdAsync(Guid sprintId);   // اللي كانت Placeholder في CloseSprintCommandHandler
        Task<List<TaskItem>> GetOverdueCriticalTasksAsync(int hoursThreshold);
        Task<TaskItem?> GetByPullRequestUrlAsync(string pullRequestUrl);
        Task<(List<TaskItem> Items, int TotalCount)> GetByProjectIdWithAssigneeAsync(
            Guid projectId, int page, int pageSize, CancellationToken ct = default);

        // يجيب المهام اللي عدّى موعدها ومش Done ولسه ما اتبعتش تذكير عنها (من كل الشركات)
        Task<List<TaskItem>> GetOverdueUnremindedTasksAsync(DateTime nowUtc, CancellationToken ct = default);

        // يسجل إن التذكير اتبعت، عشان ما يتكررش
        Task MarkDueReminderSentAsync(Guid taskId, DateTime sentAtUtc);
        Task<bool> AnyByAssigneeIdAsync(Guid assigneeId, CancellationToken ct = default);
        Task<bool> AnyByProjectIdAsync(Guid projectId, CancellationToken ct = default);

        // يبحث عن مهمة مربوطة صراحةً باسم برانش معين داخل نفس المشروع والشركة (أعلى دقة)
        Task<TaskItem?> GetByProjectAndBranchNameAsync(Guid tenantId, Guid projectId, string branchName);

        // يجلب مهام المشروع اللي ليها TaskKey معرّف (عشان نطابق كود المهمة من البرانش أو الكوميتات)
        Task<List<TaskItem>> GetByProjectWithTaskKeysAsync(Guid tenantId, Guid projectId);
    }
}
