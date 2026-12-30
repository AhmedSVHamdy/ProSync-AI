using Application.Features.Projects.Dto;
using Domain.Projects;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Application.Features.Projects.Commands.UpdateProject
{
    public class UpdateProjectCommand : IRequest<ProjectResponseDto>
    {
        [JsonIgnore]
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ProjectStatus Status { get; set; }
        public string? RepositoryUrl { get; set; }
    }
}
