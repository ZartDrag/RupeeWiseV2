using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DAO
{
    public class BankMaster
    {
        [Key]
        public string AccountNumber { get; set; }=string.Empty;
        public string BankName { get; set; }= string.Empty;
        public double Balance { get; set; }
    }
}
