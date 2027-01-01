using MotoManualAI.Models;

namespace MotoManualAI.Services;

public interface IManualService
{
    Task<ManualIndexResponse> IndexAsync(
        ManualIndexRequest request,
        CancellationToken cancellationToken);
}
