using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Projects.Commands.UpdateProject
{
    public class UpdateProjectCommandValidator : AbstractValidator<UpdateProjectCommand>
    {
        public UpdateProjectCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
            RuleFor(x => x.Status).IsInEnum();

            RuleFor(x => x.RepositoryUrl)
                .MaximumLength(500)
                .Must(BeValidHttpUrl)
                .When(x => !string.IsNullOrWhiteSpace(x.RepositoryUrl))
                .WithMessage("رابط المستودع يجب أن يكون رابطاً صحيحاً يبدأ بـ http أو https.");
        }
        private static bool BeValidHttpUrl(string? url)
           => Uri.TryCreate(url, UriKind.Absolute, out var uri)
              && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
