using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace FileStorage.Application.Queries.GetFileStatistics;

public sealed class GetFileStatisticsQueryHandler : IQueryHandler<GetFileStatisticsQuery, Result<FileStatisticsDto>>
{
    public Task<Result<FileStatisticsDto>> Handle(GetFileStatisticsQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result<FileStatisticsDto>.Failure(
                Error.Validation(
                    ErrorCodes.FeatureNotImplemented,
                    "File statistics are not implemented yet")));
    }
}
