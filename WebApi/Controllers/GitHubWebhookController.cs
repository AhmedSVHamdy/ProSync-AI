using Application.Features.GitHub.ServiceContracts;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/webhooks/github")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class GitHubWebhookController : ControllerBase
    {
        private readonly IGitHubWebhookService _webhookService;
        private readonly IConfiguration _configuration;

        public GitHubWebhookController(IGitHubWebhookService webhookService, IConfiguration configuration)
        {
            _webhookService = webhookService;
            _configuration = configuration;
        }

        [HttpPost]
        public async Task<IActionResult> HandleWebhook()
        {
            Request.EnableBuffering();
            using var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true);
            var rawBody = await reader.ReadToEndAsync();
            Request.Body.Position = 0;

            var signatureHeader = Request.Headers["X-Hub-Signature-256"].ToString();
            if (string.IsNullOrWhiteSpace(signatureHeader))
                return Unauthorized(new { message = "التوقيع مفقود." });

            var secret = _configuration["GitHubApp:WebhookSecret"]
                         ?? _configuration["GitHub:WebhookSecret"];

            if (string.IsNullOrWhiteSpace(secret))
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "إعداد WebhookSecret غير مضبوط." });

            if (!VerifySignature(rawBody, signatureHeader, secret))
                return Unauthorized(new { message = "التوقيع غير صالح." });

            var eventType = Request.Headers["X-GitHub-Event"].ToString();

            switch (eventType)
            {
                case "pull_request":
                    await _webhookService.HandlePullRequestEventAsync(rawBody);
                    break;
                case "pull_request_review":
                    await _webhookService.HandlePullRequestReviewEventAsync(rawBody);
                    break;
                case "push":
                    // اربطها بميثود الـ push في IGitHubWebhookService لو موجودة
                    break;
            }

            return Ok();
        }

        private static bool VerifySignature(string payload, string signatureHeader, string secret)
        {
            const string expectedPrefix = "sha256=";
            if (!signatureHeader.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
                return false;

            var receivedHex = signatureHeader[expectedPrefix.Length..].Trim();
            byte[] receivedBytes;
            try
            {
                receivedBytes = Convert.FromHexString(receivedHex);
            }
            catch (FormatException)
            {
                return false;
            }

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var computedBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));

            return CryptographicOperations.FixedTimeEquals(computedBytes, receivedBytes);
        }
    }
}
