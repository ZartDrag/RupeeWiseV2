using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class BankController(IBankCommands bankCommands, ILogger<BankController> logger) : Controller
    {
        [HttpPost]
        [Route("AddUpdateBankInfo")]
        public async Task<IActionResult> AddUpdateBankInfo(BankInfo bankDetails)
        {
            logger.LogInformation("AddUpdateBankInfo called with {@BankInfo}", bankDetails);
            await bankCommands.AddUpdateBankInfoAsync(bankDetails);
            logger.LogInformation("AddUpdateBankInfo completed. {@BankInfo}", bankDetails);
            return Ok();
        }
    }
}
