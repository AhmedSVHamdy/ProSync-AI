using Application.Features.Tasks.Dto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;
using TaskStatus = Domain.Tasks.TaskStatus;

namespace Application.Features.Tasks.Commands.UpdateTaskStatus
{
    public class UpdateTaskStatusCommand : IRequest<TaskItemResponseDto>
    {
        [JsonIgnore]
        public Guid Id { get; set; }
        public TaskStatus NewStatus { get; set; }

        [JsonIgnore]
        public Guid CurrentUserId { get; set; }   // بيتحط من الكونترولر، مش من اليوزر

        [JsonIgnore]
        public string CurrentUserRole { get; set; } = string.Empty;   // نفس الكلام
    }
}
