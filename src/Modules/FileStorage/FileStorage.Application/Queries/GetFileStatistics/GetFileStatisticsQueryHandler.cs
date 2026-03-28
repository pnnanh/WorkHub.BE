using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace FileStorage.Application.Queries.GetFileStatistics;

public sealed class GetFileStatisticsQueryHandler : IQueryHandler<GetFileStatisticsQuery, Result<FileStatisticsDto>>
{
    public Task<Result<FileStatisticsDto>> Handle(GetFileStatisticsQuery request, CancellationToken cancellationToken)
    {
        // Placeholder: Would query file statistics from database
        var stats = new FileStatisticsDto(
            TotalFiles: 0,
            TotalStorageUsedBytes: 0,
            TotalStorageUsedFormatted: "0 MB",
            FilesUploadedToday: 0,
            FilesByType: new Dictionary<string, int>()
        );

        return Task.FromResult(Result<FileStatisticsDto>.Success(stats));
    }
}
