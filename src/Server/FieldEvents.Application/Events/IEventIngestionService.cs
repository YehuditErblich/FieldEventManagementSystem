using FieldEvents.Contracts.Events;

namespace FieldEvents.Application.Events;

public interface IEventIngestionService
{
    Task<IngestResult> IngestAsync(IngestEventRequest request, CancellationToken cancellationToken);
}
