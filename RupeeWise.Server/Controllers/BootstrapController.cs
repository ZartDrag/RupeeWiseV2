using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Controllers
{
    [Authorize(Policy = "RequireRupeeWise")]
    [ApiController]
    [Route("api/bootstrap")]
    public class BootstrapController(IBootstrapCommands bootstrapCommands, ILogger<BootstrapController> logger) : Controller
    {
        [HttpPost]
        public async Task<IActionResult> Bootstrap()
        {
            logger.LogInformation("Bootstrap called");
            await bootstrapCommands.BootstrapAsync();
            logger.LogInformation("Bootstrap completed");
            return Ok();
        }
    }
}
