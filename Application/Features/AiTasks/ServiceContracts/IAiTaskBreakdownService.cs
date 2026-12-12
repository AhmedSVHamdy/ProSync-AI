using Application.Features.AiTasks.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.AiTasks.ServiceContracts
{
    public interface IAiTaskBreakdownService
    {
       // Task<List<TaskBreakdownItemDto>> BreakdownDescriptionAsync(string description, List<(string Name, string? Specialty)> teamMembers);

        // الجديدة: خطة كاملة (System Design + Sprints + Tasks بساعات)
        Task<ProjectPlanDto> GeneratePlanAsync(
            string description, List<(string Name, string? Specialty)> teamMembers);
    }
}
