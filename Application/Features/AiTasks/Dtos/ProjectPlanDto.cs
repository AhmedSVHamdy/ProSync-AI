using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.AiTasks.Dtos
{
    public class ProjectPlanDto
    {
        public SystemDesignDto SystemDesign { get; set; } = new();
        public List<SprintPlanDto> Sprints { get; set; } = [];
    }
}
