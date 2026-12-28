using AotValidation.Generator.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AotValidation.Generator.Models;

internal enum DiagnosticKind
{
    UnsupportedExpression,
    NonInterceptableCallSite,
    NonInterceptableInterfaceCallSite,
    PredicateCapturesDynamicState,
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
    public static DiagnosticInfo? FromNodeIfNotSuppressed(
        DiagnosticKind kind,
        SyntaxNode node,
        string secondaryArgument = "",
        CancellationToken ct = default)
    {
        var diagnosticId = kind == DiagnosticKind.PredicateCapturesDynamicState ? "AOTV003" : "AOTV001";
        if (IsSuppressedByPragma(node, diagnosticId, ct))
        {
            return null;
        }

        return FromNode(kind, node, secondaryArgument);
    }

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

    public static bool IsSuppressedByPragma(SyntaxNode node, string diagnosticId, CancellationToken ct = default)
    {
        var tree = node.SyntaxTree;
        if (tree is null)
        {
            return false;
        }

        var root = tree.GetRoot(ct);
        if (!root.ContainsDirectives || root is not CSharpSyntaxNode csRoot)
        {
            return false;
        }

        var suppressed = false;
        var position = node.SpanStart;

        for (var directive = csRoot.GetFirstDirective(); directive is not null; directive = directive.GetNextDirective())
        {
            if (directive.SpanStart >= position)
            {
                break;
            }

            if (directive is PragmaWarningDirectiveTriviaSyntax pragma && MatchesPragmaErrorCodes(pragma, diagnosticId))
            {
                suppressed = pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword);
            }
        }

        return suppressed;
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
            DiagnosticKind.PredicateCapturesDynamicState => Diagnostic.Create(
                DiagnosticDescriptors.PredicateCapturesDynamicState,
                location,
                PrimaryArgument,
                SecondaryArgument),
            _ => Diagnostic.Create(
                DiagnosticDescriptors.UnsupportedExpression,
                location,
                PrimaryArgument),
        };
    }

    private static bool MatchesPragmaErrorCodes(PragmaWarningDirectiveTriviaSyntax pragma, string diagnosticId)
    {
        if (pragma.ErrorCodes.Count == 0)
        {
            return true;
        }

        for (var i = 0; i < pragma.ErrorCodes.Count; i++)
        {
            if (string.Equals(pragma.ErrorCodes[i].ToString().Trim(), diagnosticId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
