using Domain.Projects;
using Domain.Sprints;
using Infrastructure.ApplicationDbContext;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Repositories
{
    public class SprintRepository : GenericRepository<Sprint>, ISprintRepository
    {
        public SprintRepository(ProSyncContext context) : base(context) { }

       
        public Task<(List<Sprint> Items, int TotalCount)> GetPagedByProjectIdAsync(
     Guid projectId, int page, int pageSize, CancellationToken ct = default)
    => _context.Sprints.AsNoTracking()
        .Where(s => s.ProjectId == projectId)
        .OrderBy(s => s.Id)
        .OrderBy(s => s.StartDate)
        .ToPagedAsync(page, pageSize, ct);
    }
}
