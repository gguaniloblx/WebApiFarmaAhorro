using System.ComponentModel.DataAnnotations;

namespace WebApiFarmaAhorro.Api.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class FutureDateAttribute : ValidationAttribute
{
    public FutureDateAttribute()
    {
        ErrorMessage = "The appointment date must be greater than the current date.";
    }

    public override bool IsValid(object? value)
    {
        return value is DateTime date && date > DateTime.UtcNow;
    }
}
