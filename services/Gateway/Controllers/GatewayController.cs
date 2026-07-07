using Microsoft.AspNetCore.Mvc;

namespace Gateway.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GatewayController : ControllerBase
{
    private readonly ILogger<GatewayController> _logger;

    public GatewayController(ILogger<GatewayController> logger)
    {
        _logger = logger;
    }

    [HttpGet("status")]
    public IActionResult GetStatus()
    {
        return Ok(new
        {
            gateway = "API Gateway",
            status = "Running",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            services = new[]
            {
                new { name = "IdentityService", url = "http://localhost:5101" },
                new { name = "UserAuthService", url = "http://localhost:5108" }
            }
        });
    }

    [HttpGet("routes")]
    public IActionResult GetRoutes()
    {
        var routes = new object[]
        {
            new { upstream = "/api/auth/**", downstream = "identity-service", requiresAuth = false },
            new { upstream = "/api/users/**", downstream = "userauth-service", requiresAuth = true },
            new { upstream = "/api/catalog/**", downstream = "product-catalog-proxy", requiresAuth = true }
        };

        return Ok(new { routes, timestamp = DateTime.UtcNow });
    }

    [HttpGet("health")]
    public IActionResult GetHealth()
    {
        var health = new { status = "Healthy", timestamp = DateTime.UtcNow };
        return Ok(health);
    }

    [HttpGet("examples")]
    public IActionResult GetExamples()
    {
        return Ok(new { message = "Use /api/auth/login to get a token, then Authorize in Swagger" });
    }
}
