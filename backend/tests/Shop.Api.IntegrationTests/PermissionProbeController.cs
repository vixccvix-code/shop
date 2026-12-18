using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Shop.Api.IntegrationTests;

/// <summary>Test-only controller proving that a permission policy is enforced on a real route.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/permission-probe")]
public sealed class PermissionProbeController : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = "products.read")]
    public IActionResult Get() => Ok(new { ok = true });
}
