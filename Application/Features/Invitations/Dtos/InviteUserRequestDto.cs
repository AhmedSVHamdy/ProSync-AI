using Domain.Users;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Invitations.Dtos
{
    public class InviteUserRequestDto
    {
        public string Email { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public string? Specialty { get; set; }
        public string? RepositoryUrl { get; set; }
        public Guid? ProjectId { get; set; } // null = دعوة عامة، Guid = دعوة على مشروع محدد
    }
    public class InvitationResponseDto
    {
        public Guid Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsAccepted { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public Guid? ProjectId { get; set; }
        public string? RepositoryUrl { get; set; }
    }
}
