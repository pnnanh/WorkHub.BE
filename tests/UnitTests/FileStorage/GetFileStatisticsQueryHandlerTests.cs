using BuildingBlocks.Results;
using FileStorage.Application.Queries.GetFileStatistics;
using FileStorage.Application.ReadStores;
using FluentAssertions;
using NSubstitute;
using SharedKernel.Interfaces;

namespace UnitTests.FileStorage;

public class GetFileStatisticsQueryHandlerTests
{
    [Fact(DisplayName = "FILE-P1-01 Get statistics should fail when user is not authenticated")]
    public async Task Handle_ShouldFail_WhenUnauthenticated()
    {
        var readStore = Substitute.For<IFileStorageReadStore>();
        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns((Guid?)null);

        var handler = new GetFileStatisticsQueryHandler(readStore, currentUserService);

        var result = await handler.Handle(new GetFileStatisticsQuery(Guid.NewGuid()), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.UserNotAuthenticated);
        await readStore.DidNotReceive().GetStatisticsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "FILE-P1-02 Get statistics should return read-store result for current user")]
    public async Task Handle_ShouldReturnStatistics_ForCurrentUser()
    {
        var currentUserId = Guid.NewGuid();

        var readStore = Substitute.For<IFileStorageReadStore>();
        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns(currentUserId);

        var expected = new FileStatisticsDto(
            TotalFiles: 12,
            TotalStorageUsedBytes: 25_165_824,
            TotalStorageUsedFormatted: "24.00 MB",
            FilesUploadedToday: 2,
            FilesByType: new Dictionary<string, int>
            {
                ["image/png"] = 5,
                ["application/pdf"] = 7
            });

        readStore.GetStatisticsAsync(currentUserId, Arg.Any<CancellationToken>())
            .Returns(expected);

        var handler = new GetFileStatisticsQueryHandler(readStore, currentUserService);

        var result = await handler.Handle(new GetFileStatisticsQuery(Guid.NewGuid()), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalFiles.Should().Be(12);
        result.Value.FilesByType["application/pdf"].Should().Be(7);
    }
}
