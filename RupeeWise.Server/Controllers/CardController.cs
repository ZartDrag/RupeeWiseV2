using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Utils;

namespace RupeeWise.Server.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class CardController(ICardCommands cardCommands) : Controller
    {
        [HttpPost]
        public async Task<IActionResult> AddCardInfo(CardInfo cardDetails)
        {
            return await this.ExceptionWrapper(async () =>
            {
                await cardCommands.AddCardInfo(cardDetails);
                return "Details Added Successfully";
            });
        }
    }
}
