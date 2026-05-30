namespace WebApiFarmaAhorro.Api.Models;

public static class AppointmentStatuses
{
    public const string Scheduled = "Scheduled";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";

    public static readonly string[] All = { Scheduled, Completed, Cancelled };

    public static bool IsValid(string? status) =>
        All.Contains(status, StringComparer.Ordinal);
}
