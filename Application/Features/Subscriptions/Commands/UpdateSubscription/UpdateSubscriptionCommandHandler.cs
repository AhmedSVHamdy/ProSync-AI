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
            subscription.PlanTier = request.NewPlanTier.ToString();
            (subscription.MaxEmployees, subscription.GitHubEnabled, subscription.MaxAiPlansPerMonth) = request.NewPlanTier switch
            {
                PlanTier.Free => (5, false, 5),
                PlanTier.Pro => (25, true, 50),
                PlanTier.Enterprise => (int.MaxValue, true, 500),
                _ => throw new InvalidOperationException("باقة غير معروفة.")
            };

            await _subscriptionRepository.UpdateAsync(subscription);

            // نقطة مهمة جداً: فاكر ليه عملنا InvalidateCacheAsync أصلاً؟ ده استخدامها الحقيقي الأول
            await _subscriptionService.InvalidateCacheAsync(request.TenantId);

            return new SubscriptionResponseDto
            {
                Id = subscription.Id,
                PlanTier = subscription.PlanTier,
                MaxEmployees = subscription.MaxEmployees,
                GitHubEnabled = subscription.GitHubEnabled
            };
        }
    }
}
