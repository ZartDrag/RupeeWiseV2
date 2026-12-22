using RupeeWise.Server.DAO;
using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class BankInfo
    {
        public BankInfo() { }
        public BankInfo(BankMaster bankMaster) 
        {
            Id = bankMaster.Id;
            AccountNumber = bankMaster.AccountNumber;
            BankName = bankMaster.BankName;
            Balance = bankMaster.Balance;
        }
        public int Id { get; set; }
        [Required]
        public string? AccountNumber { get; set; }
        [Required]
        public string? BankName { get; set; }
        public double? Balance { get; set; }
    }
}
