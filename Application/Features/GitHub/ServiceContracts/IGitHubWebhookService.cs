using System;
using System.Collections.Generic;
using System.Text;
namespace Application.Features.GitHub.ServiceContracts
{
    public interface IGitHubWebhookService
    {
        Task HandlePullRequestEventAsync(string rawPayload);
        Task HandlePullRequestReviewEventAsync(string rawPayload);
    }
}
