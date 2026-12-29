using Application.Common.Model;
using Application.Features.Projects.Dto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Projects.Queries.GetProjects
{
    public class GetAllProjectsQuery : IRequest<PaginatedList<ProjectResponseDto>>
    {
        public Guid TenantId { get; set; }
        public Guid CurrentUserId { get; set; }
        public string CurrentUserRole { get; set; } = string.Empty;
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
