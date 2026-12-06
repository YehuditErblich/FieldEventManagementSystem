namespace FieldEvents.Application.Technicians;

/// <summary>The dispatcher dashboard: every technician, whether connected now, and how many active events they hold.</summary>
public interface ITechnicianBoard
{
    Task<IReadOnlyList<TechnicianStatusResponse>> ListAsync(CancellationToken cancellationToken);
}
