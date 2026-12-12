using Application.Features.AiTasks.Dtos;
using Application.Features.Tasks.Dto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Application.Features.AiTasks.Commands.AiTasks.ConfirmBreakdown
{
    public class ConfirmBreakdownCommand : IRequest<List<TaskItemResponseDto>>
    {
        public Guid ProjectId { get; set; }

        public DateTime StartDate { get; set; }              // تاريخ بداية أول سبرنت
        public List<SprintPlanDto> Sprints { get; set; } = new();

        [JsonIgnore]
        public Guid TenantId { get; set; }

        [JsonIgnore]
        public Guid RequestedByUserId { get; set; }
    }

    
}
