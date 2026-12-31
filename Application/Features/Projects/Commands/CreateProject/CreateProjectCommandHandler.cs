using Application.Features.Projects.Dto;
using Domain.Projects;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Projects.Commands.CreateProject
{
    public class CreateProjectCommandHandler : IRequestHandler<CreateProjectCommand, ProjectResponseDto>
    {
        private readonly IProjectRepository _projectRepository;

        public CreateProjectCommandHandler(IProjectRepository projectRepository)
        {
            _projectRepository = projectRepository;
        }

        public async Task<ProjectResponseDto> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
        {
            var normalizedRepoUrl = string.IsNullOrWhiteSpace(request.RepositoryUrl)
                ? null
                : request.RepositoryUrl.Trim();

            var project = new Project
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                Name = request.Name,
                RepositoryUrl = normalizedRepoUrl,
                Status = ProjectStatus.Active
            };

            await _projectRepository.AddAsync(project);

            var isGitHubAppInstalled = await _projectRepository
                .IsGitHubAppInstalledAsync(project.TenantId, cancellationToken);

            return new ProjectResponseDto
            {
                Id = project.Id,
                Name = project.Name,
                RepositoryUrl = project.RepositoryUrl,
                Status = project.Status,
                TenantId = project.TenantId,
                IsGitHubAppInstalled = isGitHubAppInstalled
            };
        }
    }
}
