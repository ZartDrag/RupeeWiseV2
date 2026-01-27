using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class BankController(IBankCommands bankCommands, IBankQueries bankQueries, ILogger<BankController> logger) : Controller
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

        [HttpGet]
        [Route("GetAllBanksInfo")]
        public async Task<IActionResult> GetAllBanksInfo()
        {
            logger.LogInformation("GetAllBanksInfo called");
            List<BankInfo> banks = await bankQueries.GetAllBanksInfoAsync();
            logger.LogInformation("GetAllBanksInfo returning {Count} entries", banks?.Count ?? 0);
            return Ok(banks);
        }

        [HttpGet]
        [Route("GetBankInfo")]
        public async Task<IActionResult> GetBankInfo([FromQuery] string AccountNumber)
        {
            logger.LogInformation("GetBankInfo called");
            BankInfo? bank = await bankQueries.GetBankInfoAsync(AccountNumber);
            logger.LogInformation("GetBankInfo returning {@bank}", bank);
            return Ok(bank);
        }


    }
}
