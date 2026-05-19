namespace DriveFlow.Fleet.Application.Models;

public sealed record ReserveCarResult(bool Succeeded, string? FailureReason)
{
    public static ReserveCarResult Success() => new(true, null);

    public static ReserveCarResult Failure(string reason) => new(false, reason);
}
