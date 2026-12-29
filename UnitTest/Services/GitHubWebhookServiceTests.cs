using Application.Common.Interfaces;
using Application.Features.Notifications.ServiceContracts;
using Domain.Notifications;
using Domain.Tasks;
using Domain.Users;
using FluentAssertions;
using Infrastructure.Services;
using Moq;
using System;
using System.Collections.Generic;

namespace UnitTest.Services
{
    public class GitHubWebhookServiceTests
    {
        private readonly Mock<ITaskItemRepository> _taskItemRepositoryMock;
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<ITaskNotifier> _taskNotifierMock;
        private readonly Mock<INotificationService> _notificationServiceMock;
        private readonly GitHubWebhookService _webhookService;

        public GitHubWebhookServiceTests()
        {
            _taskItemRepositoryMock = new Mock<ITaskItemRepository>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _taskNotifierMock = new Mock<ITaskNotifier>();
            _notificationServiceMock = new Mock<INotificationService>();

            _userRepositoryMock
                .Setup(r => r.GetAllByTenantIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync(new List<User>());

            _webhookService = new GitHubWebhookService(
                _taskItemRepositoryMock.Object,
                _userRepositoryMock.Object,
                _taskNotifierMock.Object,
                _notificationServiceMock.Object);
        }

        [Fact]
        public async Task HandlePullRequestEventAsync_WhenMerged_MarksTaskAsDone()
        {
            var prUrl = "https://github.com/test/repo/pull/1";
            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                TenantId = Guid.NewGuid(),
                AssigneeId = Guid.NewGuid(),
                Title = "تصميم قاعدة البيانات",
                Status = Domain.Tasks.TaskStatus.Review,
                PullRequestUrl = prUrl
            };

            var payload = $$"""
                {
                    "action": "closed",
                    "pull_request": {
                        "html_url": "{{prUrl}}",
                        "merged": true
                    }
                }
                """;

            _taskItemRepositoryMock.Setup(r => r.GetByPullRequestUrlAsync(prUrl)).ReturnsAsync(task);

            await _webhookService.HandlePullRequestEventAsync(payload);

            task.Status.Should().Be(Domain.Tasks.TaskStatus.Done);
            _taskItemRepositoryMock.Verify(r => r.UpdateAsync(task), Times.Once);
            _notificationServiceMock.Verify(
                n => n.CreateNotificationAsync(
                    task.AssigneeId, task.TenantId, NotificationType.PullRequestMerged,
                    It.IsAny<string>(), It.IsAny<string>(), task.Id),
                Times.Once);
        }

        [Fact]
        public async Task HandlePullRequestEventAsync_WhenClosedWithoutMerge_RevertsTaskToInProgress()
        {
            var prUrl = "https://github.com/test/repo/pull/2";
            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                TenantId = Guid.NewGuid(),
                AssigneeId = Guid.NewGuid(),
                Title = "تطوير الواجهة",
                Status = Domain.Tasks.TaskStatus.Review,
                PullRequestUrl = prUrl
            };

            var payload = $$"""
                {
                    "action": "closed",
                    "pull_request": {
                        "html_url": "{{prUrl}}",
                        "merged": false
                    }
                }
                """;

            _taskItemRepositoryMock.Setup(r => r.GetByPullRequestUrlAsync(prUrl)).ReturnsAsync(task);

            await _webhookService.HandlePullRequestEventAsync(payload);

            task.Status.Should().Be(Domain.Tasks.TaskStatus.InProgress);
            task.PullRequestUrl.Should().Be(prUrl);
            _taskItemRepositoryMock.Verify(r => r.UpdateAsync(task), Times.Once);
            _notificationServiceMock.Verify(
                n => n.CreateNotificationAsync(
                    task.AssigneeId, task.TenantId, NotificationType.TaskStatusChanged,
                    It.IsAny<string>(), It.IsAny<string>(), task.Id),
                Times.Once);
        }

        [Fact]
        public async Task HandlePullRequestEventAsync_WhenOpened_NotifiesManagersWithoutChangingStatus()
        {
            var prUrl = "https://github.com/test/repo/pull/3";
            var tenantId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                AssigneeId = Guid.NewGuid(),
                Title = "إعداد الـ API",
                Status = Domain.Tasks.TaskStatus.InProgress,
                PullRequestUrl = prUrl
            };

            var payload = $$"""
                {
                    "action": "opened",
                    "pull_request": {
                        "html_url": "{{prUrl}}",
                        "merged": false
                    }
                }
                """;

            _taskItemRepositoryMock.Setup(r => r.GetByPullRequestUrlAsync(prUrl)).ReturnsAsync(task);
            _userRepositoryMock.Setup(r => r.GetAllByTenantIdAsync(tenantId)).ReturnsAsync(new List<User>
            {
                new() { Id = ownerId, TenantId = tenantId, Role = UserRole.Owner.ToString() }
            });

            await _webhookService.HandlePullRequestEventAsync(payload);

            task.Status.Should().Be(Domain.Tasks.TaskStatus.InProgress);
            _taskItemRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>()), Times.Never);
            _notificationServiceMock.Verify(
                n => n.CreateNotificationAsync(
                    ownerId, tenantId, NotificationType.TaskStatusChanged,
                    It.IsAny<string>(), It.IsAny<string>(), task.Id),
                Times.Once);
        }

        [Fact]
        public async Task HandlePullRequestEventAsync_WhenSynchronize_MovesTaskToReviewAndNotifiesManagers()
        {
            var prUrl = "https://github.com/test/repo/pull/3";
            var tenantId = Guid.NewGuid();
            var adminId = Guid.NewGuid();
            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                AssigneeId = Guid.NewGuid(),
                Title = "إعداد الـ API",
                Status = Domain.Tasks.TaskStatus.InProgress,
                PullRequestUrl = prUrl
            };

            var payload = $$"""
                {
                    "action": "synchronize",
                    "pull_request": {
                        "html_url": "{{prUrl}}",
                        "merged": false
                    }
                }
                """;

            _taskItemRepositoryMock.Setup(r => r.GetByPullRequestUrlAsync(prUrl)).ReturnsAsync(task);
            _userRepositoryMock.Setup(r => r.GetAllByTenantIdAsync(tenantId)).ReturnsAsync(new List<User>
            {
                new() { Id = adminId, TenantId = tenantId, Role = UserRole.Admin.ToString() }
            });

            await _webhookService.HandlePullRequestEventAsync(payload);

            task.Status.Should().Be(Domain.Tasks.TaskStatus.Review);
            _taskItemRepositoryMock.Verify(r => r.UpdateAsync(task), Times.Once);
            _notificationServiceMock.Verify(
                n => n.CreateNotificationAsync(
                    adminId, tenantId, NotificationType.TaskStatusChanged,
                    It.IsAny<string>(), It.IsAny<string>(), task.Id),
                Times.Once);
        }

        [Fact]
        public async Task HandlePullRequestEventAsync_WhenTaskNotFound_DoesNothingSilently()
        {
            var prUrl = "https://github.com/unrelated/repo/pull/99";
            var payload = $$"""
                {
                    "action": "closed",
                    "pull_request": {
                        "html_url": "{{prUrl}}",
                        "merged": true
                    }
                }
                """;

            _taskItemRepositoryMock.Setup(r => r.GetByPullRequestUrlAsync(prUrl)).ReturnsAsync((TaskItem?)null);

            var act = async () => await _webhookService.HandlePullRequestEventAsync(payload);

            await act.Should().NotThrowAsync();
            _taskItemRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>()), Times.Never);
        }

        [Fact]
        public async Task HandlePullRequestReviewEventAsync_WhenChangesRequested_MovesToInProgressAndNotifies()
        {
            var prUrl = "https://github.com/test/repo/pull/4";
            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                TenantId = Guid.NewGuid(),
                AssigneeId = Guid.NewGuid(),
                Title = "دمج Redis Cache",
                Status = Domain.Tasks.TaskStatus.Review,
                PullRequestUrl = prUrl
            };

            var payload = $$"""
                {
                    "review": {
                        "state": "changes_requested",
                        "body": "محتاج إضافة Null Check هنا"
                    },
                    "pull_request": {
                        "html_url": "{{prUrl}}"
                    }
                }
                """;

            _taskItemRepositoryMock.Setup(r => r.GetByPullRequestUrlAsync(prUrl)).ReturnsAsync(task);

            await _webhookService.HandlePullRequestReviewEventAsync(payload);

            task.Status.Should().Be(Domain.Tasks.TaskStatus.InProgress);
            _taskItemRepositoryMock.Verify(r => r.UpdateAsync(task), Times.Once);
            _notificationServiceMock.Verify(
                n => n.CreateNotificationAsync(
                    task.AssigneeId, task.TenantId, NotificationType.TaskStatusChanged,
                    It.IsAny<string>(), It.Is<string>(msg => msg.Contains("محتاج إضافة Null Check هنا")), task.Id),
                Times.Once);
        }

        [Fact]
        public async Task HandlePullRequestReviewEventAsync_WhenApproved_DoesNothing()
        {
            var payload = """
                {
                    "review": {
                        "state": "approved",
                        "body": ""
                    },
                    "pull_request": {
                        "html_url": "https://github.com/test/repo/pull/5"
                    }
                }
                """;

            await _webhookService.HandlePullRequestReviewEventAsync(payload);

            _taskItemRepositoryMock.Verify(r => r.GetByPullRequestUrlAsync(It.IsAny<string>()), Times.Never);
            _notificationServiceMock.Verify(
                n => n.CreateNotificationAsync(
                    It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<NotificationType>(),
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid>()),
                Times.Never);
        }
    }
}
