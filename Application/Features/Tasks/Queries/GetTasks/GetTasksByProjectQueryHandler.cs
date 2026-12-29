using Application.Common.Model;
using Application.Features.Tasks.Dto;
using AutoMapper;
using Domain.Tasks;
using Domain.Users;
using MediatR;

namespace Application.Features.Tasks.Queries.GetTasks
{
    public class GetTasksByProjectQueryHandler : IRequestHandler<GetTasksByProjectQuery, PaginatedList<TaskItemResponseDto>>
    {
        private readonly ITaskItemRepository _taskItemRepository;
        private readonly IMapper _mapper;

        public GetTasksByProjectQueryHandler(ITaskItemRepository taskItemRepository, IMapper mapper)
        {
            _taskItemRepository = taskItemRepository;
            _mapper = mapper;
        }

        public async Task<PaginatedList<TaskItemResponseDto>> Handle(GetTasksByProjectQuery request, CancellationToken cancellationToken)
        {
            var page = Math.Max(request.Page, 1);
            var pageSize = Math.Clamp(request.PageSize, 1, 100);

            // النداء الأصلي بـ 4 arguments — مفيش أي كسر في الكود القديم
            var (tasks, total) = await _taskItemRepository.GetByProjectIdWithAssigneeAsync(
                request.ProjectId, page, pageSize, cancellationToken);

            var isOwnerOrAdmin =
                string.Equals(request.CurrentUserRole, UserRole.Owner.ToString(), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(request.CurrentUserRole, UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase);

            var mappedItems = _mapper.Map<List<TaskItemResponseDto>>(tasks);

            if (!isOwnerOrAdmin)
            {
                mappedItems = mappedItems
                    .Where(t => t.AssigneeId == request.CurrentUserId)
                    .ToList();

                return new PaginatedList<TaskItemResponseDto>
                {
                    Items = mappedItems,
                    PageNumber = page,
                    PageSize = pageSize,
                    TotalCount = mappedItems.Count
                };
            }

            return new PaginatedList<TaskItemResponseDto>
            {
                Items = mappedItems,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }
    }
}
