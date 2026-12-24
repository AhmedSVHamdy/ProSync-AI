using Application.Features.Subscriptions.Dtos;
using Application.Features.Subscriptions.ServiceContracts;
using Domain.Subscriptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Subscriptions.Commands.UpdateSubscription
{
    public class UpdateSubscriptionCommandHandler : IRequestHandler<UpdateSubscriptionCommand, SubscriptionResponseDto>
    {
        private readonly ISubscriptionRepository _subscriptionRepository;
        private readonly ISubscriptionService _subscriptionService;   // ← عشان نمسح الكاش القديم

        public UpdateSubscriptionCommandHandler(
            ISubscriptionRepository subscriptionRepository,
            ISubscriptionService subscriptionService)
        {
            _subscriptionRepository = subscriptionRepository;
            _subscriptionService = subscriptionService;
        }

        public async Task<SubscriptionResponseDto> Handle(UpdateSubscriptionCommand request, CancellationToken cancellationToken)
        {
            var subscription = await _subscriptionRepository.GetByTenantIdAsync(request.TenantId)
                ?? throw new InvalidOperationException("الاشتراك غير موجود.");

            // فاكر الجدول اللي عملناه زمان في خطة المشروع (Free/Pro/Enterprise)؟
            var limits = PlanLimits.For(request.NewPlanTier);

            subscription.PlanTier = request.NewPlanTier.ToString();
            subscription.MaxEmployees = limits.MaxEmployees;
            subscription.GitHubEnabled = limits.GitHubEnabled;
            subscription.MaxAiPlansPerMonth = limits.MaxAiPlansPerMonth;

            await _subscriptionRepository.UpdateAsync(subscription);

            // نقطة مهمة جداً: فاكر ليه عملنا InvalidateCacheAsync أصلاً؟ ده استخدامها الحقيقي الأول
            await _subscriptionService.InvalidateCacheAsync(request.TenantId);

            return new SubscriptionResponseDto
            {
                Id = subscription.Id,
                PlanTier = subscription.PlanTier,
                MaxEmployees = subscription.MaxEmployees,
                GitHubEnabled = subscription.GitHubEnabled,
                MaxAiPlansPerMonth = subscription.MaxAiPlansPerMonth,
                AiPlansUsed = subscription.AiPlansUsed,
                AiUsagePeriodStart = subscription.AiUsagePeriodStart
            };

        }
    }
}
