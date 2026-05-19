using RupeeWise.Server.DTO;

namespace RupeeWise.Server.DAO
{
    public class CashMaster : PaymentMaster
    {
        public CashMaster() { }
        public CashMaster(CashInfo cashInfo)
        {
            Amount = (double)cashInfo.Amount!;
        }
        public double Amount { get; set; }
    }
}
