using RupeeWise.Server.DTO;

namespace RupeeWise.Server.DAO
{
    public class ExpenseGroupMaster : IUserOwned
    {
        public ExpenseGroupMaster() { }

        public ExpenseGroupMaster(ExpenseGroupInfo expenseGroupInfo) 
        {
            Name = expenseGroupInfo.Name!;
            Limit = expenseGroupInfo.Limit;
            Category = expenseGroupInfo.Category!;
        }


        public int Id { get; set; }
        public Guid UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public double? Limit { get; set; }
        public string Category { get; set; } = string.Empty;

    }
}
