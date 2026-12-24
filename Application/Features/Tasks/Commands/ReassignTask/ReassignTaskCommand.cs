using Application.Features.Tasks.Dto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Application.Features.Tasks.Commands.ReassignTask
{
    public class ReassignTaskCommand : IRequest<TaskItemResponseDto>
    {
        [JsonIgnore]
        public Guid Id { get; set; }
        public Guid NewAssigneeId { get; set; }

        [JsonIgnore]
        public Guid TenantId { get; set; }
    }
}
