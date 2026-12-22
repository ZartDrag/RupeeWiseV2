namespace Gateway.Entitlements;

public sealed class AdminOperationException : Exception
{
    public AdminOperationException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }
}
