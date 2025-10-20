using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Utils;

namespace RupeeWise.Server.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class CardController(ICardCommands cardCommands, ICardQueries cardQueries) : Controller
    {
        [HttpPost]
        [Route("AddUpdateCardInfo")]
        public async Task<IActionResult> AddCardUpdateInfo(CardInfo cardDetails)
        {            
            await cardCommands.AddUpdateCardInfoAsync(cardDetails);
            return Ok();
        }

        [HttpGet]
        [Route("GetAllCardLimits")]
        public async Task<IActionResult> GetAllCardLimits()
        {
            return Ok(await cardQueries.GetAllCardLimitsAsync());
        }

        [HttpGet]
        [Route("GetAllCardsInfo")]
        public async Task<IActionResult> GetAllCardsInfo()
        {
            return Ok(await cardQueries.GetAllCardInfoAsync());
        }

        [HttpDelete]
        [Route("DeleteCardInfo")]
        public async Task<IActionResult> DeleteCardInfo([FromQuery] int cardId)
        {
            await cardCommands.DeleteCardInfoAsync(cardId);
            return Ok();
        }
    }
}
