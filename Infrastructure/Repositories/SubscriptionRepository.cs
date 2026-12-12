using Domain.Subscriptions;
using Infrastructure.ApplicationDbContext;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Repositories
{
    public class SubscriptionRepository : GenericRepository<Subscription>, ISubscriptionRepository
    {
        public SubscriptionRepository(ProSyncContext context) : base(context) { }

        public async Task<Subscription?> GetByTenantIdAsync(Guid tenantId)
        {
            return await _dbSet.FirstOrDefaultAsync(s => s.TenantId == tenantId);
        }
        // يخصم 1 من الحصة لو لسه فيه رصيد. يرجع false لو الحد خلص
        public async Task<bool> TryConsumeAiQuotaAsync(Guid tenantId, DateTime monthStartUtc)
        {
            // شهر جديد؟ صفّر العداد وابدأ الفترة الجديدة
            await _dbSet
                .Where(s => s.TenantId == tenantId && s.AiUsagePeriodStart < monthStartUtc)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.AiPlansUsed, 0)
                    .SetProperty(x => x.AiUsagePeriodStart, monthStartUtc));

            // الشرط والزيادة في أمر واحد، فلو طلبين جم مع بعض ما يعدّوش الحد
            var rows = await _dbSet
                .Where(s => s.TenantId == tenantId && s.AiPlansUsed < s.MaxAiPlansPerMonth)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.AiPlansUsed, x => x.AiPlansUsed + 1));

            return rows > 0;   // 0 يعني الشرط ما اتحققش: الحد خلص
        }

        // يرجّع حصة واحدة (لو الـ AI فشل)
        public async Task RefundAiQuotaAsync(Guid tenantId)
            => await _dbSet
                .Where(s => s.TenantId == tenantId && s.AiPlansUsed > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.AiPlansUsed, x => x.AiPlansUsed - 1));
    }
}
