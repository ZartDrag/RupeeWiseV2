using RupeeWise.Server.DTO;

namespace RupeeWise.Server.DAO
{
    public class CashMaster
    {
        public CashMaster() { }
        public CashMaster(CashInfo cashInfo)
        {
            Amount = (double)cashInfo.Amount!;
        }
        public int Id { get; set; }
        public double Amount { get; set; }
    }
}
