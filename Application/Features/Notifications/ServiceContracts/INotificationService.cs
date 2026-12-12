using Domain.Notifications;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Notifications.ServiceContracts
{
    public interface INotificationService
    {
        Task CreateNotificationAsync(Guid userId, Guid tenantId, NotificationType type, string title, string message, Guid? taskItemId = null, bool sendEmail = true);
    }
}
