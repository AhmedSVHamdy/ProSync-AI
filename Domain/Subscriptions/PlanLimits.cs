using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Subscriptions
{
    public static class PlanLimits
    {
        // حدود باقة واحدة
        public record Limits(int MaxEmployees, bool GitHubEnabled, int MaxAiPlansPerMonth);

        // يرجّع حدود الباقة، ويرفض أي باقة مش معروفة
        public static Limits For(PlanTier tier) => tier switch
        {
            PlanTier.Free => new Limits(5, false, 5),
            PlanTier.Pro => new Limits(25, true, 50),
            PlanTier.Enterprise => new Limits(int.MaxValue, true, 500),
            _ => throw new InvalidOperationException("باقة غير معروفة.")
        };
    }
}
