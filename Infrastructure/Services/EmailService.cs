using Application.Common.Interfaces;
using Application.Common.Model;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using System;
using System.Collections.Generic;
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
            var body = $"كود التأكيد بتاعك هو: <b>{otpCode}</b><br/>الكود صالح لمدة 5 دقائق.";

            await SendEmailAsync(toEmail, subject, body);
        }

        public async Task SendPasswordResetEmailAsync(string toEmail, string otpCode)
        {
            var subject = "إعادة تعيين كلمة المرور - ProSync";
            var body = $"كود إعادة تعيين كلمة المرور: <b>{otpCode}</b><br/>الكود صالح لمدة 5 دقائق.";

            await SendEmailAsync(toEmail, subject, body);
        }

        public async Task SendInvitationEmailAsync(string toEmail, string invitationLink, string tenantName)
        {
            var subject = $"دعوة للانضمام إلى {tenantName} على ProSync";
            var body = $"تمت دعوتك للانضمام إلى فريق {tenantName}.<br/>" +
                       $"اضغط على الرابط للانضمام: <a href='{invitationLink}'>{invitationLink}</a>";

            await SendEmailAsync(toEmail, subject, body);
        }

        // Method خاصة (private) تجمع منطق الإرسال المشترك بين الـ 3 methods فوق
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
                _configuration["EmailSettings:SenderPassword"]);   // ده هو اللي محطوطه في User Secrets

            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
        public async Task SendNotificationEmailAsync(string toEmail, string title, string message)
        {
            var body = $"<h3>{title}</h3><p>{message}</p><p><small>هذا إشعار تلقائي من ProSync.</small></p>";
            await SendEmailAsync(toEmail, title, body);
        }

        public async Task SendTaskAssignmentEmailAsync(
    string toEmail, string memberName, string projectName, List<AssignedTaskEmailItem> tasks)
        {
            var subject = $"مهام جديدة لك في مشروع {projectName} - ProSync";

            // نبني الـ HTML (RTL عشان العربي)، وبنعمل Encode للنصوص عشان أي رموز HTML ما تبوّظش الإيميل
            var sb = new StringBuilder();
            sb.Append("<div dir='rtl' style='font-family:Arial,sans-serif'>");
            sb.Append($"<h3>أهلاً {WebUtility.HtmlEncode(memberName)}</h3>");
            sb.Append($"<p>تم تعيين <b>{tasks.Count}</b> مهمة لك في مشروع <b>{WebUtility.HtmlEncode(projectName)}</b>:</p>");

            // نجمع المهام حسب السبرنت، وكل سبرنت بقائمته
            foreach (var sprint in tasks.GroupBy(t => t.SprintTitle))
            {
                sb.Append($"<h4>{WebUtility.HtmlEncode(sprint.Key)}</h4><ul>");
                foreach (var t in sprint)
                {
                    // لو الساعات أو الموعد مش موجودين نكتب "غير محدد"
                    var hours = t.EstimatedHours is double h ? $"{h:0.#} ساعة" : "غير محدد";
                    var due = t.DueDate is DateTime d ? d.ToString("dd/MM/yyyy") : "غير محدد";

                    sb.Append($"<li><b>{WebUtility.HtmlEncode(t.TaskTitle)}</b>" +
                              $"<br/>الأولوية: {WebUtility.HtmlEncode(t.Priority)} | المدة: {hours} | التسليم: {due}</li>");
                }
                sb.Append("</ul>");
            }

            sb.Append("<p><small>هذا إشعار تلقائي من ProSync.</small></p></div>");

            // نفس طريقة الإرسال المشتركة
            await SendEmailAsync(toEmail, subject, sb.ToString());
        }
    }
}
