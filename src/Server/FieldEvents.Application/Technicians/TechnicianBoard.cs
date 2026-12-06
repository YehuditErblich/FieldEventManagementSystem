namespace FieldEvents.Application.Technicians;

/// <summary>Skeleton - see docs/architecture.md. Connection state comes from <c>IConnectionTracker</c>.</summary>
public sealed class TechnicianBoard : ITechnicianBoard
{
    public Task<IReadOnlyList<TechnicianStatusResponse>> ListAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException("The technician board is a skeleton - see docs/architecture.md.");
}
