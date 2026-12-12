using Application.Features.Notifications.ServiceContracts;
using Application.Features.Sla.ServiceContracts;
using Domain.Notifications;
using Domain.Tasks;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Services
{
    // الهدف: يلاقي المهام المتأخرة ويبعت لصاحبها تذكير مرة واحدة بس
    public class DueDateReminderService : IDueDateReminderService
    {
        private readonly ITaskItemRepository _taskItemRepository;     // يجيب المهام المتأخرة ويعلّم عليها
        private readonly INotificationService _notificationService;   // يبعت الإشعار
        private readonly ILogger<DueDateReminderService> _logger;     // لتسجيل الأخطاء

        public DueDateReminderService(
            ITaskItemRepository taskItemRepository,
            INotificationService notificationService,
            ILogger<DueDateReminderService> logger)
        {
            _taskItemRepository = taskItemRepository;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task SendOverdueRemindersAsync()
        {
            var now = DateTime.UtcNow;

            // المهام المتأخرة اللي ما اتذكّرش عنها
            var overdueTasks = await _taskItemRepository.GetOverdueUnremindedTasksAsync(now);

            foreach (var task in overdueTasks)
            {
                try
                {
                    // إشعار لصاحب المهمة
                    await _notificationService.CreateNotificationAsync(
                        userId: task.AssigneeId,
                        tenantId: task.TenantId,
                        type: NotificationType.TaskOverdue,
                        title: "عدّى موعد تسليم مهمة",
                        message: $"عدّى موعد تسليم المهمة '{task.Title}'، خلصتها ولا لأ؟ لو لسه شغال عليها حدّث حالتها.",
                        taskItemId: task.Id);

                    // علّم إن التذكير اتبعت (بعد نجاح الإرسال عشان ما نضيعش تذكير)
                    await _taskItemRepository.MarkDueReminderSentAsync(task.Id, now);
                }
                catch (Exception ex)
                {
                    // مهمة واحدة تفشل ما توقفش الباقي، وهتتحاول تاني في الساعة الجاية
                    _logger.LogError(ex, "فشل إرسال تذكير الموعد للمهمة {TaskId}", task.Id);
                }
            }
        }
    }
}
