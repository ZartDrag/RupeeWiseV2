using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Controllers
{
    [Authorize(Policy = "RequireRupeeWise")]
    [ApiController]
    [Route("api/[controller]")]
    public class CardController(ICardCommands cardCommands, ICardQueries cardQueries, ILogger<CardController> logger) : Controller
    {
        [HttpPost]
        [Route("AddUpdateCardInfo")]
        public async Task<IActionResult> AddCardUpdateInfo([FromBody] CardInfo cardDetails)
        {            
            logger.LogInformation("AddCardUpdateInfo called with CardInfo {@CardInfo}", cardDetails);
            await cardCommands.AddUpdateCardInfoAsync(cardDetails);
            logger.LogInformation("AddCardUpdateInfo completed. CardInfo {@CardInfo}", cardDetails);
            return Ok();
        }

        [HttpGet]
        [Route("GetAllCardLimits")]
        public async Task<IActionResult> GetAllCardLimits()
        {
            logger.LogInformation("GetAllCardLimits called");
            Dictionary<string, double> limits = await cardQueries.GetAllCardLimitsAsync();
            logger.LogInformation("GetAllCardLimits returning {Count} entries", limits?.Count ?? 0);
            return Ok(limits);
        }

        [HttpGet]
        [Route("GetAllCardsInfo")]
        public async Task<IActionResult> GetAllCardsInfo()
        {
            logger.LogInformation("GetAllCardsInfo called");
            List<CardInfo> cards = await cardQueries.GetAllCardInfoAsync();
            logger.LogInformation("GetAllCardsInfo returning {Count} entries", cards?.Count ?? 0);
            return Ok(cards);
        }

        [HttpDelete]
        [Route("DeleteCardInfo")]
        public async Task<IActionResult> DeleteCardInfo([FromQuery] string cardNumber)
        {
            logger.LogInformation("DeleteCardInfo called for CardNumber {CardNumber}", cardNumber);
            await cardCommands.DeleteCardInfoAsync(cardNumber);
            logger.LogInformation("DeleteCardInfo completed for CardNumber {CardNumber}", cardNumber);
            return Ok();
        }

        [HttpPost]
        [Route("CardRepayment")]
        public async Task<IActionResult> CardRepayment(CardRepayRequest cardRepayRequest)
        {
            double newAvailableLimit = await cardCommands.CardRepaymentAsync(cardRepayRequest);
            return Ok(newAvailableLimit);
        }
    }
}
