using Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Projects
{
    public class Project : TenantEntity
    {
        public string Name { get; set; } = string.Empty;
        public ProjectStatus Status { get; set; }
        public string? RepositoryUrl { get; set; }
    }
}
