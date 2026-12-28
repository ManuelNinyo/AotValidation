using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AotValidation.Generator.Parsing;

/// <summary>
/// Qualifies non-capturing lambda expressions so they can be lowered directly into generated
/// static interceptor code with <c>global::</c> type references and zero closure captures.
/// </summary>
internal static class LambdaQualificationRewriter
{
    public const string InstancePlaceholder = "__AOTV_INSTANCE__";
    public const string ValuePlaceholder = "__AOTV_VALUE__";
    public const string FailurePlaceholder = "__AOTV_FAILURE__";

    public static bool TryLowerLambda(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        string? returnTypeFqn,
        CancellationToken ct,
        out LambdaExpressionModel? model)
    {
        model = null;
        if (expr is not LambdaExpressionSyntax lambda)
        {
            return false;
        }

        var parameters = ExtractParameters(lambda);
        if (parameters.Count > 3)
        {
            return false;
        }

        var paramSymbols = new List<IParameterSymbol>(parameters.Count);
        for (var i = 0; i < parameters.Count; i++)
        {
            if (semanticModel.GetDeclaredSymbol(parameters[i], ct) is not IParameterSymbol paramSym)
            {
                return false;
            }

            paramSymbols.Add(paramSym);
        }

        // Reject lambdas that capture outer locals, outer parameters, or 'this'.
        if (HasCapturedOuterSymbols(lambda, paramSymbols, semanticModel))
        {
            return false;
        }

        var isBlock = lambda.Body is BlockSyntax;
        var rewriter = new QualifyingRewriter(semanticModel, paramSymbols, replaceParamsWithPlaceholders: !isBlock, ct);
        var rewrittenBody = rewriter.Visit(lambda.Body);
        if (rewriter.HasUnsupportedNode || rewrittenBody is null)
        {
            return false;
        }

        var code = rewrittenBody.ToFullString().Trim();
        model = new LambdaExpressionModel(
            Kind: isBlock ? OptionExpressionKind.BlockLambda : OptionExpressionKind.InlineExpression,
            Code: code,
            ParameterCount: parameters.Count,
            Parameter0Name: parameters.Count > 0 ? parameters[0].Identifier.ValueText : null,
            Parameter1Name: parameters.Count > 1 ? parameters[1].Identifier.ValueText : null,
            Parameter2Name: parameters.Count > 2 ? parameters[2].Identifier.ValueText : null,
            ReturnTypeFqn: returnTypeFqn);

        return true;
    }

    private static bool HasCapturedOuterSymbols(
        LambdaExpressionSyntax lambda,
        List<IParameterSymbol> paramSymbols,
        SemanticModel semanticModel)
    {
        var dataFlow = semanticModel.AnalyzeDataFlow(lambda);
        if (dataFlow is null || !dataFlow.Succeeded)
        {
            return true;
        }

        foreach (var sym in dataFlow.DataFlowsIn)
        {
            if (!ContainsSymbol(paramSymbols, sym))
            {
                return true;
            }
        }

        foreach (var sym in dataFlow.CapturedInside)
        {
            if (!ContainsSymbol(paramSymbols, sym))
            {
                return true;
            }
        }

        return false;
    }

    private static List<ParameterSyntax> ExtractParameters(LambdaExpressionSyntax lambda)
    {
        var list = new List<ParameterSyntax>();
        if (lambda is SimpleLambdaExpressionSyntax simple)
        {
            list.Add(simple.Parameter);
        }
        else if (lambda is ParenthesizedLambdaExpressionSyntax paren)
        {
            foreach (var p in paren.ParameterList.Parameters)
            {
                list.Add(p);
            }
        }

        return list;
    }

    private static bool ContainsSymbol(List<IParameterSymbol> parameters, ISymbol target)
    {
        for (var i = 0; i < parameters.Count; i++)
        {
            if (SymbolEqualityComparer.Default.Equals(parameters[i], target))
            {
                return true;
            }
        }

        return false;
    }

    private sealed class QualifyingRewriter : CSharpSyntaxRewriter
    {
        private readonly SemanticModel _semanticModel;
        private readonly List<IParameterSymbol> _paramSymbols;
        private readonly bool _replaceParamsWithPlaceholders;
        private readonly CancellationToken _ct;

        public QualifyingRewriter(
            SemanticModel semanticModel,
            List<IParameterSymbol> paramSymbols,
            bool replaceParamsWithPlaceholders,
            CancellationToken ct)
        {
            _semanticModel = semanticModel;
            _paramSymbols = paramSymbols;
            _replaceParamsWithPlaceholders = replaceParamsWithPlaceholders;
            _ct = ct;
        }

        public bool HasUnsupportedNode { get; private set; }

        public override SyntaxNode? VisitThisExpression(ThisExpressionSyntax node)
        {
            HasUnsupportedNode = true;
            return node;
        }

        public override SyntaxNode? VisitBaseExpression(BaseExpressionSyntax node)
        {
            HasUnsupportedNode = true;
            return node;
        }

        public override SyntaxNode? VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
        {
            if (HasUnsupportedNode)
            {
                return node;
            }

            var symbol = _semanticModel.GetSymbolInfo(node, _ct).Symbol;
            if (symbol is INamedTypeSymbol namedType)
            {
                if (!IsSymbolAccessibleFromGeneratedCode(namedType))
                {
                    HasUnsupportedNode = true;
                    return node;
                }

                return SyntaxFactory.ParseExpression(namedType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                    .WithTriviaFrom(node);
            }

            if (symbol is not null && symbol is not INamespaceSymbol && !IsSymbolAccessibleFromGeneratedCode(symbol))
            {
                HasUnsupportedNode = true;
                return node;
            }

            var newExpr = (ExpressionSyntax)Visit(node.Expression)!;
            return node.WithExpression(newExpr);
        }

        public override SyntaxNode? VisitQualifiedName(QualifiedNameSyntax node)
        {
            if (HasUnsupportedNode)
            {
                return node;
            }

            var symbol = _semanticModel.GetSymbolInfo(node, _ct).Symbol;
            if (symbol is INamedTypeSymbol namedType)
            {
                if (!IsSymbolAccessibleFromGeneratedCode(namedType))
                {
                    HasUnsupportedNode = true;
                    return node;
                }

                return SyntaxFactory.ParseTypeName(namedType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                    .WithTriviaFrom(node);
            }

            return base.VisitQualifiedName(node);
        }

        public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
        {
            if (HasUnsupportedNode || ShouldSkipSimpleName(node))
            {
                return node;
            }

            var symbol = _semanticModel.GetSymbolInfo(node, _ct).Symbol;
            if (symbol is null)
            {
                return node;
            }

            if (symbol is IParameterSymbol paramSym)
            {
                return RewriteParameterIdentifier(node, paramSym);
            }

            if (symbol is INamedTypeSymbol namedType)
            {
                return RewriteTypeReference(node, namedType);
            }

            if (symbol is IFieldSymbol or IPropertySymbol or IMethodSymbol)
            {
                return RewriteStaticMemberReference(node, symbol);
            }

            return node;
        }

        private IdentifierNameSyntax RewriteParameterIdentifier(IdentifierNameSyntax node, IParameterSymbol paramSym)
        {
            for (var i = 0; i < _paramSymbols.Count; i++)
            {
                if (!SymbolEqualityComparer.Default.Equals(_paramSymbols[i], paramSym))
                {
                    continue;
                }

                if (!_replaceParamsWithPlaceholders)
                {
                    return node;
                }

                var placeholder = i switch
                {
                    0 => InstancePlaceholder,
                    1 => ValuePlaceholder,
                    _ => FailurePlaceholder,
                };
                return SyntaxFactory.IdentifierName(placeholder).WithTriviaFrom(node);
            }

            return node;
        }

        private SyntaxNode RewriteTypeReference(SyntaxNode node, INamedTypeSymbol namedType)
        {
            if (!IsSymbolAccessibleFromGeneratedCode(namedType))
            {
                HasUnsupportedNode = true;
                return node;
            }

            return SyntaxFactory.ParseTypeName(namedType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                .WithTriviaFrom(node);
        }

        private SyntaxNode RewriteStaticMemberReference(SyntaxNode node, ISymbol symbol)
        {
            if (!symbol.IsStatic || !IsSymbolAccessibleFromGeneratedCode(symbol))
            {
                HasUnsupportedNode = true;
                return node;
            }

            var containingType = symbol.ContainingType;
            if (containingType is not null)
            {
                var qualified = $"{containingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{symbol.Name}";
                return SyntaxFactory.ParseExpression(qualified).WithTriviaFrom(node);
            }

            return node;
        }

        private static bool IsSymbolAccessibleFromGeneratedCode(ISymbol symbol)
        {
            var current = symbol;
            while (current is not null && current is not INamespaceSymbol)
            {
                if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal or Accessibility.NotApplicable))
                {
                    return false;
                }

                current = current.ContainingType;
            }

            return true;
        }

        public override SyntaxNode? VisitGenericName(GenericNameSyntax node)
        {
            if (HasUnsupportedNode || ShouldSkipSimpleName(node))
            {
                return node;
            }

            var symbol = _semanticModel.GetSymbolInfo(node, _ct).Symbol;
            if (symbol is INamedTypeSymbol namedType)
            {
                if (!IsSymbolAccessibleFromGeneratedCode(namedType))
                {
                    HasUnsupportedNode = true;
                    return node;
                }

                return SyntaxFactory.ParseTypeName(namedType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                    .WithTriviaFrom(node);
            }

            return base.VisitGenericName(node);
        }

        private static bool ShouldSkipSimpleName(SimpleNameSyntax node)
        {
            var parent = node.Parent;
            if (parent is MemberAccessExpressionSyntax ma && ma.Name == node)
            {
                return true;
            }

            if (parent is NameColonSyntax nc && nc.Name == node)
            {
                return true;
            }

            if (parent is MemberBindingExpressionSyntax mb && mb.Name == node)
            {
                return true;
            }

            if (parent is AssignmentExpressionSyntax assign &&
                assign.Left == node &&
                assign.Parent is InitializerExpressionSyntax init &&
                init.IsKind(SyntaxKind.ObjectInitializerExpression))
            {
                return true;
            }

            return false;
        }
    }
}
