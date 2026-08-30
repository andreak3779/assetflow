using AssetFlow.Application.Dtos;
using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Login by email + password. Returns <see cref="LoginResultDto"/> on
/// success; throws <see cref="System.Security.Authentication.AuthenticationException"/>
/// on bad credentials (mapped to 401 by the global exception handler).
/// </summary>
public sealed record LoginCommand(string Email, string Password) : IRequest<LoginResultDto>;

/// <summary>
/// Exchange a refresh token for a new access + refresh pair. The old
/// refresh token is invalidated; if the supplied token is unknown,
/// expired, or already used, throws
/// <see cref="System.Security.Authentication.AuthenticationException"/>.
/// </summary>
public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<LoginResultDto>;