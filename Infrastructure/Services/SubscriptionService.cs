using Application.Common.Interfaces;
using Application.Features.Subscriptions.Dtos;
using Application.Features.Subscriptions.ServiceContracts;
using Domain.Subscriptions;
using System;
using System.Collections.Generic;
using System.Text;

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

        public async Task<SubscriptionCacheDto> GetSubscriptionAsync(Guid tenantId)
        {
            var cacheKey = $"subscription:{tenantId}";

            // الخطوة 1: هل موجودة في الكاش؟ (فاكر "المكتب في الغرفة"؟)
            var cached = await _cacheService.GetAsync<SubscriptionCacheDto>(cacheKey);
            if (cached is not null)
            {
                return cached;   // لقيناها في الكاش، رجّعها فوراً، من غير ما نروح للداتابيز خالص
            }

            // الخطوة 2: مش موجودة؟ روح جيبها من الداتابيز (فاكر "المكتبة البعيدة"؟)
            var subscription = await _subscriptionRepository.GetByTenantIdAsync(tenantId)
                ?? throw new InvalidOperationException("الاشتراك غير موجود.");

            var dto = new SubscriptionCacheDto
            {
                PlanTier = subscription.PlanTier,
                MaxEmployees = subscription.MaxEmployees,
                GitHubEnabled = subscription.GitHubEnabled
            };

            // الخطوة 3: خزّنها في الكاش عشان المرة الجاية (فاكر "حط نسخة على مكتبك"؟)
            await _cacheService.SetAsync(cacheKey, dto, TimeSpan.FromHours(1));

            return dto;
        }

        public async Task InvalidateCacheAsync(Guid tenantId)
        {
            var cacheKey = $"subscription:{tenantId}";
            await _cacheService.RemoveAsync(cacheKey);
        }

        // يخصم حصة، ويرمي رسالة واضحة لو الحد خلص
        public async Task ConsumeAiQuotaAsync(Guid tenantId)
        {
            // أول يوم في الشهر الحالي بتوقيت UTC
            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var allowed = await _subscriptionRepository.TryConsumeAiQuotaAsync(tenantId, monthStart);
            if (!allowed)
            {
                // بنجيب الباقة بس عشان نكتبها في الرسالة (ولو مفيش اشتراك هيرمي "الاشتراك غير موجود")
                var subscription = await GetSubscriptionAsync(tenantId);
                throw new InvalidOperationException(
                    $"وصلت للحد الشهري لخطط الذكاء الاصطناعي في باقة {subscription.PlanTier}. رقّي الباقة أو انتظر الشهر الجاي.");
            }
        }

        // يرجّع الحصة لو الـ AI فشل
        public Task RefundAiQuotaAsync(Guid tenantId)
            => _subscriptionRepository.RefundAiQuotaAsync(tenantId);
    }
}
