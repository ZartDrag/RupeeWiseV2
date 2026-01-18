using RupeeWise.Server.DTO;
using System.ComponentModel.DataAnnotations;
using System.Reflection.Metadata.Ecma335;

namespace RupeeWise.Server.DAO
{
    public class BankMaster
    {
        public BankMaster() { }
        public BankMaster(BankInfo bankInfo)
        {
            AccountNumber = bankInfo.AccountNumber!;
            BankName = bankInfo.BankName!;
            Balance = (double)bankInfo.Balance!;
        }

        [Key]
        public string AccountNumber { get; set; }=string.Empty;
        public string BankName { get; set; }= string.Empty;
        public double Balance { get; set; }

        public BankInfo GetAsBankInfo()
        {
            return new BankInfo
            {
                AccountNumber = AccountNumber,
                BankName = BankName,
                Balance = Balance
            };
        }
    }
}
