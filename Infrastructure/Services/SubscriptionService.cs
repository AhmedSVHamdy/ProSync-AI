using Application.Common.Interfaces;
using Application.Features.Subscriptions.Dtos;
using Application.Features.Subscriptions.ServiceContracts;
using Domain.Subscriptions;
using System;

namespace Infrastructure.Services
{
    public class SubscriptionService : ISubscriptionService
    {
        private readonly ISubscriptionRepository _subscriptionRepository;
        private readonly ICacheService _cacheService;

        public SubscriptionService(ISubscriptionRepository subscriptionRepository, ICacheService cacheService)
        {
            _subscriptionRepository = subscriptionRepository;
            _cacheService = cacheService;
        }

        private static string GetCacheKey(Guid tenantId) => $"subscription:v2:{tenantId}";

        public async Task<SubscriptionCacheDto> GetSubscriptionAsync(Guid tenantId)
        {
            var cacheKey = GetCacheKey(tenantId);

            var cached = await _cacheService.GetAsync<SubscriptionCacheDto>(cacheKey);
            if (cached is not null)
                return cached;

            var subscription = await _subscriptionRepository.GetByTenantIdAsync(tenantId)
                ?? throw new InvalidOperationException("الاشتراك غير موجود.");

            var dto = new SubscriptionCacheDto
            {
                Id = subscription.Id,
                PlanTier = subscription.PlanTier,
                MaxEmployees = subscription.MaxEmployees,
                GitHubEnabled = subscription.GitHubEnabled,
                MaxAiPlansPerMonth = subscription.MaxAiPlansPerMonth,
                AiPlansUsed = subscription.AiPlansUsed,
                AiUsagePeriodStart = subscription.AiUsagePeriodStart
            };

            await _cacheService.SetAsync(cacheKey, dto, TimeSpan.FromHours(1));

            return dto;
        }

        public async Task InvalidateCacheAsync(Guid tenantId)
        {
            await _cacheService.RemoveAsync(GetCacheKey(tenantId));
        }

        // يخصم حصة، ويرمي رسالة واضحة لو الحد خلص
        public async Task ConsumeAiQuotaAsync(Guid tenantId)
        {
            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var allowed = await _subscriptionRepository.TryConsumeAiQuotaAsync(tenantId, monthStart);
            if (!allowed)
            {
                var subscription = await GetSubscriptionAsync(tenantId);
                throw new InvalidOperationException(
                    $"وصلت للحد الشهري لخطط الذكاء الاصطناعي في باقة {subscription.PlanTier}. رقّي الباقة أو انتظر الشهر الجاي.");
            }

            await InvalidateCacheAsync(tenantId);
        }

        public async Task RefundAiQuotaAsync(Guid tenantId)
        {
            await _subscriptionRepository.RefundAiQuotaAsync(tenantId);
            await InvalidateCacheAsync(tenantId);
        }

    }
}