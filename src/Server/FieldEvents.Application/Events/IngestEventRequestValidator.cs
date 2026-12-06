using FieldEvents.Contracts.Events;
using FluentValidation;

namespace FieldEvents.Application.Events;

public sealed class IngestEventRequestValidator : AbstractValidator<IngestEventRequest>
{
    public IngestEventRequestValidator()
    {
        RuleFor(r => r.EventId).NotEmpty();
        RuleFor(r => r.SourceId).NotEmpty().MaximumLength(EventFieldLimits.SourceId);
        RuleFor(r => r.SourceEventId).NotEmpty().MaximumLength(EventFieldLimits.SourceEventId);
        RuleFor(r => r.Title).NotEmpty().MaximumLength(EventFieldLimits.Title);
        RuleFor(r => r.Description).MaximumLength(EventFieldLimits.Description);
        RuleFor(r => r.Location).NotEmpty().MaximumLength(EventFieldLimits.Location);
        RuleFor(r => r.ReceivedAt).NotEmpty();
    }
}
