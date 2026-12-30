using Application.Common.Interfaces;
using Application.Features.GitHub.ServiceContracts;
using Application.Features.Notifications.ServiceContracts;
using Application.Features.Tasks.Dto;
using Domain.Notifications;
using Domain.Tasks;
using Domain.Users;
using System.Text.Json;
using TaskStatus = Domain.Tasks.TaskStatus;

namespace Infrastructure.Services
{
    public class GitHubWebhookService : IGitHubWebhookService
    {
        private readonly ITaskItemRepository _taskItemRepository;
        private readonly IUserRepository _userRepository;
        private readonly ITaskNotifier _taskNotifier;
        private readonly INotificationService _notificationService;

        public GitHubWebhookService(
            ITaskItemRepository taskItemRepository,
            IUserRepository userRepository,
            ITaskNotifier taskNotifier,
            INotificationService notificationService)
        {
            _taskItemRepository = taskItemRepository;
            _userRepository = userRepository;
            _taskNotifier = taskNotifier;
            _notificationService = notificationService;
        }

        public async Task HandlePullRequestEventAsync(string rawPayload)
        {
            using var doc = JsonDocument.Parse(rawPayload);
            var root = doc.RootElement;

            var action = root.GetProperty("action").GetString();
            var prElement = root.GetProperty("pull_request");
            var prUrl = prElement.GetProperty("html_url").GetString();

            if (string.IsNullOrEmpty(prUrl))
                return;

            var task = await _taskItemRepository.GetByPullRequestUrlAsync(prUrl);
            if (task is null)
                return;

            switch (action)
            {
                case "opened":
                    await NotifyManagersAsync(
                        task,
                        title: "تم فتح Pull Request جديد",
                        message: $"تم فتح PR للمهمة '{task.Title}'، والمهمة ما زالت قيد التنفيذ (InProgress).");
                    break;

                case "synchronize":
                case "reopened":
                    task.Status = TaskStatus.Review;
                    task.LastActivityAt = DateTime.UtcNow;
                    await _taskItemRepository.UpdateAsync(task);

                    await _taskNotifier.NotifyTaskStatusChangedAsync(task.ProjectId, MapToDto(task));

                    await NotifyManagersAsync(
                        task,
                        title: "مهمة جاهزة للمراجعة",
                        message: $"تم رفع تحديث جديد على PR الخاص بالمهمة '{task.Title}' وتم تحويلها إلى Review.");
                    break;

                case "closed":
                    var isMerged = prElement.GetProperty("merged").GetBoolean();
                    if (isMerged)
                        await MarkTaskAsCompletedAsync(task);
                    else
                        await MoveTaskBackToInProgressAsync(task, "تم إغلاق PR بدون دمج، رجعت المهمة إلى InProgress.");
                    break;
            }
        }

        public async Task HandlePullRequestReviewEventAsync(string rawPayload)
        {
            using var doc = JsonDocument.Parse(rawPayload);
            var root = doc.RootElement;

            var reviewState = root.GetProperty("review").GetProperty("state").GetString();
            if (reviewState != "changes_requested")
                return;

            var prUrl = root.GetProperty("pull_request").GetProperty("html_url").GetString();
            if (string.IsNullOrEmpty(prUrl))
                return;

            var task = await _taskItemRepository.GetByPullRequestUrlAsync(prUrl);
            if (task is null)
                return;

            var reviewElement = root.GetProperty("review");
            var reviewComment = reviewElement.TryGetProperty("body", out var bodyProp) && bodyProp.ValueKind == JsonValueKind.String
                ? bodyProp.GetString() ?? "لا توجد ملاحظات مكتوبة."
                : "لا توجد ملاحظات مكتوبة.";

            if (task.Status != TaskStatus.Done)
            {
                task.Status = TaskStatus.InProgress;
                task.LastActivityAt = DateTime.UtcNow;
                await _taskItemRepository.UpdateAsync(task);
                await _taskNotifier.NotifyTaskStatusChangedAsync(task.ProjectId, MapToDto(task));
            }

            await _notificationService.CreateNotificationAsync(
                userId: task.AssigneeId,
                tenantId: task.TenantId,
                type: NotificationType.TaskStatusChanged,
                title: "طلب تعديلات على الكود",
                message: $"المراجع طلب تعديلات على مهمتك '{task.Title}' ورجعت إلى InProgress: {reviewComment}",
                taskItemId: task.Id);
        }

        private async Task MarkTaskAsCompletedAsync(TaskItem task)
        {
            task.Status = TaskStatus.Done;
            task.LastActivityAt = DateTime.UtcNow;
            await _taskItemRepository.UpdateAsync(task);

            await _taskNotifier.NotifyTaskStatusChangedAsync(task.ProjectId, MapToDto(task));

            await _notificationService.CreateNotificationAsync(
                userId: task.AssigneeId,
                tenantId: task.TenantId,
                type: NotificationType.PullRequestMerged,
                title: "تم إغلاق المهمة تلقائياً",
                message: $"تم دمج Pull Request الخاص بالمهمة '{task.Title}' وتم تحديث حالتها إلى Done.",
                taskItemId: task.Id);
        }

        private async Task MoveTaskBackToInProgressAsync(TaskItem task, string message)
        {
            task.Status = TaskStatus.InProgress;
            task.LastActivityAt = DateTime.UtcNow;
            await _taskItemRepository.UpdateAsync(task);

            await _taskNotifier.NotifyTaskStatusChangedAsync(task.ProjectId, MapToDto(task));

            await _notificationService.CreateNotificationAsync(
                userId: task.AssigneeId,
                tenantId: task.TenantId,
                type: NotificationType.TaskStatusChanged,
                title: "مطلوب تعديلات على مهمتك",
                message: $"{message} ({task.Title})",
                taskItemId: task.Id);
        }

        private async Task NotifyManagersAsync(TaskItem task, string title, string message)
        {
            var users = await _userRepository.GetAllByTenantIdAsync(task.TenantId);
            var managers = users.Where(u =>
                string.Equals(u.Role, UserRole.Owner.ToString(), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(u.Role, UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase));

            foreach (var manager in managers)
            {
                await _notificationService.CreateNotificationAsync(
                    userId: manager.Id,
                    tenantId: task.TenantId,
                    type: NotificationType.TaskStatusChanged,
                    title: title,
                    message: message,
                    taskItemId: task.Id);
            }
        }

        private static TaskItemResponseDto MapToDto(TaskItem task)
        {
            return new TaskItemResponseDto
            {
                Id = task.Id,
                Title = task.Title,
                Status = task.Status,
                PullRequestUrl = task.PullRequestUrl,
                LastActivityAt = task.LastActivityAt,
                ProjectId = task.ProjectId,
                SprintId = task.SprintId,
                AssigneeId = task.AssigneeId
            };
        }
    }
}
