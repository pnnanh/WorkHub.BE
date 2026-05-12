using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Application;
using SharedKernel.Domain.Enums;
using Tasks.Domain.Repositories;
using SharedKernel.Interfaces;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace Tasks.Application.Commands.CreateTask;

internal sealed class CreateTaskCommandHandler : ICommandHandler<CreateTaskCommand, Result<Guid>>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _organizationMembershipIntegrationService;
    private readonly ITasksUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CreateTaskCommandHandler(
        ITaskRepository taskRepository,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService organizationMembershipIntegrationService,
        ITasksUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _taskRepository = taskRepository;
        _currentUserService = currentUserService;
        _organizationMembershipIntegrationService = organizationMembershipIntegrationService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<Guid>> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
    {
        // Check for duplicate title in organization
        var exists = await _taskRepository.ExistsByTitleAsync(request.OrganizationId, request.Title, cancellationToken);
        if (exists)
        {
            return Result<Guid>.Failure(
                Error.Validation(ErrorCodes.TaskTitleAlreadyExists, "A task with this title already exists in the organization"));
        }

        if (_currentUserService.UserId is not { } currentUserId)
            return Result<Guid>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var organizationExists = await _organizationMembershipIntegrationService.OrganizationExistsAsync(
            request.OrganizationId,
            cancellationToken);
        if (!organizationExists)
            return Result<Guid>.Failure(Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));

        var isMember = await _organizationMembershipIntegrationService.IsUserMemberOfOrganizationAsync(
            request.OrganizationId,
            currentUserId,
            cancellationToken);
        if (!isMember)
            return Result<Guid>.Failure(Error.Forbidden(ErrorCodes.OrganizationNotAuthorized, "User is not a member of this organization"));

        var taskResult = TaskAggregate.Create(
            request.OrganizationId,
            request.TeamId,
            request.Title,
            request.Description,
            request.Priority,
            currentUserId,
            request.DueDate,
            _dateTimeProvider.UtcNow);

        if (taskResult.IsFailure)
            return Result<Guid>.Failure(taskResult.Error);

        if (request.AssigneeId.HasValue && request.AssigneeId.Value != currentUserId)
        {
            var assignResult = taskResult.Value.Assign(request.AssigneeId.Value, currentUserId);
            if (assignResult.IsFailure)
                return Result<Guid>.Failure(assignResult.Error);
        }

        await _taskRepository.AddAsync(taskResult.Value, cancellationToken);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Result<Guid>.Failure(
                Error.Conflict(ErrorCodes.TaskTitleAlreadyExists, "A task with this title already exists in the organization"));
        }

        return Result<Guid>.Success(taskResult.Value.Id.Value);
    }
}
