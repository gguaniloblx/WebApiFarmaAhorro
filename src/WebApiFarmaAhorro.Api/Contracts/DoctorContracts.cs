using System.ComponentModel.DataAnnotations;

namespace WebApiFarmaAhorro.Api.Contracts;

public sealed class CreateDoctorRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Specialty { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;
}

public sealed class UpdateDoctorRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Specialty { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;
}

public sealed class DoctorResponse
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Specialty { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
}
