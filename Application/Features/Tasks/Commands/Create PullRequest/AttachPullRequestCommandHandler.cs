using Application.Common.Interfaces;
using Application.Features.Notifications.ServiceContracts;
using Application.Features.Tasks.Dto;
using Domain.Notifications;
using Domain.Projects;
using Domain.Tasks;
using Domain.Users;
using MediatR;
using System.Text.RegularExpressions;
using TaskStatus = Domain.Tasks.TaskStatus;

namespace Core.Domain.Features.Projects.Commands.Create_PullRequest
{
    public class AttachPullRequestCommandHandler : IRequestHandler<AttachPullRequestCommand, TaskItemResponseDto>
    {
        private static readonly Regex GitHubPrRegex = new(
            @"^https://github\.com/[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+/pull/\d+/?$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly ITaskItemRepository _taskItemRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly IUserRepository _userRepository;
        private readonly ITaskNotifier _taskNotifier;
        private readonly INotificationService _notificationService;

        public AttachPullRequestCommandHandler(
            ITaskItemRepository taskItemRepository,
            IProjectRepository projectRepository,
            IUserRepository userRepository,
            ITaskNotifier taskNotifier,
            INotificationService notificationService)
        {
            _taskItemRepository = taskItemRepository;
            _projectRepository = projectRepository;
            _userRepository = userRepository;
            _taskNotifier = taskNotifier;
            _notificationService = notificationService;
        }

        public async Task<TaskItemResponseDto> Handle(AttachPullRequestCommand request, CancellationToken cancellationToken)
        {
            var task = await _taskItemRepository.GetByIdWithAssigneeAsync(request.Id)
                ?? throw new InvalidOperationException("المهمة غير موجودة.");

            var isOwnerOrAdmin =
                string.Equals(request.CurrentUserRole, UserRole.Owner.ToString(), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(request.CurrentUserRole, UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase);

            if (task.AssigneeId != request.CurrentUserId && !isOwnerOrAdmin)
                throw new UnauthorizedAccessException("لا يمكنك إرفاق Pull Request لمهمة غير معيّنة لك.");

            if (task.Status == TaskStatus.Done)
                throw new InvalidOperationException("لا يمكن إرفاق Pull Request لمهمة مكتملة (Done).");

            var trimmedUrl = request.PullRequestUrl.Trim();
            if (!GitHubPrRegex.IsMatch(trimmedUrl))
                throw new InvalidOperationException("يجب إدخال رابط Pull Request صحيح على GitHub.");

            var previousStatus = task.Status;
            task.PullRequestUrl = trimmedUrl;
            task.Status = TaskStatus.Review;
            task.LastActivityAt = DateTime.UtcNow;

            await _taskItemRepository.UpdateAsync(task);

            var responseDto = new TaskItemResponseDto
            {
                Id = task.Id,
                Title = task.Title,
                Status = task.Status,
                PullRequestUrl = task.PullRequestUrl,
                LastActivityAt = task.LastActivityAt,
                ProjectId = task.ProjectId,
                SprintId = task.SprintId,
                AssigneeId = task.AssigneeId,
                AssigneeName = task.Assignee.Name,
                Priority = task.Priority,
                Description = task.Description
            };

            await _taskNotifier.NotifyTaskStatusChangedAsync(task.ProjectId, responseDto);

            if (previousStatus != TaskStatus.Review)
            {
                var project = await _projectRepository.GetByIdAsync(task.ProjectId);
                var teamMembers = await _userRepository.GetAllByTenantIdAsync(task.TenantId);
                var managers = teamMembers.Where(u =>
                    u.Role == UserRole.Owner.ToString() || u.Role == UserRole.Admin.ToString());

                foreach (var manager in managers)
                {
                    await _notificationService.CreateNotificationAsync(
                        userId: manager.Id,
                        tenantId: task.TenantId,
                        type: NotificationType.PullRequestMerged,
                        title: "طلب مراجعة كود جديد",
                        message: $"قام {task.Assignee.Name} برفع Pull Request للمهمة '{task.Title}'، بانتظار المراجعة.",
                        taskItemId: task.Id);
                }
            }

            return responseDto;
        }
    }
}
