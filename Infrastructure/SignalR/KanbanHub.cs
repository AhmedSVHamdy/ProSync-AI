using Infrastructure.ApplicationDbContext;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.SignalR
{
    [Authorize]   // محدش يقدر يتصل بالـ Hub من غير توكن صالح
    public class KanbanHub : Hub
    {
        private readonly ProSyncContext _context;   // نستخدمه عشان نتأكد إن المشروع تابع لشركة المستخدم

        // الـ DI بيدي الـ Hub الـ DbContext
        public KanbanHub(ProSyncContext context)
        {
            _context = context;
        }

        public async Task JoinProjectGroup(string projectId)
        {
            // الـ TenantId بتاع المستخدم من الـ JWT (مش من اللي بعته الـ Client)
            var tenantClaim = Context.User?.FindFirst("TenantId")?.Value;

            // لو الـ projectId أو الـ TenantId مش Guid سليم، ارفض
            if (!Guid.TryParse(projectId, out var projectGuid) || !Guid.TryParse(tenantClaim, out var tenantId))
                throw new HubException("المشروع غير موجود.");

            // المشروع لازم يكون موجود وتابع لنفس الشركة (نتخطى الفلتر العام ونقارن بإيدينا)
            var allowed = await _context.Projects
                .IgnoreQueryFilters()
                .AnyAsync(p => p.Id == projectGuid && p.TenantId == tenantId);

            // نفس الرسالة في الحالتين (مش موجود / شركة تانية)، عشان ما نكشفش إن الـ ID موجود
            if (!allowed)
                throw new HubException("المشروع غير موجود.");

            // الفحص عدّى: ضم المستخدم للمجموعة
            await Groups.AddToGroupAsync(Context.ConnectionId, $"project-{projectGuid}");
        }

        // الخروج من المجموعة مش محتاج فحص (مفيش بيانات بتتسرّب)
        public async Task LeaveProjectGroup(string projectId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"project-{projectId}");
        }
    }
}