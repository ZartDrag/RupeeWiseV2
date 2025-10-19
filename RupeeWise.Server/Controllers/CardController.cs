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
            return await this.ExceptionWrapper(async () =>
            {
                await cardCommands.AddUpdateCardInfoAsync(cardDetails);
                return "Details Added Successfully";
            });
        }

        [HttpGet]
        [Route("GetAllCardLimits")]
        public async Task<IActionResult> GetAllCardLimits()
        {
            return await this.ExceptionWrapper(cardQueries.GetAllCardLimitsAsync);
        }

        [HttpGet]
        [Route("GetAllCardInfo")]
        public async Task<IActionResult> GetAllCardsInfo()
        {
            return await this.ExceptionWrapper(cardQueries.GetAllCardInfoAsync);
        }
    }
}
