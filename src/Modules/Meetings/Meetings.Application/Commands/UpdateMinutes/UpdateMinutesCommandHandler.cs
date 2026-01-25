using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Meetings.Application.Commands.UpdateMinutes;

internal sealed class UpdateMinutesCommandHandler : ICommandHandler<UpdateMinutesCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateMinutesCommandHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateMinutesCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound("Meeting.NotFound", "Meeting not found"));

        var updateResult = meeting.UpdateMinutes(currentUserId, request.Content);
        if (updateResult.IsFailure)
            return updateResult;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
