using Application.Features.Projects.Dto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Projects.Queries.GetProjects
{
    public class GetProjectByIdQuery : IRequest<ProjectResponseDto>
    {
        public Guid Id { get; set; }
        public Guid CurrentUserId { get; set; }
        public string CurrentUserRole { get; set; } = string.Empty;
    }
}
