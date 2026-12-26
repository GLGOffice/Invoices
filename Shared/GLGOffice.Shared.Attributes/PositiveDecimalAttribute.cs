using System;
using System.ComponentModel.DataAnnotations;

namespace GLGOffice.Shared.Attributes;

[AttributeAllowedTypes(typeof(decimal))]
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class PositiveDecimalAttribute() : ValidationAttribute("The field {0} must be greater than zero.")
{
    public bool AllowZero { get; set; } = false;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // Let [Required] handle null values (e.g., for optional decimal? properties)
        if (value is null)
            return ValidationResult.Success;

        if (value is not decimal number)
            return new ValidationResult($"The field {validationContext.DisplayName} must be a decimal.");

        var isValid = AllowZero ? number >= 0m : number > 0m;

        return isValid
            ? ValidationResult.Success
            : new ValidationResult(FormatErrorMessage(validationContext.DisplayName));
    }

    public override string FormatErrorMessage(string name)
    {
        if (AllowZero && ErrorMessage is null && ErrorMessageResourceName is null)
            return $"The field {name} must be greater than or equal to zero.";

        return base.FormatErrorMessage(name);
    }
}