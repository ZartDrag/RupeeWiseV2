using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using static RupeeWise.Server.DTO.BankRequests;

namespace RupeeWise.Server.Controllers
{
    [Authorize(Policy = "RequireRupeeWise")]
    [ApiController]
    [Route("api/[controller]")]
    public class BankController(IBankCommands bankCommands, IBankQueries bankQueries, ILogger<BankController> logger) : Controller
    {
        [HttpPost]
        [Route("AddUpdateBankInfo")]
        public async Task<IActionResult> AddUpdateBankInfo([FromBody] BankInfo bankDetails)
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
        public async Task<IActionResult> GetBankInfo([FromQuery] string accountNumber)
        {
            logger.LogInformation("GetBankInfo called with {AccountNumber}", accountNumber);
            BankInfo bank = await bankQueries.GetBankInfoAsync(accountNumber);
            logger.LogInformation("GetBankInfo returning {@BankInfo}", bank);
            return Ok(bank);
        }

        [HttpPost]
        [Route("DepositBankAmount")]
        public async Task<IActionResult> DepositBankAmount([FromBody] AccountAmountRequest accountAmountRequest)
        {
            logger.LogInformation("DepositBankAmount called with {amount} for {AccountNumber}", accountAmountRequest.Amount, accountAmountRequest.AccountNumber);
            double updatedAmount = await bankCommands.DepositBankAmountAsync(accountAmountRequest);
            logger.LogInformation("DepositBankAmount returning {updatedAmount} for {AccountNumber}", updatedAmount, accountAmountRequest.AccountNumber);
            return Ok(updatedAmount);
        }

        [HttpPost]
        [Route("WithdrawBankAmount")]
        public async Task<IActionResult> WithdrawBankAmount([FromBody] AccountAmountRequest accountAmountRequest)
        {
            logger.LogInformation("WithdrawBankAmount called with {amount} for {AccountNumber}", accountAmountRequest.Amount, accountAmountRequest.AccountNumber);
            double updatedAmount = await bankCommands.WithdrawBankAmountAsync(accountAmountRequest);
            logger.LogInformation("WithdrawBankAmount returning {updatedAmount} for {AccountNumber}", updatedAmount, accountAmountRequest.Amount);
            return Ok(updatedAmount);
        }

        [HttpPost]
        [Route("TransferBankAmount")]
        public async Task<IActionResult> TransferBankAmount([FromBody] TransferRequest transferRequest)
        {
            logger.LogInformation("TransferBankAmount called to transfer {transferAmount} from {fromBankAccount} to {toBankAccount}", transferRequest.Amount, transferRequest.FromBankAccount, transferRequest.ToBankAccount);
            Dictionary<string, double> updatedBankBalance = await bankCommands.TransferBankAmountAsync(transferRequest);
            logger.LogInformation("TransferBankAmount completed for amount {transferAmount} from {fromBankAccount} to {toBankAccount}", transferRequest.Amount, transferRequest.FromBankAccount, transferRequest.ToBankAccount);
            return Ok(updatedBankBalance);
        }

        [HttpDelete]
        [Route("DeleteBankInfo")]
        public async Task<IActionResult> DeleteBankInfo([FromQuery] string accountNumber)
        {
            logger.LogInformation("DeleteBankInfo called for AccountNumber {AccountNumber}", accountNumber);
            await bankCommands.DeleteBankInfoAsync(accountNumber);
            logger.LogInformation("DeleteBankInfo completed for AccountNumber {AccountNumber}", accountNumber);
            return Ok();
        }

    }
}
