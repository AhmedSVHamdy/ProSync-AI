using Application.Features.Subscriptions.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Subscriptions.ServiceContracts
{
    public interface ISubscriptionService
    {
        Task<SubscriptionCacheDto> GetSubscriptionAsync(Guid tenantId);
        Task InvalidateCacheAsync(Guid tenantId);
        Task ConsumeAiQuotaAsync(Guid tenantId);
        Task RefundAiQuotaAsync(Guid tenantId);
    }
}
