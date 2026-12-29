using Application.Features.Projects.Dto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Projects.Queries.GetProjects
{
    public class GetProjectMembersQuery : IRequest<List<ProjectMemberDto>>
    {
        public Guid ProjectId { get; set; }
        public Guid TenantId { get; set; }
        public Guid CurrentUserId { get; set; }
        public string CurrentUserRole { get; set; } = string.Empty;
    }
}
