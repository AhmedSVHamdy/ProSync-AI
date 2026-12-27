using Application.Common.Interfaces;
using Application.Common.MultiTenancy;
using Application.Features.Admin.ServiceContracts;
using Application.Features.AiTasks.ServiceContracts;
using Application.Features.Authentication.ServiceContracts;
using Application.Features.GitHub.ServiceContracts;
using Application.Features.Invitations.ServiceContracts;
using Application.Features.Notifications.ServiceContracts;
using Application.Features.Sla.ServiceContracts;
using Application.Features.Subscriptions.ServiceContracts;
using Core.ServiceContracts.Core.Application.Contracts.Services;
using Domain.Authentication;
using Domain.Common;
using Domain.Invitations;
using Domain.Notifications;
using Domain.Projects;
using Domain.Sprints;
using Domain.Subscriptions;
using Domain.Tasks;
using Domain.Users;
using Hangfire;
using Infrastructure.ApplicationDbContext;
using Infrastructure.Interceptors;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Infrastructure.Services.Authentication;
using Infrastructure.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        {
            // ====================================================
            // 1. إعدادات قواعد البيانات (SQL)
            // ====================================================
            services.AddDbContext<ProSyncContext>((serviceProvider ,options) =>
            {
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"),
                sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(10),
                        errorNumbersToAdd: null);
                });
                options.AddInterceptors(new AuditLogInterceptor());
            });

            // ====================================================
            // 3. إعدادات Hangfire (العسكري اللي مش بينام)
            // ====================================================
            services.AddHangfire(config => config
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                // بيستخدم نفس الـ ConnectionString بتاع المشروع
                .UseSqlServerStorage(configuration.GetConnectionString("DefaultConnection")));


            services.AddHttpClient<IAiTaskBreakdownService, GeminiTaskBreakdownService>(client =>
            {
                client.Timeout = TimeSpan.FromMinutes(3); // أو حسب أقصى وقت مقبول للـ breakdown
            });


            // تشغيل السيرفر الداخلي لـ Hangfire عشان يبدأ ينفذ المهام
            services.AddHangfireServer();


            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<ITenantProviderRepository, TenantProviderRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
            services.AddScoped<IInvitationRepository, InvitationRepository>();
            services.AddScoped<IProjectRepository, ProjectRepository>();
            services.AddScoped<ISprintRepository, SprintRepository>();
            services.AddScoped<ITaskItemRepository, TaskItemRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IUserSettingsRepository, UserSettingsRepository>();
            services.AddScoped<ITaskNotifier, SignalRTaskNotifier>();
            services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
            services.AddSignalR();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IOtpService, OtpService>();
            services.AddScoped<IPasswordHasher, PasswordHasher>();
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IGoogleAuthValidator, GoogleAuthValidator>();
            services.AddScoped<IAdminUserService, AdminUserService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ITokenIssuerService, TokenIssuerService>();
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IInvitationService, InvitationService>();
            services.AddScoped<ITokenIssuerService, TokenIssuerService>();
            services.AddScoped<ICacheService, RedisCacheService>();
            services.AddScoped<ISubscriptionService, SubscriptionService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<ISlaEscalationService, SlaEscalationService>();
            services.AddScoped<IGitHubWebhookService, GitHubWebhookService>();
            services.AddScoped<IBackgroundJobService, HangfireBackgroundJobService>();
            services.AddScoped<IProjectPlanRepository, ProjectPlanRepository>();
            services.AddScoped<IDueDateReminderService, DueDateReminderService>();
            return services;
        }
       
    }
}
