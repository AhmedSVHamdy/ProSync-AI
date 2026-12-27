using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Core.Domain.Features.Projects.Commands.Create_PullRequest
{
    public class AttachPullRequestCommandValidator : AbstractValidator<AttachPullRequestCommand>
    {
        private static readonly Regex GitHubPrRegex = new(
             @"^https://github\.com/[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+/pull/\d+/?$",
             RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public AttachPullRequestCommandValidator()
        {
            RuleFor(x => x.PullRequestUrl)
                .NotEmpty().WithMessage("رابط الـ Pull Request مطلوب.")
                .Must(url => GitHubPrRegex.IsMatch(url.Trim()))
                .WithMessage("يجب إدخال رابط Pull Request صحيح على GitHub (مثال: https://github.com/org/repo/pull/12).");
        }
    }
}
