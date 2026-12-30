using Application.Common.Model;
using Application.Features.Projects.Dto;
using AutoMapper;
using Domain.Projects;
using Domain.Users;
using MediatR;

namespace Application.Features.Projects.Queries.GetProjects
{
    public class GetAllProjectsQueryHandler : IRequestHandler<GetAllProjectsQuery, PaginatedList<ProjectResponseDto>>
    {
        private readonly IProjectRepository _projectRepository;
        private readonly IMapper _mapper;

        public GetAllProjectsQueryHandler(IProjectRepository projectRepository, IMapper mapper)
        {
            _projectRepository = projectRepository;
            _mapper = mapper;
        }

        public async Task<PaginatedList<ProjectResponseDto>> Handle(
            GetAllProjectsQuery request, CancellationToken cancellationToken)
        {
            var page = Math.Max(request.Page, 1);
            var pageSize = Math.Clamp(request.PageSize, 1, 100);

            var isOwnerOrAdmin =
                string.Equals(request.CurrentUserRole, UserRole.Owner.ToString(), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(request.CurrentUserRole, UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase);

            Guid? assigneeFilter = isOwnerOrAdmin ? null : request.CurrentUserId;

            var (projects, total) = await _projectRepository.GetPagedByTenantIdAsync(
                request.TenantId, page, pageSize, cancellationToken, assigneeFilter);

            var isGitHubAppInstalled = await _projectRepository
                .IsGitHubAppInstalledAsync(request.TenantId, cancellationToken);

            var items = _mapper.Map<List<ProjectResponseDto>>(projects);
            foreach (var item in items)
                item.IsGitHubAppInstalled = isGitHubAppInstalled;

            return new PaginatedList<ProjectResponseDto>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }
    }
}
