using Domain.Common;
using Domain.Projects;
using Domain.Sprints;
using Domain.Users;
using System;
using System.Collections.Generic;
using System.Text;
using TaskStatus = Domain.Tasks.TaskStatus;

namespace Domain.Tasks
{
    public class TaskItem : TenantEntity
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public TaskStatus Status { get; set; }
        public string PullRequestUrl { get; set; } = string.Empty;
        public string? TaskKey { get; set; }          // <-- جديد: مثال PS-12
        public string? GitHubBranchName { get; set; } // <-- جديد: مثال feat/ps-12-auth
        public TaskPriority Priority { get; set; }
        public DateTime LastActivityAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public double? EstimatedHours { get; set; }       // تقدير الـ AI بالساعات
        public DateTime? DueDate { get; set; }            // بيتحسب في الكود مش من الـ AI
        public DateTime? DueReminderSentAt { get; set; }  // عشان الـ Notification تتبعت مرة واحدة بس

        public Guid ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        public Guid? SprintId { get; set; }
        public Sprint? Sprint { get; set; }

        public Guid AssigneeId { get; set; }
        public User Assignee { get; set; } = null!;
    }
}
