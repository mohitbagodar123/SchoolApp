using School.Messaging.Contracts.DTOs;
using School.SharedKernel.Primitives;

namespace School.Messaging.Contracts;

public interface IConcernSyncService
{
    Task<Result<ConcernDetailDto>> SubmitOfflineConcernAsync(
        CreateConcernRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ConcernSlaSummaryDto> ProcessConcernSlaAsync(
        CancellationToken cancellationToken = default);
}
