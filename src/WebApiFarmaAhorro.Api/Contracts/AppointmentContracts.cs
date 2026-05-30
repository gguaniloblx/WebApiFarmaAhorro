using System.ComponentModel.DataAnnotations;
using WebApiFarmaAhorro.Api.Models;
using WebApiFarmaAhorro.Api.Validation;

namespace WebApiFarmaAhorro.Api.Contracts;

public sealed class CreateAppointmentRequest
{
    [Range(1, int.MaxValue)]
    public int DoctorId { get; init; }

    [Required]
    [MaxLength(100)]
    public string PatientName { get; init; } = string.Empty;

    [FutureDate]
    public DateTime AppointmentDate { get; init; }

    [Range(1, int.MaxValue)]
    public int DurationMinutes { get; init; }

    [Required]
    [RegularExpression("Scheduled|Completed|Cancelled")]
    public string Status { get; init; } = AppointmentStatuses.Scheduled;

    [MaxLength(1000)]
    public string? Notes { get; init; }
}

public sealed class UpdateAppointmentRequest
{
    [Range(1, int.MaxValue)]
    public int DoctorId { get; init; }

    [Required]
    [MaxLength(100)]
    public string PatientName { get; init; } = string.Empty;

    [FutureDate]
    public DateTime AppointmentDate { get; init; }

    [Range(1, int.MaxValue)]
    public int DurationMinutes { get; init; }

    [Required]
    [RegularExpression("Scheduled|Completed|Cancelled")]
    public string Status { get; init; } = AppointmentStatuses.Scheduled;

    [MaxLength(1000)]
    public string? Notes { get; init; }
}

public sealed class AppointmentQueryParameters
{
    public int? DoctorId { get; init; }
    public string? Status { get; init; }
    public string? PatientName { get; init; }
    public DateTime? AppointmentDateFrom { get; init; }
    public DateTime? AppointmentDateTo { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? SortBy { get; init; }
    public string? SortOrder { get; init; }
}

public sealed class AppointmentResponse
{
    public int Id { get; init; }
    public int DoctorId { get; init; }
    public string? DoctorName { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public DateTime AppointmentDate { get; init; }
    public int DurationMinutes { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? Notes { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class PagedResponse<T>
{
    public IReadOnlyCollection<T> Data { get; init; } = Array.Empty<T>();
    public int Total { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
}
