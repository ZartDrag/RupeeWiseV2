namespace RupeeWise.Server.DAO
{
    public abstract class PaymentMaster : IUserOwned
    {
        public int Id { get; set; }

        // Shared by cards, banks, and cash. Child tables do not copy it.
        public Guid UserId { get; set; }
    }
}
