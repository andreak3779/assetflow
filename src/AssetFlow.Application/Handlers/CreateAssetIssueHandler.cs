using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Interfaces;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Files a new <see cref="Domain.Entities.AssetIssue"/> against an asset.
/// The issue starts in <c>Open</c> status and can transition through
/// <c>InProgress</c> -> <c>Resolved</c> -> <c>Closed</c> via
/// <see cref="UpdateIssueStatusHandler"/>.
/// </summary>
public class CreateAssetIssueHandler : IRequestHandler<CreateAssetIssueCommand, Guid>
{
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;
    private readonly IUserContext _userContext;

    public CreateAssetIssueHandler(
        IUnitOfWork uow,
        IDateTimeProvider clock,
        IUserContext userContext)
    {
        _uow = uow;
        _clock = clock;
        _userContext = userContext;
    }

    public async Task<Guid> Handle(CreateAssetIssueCommand request, CancellationToken cancellationToken)
    {
        var assetExists = await _uow.Assets.GetByIdAsync(request.AssetId, cancellationToken);
        if (assetExists is null)
            throw new KeyNotFoundException($"Asset {request.AssetId} not found.");

        // P1.5 / P3.7: the reporter is NOT client-supplied. It is derived
        // from the authenticated caller's linked Employee row via the
        // ApplicationUser.EmployeeId -> Employee.Id bridge (the same
        // lookup GetMyAssignmentsHandler and GetDashboardSummaryHandler
        // use). Accepting a reporter id on the wire let any
        // authenticated user file an issue impersonating another
        // employee.
        //
        // The FK guard below is now a 403 rather than a 404: the caller
        // is authenticated but their Identity account isn't linked to an
        // Employee row, so the request cannot be attributed. That is an
        // authorization failure, not a missing resource.
        var callerUserId = _userContext.RequireUserId();
        var reporter = await _uow.Employees
            .GetByUserIdAsync(callerUserId, cancellationToken);
        if (reporter is null)
            throw new UnauthorizedAccessException(
                "The authenticated account is not linked to an Employee record, " +
                "so issues cannot be filed. Contact an administrator.");

        var issue = AssetIssue.Create(
            request.AssetId,
            reporter.Id,
            request.Title,
            request.Description,
            request.Priority,
            _clock);

        await _uow.AssetIssues.AddAsync(issue, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return issue.Id;
    }
}