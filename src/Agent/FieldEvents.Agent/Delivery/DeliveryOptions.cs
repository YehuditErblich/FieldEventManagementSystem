using System.ComponentModel.DataAnnotations;

namespace FieldEvents.Agent.Delivery;

public sealed class DeliveryOptions
{
    public const string SectionName = "Delivery";

    [Required]
    public Uri ServerBaseUrl { get; init; } = null!;

    [Range(1, 1000)]
    public int BatchSize { get; init; } = 20;

    public TimeSpan PollInterval { get; init; } = TimeSpan.FromSeconds(2);

    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(10);
}
