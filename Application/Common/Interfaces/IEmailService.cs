using Application.Common.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Common.Interfaces
{
    public interface IEmailService
    {
        Task SendOtpEmailAsync(string toEmail, string otpCode);
        Task SendPasswordResetEmailAsync(string toEmail, string otpCode);
        Task SendInvitationEmailAsync(string toEmail, string invitationLink, string tenantName, string? repositoryUrl = null);
        Task SendNotificationEmailAsync(string toEmail, string title, string message);

        // يبعت لعضو واحد إيميل واحد فيه كل مهامه الجديدة
        Task SendTaskAssignmentEmailAsync(string toEmail, string memberName, string projectName, List<AssignedTaskEmailItem> tasks);

    }
}
