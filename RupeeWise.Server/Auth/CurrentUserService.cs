using System.Net;

namespace RupeeWise.Server.Auth
{
    public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
    {
        public Guid UserId
        {
            get
            {
                var sub = httpContextAccessor.HttpContext?.User.FindFirst("sub")?.Value;
                if (!Guid.TryParse(sub, out var userId))
                {
                    throw new RupeeWiseException(HttpStatusCode.Unauthorized, "The access token has no user id.");
                }

                return userId;
            }
        }
    }
}
