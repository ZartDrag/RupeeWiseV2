using RupeeWise.Server.DAO;
using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class CashInfo
    {
        public CashInfo() { }
        public CashInfo(CashMaster cashMaster)
        {
            Amount = cashMaster.Amount;
        }
        [Required]
        public double? Amount { get; set; }
    }
}
