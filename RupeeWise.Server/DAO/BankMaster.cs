using RupeeWise.Server.DTO;
using System.ComponentModel.DataAnnotations;
using System.Reflection.Metadata.Ecma335;

namespace RupeeWise.Server.DAO
{
    public class BankMaster : PaymentMaster
    {
        public BankMaster() { }
        public BankMaster(BankInfo bankInfo)
        {
            AccountNumber = bankInfo.AccountNumber!;
            BankName = bankInfo.BankName!;
            Balance = (double)bankInfo.Balance!;
        }

        public string AccountNumber { get; set; }=string.Empty;
        public string BankName { get; set; }= string.Empty;
        public double Balance { get; set; }

    }
}
