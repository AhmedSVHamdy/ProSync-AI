using Application.Features.Projects.Dto;
using Domain.Projects;
using Domain.Users;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Projects.Queries.GetProjects
{
    public class GetProjectMembersQueryHandler : IRequestHandler<GetProjectMembersQuery, List<ProjectMemberDto>>
    {
        private readonly IProjectRepository _projectRepository;

        public GetProjectMembersQueryHandler(IProjectRepository projectRepository)
        {
            _projectRepository = projectRepository;
        }

        public async Task<List<ProjectMemberDto>> Handle(
            GetProjectMembersQuery request, CancellationToken cancellationToken)
        {
            var project = await _projectRepository.GetByIdAsync(request.ProjectId)
                ?? throw new InvalidOperationException("المشروع غير موجود.");

            if (project.TenantId != request.TenantId)
                throw new UnauthorizedAccessException("ليس لديك صلاحية الوصول إلى هذا المشروع.");

            var isOwnerOrAdmin =
                string.Equals(request.CurrentUserRole, UserRole.Owner.ToString(), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(request.CurrentUserRole, UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase);

            if (!isOwnerOrAdmin)
            {
                var hasAccess = await _projectRepository.IsUserAssignedToProjectAsync(
                    project.Id, request.CurrentUserId, cancellationToken);

                if (!hasAccess)
                    throw new UnauthorizedAccessException("ليس لديك صلاحية الوصول إلى أعضاء هذا المشروع.");
            }

            var members = await _projectRepository.GetProjectMembersAsync(project.Id, cancellationToken);

            return members.Select(u => new ProjectMemberDto
            {
                UserId = u.Id,
                FullName = u.Name,
                Role = u.Role,
                Specialization = u.Specialty
            }).ToList();
        }
    }
}
