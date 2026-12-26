using System;

namespace GLGOffice.Shared.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public sealed class AttributeAllowedTypesAttribute(params Type[] allowedTypes) : Attribute
{
    public Type[] AllowedTypes { get; } = allowedTypes ?? throw new ArgumentNullException(nameof(allowedTypes));
    public bool AllowAssignable { get; set; } = true;
}