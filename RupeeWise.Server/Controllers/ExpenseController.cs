using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Controllers
{
    [ApiController]
    [Route("controller")]
    public class ExpenseController(IExpenseQueries expenseQueries) : Controller
    {
        [HttpGet]
        [Route("GetPaymentMethods")]
        public IActionResult GetPaymentMethods()
        {
            Dictionary<string, int> paymentMethods = expenseQueries.GetPaymentMethodTypes();
            return Ok(paymentMethods);
        }
    }
}
