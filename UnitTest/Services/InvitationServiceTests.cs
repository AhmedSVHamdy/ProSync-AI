using Application.Common.Interfaces;
using Application.Features.Authentication.Dtos;
using Application.Features.Authentication.ServiceContracts;
using Application.Features.Invitations.Dtos;
using Application.Features.Subscriptions.Dtos;
using Application.Features.Subscriptions.ServiceContracts;
using Core.ServiceContracts.Core.Application.Contracts.Services;
using Domain.Invitations;
using Domain.Projects;
using Domain.Tenants;
using Domain.Users;
using FluentAssertions;
using Infrastructure.Helpers;
using Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace UnitTest.Services
{
    public class InvitationServiceTests
    {
        private readonly Mock<IInvitationRepository> _invitationRepositoryMock;
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IPasswordHasher> _passwordHasherMock;
        private readonly Mock<IEmailService> _emailServiceMock;
        private readonly Mock<ITokenIssuerService> _tokenIssuerServiceMock;
        private readonly Mock<IConfiguration> _configurationMock;
        private readonly Mock<IUserSettingsRepository> _userSettingsRepositoryMock;
        private readonly Mock<ISubscriptionService> _subscriptionServiceMock;
        private readonly Mock<IProjectRepository> _projectRepositoryMock;
        private readonly InvitationService _invitationService;

        public InvitationServiceTests()
        {
            _invitationRepositoryMock = new Mock<IInvitationRepository>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _passwordHasherMock = new Mock<IPasswordHasher>();
            _emailServiceMock = new Mock<IEmailService>();
            _tokenIssuerServiceMock = new Mock<ITokenIssuerService>();
            _configurationMock = new Mock<IConfiguration>();
            _userSettingsRepositoryMock = new Mock<IUserSettingsRepository>();
            _subscriptionServiceMock = new Mock<ISubscriptionService>();
            _projectRepositoryMock = new Mock<IProjectRepository>();

            _invitationService = new InvitationService(
                _invitationRepositoryMock.Object,
                _userRepositoryMock.Object,
                _passwordHasherMock.Object,
                _emailServiceMock.Object,
                _tokenIssuerServiceMock.Object,
                _configurationMock.Object,
                _userSettingsRepositoryMock.Object,
                _subscriptionServiceMock.Object,
                _projectRepositoryMock.Object);
        }

        [Fact]
        public async Task InviteUserAsync_WithNewEmail_CreatesWorkspaceInvitationAndSendsEmail()
        {
            var invitedByUserId = Guid.NewGuid();
            var tenant = new Tenant { Id = Guid.NewGuid(), Name = "Ahmed's Company" };
            var invitingUser = new User
            {
                Id = invitedByUserId,
                TenantId = tenant.Id,
                Tenant = tenant,
                Role = UserRole.Owner.ToString()
            };

            var dto = new InviteUserRequestDto
            {
                Email = "newmember@test.com",
                Role = UserRole.Member,
                ProjectId = null,
                RepositoryUrl = null
            };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(invitedByUserId)).ReturnsAsync(invitingUser);
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(dto.Email)).ReturnsAsync((User?)null);
            _configurationMock.Setup(c => c["ClientApp:BaseUrl"]).Returns("http://localhost:3000");

            _subscriptionServiceMock
                .Setup(s => s.GetSubscriptionAsync(tenant.Id))
                .ReturnsAsync(new SubscriptionCacheDto { PlanTier = "Free", MaxEmployees = 5, GitHubEnabled = false });

            _userRepositoryMock
                .Setup(r => r.GetEmployeeCountByTenantIdAsync(tenant.Id))
                .ReturnsAsync(1);

            await _invitationService.InviteUserAsync(invitedByUserId, dto);

            _invitationRepositoryMock.Verify(
                r => r.AddAsync(It.Is<Invitation>(i =>
                    i.Email == dto.Email &&
                    i.Role == dto.Role &&
                    i.TenantId == tenant.Id &&
                    i.ProjectId == null &&
                    !i.IsAccepted)),
                Times.Once);

            _emailServiceMock.Verify(
                e => e.SendInvitationEmailAsync(dto.Email, It.IsAny<string>(), tenant.Name, dto.RepositoryUrl),
                Times.Once);
        }

        [Fact]
        public async Task InviteUserAsync_WithProjectInSameTenant_CreatesProjectInvitation()
        {
            var invitedByUserId = Guid.NewGuid();
            var tenantId = Guid.NewGuid();
            var projectId = Guid.NewGuid();
            var repoUrl = "https://github.com/org/repo";

            var invitingUser = new User { Id = invitedByUserId, TenantId = tenantId };
            var project = new Project { Id = projectId, TenantId = tenantId };
            var dto = new InviteUserRequestDto
            {
                Email = "dev@test.com",
                Role = UserRole.Member,
                ProjectId = projectId,
                RepositoryUrl = repoUrl
            };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(invitedByUserId)).ReturnsAsync(invitingUser);
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(dto.Email)).ReturnsAsync((User?)null);
            _subscriptionServiceMock
                .Setup(s => s.GetSubscriptionAsync(tenantId))
                .ReturnsAsync(new SubscriptionCacheDto { PlanTier = "Pro", MaxEmployees = 10, GitHubEnabled = true });
            _userRepositoryMock.Setup(r => r.GetEmployeeCountByTenantIdAsync(tenantId)).ReturnsAsync(2);
            _projectRepositoryMock.Setup(r => r.GetByIdAsync(projectId)).ReturnsAsync(project);

            await _invitationService.InviteUserAsync(invitedByUserId, dto);

            _invitationRepositoryMock.Verify(
                r => r.AddAsync(It.Is<Invitation>(i =>
                    i.ProjectId == projectId &&
                    i.RepositoryUrl == repoUrl &&
                    i.TenantId == tenantId)),
                Times.Once);
        }

        [Fact]
        public async Task InviteUserAsync_WithProjectFromDifferentTenant_ThrowsInvalidOperationException()
        {
            var invitedByUserId = Guid.NewGuid();
            var tenantId = Guid.NewGuid();
            var otherTenantId = Guid.NewGuid();
            var projectId = Guid.NewGuid();

            var invitingUser = new User { Id = invitedByUserId, TenantId = tenantId };
            var project = new Project { Id = projectId, TenantId = otherTenantId };
            var dto = new InviteUserRequestDto
            {
                Email = "dev@test.com",
                Role = UserRole.Member,
                ProjectId = projectId
            };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(invitedByUserId)).ReturnsAsync(invitingUser);
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(dto.Email)).ReturnsAsync((User?)null);
            _subscriptionServiceMock
                .Setup(s => s.GetSubscriptionAsync(tenantId))
                .ReturnsAsync(new SubscriptionCacheDto { PlanTier = "Pro", MaxEmployees = 10, GitHubEnabled = true });
            _userRepositoryMock.Setup(r => r.GetEmployeeCountByTenantIdAsync(tenantId)).ReturnsAsync(2);
            _projectRepositoryMock.Setup(r => r.GetByIdAsync(projectId)).ReturnsAsync(project);

            var act = async () => await _invitationService.InviteUserAsync(invitedByUserId, dto);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("المشروع غير موجود أو لا يتبع مساحة العمل الحالية.");

            _invitationRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Invitation>()), Times.Never);
        }

        [Fact]
        public async Task InviteUserAsync_WithAlreadyRegisteredEmail_ThrowsInvalidOperationException()
        {
            var invitedByUserId = Guid.NewGuid();
            var invitingUser = new User { Id = invitedByUserId, TenantId = Guid.NewGuid() };
            var dto = new InviteUserRequestDto { Email = "existing@test.com", Role = UserRole.Member };
            var existingUser = new User { Id = Guid.NewGuid(), Email = dto.Email };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(invitedByUserId)).ReturnsAsync(invitingUser);
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(dto.Email)).ReturnsAsync(existingUser);

            var act = async () => await _invitationService.InviteUserAsync(invitedByUserId, dto);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("هذا البريد الإلكتروني مسجل بالفعل.");

            _invitationRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Invitation>()), Times.Never);
            _emailServiceMock.Verify(
                e => e.SendInvitationEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()),
                Times.Never);
        }

        [Fact]
        public async Task AcceptInvitationAsync_WorkspaceInvitation_CreatesUserWithoutAddingProjectMember()
        {
            var rawToken = "raw_invitation_token";
            var dto = new AcceptInvitationRequestDto
            {
                Token = rawToken,
                Name = "New Member",
                Password = "P@ssw0rd123"
            };

            var invitation = new Invitation
            {
                Id = Guid.NewGuid(),
                TenantId = Guid.NewGuid(),
                Email = "newmember@test.com",
                Role = UserRole.Member,
                ProjectId = null,
                TokenHash = TokenHasher.HashDeterministic(rawToken),
                ExpiresAt = DateTime.UtcNow.AddDays(1),
                IsAccepted = false
            };

            var expectedResponse = new AuthResponseDto { AccessToken = "access_token", RefreshToken = "refresh_token" };

            _invitationRepositoryMock
                .Setup(r => r.GetPendingByTokenHashAsync(invitation.TokenHash))
                .ReturnsAsync(invitation);
            _passwordHasherMock.Setup(h => h.Hash(dto.Password)).Returns("hashed_password");
            _tokenIssuerServiceMock
                .Setup(t => t.IssueTokensAsync(It.Is<User>(u => u.Email == invitation.Email && u.Role == invitation.Role.ToString())))
                .ReturnsAsync(expectedResponse);

            var result = await _invitationService.AcceptInvitationAsync(dto);

            result.Should().BeEquivalentTo(expectedResponse);
            invitation.IsAccepted.Should().BeTrue();

            _userRepositoryMock.Verify(
                r => r.AddAsync(It.Is<User>(u => u.Email == invitation.Email && u.IsEmailVerified == true)),
                Times.Once);
            _userSettingsRepositoryMock.Verify(
                r => r.AddAsync(It.Is<UserSettings>(s => s.NotificationsEnabled == true && s.EmailNotifications == true)),
                Times.Once);
            _projectRepositoryMock.Verify(
                r => r.AddMemberAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _invitationRepositoryMock.Verify(r => r.UpdateAsync(invitation), Times.Once);
        }

        [Fact]
        public async Task AcceptInvitationAsync_ProjectInvitation_AddsUserToProjectMembers()
        {
            var rawToken = "project_invitation_token";
            var projectId = Guid.NewGuid();
            var tenantId = Guid.NewGuid();

            var dto = new AcceptInvitationRequestDto
            {
                Token = rawToken,
                Name = "Project Member",
                Password = "P@ssw0rd123"
            };

            var invitation = new Invitation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Email = "pmember@test.com",
                Role = UserRole.Member,
                ProjectId = projectId,
                TokenHash = TokenHasher.HashDeterministic(rawToken),
                ExpiresAt = DateTime.UtcNow.AddDays(1),
                IsAccepted = false
            };

            var expectedResponse = new AuthResponseDto { AccessToken = "access_token", RefreshToken = "refresh_token" };

            _invitationRepositoryMock
                .Setup(r => r.GetPendingByTokenHashAsync(invitation.TokenHash))
                .ReturnsAsync(invitation);
            _passwordHasherMock.Setup(h => h.Hash(dto.Password)).Returns("hashed_password");
            _projectRepositoryMock
                .Setup(r => r.IsUserAssignedToProjectAsync(projectId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
            _tokenIssuerServiceMock
                .Setup(t => t.IssueTokensAsync(It.IsAny<User>()))
                .ReturnsAsync(expectedResponse);

            var result = await _invitationService.AcceptInvitationAsync(dto);

            result.Should().BeEquivalentTo(expectedResponse);
            invitation.IsAccepted.Should().BeTrue();

            _projectRepositoryMock.Verify(
                r => r.AddMemberAsync(projectId, It.IsAny<Guid>(), tenantId, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task AcceptInvitationAsync_WithExpiredInvitation_ThrowsInvalidOperationException()
        {
            var dto = new AcceptInvitationRequestDto
            {
                Token = "expired_token",
                Name = "New Member",
                Password = "P@ssw0rd123"
            };

            _invitationRepositoryMock
                .Setup(r => r.GetPendingByTokenHashAsync(It.IsAny<string>()))
                .ReturnsAsync((Invitation?)null);

            var act = async () => await _invitationService.AcceptInvitationAsync(dto);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("الدعوة غير صالحة أو منتهية الصلاحية.");

            _userRepositoryMock.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
        }

        [Fact]
        public async Task InviteUserAsync_WhenEmployeeLimitReached_ThrowsInvalidOperationException()
        {
            var invitedByUserId = Guid.NewGuid();
            var tenant = new Tenant { Id = Guid.NewGuid(), Name = "Ahmed's Company" };
            var invitingUser = new User { Id = invitedByUserId, TenantId = tenant.Id, Tenant = tenant };
            var dto = new InviteUserRequestDto { Email = "newmember@test.com", Role = UserRole.Member };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(invitedByUserId)).ReturnsAsync(invitingUser);
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(dto.Email)).ReturnsAsync((User?)null);
            _subscriptionServiceMock
                .Setup(s => s.GetSubscriptionAsync(tenant.Id))
                .ReturnsAsync(new SubscriptionCacheDto { PlanTier = "Free", MaxEmployees = 5, GitHubEnabled = false });
            _userRepositoryMock
                .Setup(r => r.GetEmployeeCountByTenantIdAsync(tenant.Id))
                .ReturnsAsync(5);

            var act = async () => await _invitationService.InviteUserAsync(invitedByUserId, dto);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*وصلت لحد الموظفين المسموح به*");

            _invitationRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Invitation>()), Times.Never);
        }
    }
}
