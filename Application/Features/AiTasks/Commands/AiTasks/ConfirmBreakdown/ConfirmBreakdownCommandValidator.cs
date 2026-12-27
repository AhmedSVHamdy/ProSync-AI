using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.AiTasks.Commands.AiTasks.ConfirmBreakdown
{
    public class ConfirmBreakdownCommandValidator : AbstractValidator<ConfirmBreakdownCommand>
    {
        private static readonly string[] AllowedPriorities = { "Low", "Medium", "High", "Critical" };

        public ConfirmBreakdownCommandValidator()
        {
            RuleFor(x => x.ProjectId)
                .NotEmpty().WithMessage("معرّف المشروع مطلوب.");

            RuleFor(x => x.StartDate)
                .NotEqual(default(DateTime)).WithMessage("حدد تاريخ بداية المشروع.");

            RuleFor(x => x.Sprints)
                .NotEmpty().WithMessage("يجب إضافة سبرنت واحد على الأقل.");

            RuleForEach(x => x.Sprints).ChildRules(sprint =>
            {
                sprint.RuleFor(s => s.Title)
                    .NotEmpty().WithMessage("عنوان السبرنت مطلوب.")
                    .MaximumLength(200).WithMessage("عنوان السبرنت طويل جداً.");

                sprint.RuleFor(s => s.DurationDays)
                    .InclusiveBetween(1, 30).WithMessage("مدة السبرنت يجب أن تكون بين 1 و 30 يوماً.");

                sprint.RuleFor(s => s.Tasks)
                    .NotEmpty().WithMessage("كل سبرنت يجب أن يحتوي على مهمة واحدة على الأقل.");

                sprint.RuleForEach(s => s.Tasks).ChildRules(task =>
                {
                    task.RuleFor(t => t.Title)
                        .NotEmpty().WithMessage("عنوان المهمة مطلوب.")
                        .MaximumLength(200).WithMessage("عنوان المهمة طويل جداً.");

                    task.RuleFor(t => t.EstimatedHours)
                        .GreaterThan(0).WithMessage("الساعات المقدرة يجب أن تكون أكبر من صفر.")
                        .LessThanOrEqualTo(100).WithMessage("الساعات المقدرة للمهمة الواحدة مبالغ فيها.");

                    task.RuleFor(t => t.SuggestedAssigneeId)
                        .NotNull().WithMessage("اختر مسؤولاً لكل مهمة.");

                    task.RuleFor(t => t.Priority)
                        .Must(p => string.IsNullOrWhiteSpace(p) || AllowedPriorities.Contains(p, StringComparer.OrdinalIgnoreCase))
                        .WithMessage("الأولوية يجب أن تكون واحدة من: Low, Medium, High, Critical.");
                });
            });
        }
    }
}
