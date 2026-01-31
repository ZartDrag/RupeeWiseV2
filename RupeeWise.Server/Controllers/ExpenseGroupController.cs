using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ExpenseGroupController(IExpenseGroupCommands expenseGroupCommands, ILogger<ExpenseGroupController> logger) : Controller
    {
        [HttpPost]
        [Route("AddUpdateExpenseGroup")]
        public async Task<IActionResult> AddUpdateExpenseGroup(ExpenseGroupInfo expenseGroupInfo)
        {
            logger.LogInformation("AddUpdateExpenseGroup called with ExpenseGroup  {@ExpenseGroupInfo}", expenseGroupInfo);
            int id = await expenseGroupCommands.AddUpdateExpenseGroupAsync(expenseGroupInfo);
            logger.LogInformation("AddUpdateExpenseGroup cpmpleted. Expense Group Id: {ExpenseGroupId}", id);
            return Ok(id);
        }


    }
}
