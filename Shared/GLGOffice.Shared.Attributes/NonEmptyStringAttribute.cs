using System;
using System.ComponentModel.DataAnnotations;

namespace GLGOffice.Shared.Attributes;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public sealed class NonEmptyStringAttribute()
    : StringOnlyAttribute("The field {0} cannot be empty.")
{
    public bool AllowWhitespace { get; init; } = false;

    protected override ValidationResult? IsStringValid(string value, ValidationContext validationContext)
    {
        var isValid = AllowWhitespace ? value.Length > 0 : !string.IsNullOrWhiteSpace(value);

        return isValid
            ? ValidationResult.Success
            : new ValidationResult(FormatErrorMessage(validationContext.DisplayName));
    }
}