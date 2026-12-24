using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Tasks.Commands.UpdateTaskStatus
{
    public class UpdateTaskStatusCommandValidator : AbstractValidator<UpdateTaskStatusCommand>
    {
        public UpdateTaskStatusCommandValidator()
        {
            RuleFor(x => x.NewStatus).IsInEnum();
        }
    }
}
