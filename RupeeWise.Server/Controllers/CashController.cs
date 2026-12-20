using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Controllers
{
    [Authorize(Policy = "RequireRupeeWise")]
    [ApiController]
    [Route("api/[controller]")]
    public class CashController(ICashCommands cashCommands, ICashQueries cashQueries) : Controller
    {
        [HttpPost]
        [Route("AddCashInfo")]
        public async Task<IActionResult> AddCashInfo([FromBody] CashInfo cashInfo)
        {
            int cashId = await cashCommands.AddCashInfoAsync(cashInfo);
            return Ok(cashId);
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

        [HttpPost]
        [Route("AddCash")]
        public async Task<IActionResult> AddCash(CashRequest cashRequest)
        {
            double updatedCash = await cashCommands.AddCashAsync(cashRequest);
            return Ok(updatedCash);
        }

        [HttpPost]
        [Route("DeductCash")]
        public async Task<IActionResult> DeductCash(CashRequest cashRequest)
        {
            double updatedCash = await cashCommands.DeductCashAsync(cashRequest);
            return Ok(updatedCash);
        }

    }
}
