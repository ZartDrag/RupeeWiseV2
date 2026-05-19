using System.ComponentModel.DataAnnotations;

namespace RupeeWise.Server.DTO
{
    public class BankRequests
    {
        public class AccountAmountRequest
        {
            [Required]
            public string? AccountNumber { get; set; }

            [Required]
            public double Amount { get; set; }
        }

        public class TransferRequest
        {
            [Required]
            public string? FromBankAccount { get; set; }

            [Required]
            public string? ToBankAccount { get; set; }

            [Required]
            public double Amount { get; set; }
        }

    }
}
