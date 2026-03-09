using RupeeWise.Server.DAO;
using RupeeWise.Server.Interfaces;

namespace RupeeWise.Server.Queries
{
    public class ExpenseQueries : IExpenseQueries
    {
        public Dictionary<string, int> GetPaymentMethodTypes()
        {
            Dictionary<string, int> paymentMethods = Enum.GetValues<PaymentMethod>().ToDictionary(e => e.ToString(), e => (int)e);
            return paymentMethods;
        }
    }
}
