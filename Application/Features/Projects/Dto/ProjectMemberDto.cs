using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Projects.Dto
{
    public class ProjectMemberDto
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string? Specialization { get; set; }
    }
}
