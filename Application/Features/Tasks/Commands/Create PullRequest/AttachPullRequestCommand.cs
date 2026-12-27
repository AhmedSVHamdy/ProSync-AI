using Application.Features.Tasks.Dto;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Core.Domain.Features.Projects.Commands.Create_PullRequest
{
    public class AttachPullRequestCommand : IRequest<TaskItemResponseDto>
    {
        [JsonIgnore]
        public Guid Id { get; set; }
        public string PullRequestUrl { get; set; } = string.Empty;

        [JsonIgnore]
        public Guid CurrentUserId { get; set; }

        [JsonIgnore]
        public string CurrentUserRole { get; set; } = string.Empty;
    }
}
