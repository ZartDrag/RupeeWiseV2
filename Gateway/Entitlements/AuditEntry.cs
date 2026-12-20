namespace Gateway.Entitlements;

public sealed class AuditEntry
{
    public long Id { get; set; }

    public DateTimeOffset OccurredAt { get; set; }

    public Guid ActorUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public Guid? TargetUserId { get; set; }

    public string? ProductCode { get; set; }

    public string? PreviousState { get; set; }

    public string? NewState { get; set; }

    public string? Reason { get; set; }

    public string? Detail { get; set; }
}
