using Application.Common.Interfaces;
using Application.Common.Model;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using System.Net;
using System.Text;

namespace Infrastructure.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendOtpEmailAsync(string toEmail, string otpCode)
        {
            var subject = "تأكيد بريدك الإلكتروني - ProSync";
            var body = $"كود التأكيد بتاعك هو: <b>{WebUtility.HtmlEncode(otpCode)}</b><br/>الكود صالح لمدة 5 دقائق.";

            await SendEmailAsync(toEmail, subject, body);
        }

        public async Task SendPasswordResetEmailAsync(string toEmail, string otpCode)
        {
            var subject = "إعادة تعيين كلمة المرور - ProSync";
            var body = $"كود إعادة تعيين كلمة المرور: <b>{WebUtility.HtmlEncode(otpCode)}</b><br/>الكود صالح لمدة 5 دقائق.";

            await SendEmailAsync(toEmail, subject, body);
        }

        public async Task SendInvitationEmailAsync(
            string toEmail,
            string invitationLink,
            string tenantName,
            string? repositoryUrl = null)
        {
            var safeTenantName = WebUtility.HtmlEncode(
                string.IsNullOrWhiteSpace(tenantName) ? "فريق العمل" : tenantName);
            var safeLink = WebUtility.HtmlEncode(invitationLink);

            var hasRepo = !string.IsNullOrWhiteSpace(repositoryUrl);
            var safeRepoUrl = hasRepo ? WebUtility.HtmlEncode(repositoryUrl!.Trim()) : string.Empty;

            var repoSection = hasRepo
                ? $@"
    <div style=""margin: 18px 0; padding: 12px 14px; background-color: #f0fdfa; border: 1px solid #99f6e4; border-radius: 8px; text-align: right;"">
      <div style=""font-size: 12px; color: #0f3d36; font-weight: 700; margin-bottom: 4px;"">مستودع GitHub الخاص بالشركة/المشروع</div>
      <a href=""{safeRepoUrl}"" style=""color: #0f766e; font-size: 13px; word-break: break-all; text-decoration: none;"">{safeRepoUrl}</a>
    </div>"
                : string.Empty;

            var subject = $"دعوة للانضمام إلى {safeTenantName} على ProSync";

            var body = $@"
<div dir=""rtl"" style=""font-family: 'Segoe UI', Tahoma, Arial, sans-serif; background-color: #f4f5f7; padding: 32px 12px; text-align: center;"">
  <div style=""max-width: 480px; margin: 0 auto; background-color: #ffffff; border-radius: 12px; padding: 32px; border: 1px solid #e5e7eb;"">
    <h2 style=""margin: 0 0 12px; color: #0f3d36; font-size: 20px;"">دعوة للانضمام</h2>
    <p style=""margin: 0 0 18px; color: #4b5563; font-size: 15px; line-height: 1.6;"">
      تمت دعوتك للانضمام إلى <strong>{safeTenantName}</strong> على ProSync. اضغط على الزر بالأسفل لمتابعة قبول الدعوة.
    </p>
    {repoSection}
    <a href=""{safeLink}""
       style=""display: inline-block; padding: 14px 28px; background-color: #0f766e; color: #ffffff; text-decoration: none; border-radius: 8px; font-weight: bold; font-size: 15px;"">
      قبول الدعوة
    </a>
    <p style=""margin: 24px 0 0; color: #9ca3af; font-size: 12px;"">
      إذا لم تتوقع هذه الدعوة يمكنك تجاهل هذه الرسالة.
    </p>
  </div>
</div>";

            await SendEmailAsync(toEmail, subject, body);
        }

        private async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            Console.WriteLine($"[DEBUG] Sending to: {toEmail}");
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(
                _configuration["EmailSettings:SenderName"],
                _configuration["EmailSettings:SenderEmail"]));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;

            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var client = new SmtpClient();

            await client.ConnectAsync(
                _configuration["EmailSettings:SmtpServer"],
                int.Parse(_configuration["EmailSettings:SmtpPort"]!),
                SecureSocketOptions.StartTls);

            await client.AuthenticateAsync(
                _configuration["EmailSettings:SenderEmail"],
                _configuration["EmailSettings:SenderPassword"]);

            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }

        public async Task SendNotificationEmailAsync(string toEmail, string title, string message)
        {
            var safeTitle = WebUtility.HtmlEncode(title);
            var safeMessage = WebUtility.HtmlEncode(message);
            var body = $"<div dir='rtl' style='font-family:Segoe UI,Tahoma,Arial,sans-serif'><h3>{safeTitle}</h3><p>{safeMessage}</p><p><small>هذا إشعار تلقائي من ProSync.</small></p></div>";
            await SendEmailAsync(toEmail, title, body);
        }

        public async Task SendTaskAssignmentEmailAsync(
            string toEmail, string memberName, string projectName, List<AssignedTaskEmailItem> tasks)
        {
            var safeMemberName = WebUtility.HtmlEncode(memberName);
            var safeProjectName = WebUtility.HtmlEncode(projectName);
            var subject = $"مهام جديدة لك في مشروع {safeProjectName} - ProSync";

            var projectUrl = _configuration["AppSettings:FrontendUrl"]
                ?? _configuration["EmailSettings:FrontendUrl"]
                ?? "#";
            var safeProjectUrl = WebUtility.HtmlEncode(projectUrl);

            var sprintsSb = new StringBuilder();

            foreach (var sprint in tasks.GroupBy(t => string.IsNullOrWhiteSpace(t.SprintTitle) ? "بدون Sprint" : t.SprintTitle))
            {
                var safeSprintTitle = WebUtility.HtmlEncode(sprint.Key);

                sprintsSb.Append($@"
<table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""background-color:#f9fafb; border:1px solid #e5e7eb; border-radius:10px; margin-bottom:16px;"">
  <tr>
    <td style=""padding:12px 16px; border-bottom:1px solid #e5e7eb; background-color:#f0fdfa; border-radius:10px 10px 0 0;"">
      <span style=""font-size:14px; font-weight:700; color:#0f3d36;"">{safeSprintTitle}</span>
    </td>
  </tr>
  <tr>
    <td style=""padding:12px 16px;"">");

                foreach (var task in sprint)
                {
                    var priorityRaw = task.Priority ?? "Normal";
                    var (badgeBg, badgeText) = priorityRaw.Trim().ToLowerInvariant() switch
                    {
                        "high" or "urgent" or "عالي" => ("#fee2e2", "#991b1b"),
                        "medium" or "متوسط" => ("#fef3c7", "#92400e"),
                        _ => ("#e0f2fe", "#075985")
                    };

                    var safePriority = WebUtility.HtmlEncode(priorityRaw);
                    var safeTaskTitle = WebUtility.HtmlEncode(task.TaskTitle);
                    var hours = task.EstimatedHours is double h ? $"{h:0.#} ساعة" : "غير محدد";
                    var due = task.DueDate is DateTime d ? d.ToString("dd/MM/yyyy") : "غير محدد";

                    sprintsSb.Append($@"
      <div style=""background-color:#ffffff; border:1px solid #e5e7eb; border-right:4px solid #0f766e; border-radius:6px; padding:12px 14px; margin-bottom:10px;"">
        <div style=""font-size:14px; font-weight:600; color:#111827; margin-bottom:8px;"">{safeTaskTitle}</div>
        <div style=""font-size:12px; color:#6b7280; line-height:1.7;"">
          <span style=""display:inline-block; background-color:{badgeBg}; color:{badgeText}; padding:2px 8px; border-radius:12px; font-weight:600; margin-left:8px;"">{safePriority}</span>
          <span style=""margin-left:10px;"">⏱ المدة: <strong style=""color:#374151;"">{WebUtility.HtmlEncode(hours)}</strong></span>
          <span>📅 التسليم: <strong style=""color:#374151;"">{WebUtility.HtmlEncode(due)}</strong></span>
        </div>
      </div>");
                }

                sprintsSb.Append(@"
    </td>
  </tr>
</table>");
            }

            var htmlBody = $@"<!DOCTYPE html>
<html lang=""ar"" dir=""rtl"">
<head>
  <meta charset=""UTF-8"" />
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
  <title>مهام جديدة في {safeProjectName}</title>
</head>
<body style=""margin:0; padding:0; background-color:#f3f4f6; font-family:'Segoe UI', Tahoma, Arial, sans-serif; direction:rtl; text-align:right;"">
  <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""background-color:#f3f4f6; padding:32px 12px;"">
    <tr>
      <td align=""center"">
        <table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""max-width:600px; width:100%; background-color:#ffffff; border-radius:12px; overflow:hidden; box-shadow:0 4px 12px rgba(0,0,0,0.06); border:1px solid #e5e7eb;"">
          <tr>
            <td style=""background-color:#0f3d36; padding:24px 28px; text-align:right;"">
              <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0"">
                <tr>
                  <td style=""color:#ffffff; font-size:20px; font-weight:700; letter-spacing:0.3px;"">
                    ProSync <span style=""color:#5eead4; font-weight:600;"">AI</span>
                  </td>
                  <td align=""left"" style=""color:#99f6e4; font-size:13px;"">
                    إشعار مهام جديدة
                  </td>
                </tr>
              </table>
            </td>
          </tr>
          <tr>
            <td style=""padding:28px 28px 16px 28px;"">
              <h1 style=""margin:0 0 10px 0; font-size:20px; color:#111827; font-weight:700;"">
                أهلاً {safeMemberName} 👋
              </h1>
              <p style=""margin:0; font-size:15px; line-height:1.7; color:#4b5563;"">
                تم تعيين <strong style=""color:#0f3d36;"">{tasks.Count} مهام</strong> لك في مشروع
                <strong style=""color:#0f3d36;"">{safeProjectName}</strong>. إليك تفاصيل المهام مرتبة حسب الـ Sprints:
              </p>
            </td>
          </tr>
          <tr>
            <td style=""padding:8px 28px 20px 28px;"">
              {sprintsSb}
            </td>
          </tr>
          <tr>
            <td align=""center"" style=""padding:4px 28px 28px 28px;"">
              <a href=""{safeProjectUrl}"" style=""display:inline-block; background-color:#0f766e; color:#ffffff; text-decoration:none; font-size:14px; font-weight:600; padding:12px 28px; border-radius:8px;"">
                عرض المهام في ProSync
              </a>
            </td>
          </tr>
          <tr>
            <td style=""background-color:#f9fafb; padding:18px 28px; border-top:1px solid #e5e7eb; text-align:center;"">
              <p style=""margin:0; font-size:12px; color:#6b7280; line-height:1.6;"">
                هذا إشعار تلقائي من منصة <strong>ProSync</strong>. يُرجى عدم الرد على هذه الرسالة.
              </p>
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>";

            await SendEmailAsync(toEmail, subject, htmlBody);
        }
    }
}
