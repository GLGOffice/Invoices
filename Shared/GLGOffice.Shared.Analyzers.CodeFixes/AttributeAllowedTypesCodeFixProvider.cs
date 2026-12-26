using System;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;

namespace GLGOffice.Shared.Analyzers.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AttributeAllowedTypesCodeFixProvider)), Shared]
public sealed class AttributeAllowedTypesCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [AttributeAllowedTypesAnalyzer.DiagnosticId];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
            return;

        var diagnostic = context.Diagnostics.First();
        var diagnosticSpan = diagnostic.Location.SourceSpan;

        var attributeSyntax = root.FindToken(diagnosticSpan.Start)
            .Parent?
            .AncestorsAndSelf()
            .OfType<AttributeSyntax>()
            .FirstOrDefault();

        if (attributeSyntax is null)
            return;

        var attributeName = attributeSyntax.Name.ToString();

        // Action 1: Remove the invalid attribute
        context.RegisterCodeFix(
            CodeAction.Create(
                title: $"Remove '[{attributeName}]'",
                createChangedDocument: ct => RemoveAttributeAsync(context.Document, attributeSyntax, ct),
                equivalenceKey: $"RemoveAttribute_{attributeName}"),
            diagnostic);

        // Action 2: Change the member's type to each closed allowed type (primitives, arrays, closed generics, etc.)
        var memberDeclaration = attributeSyntax.FirstAncestorOrSelf<MemberDeclarationSyntax>();
        var parameterSyntax = attributeSyntax.FirstAncestorOrSelf<ParameterSyntax>();

        if (memberDeclaration is null && parameterSyntax is null)
            return;

        if (!diagnostic.Properties.TryGetValue(AttributeAllowedTypesAnalyzer.AllowedTypesPropertyKey, out var rawAllowedTypes) ||
            string.IsNullOrWhiteSpace(rawAllowedTypes))
        {
            return;
        }

        var typeEntries = rawAllowedTypes!
            .Split(['|'], StringSplitOptions.RemoveEmptyEntries)
            .Distinct();

        foreach (var entry in typeEntries)
        {
            var separatorIndex = entry.IndexOf("::", StringComparison.Ordinal);
            if (separatorIndex <= 0)
                continue;

            var friendlyTypeName = entry.Substring(0, separatorIndex);
            var fullyQualifiedName = entry.Substring(separatorIndex + 2);

            context.RegisterCodeFix(
                CodeAction.Create(
                    title: $"Change member type to '{friendlyTypeName}'",
                    createChangedDocument: ct => ChangeMemberTypeAsync(
                        context.Document,
                        attributeSyntax,
                        fullyQualifiedName,
                        ct),
                    equivalenceKey: $"ChangeType_{fullyQualifiedName}"),
                diagnostic);
        }
    }

    private static async Task<Document> RemoveAttributeAsync(
        Document document,
        AttributeSyntax attributeSyntax,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
            return document;

        if (attributeSyntax.Parent is AttributeListSyntax attributeList)
        {
            SyntaxNode newRoot;
            if (attributeList.Attributes.Count == 1)
            {
                var leadingTrivia = attributeList.GetLeadingTrivia();
                newRoot = root.RemoveNode(attributeList, SyntaxRemoveOptions.KeepNoTrivia)!;

                var nextToken = newRoot.FindToken(attributeList.SpanStart);
                if (nextToken != default && leadingTrivia.Count > 0)
                {
                    newRoot = newRoot.ReplaceToken(
                        nextToken,
                        nextToken.WithLeadingTrivia(leadingTrivia.AddRange(nextToken.LeadingTrivia)));
                }
            }
            else
            {
                newRoot = root.RemoveNode(attributeSyntax, SyntaxRemoveOptions.KeepExteriorTrivia)!;
            }

            return document.WithSyntaxRoot(newRoot);
        }

        return document;
    }

    private static async Task<Document> ChangeMemberTypeAsync(
        Document document,
        AttributeSyntax attributeSyntax,
        string fullyQualifiedTypeName,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
            return document;

        // ParseTypeName supports primitives, arrays, nested types, and arbitrarily nested closed generics
        var newTypeSyntax = SyntaxFactory.ParseTypeName(fullyQualifiedTypeName)
            .WithAdditionalAnnotations(Simplifier.Annotation, Formatter.Annotation);

        TypeSyntax? existingTypeSyntax;

        var parameterSyntax = attributeSyntax.FirstAncestorOrSelf<ParameterSyntax>();
        if (parameterSyntax?.Type is not null)
        {
            existingTypeSyntax = parameterSyntax.Type;
        }
        else
        {
            var memberSyntax = attributeSyntax.FirstAncestorOrSelf<MemberDeclarationSyntax>();
            existingTypeSyntax = memberSyntax switch
            {
                PropertyDeclarationSyntax prop => prop.Type,
                FieldDeclarationSyntax field => field.Declaration.Type,
                _ => null
            };
        }

        if (existingTypeSyntax is null)
            return document;

        var preservedTypeSyntax = newTypeSyntax
            .WithLeadingTrivia(existingTypeSyntax.GetLeadingTrivia())
            .WithTrailingTrivia(existingTypeSyntax.GetTrailingTrivia());

        var newRoot = root.ReplaceNode(existingTypeSyntax, preservedTypeSyntax);
        var updatedDocument = document.WithSyntaxRoot(newRoot);

        // Reduces 'global::System.Collections.Generic.List<global::System.String>' -> 'List<string>'
        return await Simplifier.ReduceAsync(updatedDocument, Simplifier.Annotation, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }
}
