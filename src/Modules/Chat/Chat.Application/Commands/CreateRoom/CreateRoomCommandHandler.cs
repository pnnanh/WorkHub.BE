using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using ChatRoomAggregate = Chat.Domain.Aggregates.ChatRoom;

namespace Chat.Application.Commands.CreateRoom;

internal sealed class CreateRoomCommandHandler : ICommandHandler<CreateRoomCommand, Result<Guid>>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IChatUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IOrganizationContext _organizationContext;

    public CreateRoomCommandHandler(
        IChatRoomRepository chatRoomRepository,
        ICurrentUserService currentUserService,
        IChatUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IOrganizationContext organizationContext)
    {
        _chatRoomRepository = chatRoomRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _organizationContext = organizationContext;
    }

    public async Task<Result<Guid>> Handle(CreateRoomCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<Guid>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        // Check if direct room already exists
        if (request.Type == SharedKernel.Domain.Enums.ChatRoomType.Direct && request.MemberIds.Count == 2)
        {
            var existingRoom = await _chatRoomRepository.GetDirectRoomAsync(
                request.MemberIds[0],
                request.MemberIds[1],
                cancellationToken);

            if (existingRoom != null)
                return Result<Guid>.Success(existingRoom.Id.Value);
        }

        var roomResult = ChatRoomAggregate.Create(
            request.Name,
            request.Type,
            currentUserId,
            request.MemberIds,
            _organizationContext.OrganizationId ?? Guid.Empty,
            _dateTimeProvider.UtcNow);

        if (roomResult.IsFailure)
            return Result<Guid>.Failure(roomResult.Error);

        await _chatRoomRepository.AddAsync(roomResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(roomResult.Value.Id.Value);
    }
}
