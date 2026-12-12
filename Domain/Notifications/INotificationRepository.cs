using Domain.Common;
using Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Notifications
{
    public interface INotificationRepository : IGenericRepository<Notification>
    {
        Task<(List<Notification> Items, int TotalCount)> GetUnreadByUserIdAsync(
          Guid userId, int page, int pageSize, CancellationToken ct = default);
        Task MarkAsReadAsync(Guid notificationId, Guid userId);
    }
}

    