using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SocialWorld.IntegrationTests;

// Loaded only by ApiTestFactory through an MVC ApplicationPart; never part of the API assembly.
[ApiController]
[Route("__tests/api-contract")]
public sealed class ApiContractController : ControllerBase
{
    [HttpGet("authenticated")]
    public IActionResult Authenticated() => Ok(new
    {
        subject = User.FindFirstValue("sub"),
        role = User.FindFirstValue("role"),
        mappedNameIdentifier = User.FindFirstValue(ClaimTypes.NameIdentifier)
    });

    [HttpGet("admin")]
    [Authorize(Policy = "AdminOnly")]
    public IActionResult Admin() => Ok(new { subject = User.FindFirstValue("sub") });

    [HttpPost("validation")]
    [AllowAnonymous]
    public IActionResult Validation([FromBody] ApiRequiredRequest request) => Ok(new { request.Name });

    [HttpPost("throw")]
    [AllowAnonymous]
    public IActionResult Throw([FromBody] ApiExceptionRequest request) =>
        throw new InvalidOperationException(ApiCanaries.Exception);
}

public sealed class ApiRequiredRequest
{
    [Required(ErrorMessage = ApiCanaries.Validation)]
    public string? Name { get; init; }
}

public sealed class ApiExceptionRequest
{
    public string? Secret { get; init; }
}
