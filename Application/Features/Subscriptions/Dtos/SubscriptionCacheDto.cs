using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Subscriptions.Dtos
{
    public class SubscriptionCacheDto
    {
        public Guid Id { get; set; }
        public string PlanTier { get; set; } = string.Empty;
        public int MaxEmployees { get; set; }
        public bool GitHubEnabled { get; set; }
        public int MaxAiPlansPerMonth { get; set; }
        public int AiPlansUsed { get; set; }
        public DateTime AiUsagePeriodStart { get; set; }
    }
    
}
