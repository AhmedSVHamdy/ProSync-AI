using Application.Features.Subscriptions.Dtos;
using Application.Features.Subscriptions.ServiceContracts;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Subscriptions.Queries.GetSubscriptions
{
    public class GetSubscriptionQueryHandler : IRequestHandler<GetSubscriptionQuery, SubscriptionResponseDto>
    {
        private readonly ISubscriptionService _subscriptionService;

        public GetSubscriptionQueryHandler(ISubscriptionService subscriptionService)
        {
            _subscriptionService = subscriptionService;
        }

        public async Task<SubscriptionResponseDto> Handle(GetSubscriptionQuery request, CancellationToken cancellationToken)
        {
            var cached = await _subscriptionService.GetSubscriptionAsync(request.TenantId);

            return new SubscriptionResponseDto
            {
                Id = cached.Id,
                PlanTier = cached.PlanTier,
                MaxEmployees = cached.MaxEmployees,
                GitHubEnabled = cached.GitHubEnabled,
                MaxAiPlansPerMonth = cached.MaxAiPlansPerMonth,
                AiPlansUsed = cached.AiPlansUsed,
                AiUsagePeriodStart = cached.AiUsagePeriodStart
            };
        }

    }
}
