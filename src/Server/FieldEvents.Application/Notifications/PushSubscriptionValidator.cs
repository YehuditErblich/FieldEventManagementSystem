using FluentValidation;

namespace FieldEvents.Application.Notifications;

public sealed class PushSubscriptionValidator : AbstractValidator<PushSubscription>
{
    public const int EndpointMaxLength = 800;

    /// <summary>Browsers send a 65-byte p256dh and a 16-byte auth key, both base64url; this leaves room without allowing junk.</summary>
    public const int KeyMaxLength = 100;

    public PushSubscriptionValidator()
    {
        RuleFor(s => s.Endpoint)
            .NotEmpty()
            .MaximumLength(EndpointMaxLength)
            .Must(endpoint => Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
            .WithMessage("כתובת ה-Endpoint חייבת להיות כתובת HTTPS מלאה.");
        RuleFor(s => s.P256dh).NotEmpty().MaximumLength(KeyMaxLength);
        RuleFor(s => s.Auth).NotEmpty().MaximumLength(KeyMaxLength);
    }
}
