using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.PositionDelegations.Commands;

public sealed record UpdatePositionDelegationCommand(
    string RefId,
    string DelegationType,
    DateTimeOffset ValidFrom,
    DateTimeOffset ValidTo,
    string? DocumentTypeScope = null,
    string? Reason = null) : IRequest<string>;