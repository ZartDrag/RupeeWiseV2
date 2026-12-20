using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Controllers
{
    [Authorize(Policy = "RequireRupeeWise")]
    [ApiController]
    [Route("api/[controller]")]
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
        [Route("GetAllExpensesInfo")]
        public async Task<IActionResult> GetAllExpensesInfo()
        {
            List<ExpenseResponse> expenses = await expenseQueries.GetAllExpensesInfoAsync();
            return Ok(expenses);

            //var info = await _dbContext.ExpenseMasters.ToListAsync();
            //var info = await _dbContext.ExpenseMasters.Where(e => e.Id == 7).Include(e => e.ExpenseGroup).Include(e => e.Payment).FirstOrDefaultAsync();

            //return Ok(info);

            //return Ok(new
            //{
            //    info.Name,
            //    info.Payment
            //});

            // .........returns payment derived object 
            //return Ok(info.Payment);


            //var info = await _dbContext.ExpenseMasters.Where(e => e.Id == 7)
            //.Select(e => new
            //{
            //    e.Id,
            //    e.Name,
            //    e.ExpenseAction,
            //    Payment = (object)e.Payment,
            //    e.ExpenseGroup
            //})
            //.FirstOrDefaultAsync();
        }

        [HttpGet]
        [Route("GetBankExpensesInfo")]
        public async Task<IActionResult> GetBankExpensesInfo()
        {
            List<ExpenseResponse> bankExpenses = await expenseQueries.GetBankExpensesInfoAsync();
            return Ok(bankExpenses);
        }

        [HttpGet]
        [Route("GetCardExpensesInfo")]
        public async Task<IActionResult> GetCardExpensesInfo()
        {
            List<ExpenseResponse> cardExpenses = await expenseQueries.GetCardExpensesInfoAsync();
            return Ok(cardExpenses);
        }

        [HttpGet]
        [Route("GetCashExpensesInfo")]
        public async Task<IActionResult> GetCashExpensesInfo()
        {
            List<ExpenseResponse> cashExpenses = await expenseQueries.GetCashExpensesInfoAsync();
            return Ok(cashExpenses);
        }

        [HttpDelete]
        [Route("DeleteExpenseInfo")]
        public async Task<IActionResult> DeleteExpenseInfo([FromQuery] int expenseId, bool updateAmount)
        {
            await expenseCommands.DeleteExpenseInfoAsync(expenseId, updateAmount);
            return Ok();
        }

        [HttpGet]
        [Route("GetPaymentMethods")]
        public IActionResult GetPaymentMethods()
        {
            Dictionary<string, int> paymentMethods = expenseQueries.GetPaymentMethodTypes();
            return Ok(paymentMethods);
        }

        [HttpGet]
        [Route("GetPaymentSources")]
        public async Task<IActionResult> GetPaymentSources([FromQuery] PaymentMethod paymentMethod)
        {
            Dictionary<int, string> paymentSources = await expenseQueries.GetPaymentSourcesAsync(paymentMethod);
            return Ok(paymentSources);
        }

    }
}
