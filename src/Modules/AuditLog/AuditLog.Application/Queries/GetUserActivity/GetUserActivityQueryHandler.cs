using AuditLog.Application.DTOs;
using AuditLog.Application.ReadStores;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;

namespace AuditLog.Application.Queries.GetUserActivity;

internal sealed class GetUserActivityQueryHandler
    : IQueryHandler<GetUserActivityQuery, Result<List<AuditLogDto>>>
{
    private readonly IAuditLogReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public GetUserActivityQueryHandler(
        IAuditLogReadStore readStore,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<AuditLogDto>>> Handle(
        GetUserActivityQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<AuditLogDto>>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (request.UserId != currentUserId)
            return Result<List<AuditLogDto>>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "You can only view your own activity log"));

        var dtos = await _readStore.GetByUserAsync(
            request.UserId,
            request.StartDate,
            request.EndDate,
            request.PageSize,
            request.PageNumber,
            cancellationToken);

        return Result<List<AuditLogDto>>.Success(dtos);
    }
}
