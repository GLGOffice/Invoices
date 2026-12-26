using System;
using System.ComponentModel.DataAnnotations;
#if NETSTANDARD2_0
using JetBrains.Annotations;
#endif

namespace GLGOffice.Shared.Attributes;

[AttributeAllowedTypes(typeof(string))]
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class StringOnlyAttribute(
#if NETSTANDARD2_0
    [LocalizationRequired(true)]
#endif
    string errorMessage = "The field {0} must be a string.")
    : ValidationAttribute(errorMessage)
{
    public StringOnlyAttribute()
        : this("The field {0} must be a string.")
    {
    }

    protected sealed override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
        value switch
        {
            null => ValidationResult.Success,
            string str => IsStringValid(str, validationContext),
            _ => new ValidationResult($"The field {validationContext.DisplayName} must be a string.")
        };

    protected virtual ValidationResult? IsStringValid(string value, ValidationContext validationContext) =>
        ValidationResult.Success;
}