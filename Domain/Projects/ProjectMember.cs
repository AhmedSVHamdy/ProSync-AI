using Domain.Common;
using Domain.Users;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Projects
{
    public class ProjectMember : TenantEntity
    {
        public Guid ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        public Guid UserId { get; set; }
        public User User { get; set; } = null!;

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }
}
