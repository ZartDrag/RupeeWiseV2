using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Controllers
{
    [ApiController]
    [Route("controller")]
    public class CashController(ICashCommands cashCommands) : Controller
    {
        [HttpPost]
        [Route("AddCash")]
        public async Task<IActionResult> AddCash([FromBody] CashInfo cashInfo)
        {
            await cashCommands.AddCashAsync(cashInfo);
            return Ok();
        }
        
    }
}
