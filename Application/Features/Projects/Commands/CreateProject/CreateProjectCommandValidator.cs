using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Projects.Commands.CreateProject
{
    public class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
    {
        public CreateProjectCommandValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("اسم المشروع مطلوب.")
                .MaximumLength(150);
            RuleFor(x => x.RepositoryUrl)
          .Must(url => string.IsNullOrWhiteSpace(url) ||
                       (Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) &&
                        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) &&
                        uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)))
          .WithMessage("رابط مستودع GitHub يجب أن يبدأ بـ https://github.com/ أو http://github.com/.");
        }
    }
}
