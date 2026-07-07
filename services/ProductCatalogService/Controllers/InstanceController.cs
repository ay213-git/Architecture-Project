using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

namespace ProductCatalogService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InstanceController : ControllerBase
{
    [HttpGet("whoami")] 
    public IActionResult WhoAmI()
    {
        var container = System.Environment.GetEnvironmentVariable("HOSTNAME") ?? "unknown";
        Response.Headers.Add("X-Instance-Id", container);
        return Ok(new { instance = container });
    }
}
