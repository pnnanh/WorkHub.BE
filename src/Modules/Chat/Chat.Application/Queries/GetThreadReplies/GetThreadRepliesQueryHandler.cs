using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.Queries.GetHistory;
using Chat.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Chat.Application.Queries.GetThreadReplies;

internal sealed class GetThreadRepliesQueryHandler
    : IQueryHandler<GetThreadRepliesQuery, Result<List<MessageDto>>>
{
    private readonly IChatReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public GetThreadRepliesQueryHandler(
        IChatReadStore readStore,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<MessageDto>>> Handle(
        GetThreadRepliesQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<MessageDto>>.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var replies = await _readStore.GetThreadRepliesAsync(
            request.RoomId,
            request.ParentMessageId,
            request.PageSize,
            request.BeforeMessageId,
            cancellationToken);

        return Result<List<MessageDto>>.Success(replies);
    }
}
