using Microsoft.AspNetCore.Mvc;

namespace GFits.StylistAgent.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { status = "GFits API is running!" });
    }
}
