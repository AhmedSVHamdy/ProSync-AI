using Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Tenants
{
    public class Tenant:BaseEntity
    {
        public string Name { get; set; } = string.Empty;

        public string PlanType { get; set; } = string.Empty;
        public long? GitHubInstallationId { get; set; }


    }
}
