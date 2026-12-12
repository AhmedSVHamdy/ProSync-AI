using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.AiTasks.Dtos
{
    public class SprintPlanDto
    {
        public string Title { get; set; } = string.Empty;
        public int DurationDays { get; set; }                        // مدة السبرنت
        public List<PlannedTaskDto> Tasks { get; set; } = [];
    }
}
