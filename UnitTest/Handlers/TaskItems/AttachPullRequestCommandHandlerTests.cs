using Application.Common.Interfaces;
using Application.Features.Notifications.ServiceContracts;
using Core.Domain.Features.Projects.Commands.Create_PullRequest;
using Domain.Notifications;
using Domain.Projects;
using Domain.Tasks;
using Domain.Users;
using FluentAssertions;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace UnitTest.Handlers.TaskItems
{
    public class AttachPullRequestCommandHandlerTests
    {
        private readonly Mock<ITaskItemRepository> _taskItemRepositoryMock;
        private readonly Mock<IProjectRepository> _projectRepositoryMock;
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<ITaskNotifier> _taskNotifierMock;
        private readonly Mock<INotificationService> _notificationServiceMock;
        private readonly AttachPullRequestCommandHandler _handler;

        public AttachPullRequestCommandHandlerTests()
        {
            _taskItemRepositoryMock = new Mock<ITaskItemRepository>();
            _notificationServiceMock = new Mock<INotificationService>();
            _projectRepositoryMock = new Mock<IProjectRepository>();
            _taskNotifierMock = new Mock<ITaskNotifier>();
            _userRepositoryMock = new Mock<IUserRepository>();

            _handler = new AttachPullRequestCommandHandler(
                _taskItemRepositoryMock.Object,
                _projectRepositoryMock.Object,
                _userRepositoryMock.Object,
                _taskNotifierMock.Object,
                _notificationServiceMock.Object);
        }

        [Fact]
        public async Task Handle_WithValidPrUrl_NotifiesManagers()
        {
            var tenantId = Guid.NewGuid();
            var assigneeId = Guid.NewGuid();
            var managerId = Guid.NewGuid();

            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProjectId = Guid.NewGuid(),
                AssigneeId = assigneeId,
                Assignee = new User { Id = assigneeId, Name = "أحمد" },
                Status = Domain.Tasks.TaskStatus.InProgress,
                PullRequestUrl = string.Empty
            };

            var command = new AttachPullRequestCommand
            {
                Id = task.Id,
                PullRequestUrl = "https://github.com/test/repo/pull/1",
                CurrentUserId = assigneeId,
                CurrentUserRole = UserRole.Member.ToString()
            };

            var manager = new User
            {
                Id = managerId,
                TenantId = tenantId,
                Role = UserRole.Admin.ToString(),
                Name = "المدير"
            };

            _taskItemRepositoryMock.Setup(r => r.GetByIdWithAssigneeAsync(task.Id)).ReturnsAsync(task);
            _userRepositoryMock.Setup(r => r.GetAllByTenantIdAsync(tenantId)).ReturnsAsync(new List<User> { manager });

            await _handler.Handle(command, CancellationToken.None);

            _notificationServiceMock.Verify(
                n => n.CreateNotificationAsync(
                    managerId, tenantId, NotificationType.PullRequestMerged,
                    It.IsAny<string>(), It.IsAny<string>(), task.Id),
                Times.Once);
        }
    }
}
