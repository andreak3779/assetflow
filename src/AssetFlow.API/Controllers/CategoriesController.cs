using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetFlow.API.Controllers;

/// <summary>Read-only category lookup. P0 ships GET-only; write endpoints land with the Category management UI (P5).</summary>
[ApiController]
[Route("api/categories")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public class CategoriesController : ControllerBase
{
    private readonly ISender _sender;
    public CategoriesController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> List(CancellationToken ct)
        => Ok(await _sender.Send(new GetAllCategoriesQuery(), ct));
}
