namespace RupeeWise.Server.Auth
{
    public interface ICurrentUserService
    {
        Guid UserId { get; }
    }
}
