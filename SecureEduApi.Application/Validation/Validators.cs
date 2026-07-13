using FluentValidation;
using SecureEduApi.Application.DTOs;

namespace SecureEduApi.Application.Validation;

public sealed class IssuePlaybackTokenRequestValidator : AbstractValidator<IssuePlaybackTokenRequest>
{
    private static readonly string[] AllowedEntitlementSources =
        { "tutor_lms", "woocommerce", "tutor_lms_and_woocommerce", "manual" };

    public IssuePlaybackTokenRequestValidator()
    {
        RuleFor(x => x.SiteKey).NotEmpty().MaximumLength(128);
        RuleFor(x => x.WordPressUserId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.TutorLessonId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.TutorCourseId).MaximumLength(128).When(x => x.TutorCourseId is not null);
        RuleFor(x => x.Entitlement).NotNull();
        RuleFor(x => x.Entitlement.Source).NotEmpty().Must(x => AllowedEntitlementSources.Contains(x))
            .WithMessage("Entitlement source is not recognized.");
        RuleFor(x => x.Entitlement.CheckedAt).Must(x => x != default && x <= DateTime.UtcNow.AddMinutes(5))
            .WithMessage("Entitlement checkedAt must be a valid UTC timestamp not in the future.");
    }
}

public sealed class InitializePlaybackRequestValidator : AbstractValidator<InitializePlaybackRequest>
{
    public InitializePlaybackRequestValidator()
    {
        RuleFor(x => x.Device).NotNull();
        RuleFor(x => x.Device.ExternalDeviceId).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Device.FingerprintHash).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Device.Platform).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Device.PlayerVersion).NotEmpty().MaximumLength(64);
    }
}

public sealed class HeartbeatRequestValidator : AbstractValidator<HeartbeatRequest>
{
    public HeartbeatRequestValidator()
    {
        RuleFor(x => x.PositionSeconds).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ReportedAt).Must(x => x != default);
    }
}

public sealed class CreateLessonMappingRequestValidator : AbstractValidator<CreateLessonMappingRequest>
{
    public CreateLessonMappingRequestValidator()
    {
        RuleFor(x => x.SiteKey).NotEmpty().MaximumLength(128);
        RuleFor(x => x.TutorLessonId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.VideoSourceId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.MaxConcurrentSessions).GreaterThan(0).When(x => x.MaxConcurrentSessions is not null);
    }
}

public sealed class UpdateLessonMappingRequestValidator : AbstractValidator<UpdateLessonMappingRequest>
{
    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
        { "Pending", "Active", "Disabled", "Archived" };

    public UpdateLessonMappingRequestValidator()
    {
        RuleFor(x => x.MappingStatus).Must(x => x is null || AllowedStatuses.Contains(x))
            .WithMessage("MappingStatus must be an approved value.");
        RuleFor(x => x.MaxConcurrentSessions).GreaterThan(0).When(x => x.MaxConcurrentSessions is not null);
    }
}

public sealed class RegisterPluginSiteRequestValidator : AbstractValidator<RegisterPluginSiteRequest>
{
    public RegisterPluginSiteRequestValidator()
    {
        RuleFor(x => x.SiteKey).NotEmpty().MaximumLength(128);
        RuleFor(x => x.SiteUrl).NotEmpty().MaximumLength(512);
        RuleFor(x => x.PluginVersion).NotEmpty().MaximumLength(64);
    }
}

public sealed class PluginCompatibilityRequestValidator : AbstractValidator<PluginCompatibilityRequest>
{
    public PluginCompatibilityRequestValidator()
    {
        RuleFor(x => x.SiteKey).NotEmpty().MaximumLength(128);
        RuleFor(x => x.PluginVersion).NotEmpty().MaximumLength(64);
    }
}

public sealed class UpdateConfigurationRequestValidator : AbstractValidator<UpdateConfigurationRequest>
{
    public UpdateConfigurationRequestValidator()
    {
        RuleFor(x => x).Must(x => x.Value is not null || x.IsActive is not null)
            .WithMessage("At least one of value or isActive must be provided.");
    }
}
