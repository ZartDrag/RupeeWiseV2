using System.Net;

namespace RupeeWise.Server
{
    public class RupeeWiseException : Exception
    {
        public HttpStatusCode StatusCode;
        public RupeeWiseException(HttpStatusCode statusCode, string message) : base(message)
        {
            StatusCode = statusCode;
        }
    }
}
