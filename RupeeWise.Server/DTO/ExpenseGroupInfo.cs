using RupeeWise.Server.DAO;
using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class ExpenseGroupInfo
    {
        public ExpenseGroupInfo() { }
        public ExpenseGroupInfo(ExpenseGroupMaster expenseGroupMaster) 
        {
            Name = expenseGroupMaster.Name;
            Limit = expenseGroupMaster.Limit;
            Category = expenseGroupMaster.Category;
        }

        [Required]
        public string? Name { get; set; }
        public double? Limit { get; set; }
        [Required]
        public string? Category { get; set; }
    }
}
