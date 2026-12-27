using Application.Common.Interfaces;
using Application.Features.Notifications.ServiceContracts;
using Application.Features.Tasks.Dto;
using Domain.Notifications;
using Domain.Sprints;
using Domain.Tasks;
using Domain.Users;
using MediatR;
using System.Text.RegularExpressions;
using TaskStatus = Domain.Tasks.TaskStatus;

namespace Application.Features.Tasks.Commands.UpdateTaskStatus
{
    public class UpdateTaskStatusCommandHandler : IRequestHandler<UpdateTaskStatusCommand, TaskItemResponseDto>
    {
        private static readonly Regex GitHubPrRegex = new(
            @"^https://github\.com/[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+/pull/\d+/?$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly ITaskItemRepository _taskItemRepository;
        private readonly ISprintRepository _sprintRepository;
        private readonly IUserRepository _userRepository;
        private readonly ITaskNotifier _taskNotifier;
        private readonly INotificationService _notificationService;

        public UpdateTaskStatusCommandHandler(
            ITaskItemRepository taskItemRepository,
            ISprintRepository sprintRepository,
            IUserRepository userRepository,
            ITaskNotifier taskNotifier,
            INotificationService notificationService)
        {
            _taskItemRepository = taskItemRepository;
            _sprintRepository = sprintRepository;
            _userRepository = userRepository;
            _taskNotifier = taskNotifier;
            _notificationService = notificationService;
        }

        public async Task<TaskItemResponseDto> Handle(UpdateTaskStatusCommand request, CancellationToken cancellationToken)
        {
            var task = await _taskItemRepository.GetByIdWithAssigneeAsync(request.Id)
                ?? throw new InvalidOperationException("المهمة غير موجودة.");

            var isOwnerOrAdmin = request.CurrentUserRole == UserRole.Owner.ToString()
                || request.CurrentUserRole == UserRole.Admin.ToString();

            if (task.AssigneeId != request.CurrentUserId && !isOwnerOrAdmin)
                throw new UnauthorizedAccessException("لا يمكنك تعديل مهمة غير معيّنة لك.");

            if (task.SprintId.HasValue)
            {
                var sprint = await _sprintRepository.GetByIdAsync(task.SprintId.Value);
                if (sprint is not null && sprint.IsClosed)
                    throw new InvalidOperationException("لا يمكن تعديل حالة مهمة تابعة لسبرنت مقفول.");
            }

            var oldStatus = task.Status;
            var newStatus = request.NewStatus;

            if (oldStatus == newStatus)
                return MapToDto(task);

            ValidateTransition(oldStatus, newStatus, isOwnerOrAdmin, task.PullRequestUrl);

            task.Status = newStatus;
            task.LastActivityAt = DateTime.UtcNow;

            await _taskItemRepository.UpdateAsync(task);

            var responseDto = MapToDto(task);

            await _taskNotifier.NotifyTaskStatusChangedAsync(task.ProjectId, responseDto);

            // إشعار للمدراء عند دخول Review، وللموظف عند الإرجاع أو الاعتماد
            if (newStatus == TaskStatus.Review)
            {
                var teamMembers = await _userRepository.GetAllByTenantIdAsync(task.TenantId);
                var managers = teamMembers.Where(u =>
                    u.Role == UserRole.Owner.ToString() || u.Role == UserRole.Admin.ToString());

                foreach (var manager in managers)
                {
                    await _notificationService.CreateNotificationAsync(
                        userId: manager.Id,
                        tenantId: task.TenantId,
                        type: NotificationType.TaskStatusChanged,
                        title: "مهمة بانتظار المراجعة",
                        message: $"المهمة '{task.Title}' أصبحت في حالة Review بواسطة {task.Assignee.Name}.",
                        taskItemId: task.Id);
                }
            }
            else
            {
                var message = oldStatus == TaskStatus.Review && newStatus == TaskStatus.InProgress
                    ? $"تم إرجاع المهمة '{task.Title}' إلى InProgress للمراجعة/التعديل."
                    : $"تم تغيير حالة المهمة '{task.Title}' إلى {task.Status}";

                await _notificationService.CreateNotificationAsync(
                    userId: task.AssigneeId,
                    tenantId: task.TenantId,
                    type: NotificationType.TaskStatusChanged,
                    title: "تحديث حالة المهمة",
                    message: message,
                    taskItemId: task.Id);
            }

            return responseDto;
        }

        private static void ValidateTransition(
            TaskStatus current,
            TaskStatus target,
            bool isOwnerOrAdmin,
            string? pullRequestUrl)
        {
            if (isOwnerOrAdmin)
            {
                if (target == TaskStatus.Review)
                    throw new UnauthorizedAccessException("لا يمكن للمدير تحويل المهمة إلى Review يدوياً؛ يتم ذلك عند رفع Pull Request.");

                if (target == TaskStatus.Done && current != TaskStatus.Review)
                    throw new InvalidOperationException("يجب أن تكون المهمة في حالة Review قبل اعتمادها كـ Done.");

                if (target != TaskStatus.InProgress && target != TaskStatus.Done)
                    throw new InvalidOperationException("المدير يمكنه فقط إرجاع المهمة إلى InProgress أو اعتمادها كـ Done.");

                return;
            }

            // قواعد الـ Member
            if (target == TaskStatus.Done)
                throw new UnauthorizedAccessException("غير مسموح للعضو بتحويل المهمة إلى Done.");

            if (target == TaskStatus.Review)
            {
                if (current != TaskStatus.InProgress)
                    throw new InvalidOperationException("يجب أن تكون المهمة في InProgress قبل تحويلها إلى Review.");

                if (string.IsNullOrWhiteSpace(pullRequestUrl) || !GitHubPrRegex.IsMatch(pullRequestUrl.Trim()))
                    throw new InvalidOperationException("يجب إرفاق رابط Pull Request صحيح على GitHub قبل تحويل المهمة إلى Review.");
            }
        }

        private static TaskItemResponseDto MapToDto(TaskItem task) => new()
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            Status = task.Status,
            Priority = task.Priority,
            PullRequestUrl = task.PullRequestUrl,
            LastActivityAt = task.LastActivityAt,
            ProjectId = task.ProjectId,
            SprintId = task.SprintId,
            AssigneeId = task.AssigneeId,
            AssigneeName = task.Assignee.Name
        };
    }
}
