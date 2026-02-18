using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using System.Reflection.Metadata.Ecma335;

namespace RupeeWise.Server.Controllers
{
    [ApiController]
    [Route("controller")]
    public class CashController(ICashCommands cashCommands, ICashQueries cashQueries) : Controller
    {
        [HttpPost]
        [Route("AddCash")]
        public async Task<IActionResult> AddCash([FromBody] CashInfo cashInfo)
        {
            await cashCommands.AddCashAsync(cashInfo);
            return Ok();
        }

        [HttpGet]
        [Route("GetCashInfo")]
        public async Task<IActionResult> GetCashInfo()
        {
            List<CashInfo> cashInfos = await cashQueries.GetCashInfoAsync();
            return Ok(cashInfos);
        }

        [HttpDelete]
        [Route("DeleteCashInfo")]
        public async Task<IActionResult> DeleteCashInfo([FromQuery] int cashId)
        {
            await cashCommands.DeleteCashInfoAsync(cashId);
            return Ok();
        }
    }
}
