using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GLGOffice.Shared.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AttributeAllowedTypesAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "ATT001";
    public const string AllowedTypesPropertyKey = "AllowedTypes";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Attribute is not valid for this member type",
        messageFormat: "Attribute '{0}' cannot be applied to member '{1}' of type '{2}'. Allowed types: {3}.",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
        "Ensures attributes decorated with [AttributeAllowedTypes] are only applied to fields, properties, or parameters of compatible types."
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationContext =>
        {
            var metaAttributeSymbol = compilationContext.Compilation.GetTypeByMetadataName(
                "GLGOffice.Shared.Attributes.AttributeAllowedTypesAttribute");

            if (metaAttributeSymbol is null)
                return;

            compilationContext.RegisterSymbolAction(
                symbolContext => AnalyzeMember(symbolContext, metaAttributeSymbol),
                SymbolKind.Field,
                SymbolKind.Property,
                SymbolKind.Parameter);
        });
    }

    private static void AnalyzeMember(SymbolAnalysisContext context, INamedTypeSymbol metaAttributeSymbol)
    {
        var memberType = GetMemberType(context.Symbol);
        if (memberType is null || memberType.TypeKind == TypeKind.Error)
            return;

        foreach (var appliedAttribute in context.Symbol.GetAttributes())
        {
            var attributeClass = appliedAttribute.AttributeClass;
            if (attributeClass is null || attributeClass.TypeKind == TypeKind.Error)
                continue;

            var ruleData = FindAllowedTypesRule(attributeClass, metaAttributeSymbol);
            if (ruleData is null || ruleData.Value.AllowedTypes.IsEmpty)
                continue;

            var (allowedTypes, allowAssignable) = ruleData.Value;

            if (IsMemberTypeAllowed(context.Compilation, memberType, allowedTypes, allowAssignable)) continue;
            var location = appliedAttribute.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken)
                               .GetLocation()
                           ?? context.Symbol.Locations.FirstOrDefault()
                           ?? Location.None;

            var formattedAllowedTypes = string.Join(", ", allowedTypes.Select(FormatTypeName));

            var fixableTypes = string.Join("|", allowedTypes
                .Where(t => t is not INamedTypeSymbol { IsUnboundGenericType: true })
                .Select(t =>
                {
                    var friendly = t.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
                    var full = t.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                    return $"{friendly}::{full}";
                }));

            var properties = ImmutableDictionary<string, string?>.Empty
                .Add(AllowedTypesPropertyKey, fixableTypes);

            var diagnostic = Diagnostic.Create(
                Rule,
                location,
                properties,
                attributeClass.Name,
                context.Symbol.Name,
                memberType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                formattedAllowedTypes);

            context.ReportDiagnostic(diagnostic);
        }
    }

    private static ITypeSymbol? GetMemberType(ISymbol symbol) => symbol switch
    {
        IFieldSymbol field => field.Type,
        IPropertySymbol property => property.Type,
        IParameterSymbol parameter => parameter.Type,
        _ => null
    };

    private static (ImmutableArray<ITypeSymbol> AllowedTypes, bool AllowAssignable)? FindAllowedTypesRule(
        INamedTypeSymbol attributeClass,
        INamedTypeSymbol metaAttributeSymbol)
    {
        // Walk the attribute's inheritance chain (AttributeAllowedTypesAttribute has Inherited = true)
        for (var current = attributeClass; current is not null; current = current.BaseType)
        {
            foreach (var attrData in current.GetAttributes())
            {
                if (!SymbolEqualityComparer.Default.Equals(attrData.AttributeClass, metaAttributeSymbol))
                    continue;

                if (attrData.ConstructorArguments.Length == 0)
                    continue;

                var typesArg = attrData.ConstructorArguments[0];
                if (typesArg.Kind != TypedConstantKind.Array)
                    continue;

                var builder = ImmutableArray.CreateBuilder<ITypeSymbol>();
                foreach (var element in typesArg.Values)
                {
                    if (element.Value is ITypeSymbol typeSymbol)
                        builder.Add(typeSymbol);
                }

                var allowAssignable = true;
                foreach (var namedArg in attrData.NamedArguments)
                {
                    if (namedArg.Key != "AllowAssignable" || namedArg.Value.Value is not bool flag) continue;
                    allowAssignable = flag;
                    break;
                }

                return (builder.ToImmutable(), allowAssignable);
            }
        }

        return null;
    }

    private static bool IsMemberTypeAllowed(
        Compilation compilation,
        ITypeSymbol memberType,
        ImmutableArray<ITypeSymbol> allowedTypes,
        bool allowAssignable)
    {
        // Unwrap Nullable<T> (e.g., int? -> int) unless Nullable<T> itself was explicitly listed
        var unwrappedMemberType = UnwrapNullableValueType(memberType);

        foreach (var allowedType in allowedTypes)
        {
            // 1. Open generic match: e.g., typeof(Func<,>) matches Func<string, int>
            if (allowedType is INamedTypeSymbol { IsUnboundGenericType: true } unboundAllowed)
            {
                if (unwrappedMemberType is INamedTypeSymbol { IsGenericType: true } namedMember &&
                    SymbolEqualityComparer.Default.Equals(namedMember.OriginalDefinition,
                        unboundAllowed.OriginalDefinition))
                {
                    return true;
                }

                continue;
            }

            // 2. Exact match (handles primitives, closed generics, arrays, and explicit Nullable<T>)
            if (SymbolEqualityComparer.Default.Equals(memberType, allowedType) ||
                SymbolEqualityComparer.Default.Equals(unwrappedMemberType, allowedType))
            {
                return true;
            }

            // 3. Assignable / inheritance / interface match
            if (allowAssignable)
            {
                var conversion = compilation.ClassifyConversion(unwrappedMemberType, allowedType);
                if (conversion.IsImplicit && (conversion.IsIdentity || conversion.IsReference || conversion.IsBoxing))
                    return true;
            }
        }

        return false;
    }

    private static ITypeSymbol UnwrapNullableValueType(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments.Length: 1 } nullableType)
        {
            return nullableType.TypeArguments[0];
        }

        return type;
    }

    private static string FormatTypeName(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol { IsUnboundGenericType: true } unbound)
            return type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        var commas = new string(',', Math.Max(0, unbound.Arity - 1));
        return $"{unbound.Name}<{commas}>";

    }
}