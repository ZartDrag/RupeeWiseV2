using RupeeWise.Server.DAO;
using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class CashInfo
    {
        public CashInfo() { }
        public CashInfo(CashMaster cashMaster)
        {
            Id = cashMaster.Id;
            Amount = cashMaster.Amount;
        }
        public int Id { get; set; }
        [Required]
        public double? Amount { get; set; }
    }
}
