using Domain.Sprints;
using Domain.Tasks;
using Infrastructure.ApplicationDbContext;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Repositories
{
    public class ProjectPlanRepository : IProjectPlanRepository
    {
        private readonly ProSyncContext _context;
        public ProjectPlanRepository(ProSyncContext context) => _context = context;

        public async Task SaveAsync(List<Sprint> sprints, List<TaskItem> tasks, CancellationToken ct)
        {
            _context.AddRange(sprints);
            _context.AddRange(tasks);
            await _context.SaveChangesAsync(ct);   // Transaction واحدة: يا كله يا مفيش
        }
    }
}
