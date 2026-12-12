using Domain.Tasks;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Sprints
{
    public interface IProjectPlanRepository
    {
        Task SaveAsync(List<Sprint> sprints, List<TaskItem> tasks, CancellationToken ct);
    }
}
