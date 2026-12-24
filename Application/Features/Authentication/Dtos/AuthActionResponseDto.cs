using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Authentication.Dtos
{
    public class AuthActionResponseDto
    {
        public string Message { get; set; } = string.Empty;
    }

    public class RegisterResponseDto
    {
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool RequiresEmailVerification { get; set; } = true;
        public string Message { get; set; } = "تم إنشاء الحساب بنجاح. يرجى تأكيد بريدك الإلكتروني.";
    }

}
