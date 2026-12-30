using Application.Features.Projects.Dto;
using Domain.Projects;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Projects.Commands.UpdateProject
{
    public class UpdateProjectCommandHandler : IRequestHandler<UpdateProjectCommand, ProjectResponseDto>
    {
        private readonly IProjectRepository _projectRepository;

        public UpdateProjectCommandHandler(IProjectRepository projectRepository)
        {
            _projectRepository = projectRepository;
        }

        public async Task<ProjectResponseDto> Handle(UpdateProjectCommand request, CancellationToken cancellationToken)
        {
            var project = await _projectRepository.GetByIdAsync(request.Id)
                ?? throw new InvalidOperationException("المشروع غير موجود.");

            project.Name = request.Name.Trim();
            project.RepositoryUrl = string.IsNullOrWhiteSpace(request.RepositoryUrl)
                ? null
                : request.RepositoryUrl.Trim();
            project.Status = request.Status;

            await _projectRepository.UpdateAsync(project);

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
