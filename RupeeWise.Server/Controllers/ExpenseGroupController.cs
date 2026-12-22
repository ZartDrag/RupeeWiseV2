using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Controllers
{
    [Authorize(Policy = "RequireRupeeWise")]
    [ApiController]
    [Route("api/[controller]")]
    public class ExpenseGroupController(IExpenseGroupCommands expenseGroupCommands, IExpenseGroupQueries expenseGroupQueries, ILogger<ExpenseGroupController> logger) : Controller
    {
        [HttpPost]
        [Route("AddUpdateExpenseGroup")]
        public async Task<IActionResult> AddUpdateExpenseGroup([FromBody] ExpenseGroupInfo expenseGroupInfo)
        {
            logger.LogInformation("AddUpdateExpenseGroup called with ExpenseGroup  {@ExpenseGroupInfo}", expenseGroupInfo);
            int id = await expenseGroupCommands.AddUpdateExpenseGroupAsync(expenseGroupInfo);
            logger.LogInformation("AddUpdateExpenseGroup cpmpleted. Expense Group Id: {ExpenseGroupId}", id);
            return Ok(id);
        }

        [HttpPost]
        [Route("AddDefaultExpenseGroups")]
        public async Task<IActionResult> AddDefaultExpenseGroups()
        {
            await expenseGroupCommands.AddDefaultExpenseGroupsAsync();
            return Ok();
        }

        [HttpGet]
        [Route("GetAllExpenseGroups")]
        public async Task<IActionResult> GetAllExpenseGroups()
        {
            List<ExpenseGroupInfo> expenseGroups = await expenseGroupQueries.GetAllExpenseGroupsAsync();
            return Ok(expenseGroups);
        }

        [HttpDelete]
        [Route("DeleteExpenseGroupInfo")]
        public async Task<IActionResult> DeleteExpenseGroupInfo([FromQuery] string expenseGroupName)
        {
            await expenseGroupCommands.DeleteExpenseGroupInfoAsync(expenseGroupName);
            return Ok();
        }

        [HttpGet]
        [Route("GetExpenseCategories")]
        public async Task<IActionResult> GetExpenseCategories()
        {
            Dictionary<int, string> expenseCategories = await expenseGroupQueries.GetExpenseCategoriesAsync();
            return Ok(expenseCategories);
        }
    }
}
