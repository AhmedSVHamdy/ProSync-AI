using Domain.Projects;
using Domain.Tasks;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Projects.Commands.DeleteProject
{
    public class DeleteProjectCommandHandler : IRequestHandler<DeleteProjectCommand>
    {
        private readonly IProjectRepository _projectRepository;
        private readonly ITaskItemRepository _taskItemRepository;

        public DeleteProjectCommandHandler(
            IProjectRepository projectRepository,
            ITaskItemRepository taskItemRepository)
        {
            _projectRepository = projectRepository;
            _taskItemRepository = taskItemRepository;
        }

        public async Task Handle(DeleteProjectCommand request, CancellationToken cancellationToken)
        {
            var project = await _projectRepository.GetByIdAsync(request.Id)
                ?? throw new InvalidOperationException("المشروع غير موجود.");

            // لو في مهام تابعة للمشروع -> ارفض الحذف الفعلي (أو استخدم PUT للأرشفة)
            var hasTasks = await _taskItemRepository.AnyByProjectIdAsync(project.Id, cancellationToken);
            if (hasTasks)
                throw new InvalidOperationException("لا يمكن حذف المشروع لوجود مهام مرتبطة به. يمكنك أرشفته بدلاً من ذلك.");

            await _projectRepository.DeleteAsync(project);
        }
    }
}
