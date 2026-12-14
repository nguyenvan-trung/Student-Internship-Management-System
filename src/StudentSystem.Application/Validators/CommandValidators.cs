using FluentValidation;
using StudentSystem.Application.Services.Applications;
using StudentSystem.Application.Services.Evaluations;
using StudentSystem.Application.Services.InternshipPeriods;
using StudentSystem.Application.Services.Opportunities;
using StudentSystem.Application.Services.Users;

namespace StudentSystem.Application.Validators;

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6).MaximumLength(100);
        RuleFor(x => x.Role).IsInEnum();
    }
}

public sealed class CreatePeriodCommandValidator : AbstractValidator<CreatePeriodCommand>
{
    public CreatePeriodCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.StartDateUtc).LessThan(x => x.EndDateUtc)
            .WithMessage("Ngày bắt đầu phải nhỏ hơn ngày kết thúc.");
        RuleFor(x => x.ApplicationDeadlineUtc).LessThanOrEqualTo(x => x.EndDateUtc)
            .WithMessage("Hạn nộp hồ sơ không được lớn hơn ngày kết thúc.");
        RuleFor(x => x.MaxApplicationsPerStudent).GreaterThanOrEqualTo(1);
    }
}

public sealed class CreateOpportunityCommandValidator : AbstractValidator<CreateOpportunityCommand>
{
    public CreateOpportunityCommandValidator()
    {
        RuleFor(x => x.PeriodId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Organization).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Quota).GreaterThan(0);
    }
}

public sealed class CreateApplicationCommandValidator : AbstractValidator<CreateApplicationCommand>
{
    public CreateApplicationCommandValidator()
    {
        RuleFor(x => x.OpportunityId).NotEmpty();
        RuleFor(x => x.CoverLetter).MaximumLength(4000);
    }
}

public sealed class ReviewApplicationCommandValidator : AbstractValidator<ReviewApplicationCommand>
{
    public ReviewApplicationCommandValidator()
    {
        RuleFor(x => x.Decision).IsInEnum();
        RuleFor(x => x.Reason)
            .NotEmpty()
            .When(x => x.Decision == ReviewDecision.Reject)
            .WithMessage("Từ chối hồ sơ bắt buộc phải có lý do.");
    }
}

public sealed class UpsertEvaluationCommandValidator : AbstractValidator<UpsertEvaluationCommand>
{
    public UpsertEvaluationCommandValidator()
    {
        RuleFor(x => x.AttitudeScore).InclusiveBetween(0.0m, 10.0m);
        RuleFor(x => x.TechnicalScore).InclusiveBetween(0.0m, 10.0m);
        RuleFor(x => x.ReportingScore).InclusiveBetween(0.0m, 10.0m);
        RuleFor(x => x.Comments).NotEmpty().MinimumLength(10).MaximumLength(4000);
    }
}
