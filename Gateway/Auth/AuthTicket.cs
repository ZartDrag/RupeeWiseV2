namespace Gateway.Auth;

public class AuthTicket
{
    public string Key { get; set; } = string.Empty;

    public string Scheme { get; set; } = string.Empty;

    public Guid? UserId { get; set; }

    public byte[] Value { get; set; } = [];

    public DateTimeOffset ExpiresUtc { get; set; }
}
