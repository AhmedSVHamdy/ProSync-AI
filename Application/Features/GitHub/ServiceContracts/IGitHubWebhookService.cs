using System;
using System.Collections.Generic;
using System.Text;
namespace Application.Features.GitHub.ServiceContracts
{
    public interface IGitHubWebhookService
    {
        Task HandlePullRequestEventAsync(string rawPayload);
        Task HandlePullRequestReviewEventAsync(string rawPayload);
        // يعالج أحداث الـ push القادمة من GitHub ويطابقها على المهام بالمستويات التلاتة
        Task HandlePushEventAsync(string rawPayload);
    }
}
