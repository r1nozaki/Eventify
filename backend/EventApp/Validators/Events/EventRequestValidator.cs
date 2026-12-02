using EventApp.DTOs.Events;
using FluentValidation;

namespace EventApp.Validators.Events;

public class EventRequestValidator : AbstractValidator<EventRequest>
{
    private static readonly string[] CategoryValues = ["conference", "meetup", "workshop", "webinar", "hackathon"];
    private static readonly string[] FormatValues = ["online", "offline", "hybrid"];

    public EventRequestValidator()
    {
        RuleFor(x => x.MeetingUrl).MaximumLength(2000)
            .Must(x => x == null || (Uri.TryCreate(x, UriKind.Absolute, out var uri) && uri.Scheme == "https"));
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Date).Must(date => date.Kind != DateTimeKind.Unspecified && date.ToUniversalTime() > DateTime.UtcNow.AddMinutes(-30))
            .WithMessage("Use an ISO 8601 date with a timezone, no more than 30 minutes in the past.");
        RuleFor(x => x.Capacity).GreaterThan(0).LessThanOrEqualTo(100_000);

        RuleFor(x => x.Category)
            .Must(x => string.IsNullOrWhiteSpace(x) || CategoryValues.Contains(x.Trim().ToLowerInvariant()))
            .WithMessage("Invalid category.");

        RuleFor(x => x.Format)
            .Must(x => string.IsNullOrWhiteSpace(x) || FormatValues.Contains(x.Trim().ToLowerInvariant()))
            .WithMessage("Invalid format.");
    }
}
