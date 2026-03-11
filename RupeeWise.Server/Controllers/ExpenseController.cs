using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Controllers
{
    [ApiController]
    [Route("controller")]
    public class ExpenseController(IExpenseCommands expenseCommands, IExpenseQueries expenseQueries) : Controller
    {
        [HttpPost]
        [Route("AddExpenseInfo")]
        public async Task<IActionResult> AddExpenseInfo([FromBody] ExpenseInfo expenseDetails)
        {
            int expenseId = await expenseCommands.AddExpenseInfoAsync(expenseDetails);
            return Ok(expenseId);
        }

        [HttpGet]
        [Route("GetPaymentMethods")]
        public IActionResult GetPaymentMethods()
        {
            Dictionary<string, int> paymentMethods = expenseQueries.GetPaymentMethodTypes();
            return Ok(paymentMethods);
        }
    }
}
