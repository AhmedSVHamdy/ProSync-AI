using Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Projects.Dto
{
   public class ProjectResponseDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? RepositoryUrl { get; set; }
        public ProjectStatus Status { get; set; }
        public Guid TenantId { get; set; }
    }
}

