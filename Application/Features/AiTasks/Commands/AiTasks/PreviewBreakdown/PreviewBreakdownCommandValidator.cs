using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.AiTasks.Commands.AiTasks.PreviewBreakdown
{
    public class PreviewBreakdownCommandValidator : AbstractValidator<PreviewBreakdownCommand>
    {
        public PreviewBreakdownCommandValidator()
        {
            RuleFor(x => x.ProjectId)
                .NotEmpty().WithMessage("معرّف المشروع مطلوب.");

            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("اكتب وصف المشروع.")
                .MinimumLength(10).WithMessage("وصف المشروع قصير جداً (على الأقل 10 أحرف).")
                .MaximumLength(4000).WithMessage("وصف المشروع طويل جداً (الحد الأقصى 4000 حرف).");

            RuleFor(x => x.TeamMemberIds)
                .Must(ids => ids.Distinct().Count() == ids.Count)
                .WithMessage("يوجد تكرار في قائمة أعضاء الفريق.");
        }
    }
}
