using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Queries.SearchMessages;

public sealed record SearchMessagesQuery(
    Guid RoomId,
    string SearchTerm,
    int PageSize,
    int PageNumber
) : IQuery<Result<SearchMessagesResult>>;

public sealed record SearchMessagesResult(
    List<SearchMessageDto> Messages,
    int TotalCount,
    int PageNumber,
    int PageSize
);

public sealed record SearchMessageDto(
    Guid MessageId,
    Guid SenderId,
    string SenderName,
    string Content,
    DateTime SentAt
);
