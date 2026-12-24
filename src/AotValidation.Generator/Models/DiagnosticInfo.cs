using AotValidation.Generator.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace AotValidation.Generator.Models;

internal enum DiagnosticKind
{
    UnsupportedExpression,
    NonInterceptableCallSite,
    NonInterceptableInterfaceCallSite,
}

/// <summary>
/// Strictly value-equatable diagnostic payload that stores only primitive location coordinates
/// and never retains <see cref="Location"/>, <see cref="SyntaxNode"/>, or <see cref="ISymbol"/>.
/// </summary>
internal sealed record DiagnosticInfo(
    DiagnosticKind Kind,
    string PrimaryArgument,
    string SecondaryArgument,
    string FilePath,
    TextSpan Span,
    LinePositionSpan LineSpan)
{
    public static DiagnosticInfo FromNode(DiagnosticKind kind, SyntaxNode node, string secondaryArgument = "")
    {
        var location = node.GetLocation();
        return new DiagnosticInfo(
            Kind: kind,
            PrimaryArgument: node.ToString(),
            SecondaryArgument: secondaryArgument,
            FilePath: location.SourceTree?.FilePath ?? string.Empty,
            Span: location.SourceSpan,
            LineSpan: location.GetLineSpan().Span);
    }

    public Diagnostic ToDiagnostic()
    {
        var location = Location.Create(FilePath, Span, LineSpan);
        return Kind switch
        {
            DiagnosticKind.UnsupportedExpression => Diagnostic.Create(
                DiagnosticDescriptors.UnsupportedExpression,
                location,
                PrimaryArgument),
            DiagnosticKind.NonInterceptableCallSite or DiagnosticKind.NonInterceptableInterfaceCallSite => Diagnostic.Create(
                DiagnosticDescriptors.NonInterceptableCallSite,
                location,
                PrimaryArgument,
                SecondaryArgument),
            _ => Diagnostic.Create(
                DiagnosticDescriptors.UnsupportedExpression,
                location,
                PrimaryArgument),
        };
    }
}
