using Application.Features.Projects.Dto;
using AutoMapper;
using Domain.Projects;
using Domain.Users;
using MediatR;

namespace Application.Features.Projects.Queries.GetProjects
{
    public class GetProjectByIdQueryHandler : IRequestHandler<GetProjectByIdQuery, ProjectResponseDto>
    {
        private readonly IProjectRepository _projectRepository;
        private readonly IMapper _mapper;

        public GetProjectByIdQueryHandler(IProjectRepository projectRepository, IMapper mapper)
        {
            _projectRepository = projectRepository;
            _mapper = mapper;
        }

        public async Task<ProjectResponseDto> Handle(GetProjectByIdQuery request, CancellationToken cancellationToken)
        {
            var project = await _projectRepository.GetByIdAsync(request.Id)
                ?? throw new InvalidOperationException("المشروع غير موجود.");

            var isOwnerOrAdmin =
                string.Equals(request.CurrentUserRole, UserRole.Owner.ToString(), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(request.CurrentUserRole, UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase);

            if (!isOwnerOrAdmin && request.CurrentUserId != Guid.Empty)
            {
                var hasAccess = await _projectRepository.IsUserAssignedToProjectAsync(
                    project.Id, request.CurrentUserId, cancellationToken);

                if (!hasAccess)
                    throw new UnauthorizedAccessException("ليس لديك صلاحية الوصول إلى هذا المشروع.");
            }

            var dto = _mapper.Map<ProjectResponseDto>(project);
            dto.IsGitHubAppInstalled = await _projectRepository
                .IsGitHubAppInstalledAsync(project.TenantId, cancellationToken);

            return dto;
        }
    }
}
