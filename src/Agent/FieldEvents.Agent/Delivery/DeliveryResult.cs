namespace FieldEvents.Agent.Delivery;

public enum DeliveryResult
{
    /// <summary>The Server stored the event, or already had it.</summary>
    Delivered,

    /// <summary>The Server could not be reached or failed temporarily; try again later.</summary>
    Transient,

    /// <summary>The Server rejected the event; retrying the same request cannot succeed.</summary>
    Permanent,
}
