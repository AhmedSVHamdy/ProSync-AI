using Application.Common.Model;
using Application.Features.Sprints.Queries.GetSprints;
//using Application.Features.Tasks.Commands.BreakdownProjectTasks;
using Application.Features.Tasks.Commands.CreateTaskItem;
using Application.Features.Tasks.Commands.ReassignTask;
using Application.Features.Tasks.Commands.UpdateTaskStatus;
using Application.Features.Tasks.Dto;
using Application.Features.Tasks.Queries.GetTasks;
using Core.Domain.Features.Projects.Commands.Create_PullRequest;
using Domain.Tasks;
using Infrastructure.Repositories;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/tasks")]
    [Authorize]
    [EnableRateLimiting("api")]
    public class TaskItemsController : BaseApiController
    {
        private readonly IMediator _mediator;

        public TaskItemsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Creates a new task item for the current tenant.
        /// </summary>
        /// <param name="command">Task creation details.</param>
        /// <returns>Returns the created task item result.</returns>
        [HttpPost]
        [Authorize(Roles = "Owner,Admin")]
        [ProducesResponseType(typeof(TaskItemResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Create([FromBody] CreateTaskItemCommand command)
        {
            command.TenantId = GetCurrentTenantId();
            var result = await _mediator.Send(command);
            return Ok(result);
        }
        /// <summary>
        /// Updates the status of a task item identified by the specified id.
        /// </summary>
        /// <param name="id">The ID of the task to update.</param>
        /// <param name="command">Contains the new status and related metadata.</param>
        /// <returns>Returns the updated task item result.</returns>
        /// <returns></returns>
        [HttpPut("{id}/status")]
        [ProducesResponseType(typeof(TaskItemResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateTaskStatusCommand command)
        {
            command.Id = id;
            command.CurrentUserId = GetCurrentUserId();
            command.CurrentUserRole = GetCurrentUserRole();
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        [HttpPut("{id}/pull-request")]
        [ProducesResponseType(typeof(TaskItemResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> AttachPullRequest(Guid id, [FromBody] AttachPullRequestCommand command)
        {
            command.Id = id;
            command.CurrentUserId = GetCurrentUserId();
            command.CurrentUserRole = GetCurrentUserRole();
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        [HttpGet("project/{projectId}")]
        [ProducesResponseType(typeof(PaginatedList<TaskItemResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetByProject(
            Guid projectId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var result = await _mediator.Send(new GetTasksByProjectQuery
            {
                ProjectId = projectId,
                Page = page,
                PageSize = pageSize,
                TenantId = GetCurrentTenantId(),
                CurrentUserId = GetCurrentUserId(),
                CurrentUserRole = GetCurrentUserRole()
            });
            return Ok(result);
        }


        /// <summary>
        /// Reassigns a task item to a new assignee.
        /// </summary>
        /// <param name="id"></param>
        /// <param name="command"></param>
        /// <returns></returns>
        [HttpPut("{id}/reassign")]
        [Authorize(Roles = "Owner,Admin")]
        [ProducesResponseType(typeof(TaskItemResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Reassign(Guid id, [FromBody] ReassignTaskCommand command)
        {
            command.Id = id;
            command.TenantId = GetCurrentTenantId();
            var result = await _mediator.Send(command);
            return Ok(result);
        }
      
    }
}
