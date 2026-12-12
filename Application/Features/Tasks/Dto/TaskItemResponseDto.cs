using Domain.Tasks;
using System;
using System.Collections.Generic;
using System.Text;
using TaskStatus = Domain.Tasks.TaskStatus;

namespace Application.Features.Tasks.Dto
{
    public class TaskItemResponseDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public TaskStatus Status { get; set; }
        public TaskPriority Priority { get; set; }
        public string PullRequestUrl { get; set; } = string.Empty;
        public DateTime LastActivityAt { get; set; }
        public Guid ProjectId { get; set; }
        public Guid? SprintId { get; set; }
        public Guid AssigneeId { get; set; }
        public double? EstimatedHours { get; set; }
        public DateTime? DueDate { get; set; }
        public string AssigneeName { get; set; } = string.Empty;   // مفيدة للـ Kanban Board في الـ Frontend
    }
}
