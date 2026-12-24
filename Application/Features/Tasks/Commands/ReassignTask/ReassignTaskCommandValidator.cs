using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Tasks.Commands.ReassignTask
{
    public class ReassignTaskCommandValidator : AbstractValidator<ReassignTaskCommand>
    {
        public ReassignTaskCommandValidator()
        {
            RuleFor(x => x.NewAssigneeId).NotEmpty();
        }
    }
}
