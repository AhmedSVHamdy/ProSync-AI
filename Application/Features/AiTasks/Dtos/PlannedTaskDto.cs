using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.AiTasks.Dtos
{
    public class PlannedTaskDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Priority { get; set; } = "Medium";             // Low|Medium|High|Critical
        public double EstimatedHours { get; set; }                   // تقدير الـ AI
        public string? SuggestedAssigneeName { get; set; }           // من الـ AI (اسم)
        public Guid? SuggestedAssigneeId { get; set; }               // بيتملا في الـ Handler بعد التحقق
    }
}
