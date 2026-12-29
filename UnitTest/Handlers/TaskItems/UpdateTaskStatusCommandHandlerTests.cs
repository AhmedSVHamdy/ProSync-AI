using Application.Common.Interfaces;
using Application.Features.Notifications.ServiceContracts;
using Application.Features.Tasks.Commands.UpdateTaskStatus;
using Domain.Sprints;
using Domain.Tasks;
using Domain.Users;
using FluentAssertions;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using TaskStatus = Domain.Tasks.TaskStatus;

namespace UnitTest.Handlers.TaskItems
{
    public class UpdateTaskStatusCommandHandlerTests
    {
        private readonly Mock<ITaskItemRepository> _taskItemRepositoryMock;
        private readonly Mock<ISprintRepository> _sprintRepositoryMock;
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<ITaskNotifier> _taskNotifierMock;
        private readonly Mock<INotificationService> _notificationServiceMock;
        private readonly UpdateTaskStatusCommandHandler _handler;

        public UpdateTaskStatusCommandHandlerTests()
        {
            _taskItemRepositoryMock = new Mock<ITaskItemRepository>();
            _sprintRepositoryMock = new Mock<ISprintRepository>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _taskNotifierMock = new Mock<ITaskNotifier>();
            _notificationServiceMock = new Mock<INotificationService>();

            _handler = new UpdateTaskStatusCommandHandler(
                _taskItemRepositoryMock.Object,
                _sprintRepositoryMock.Object,
                _userRepositoryMock.Object,
                _taskNotifierMock.Object,
                _notificationServiceMock.Object);
        }

        [Fact]
        public async Task Handle_WhenAssigneeUpdatesOwnTask_UpdatesStatusSuccessfully()
        {
            var userId = Guid.NewGuid();

            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                AssigneeId = userId,
                Assignee = new User { Id = userId, Name = "أحمد" },
                Status = TaskStatus.ToDo,
                SprintId = null
            };

            var command = new UpdateTaskStatusCommand
            {
                Id = task.Id,
                NewStatus = TaskStatus.InProgress,
                CurrentUserId = userId,
                CurrentUserRole = UserRole.Member.ToString()
            };

            _taskItemRepositoryMock.Setup(r => r.GetByIdWithAssigneeAsync(task.Id)).ReturnsAsync(task);

            var result = await _handler.Handle(command, CancellationToken.None);

            result.Status.Should().Be(TaskStatus.InProgress);
            _taskItemRepositoryMock.Verify(r => r.UpdateAsync(task), Times.Once);
        }

        [Fact]
        public async Task Handle_WhenNonAssigneeMemberTriesToUpdate_ThrowsUnauthorizedAccessException()
        {
            var assigneeId = Guid.NewGuid();
            var otherMemberId = Guid.NewGuid();

            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                AssigneeId = assigneeId,
                Assignee = new User { Id = assigneeId, Name = "أحمد" },
                Status = TaskStatus.ToDo
            };

            var command = new UpdateTaskStatusCommand
            {
                Id = task.Id,
                NewStatus = TaskStatus.InProgress,
                CurrentUserId = otherMemberId,
                CurrentUserRole = UserRole.Member.ToString()
            };

            _taskItemRepositoryMock.Setup(r => r.GetByIdWithAssigneeAsync(task.Id)).ReturnsAsync(task);

            var act = async () => await _handler.Handle(command, CancellationToken.None);

            await act.Should().ThrowAsync<UnauthorizedAccessException>()
                .WithMessage("لا يمكنك تعديل مهمة غير معيّنة لك.");

            _taskItemRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>()), Times.Never);
        }

        [Fact]
        public async Task Handle_WhenAdminUpdatesAnyTask_UpdatesSuccessfully()
        {
            var assigneeId = Guid.NewGuid();
            var adminId = Guid.NewGuid();

            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                AssigneeId = assigneeId,
                Assignee = new User { Id = assigneeId, Name = "أحمد" },
                Status = TaskStatus.Review
            };

            var command = new UpdateTaskStatusCommand
            {
                Id = task.Id,
                NewStatus = TaskStatus.Done,
                CurrentUserId = adminId,
                CurrentUserRole = UserRole.Admin.ToString()
            };

            _taskItemRepositoryMock.Setup(r => r.GetByIdWithAssigneeAsync(task.Id)).ReturnsAsync(task);

            var result = await _handler.Handle(command, CancellationToken.None);

            result.Status.Should().Be(TaskStatus.Done);
        }

        [Fact]
        public async Task Handle_WhenSprintIsClosed_ThrowsInvalidOperationException()
        {
            var userId = Guid.NewGuid();
            var sprintId = Guid.NewGuid();

            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                AssigneeId = userId,
                Assignee = new User { Id = userId, Name = "أحمد" },
                Status = TaskStatus.Review,
                SprintId = sprintId
            };

            var closedSprint = new Sprint { Id = sprintId, IsClosed = true };

            var command = new UpdateTaskStatusCommand
            {
                Id = task.Id,
                NewStatus = TaskStatus.Done,
                CurrentUserId = userId,
                CurrentUserRole = UserRole.Admin.ToString()
            };

            _taskItemRepositoryMock.Setup(r => r.GetByIdWithAssigneeAsync(task.Id)).ReturnsAsync(task);
            _sprintRepositoryMock.Setup(r => r.GetByIdAsync(sprintId)).ReturnsAsync(closedSprint);

            var act = async () => await _handler.Handle(command, CancellationToken.None);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("لا يمكن تعديل حالة مهمة تابعة لسبرنت مقفول.");

            _taskItemRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>()), Times.Never);
        }

        [Fact]
        public async Task Handle_WhenSprintIsOpen_UpdatesSuccessfully()
        {
            var userId = Guid.NewGuid();
            var sprintId = Guid.NewGuid();

            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                AssigneeId = userId,
                Assignee = new User { Id = userId, Name = "أحمد" },
                Status = TaskStatus.Review,
                SprintId = sprintId
            };

            var openSprint = new Sprint { Id = sprintId, IsClosed = false };

            var command = new UpdateTaskStatusCommand
            {
                Id = task.Id,
                NewStatus = TaskStatus.Done,
                CurrentUserId = userId,
                CurrentUserRole = UserRole.Admin.ToString()
            };

            _taskItemRepositoryMock.Setup(r => r.GetByIdWithAssigneeAsync(task.Id)).ReturnsAsync(task);
            _sprintRepositoryMock.Setup(r => r.GetByIdAsync(sprintId)).ReturnsAsync(openSprint);

            var result = await _handler.Handle(command, CancellationToken.None);

            result.Status.Should().Be(TaskStatus.Done);
            _taskItemRepositoryMock.Verify(r => r.UpdateAsync(task), Times.Once);
        }
    }
}
