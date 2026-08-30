using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>
/// Authentication endpoints. P1.4: <c>POST /api/auth/login</c> + <c>POST /api/auth/refresh</c>.
/// Both return an access + refresh token pair on success; bad credentials
/// surface as 401 via the global exception handler.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ISender _sender;

    public AuthController(ISender sender) => _sender = sender;

    /// <summary>Authenticate with email + password. Returns access + refresh tokens.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResultDto>> Login(
        [FromBody] LoginRequestDto body,
        CancellationToken ct)
        => Ok(await _sender.Send(new LoginCommand(body.Email, body.Password), ct));

    /// <summary>Exchange a refresh token for a new access + refresh pair.</summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(LoginResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResultDto>> Refresh(
        [FromBody] RefreshTokenRequestDto body,
        CancellationToken ct)
        => Ok(await _sender.Send(new RefreshTokenCommand(body.RefreshToken), ct));
}