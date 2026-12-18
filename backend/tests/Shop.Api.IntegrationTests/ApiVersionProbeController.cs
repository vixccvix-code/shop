using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// Test-only controller. It exists to prove the T004b route convention without shipping a
/// placeholder endpoint in the API: the template is the one every real controller must use.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/version-probe")]
public sealed class ApiVersionProbeController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { version = "v1" });
}
