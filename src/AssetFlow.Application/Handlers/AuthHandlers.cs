using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Login by email + password. Delegates credential check + token issuance
/// to <see cref="IAuthTokenIssuer"/> so the Application layer doesn't
/// reference ASP.NET Core Identity types.
/// </summary>
public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResultDto>
{
    private readonly IAuthTokenIssuer _issuer;

    public LoginCommandHandler(IAuthTokenIssuer issuer) => _issuer = issuer;

    public Task<LoginResultDto> Handle(LoginCommand request, CancellationToken cancellationToken)
        => _issuer.AuthenticateAsync(request.Email, request.Password, cancellationToken);
}

/// <summary>
/// Exchange a refresh token for a new access + refresh pair. Delegates
/// lookup + issuance to <see cref="IAuthTokenIssuer"/>.
/// </summary>
public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, LoginResultDto>
{
    private readonly IAuthTokenIssuer _issuer;

    public RefreshTokenCommandHandler(IAuthTokenIssuer issuer) => _issuer = issuer;

    public Task<LoginResultDto> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
        => _issuer.RefreshAsync(request.RefreshToken, cancellationToken);
}