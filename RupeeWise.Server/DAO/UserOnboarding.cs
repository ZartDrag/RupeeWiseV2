namespace RupeeWise.Server.DAO
{
    public class UserOnboarding : IUserOwned
    {
        public Guid UserId { get; set; }
        public DateTimeOffset SeededAt { get; set; }
    }
}
