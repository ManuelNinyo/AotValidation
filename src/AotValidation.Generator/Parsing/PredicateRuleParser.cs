using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AotValidation.Generator.Parsing;

/// <summary>
/// Parses <c>Must</c> and <c>Custom</c> rule invocations into value-equatable models,
/// inlining stateless lambdas where safe and reporting <c>AOTV003</c> when dynamic runtime state is captured.
/// </summary>
internal static class PredicateRuleParser
{
    private static readonly SymbolDisplayFormat NullableFullyQualifiedFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static bool IsPredicateRuleMethod(string methodName)
        => methodName is "Must" or "Custom";

    public static bool TryParse(
        InvocationExpressionSyntax call,
        string methodName,
        ITypeSymbol targetType,
        ITypeSymbol propertyType,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall,
        out DiagnosticInfo? diagnostic)
    {
        ruleCall = null;
        diagnostic = null;

        if (call.ArgumentList.Arguments.Count != 1)
        {
            diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, call, ct: ct);
            return false;
        }

        var isCustom = string.Equals(methodName, "Custom", StringComparison.Ordinal);
        var ruleKind = isCustom ? RuleKind.Custom : RuleKind.Must;
        var argExpr = UnwrapParentheses(call.ArgumentList.Arguments[0].Expression);

        if (argExpr is AnonymousFunctionExpressionSyntax anonymousFunc)
        {
            return TryParseAnonymousFunction(
                call,
                anonymousFunc,
                ruleKind,
                isCustom,
                targetType,
                propertyType,
                semanticModel,
                ct,
                out ruleCall,
                out diagnostic);
        }

        return TryParseNonLambdaArgument(
            call,
            argExpr,
            ruleKind,
            isCustom,
            semanticModel,
            ct,
            out ruleCall,
            out diagnostic);
    }

    private static bool TryParseAnonymousFunction(
        InvocationExpressionSyntax call,
        AnonymousFunctionExpressionSyntax anonymousFunc,
        RuleKind ruleKind,
        bool isCustom,
        ITypeSymbol targetType,
        ITypeSymbol propertyType,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall,
        out DiagnosticInfo? diagnostic)
    {
        ruleCall = null;
        diagnostic = null;

        if (anonymousFunc.AsyncKeyword.RawKind != 0)
        {
            diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, call, ct: ct);
            return false;
        }

        if (!TryExtractParameters(anonymousFunc, out var parameters, out var body))
        {
            diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, call, ct: ct);
            return false;
        }

        var arity = parameters.Count;
        if (isCustom ? arity != 2 : arity is < 1 or > 3)
        {
            diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, call, ct: ct);
            return false;
        }

        var usesContext = isCustom || arity == 3;
        var isBlockBody = body is BlockSyntax;
        var canInline = !isCustom && !usesContext && !isBlockBody;

        if (!TryBuildParameterBindings(
                parameters, isCustom, canInline, targetType, propertyType, semanticModel, ct,
                out var paramTypes, out var paramNames, out var outerParamSymbols))
        {
            diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, call, ct: ct);
            return false;
        }

        var rewriter = new StaticLambdaRewriter(semanticModel, anonymousFunc, outerParamSymbols, ct);
        var rewrittenBody = rewriter.Visit(body);
        if (rewriter.CapturedStateName is not null)
        {
            diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.PredicateCapturesDynamicState, call, rewriter.CapturedStateName, ct);
            return false;
        }

        if (rewriter.HasInaccessibleSymbol || rewrittenBody is null)
        {
            diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, call, ct: ct);
            return false;
        }

        var model = new PredicateRuleModel(
            InvocationKind: canInline ? PredicateInvocationKind.InlineExpression : PredicateInvocationKind.GeneratedStaticHelper,
            Arity: arity,
            UsesContext: usesContext,
            BodyOrMethodExpression: rewrittenBody.NormalizeWhitespace().ToFullString().Trim(),
            ParameterTypes: new EquatableArray<string>(paramTypes),
            ParameterNames: new EquatableArray<string>(paramNames),
            IsBlockBody: isBlockBody);

        ruleCall = new RuleCallModel(ruleKind, null, null, null, Predicate: model);
        return true;
    }

    private static bool TryBuildParameterBindings(
        SeparatedSyntaxList<ParameterSyntax> parameters,
        bool isCustom,
        bool canInline,
        ITypeSymbol targetType,
        ITypeSymbol propertyType,
        SemanticModel semanticModel,
        CancellationToken ct,
        out string[] paramTypes,
        out string[] paramNames,
        out Dictionary<ISymbol, string> outerParamSymbols)
    {
        var arity = parameters.Count;
        paramTypes = new string[arity];
        paramNames = new string[arity];
        outerParamSymbols = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);

        for (var i = 0; i < arity; i++)
        {
            var paramSyntax = parameters[i];
            var paramSymbol = semanticModel.GetDeclaredSymbol(paramSyntax, ct);
            var paramTypeFqn = ResolveParameterTypeFqn(paramSymbol, i, arity, isCustom, targetType, propertyType);
            if (paramTypeFqn is null)
            {
                return false;
            }

            paramTypes[i] = paramTypeFqn;

            var rawName = paramSyntax.Identifier.ValueText;
            var safeParamName = string.Equals(rawName, "_", StringComparison.Ordinal)
                ? $"__discard_{i}"
                : FormatIdentifier(rawName);
            paramNames[i] = safeParamName;

            if (paramSymbol is not null)
            {
                outerParamSymbols[paramSymbol] = ResolveInlineTarget(canInline, arity, i, safeParamName);
            }
        }

        return true;
    }

    private static string ResolveInlineTarget(bool canInline, int arity, int index, string safeParamName)
    {
        if (!canInline)
        {
            return safeParamName;
        }

        if (arity == 1)
        {
            return "__prop";
        }

        return index == 0 ? "instance" : "__prop";
    }

    private static bool TryParseNonLambdaArgument(
        InvocationExpressionSyntax call,
        ExpressionSyntax argExpr,
        RuleKind ruleKind,
        bool isCustom,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall,
        out DiagnosticInfo? diagnostic)
    {
        ruleCall = null;
        diagnostic = null;

        var symbol = semanticModel.GetSymbolInfo(argExpr, ct).Symbol;

        if (symbol is IMethodSymbol methodSymbol)
        {
            return TryParseMethodGroup(call, methodSymbol, ruleKind, isCustom, ct, out ruleCall, out diagnostic);
        }

        // Local variables, parameters, or instance members holding delegates capture runtime state.
        if (symbol is ILocalSymbol or IParameterSymbol ||
            symbol is IFieldSymbol { IsStatic: false } ||
            symbol is IPropertySymbol { IsStatic: false })
        {
            diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(
                DiagnosticKind.PredicateCapturesDynamicState,
                call,
                symbol.Name,
                ct);
            return false;
        }

        diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, call, ct: ct);
        return false;
    }

    private static bool TryParseMethodGroup(
        InvocationExpressionSyntax call,
        IMethodSymbol methodSymbol,
        RuleKind ruleKind,
        bool isCustom,
        CancellationToken ct,
        out RuleCallModel? ruleCall,
        out DiagnosticInfo? diagnostic)
    {
        ruleCall = null;
        diagnostic = null;

        if (!methodSymbol.IsStatic)
        {
            diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(
                DiagnosticKind.PredicateCapturesDynamicState,
                call,
                methodSymbol.Name,
                ct);
            return false;
        }

        if (!IsMethodAccessibleFromGeneratedCode(methodSymbol))
        {
            diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, call, ct: ct);
            return false;
        }

        var arity = methodSymbol.Parameters.Length;
        if (isCustom ? arity != 2 : arity is < 1 or > 3)
        {
            diagnostic = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, call, ct: ct);
            return false;
        }

        var model = new PredicateRuleModel(
            InvocationKind: PredicateInvocationKind.StaticMethodGroup,
            Arity: arity,
            UsesContext: isCustom || arity == 3,
            BodyOrMethodExpression: FormatStaticMethodCall(methodSymbol),
            ParameterTypes: EquatableArray<string>.Empty,
            ParameterNames: EquatableArray<string>.Empty,
            IsBlockBody: false);

        ruleCall = new RuleCallModel(ruleKind, null, null, null, Predicate: model);
        return true;
    }

    private static bool TryExtractParameters(
        AnonymousFunctionExpressionSyntax func,
        out SeparatedSyntaxList<ParameterSyntax> parameters,
        out CSharpSyntaxNode body)
    {
        switch (func)
        {
            case SimpleLambdaExpressionSyntax simple:
                parameters = SyntaxFactory.SingletonSeparatedList(simple.Parameter);
                body = simple.Body;
                return true;

            case ParenthesizedLambdaExpressionSyntax paren:
                parameters = paren.ParameterList.Parameters;
                body = paren.Body;
                return true;

            case AnonymousMethodExpressionSyntax anon when anon.ParameterList is not null:
                parameters = anon.ParameterList.Parameters;
                body = anon.Block;
                return true;

            default:
                parameters = default;
                body = func;
                return false;
        }
    }

    private static string? ResolveParameterTypeFqn(
        IParameterSymbol? paramSymbol,
        int index,
        int arity,
        bool isCustom,
        ITypeSymbol targetType,
        ITypeSymbol propertyType)
    {
        if (paramSymbol is not null && paramSymbol.Type.TypeKind != TypeKind.Error)
        {
            if (!IsTypeAccessibleFromGeneratedCode(paramSymbol.Type))
            {
                return null;
            }

            return paramSymbol.Type.ToDisplayString(NullableFullyQualifiedFormat);
        }

        var targetFqn = targetType.ToDisplayString(NullableFullyQualifiedFormat);
        var propFqn = propertyType.ToDisplayString(NullableFullyQualifiedFormat);

        if (isCustom)
        {
            return index == 0
                ? propFqn
                : $"global::AotValidation.ValidationContext<{targetFqn}>";
        }

        return (arity, index) switch
        {
            (1, 0) => propFqn,
            (2, 0) => targetFqn,
            (2, 1) => propFqn,
            (3, 0) => targetFqn,
            (3, 1) => propFqn,
            (3, 2) => $"global::AotValidation.ValidationContext<{targetFqn}>",
            _ => null,
        };
    }

    private static string FormatStaticMethodCall(IMethodSymbol method)
    {
        var containingFqn = method.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        if (!method.IsGenericMethod || method.TypeArguments.Length == 0)
        {
            return $"{containingFqn}.{method.Name}";
        }

        var typeArgs = new string[method.TypeArguments.Length];
        for (var i = 0; i < method.TypeArguments.Length; i++)
        {
            typeArgs[i] = method.TypeArguments[i].ToDisplayString(NullableFullyQualifiedFormat);
        }

        return $"{containingFqn}.{method.Name}<{string.Join(", ", typeArgs)}>";
    }

    private static ExpressionSyntax UnwrapParentheses(ExpressionSyntax expr)
    {
        var current = expr;
        while (current is ParenthesizedExpressionSyntax paren)
        {
            current = paren.Expression;
        }

        return current;
    }

    private static string FormatIdentifier(string name)
        => SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? "@" + name : name;

    private static bool IsMethodAccessibleFromGeneratedCode(IMethodSymbol method)
    {
        if (!IsSymbolAccessibleFromGeneratedCode(method))
        {
            return false;
        }

        foreach (var typeArg in method.TypeArguments)
        {
            if (!IsTypeAccessibleFromGeneratedCode(typeArg))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsTypeAccessibleFromGeneratedCode(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol arr)
        {
            return IsTypeAccessibleFromGeneratedCode(arr.ElementType);
        }

        if (type is IPointerTypeSymbol ptr)
        {
            return IsTypeAccessibleFromGeneratedCode(ptr.PointedAtType);
        }

        if (type is INamedTypeSymbol named)
        {
            foreach (var typeArg in named.TypeArguments)
            {
                if (!IsTypeAccessibleFromGeneratedCode(typeArg))
                {
                    return false;
                }
            }
        }

        return IsSymbolAccessibleFromGeneratedCode(type);
    }

    private static bool IsSymbolAccessibleFromGeneratedCode(ISymbol symbol)
    {
        var current = symbol;
        while (current is not null && current is not INamespaceSymbol)
        {
            if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal))
            {
                return false;
            }

            current = current.ContainingType;
        }

        return true;
    }

    /// <summary>
    /// Rewrites a lambda body so all type, static member, and extension method references are fully qualified
    /// with <c>global::</c>, outer lambda parameters are substituted, and any captured runtime state is flagged.
    /// </summary>
    private sealed class StaticLambdaRewriter : CSharpSyntaxRewriter
    {
        private readonly SemanticModel _semanticModel;
        private readonly SyntaxNode _lambdaRoot;
        private readonly Dictionary<ISymbol, string> _outerParamReplacements;
        private readonly CancellationToken _ct;

        public StaticLambdaRewriter(
            SemanticModel semanticModel,
            SyntaxNode lambdaRoot,
            Dictionary<ISymbol, string> outerParamReplacements,
            CancellationToken ct)
        {
            _semanticModel = semanticModel;
            _lambdaRoot = lambdaRoot;
            _outerParamReplacements = outerParamReplacements;
            _ct = ct;
        }

        public string? CapturedStateName { get; private set; }

        public bool HasInaccessibleSymbol { get; private set; }

        private bool ShouldAbort => CapturedStateName is not null || HasInaccessibleSymbol;

        public override SyntaxNode? Visit(SyntaxNode? node)
        {
            if (node is null || ShouldAbort)
            {
                return node;
            }

            return base.Visit(node);
        }

        public override SyntaxNode? VisitThisExpression(ThisExpressionSyntax node)
        {
            CapturedStateName ??= "this";
            return node;
        }

        public override SyntaxNode? VisitBaseExpression(BaseExpressionSyntax node)
        {
            CapturedStateName ??= "base";
            return node;
        }

        public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
        {
            if (ShouldAbort)
            {
                return node;
            }

            if (node.Expression is MemberAccessExpressionSyntax ma &&
                _semanticModel.GetSymbolInfo(node, _ct).Symbol is IMethodSymbol { IsExtensionMethod: true, ReducedFrom: not null } extMethod)
            {
                if (!IsMethodAccessibleFromGeneratedCode(extMethod))
                {
                    HasInaccessibleSymbol = true;
                    return node;
                }

                var visitedReceiver = (ExpressionSyntax)Visit(ma.Expression)!;
                if (ShouldAbort)
                {
                    return node;
                }

                var visitedArgs = new List<ArgumentSyntax>(node.ArgumentList.Arguments.Count + 1)
                {
                    SyntaxFactory.Argument(visitedReceiver),
                };

                foreach (var arg in node.ArgumentList.Arguments)
                {
                    visitedArgs.Add((ArgumentSyntax)Visit(arg)!);
                    if (ShouldAbort)
                    {
                        return node;
                    }
                }

                var qualifiedCallee = SyntaxFactory.ParseExpression(FormatStaticMethodCall(extMethod));
                var argList = SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(visitedArgs));
                return SyntaxFactory.InvocationExpression(qualifiedCallee, argList).WithTriviaFrom(node);
            }

            return base.VisitInvocationExpression(node);
        }

        public override SyntaxNode? VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
        {
            if (ShouldAbort)
            {
                return node;
            }

            var symbol = _semanticModel.GetSymbolInfo(node, _ct).Symbol;
            if (symbol is INamespaceSymbol)
            {
                return node;
            }

            if (symbol is ITypeSymbol typeSymbol)
            {
                if (!IsTypeAccessibleFromGeneratedCode(typeSymbol))
                {
                    HasInaccessibleSymbol = true;
                    return node;
                }

                return SyntaxFactory.ParseTypeName(typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                    .WithTriviaFrom(node);
            }

            if (symbol is IFieldSymbol or IPropertySymbol or IMethodSymbol or IEventSymbol)
            {
                if (!IsSymbolAccessibleFromGeneratedCode(symbol))
                {
                    HasInaccessibleSymbol = true;
                    return node;
                }

                if (symbol.IsStatic && symbol.ContainingType is not null)
                {
                    var leftSymbol = _semanticModel.GetSymbolInfo(node.Expression, _ct).Symbol;
                    if (leftSymbol is ITypeSymbol or INamespaceSymbol)
                    {
                        if (!IsTypeAccessibleFromGeneratedCode(symbol.ContainingType))
                        {
                            HasInaccessibleSymbol = true;
                            return node;
                        }

                        var qualifiedLeft = SyntaxFactory.ParseExpression(
                            symbol.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
                        var visitedRight = VisitMemberName(node.Name);
                        return node.WithExpression(qualifiedLeft).WithName(visitedRight).WithTriviaFrom(node);
                    }
                }
            }

            var visitedExpr = (ExpressionSyntax)Visit(node.Expression)!;
            var visitedName = VisitMemberName(node.Name);
            return node.WithExpression(visitedExpr).WithName(visitedName);
        }

        public override SyntaxNode? VisitQualifiedName(QualifiedNameSyntax node)
        {
            if (ShouldAbort)
            {
                return node;
            }

            if (_semanticModel.GetSymbolInfo(node, _ct).Symbol is ITypeSymbol typeSymbol)
            {
                if (!IsTypeAccessibleFromGeneratedCode(typeSymbol))
                {
                    HasInaccessibleSymbol = true;
                    return node;
                }

                return SyntaxFactory.ParseTypeName(typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                    .WithTriviaFrom(node);
            }

            return base.VisitQualifiedName(node);
        }

        public override SyntaxNode? VisitGenericName(GenericNameSyntax node)
        {
            if (ShouldAbort || IsNonReferenceNamePosition(node))
            {
                return node;
            }

            var symbol = _semanticModel.GetSymbolInfo(node, _ct).Symbol;
            if (symbol is ITypeSymbol typeSymbol)
            {
                if (!IsTypeAccessibleFromGeneratedCode(typeSymbol))
                {
                    HasInaccessibleSymbol = true;
                    return node;
                }

                return SyntaxFactory.ParseTypeName(typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                    .WithTriviaFrom(node);
            }

            if (symbol is IMethodSymbol methodSymbol)
            {
                if (methodSymbol.MethodKind == MethodKind.LocalFunction && IsDeclaredInside(methodSymbol))
                {
                    return VisitMemberName(node);
                }

                if (!methodSymbol.IsStatic)
                {
                    CapturedStateName ??= methodSymbol.Name;
                    return node;
                }

                if (!IsMethodAccessibleFromGeneratedCode(methodSymbol))
                {
                    HasInaccessibleSymbol = true;
                    return node;
                }

                return SyntaxFactory.ParseExpression(FormatStaticMethodCall(methodSymbol)).WithTriviaFrom(node);
            }

            return base.VisitGenericName(node);
        }

        public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
        {
            if (ShouldAbort || node.IsVar || IsNonReferenceNamePosition(node))
            {
                return node;
            }

            var symbol = _semanticModel.GetSymbolInfo(node, _ct).Symbol;
            return symbol is null ? node : RewriteIdentifierSymbol(node, symbol);
        }

        private SyntaxNode RewriteIdentifierSymbol(IdentifierNameSyntax node, ISymbol symbol)
        {
            if (symbol is IParameterSymbol paramSym)
            {
                if (_outerParamReplacements.TryGetValue(paramSym, out var replacement))
                {
                    return SyntaxFactory.IdentifierName(replacement).WithTriviaFrom(node);
                }

                if (!IsDeclaredInside(paramSym))
                {
                    CapturedStateName ??= paramSym.Name;
                }

                return node;
            }

            if (symbol is ILocalSymbol localSym)
            {
                if (!IsDeclaredInside(localSym))
                {
                    CapturedStateName ??= localSym.Name;
                }

                return node;
            }

            if (symbol is ITypeSymbol typeSym)
            {
                if (!IsTypeAccessibleFromGeneratedCode(typeSym))
                {
                    HasInaccessibleSymbol = true;
                    return node;
                }

                return SyntaxFactory.ParseTypeName(typeSym.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                    .WithTriviaFrom(node);
            }

            if (symbol is IFieldSymbol or IPropertySymbol or IMethodSymbol or IEventSymbol)
            {
                return RewriteMemberIdentifier(node, symbol);
            }

            return node;
        }

        private SyntaxNode RewriteMemberIdentifier(IdentifierNameSyntax node, ISymbol symbol)
        {
            if (symbol is IMethodSymbol { MethodKind: MethodKind.LocalFunction } localFunc && IsDeclaredInside(localFunc))
            {
                return node;
            }

            if (!symbol.IsStatic)
            {
                CapturedStateName ??= symbol.Name;
                return node;
            }

            if (!IsSymbolAccessibleFromGeneratedCode(symbol) ||
                (symbol.ContainingType is not null && !IsTypeAccessibleFromGeneratedCode(symbol.ContainingType)))
            {
                HasInaccessibleSymbol = true;
                return node;
            }

            var containingFqn = symbol.ContainingType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            return SyntaxFactory.ParseExpression($"{containingFqn}.{FormatIdentifier(symbol.Name)}").WithTriviaFrom(node);
        }

        private SimpleNameSyntax VisitMemberName(SimpleNameSyntax name)
        {
            if (name is GenericNameSyntax gen)
            {
                var visitedTypeArgs = (TypeArgumentListSyntax)Visit(gen.TypeArgumentList)!;
                return gen.WithTypeArgumentList(visitedTypeArgs);
            }

            return name;
        }

        private bool IsDeclaredInside(ISymbol symbol)
        {
            foreach (var decl in symbol.DeclaringSyntaxReferences)
            {
                if (decl.SyntaxTree == _lambdaRoot.SyntaxTree && _lambdaRoot.Span.Contains(decl.Span))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsNonReferenceNamePosition(SimpleNameSyntax node)
        {
            return node.Parent switch
            {
                NameColonSyntax => true,
                NameEqualsSyntax => true,
                MemberBindingExpressionSyntax => true,
                MemberAccessExpressionSyntax ma when ma.Name == node => true,
                QualifiedNameSyntax qn when qn.Right == node => true,
                AssignmentExpressionSyntax assign when assign.Left == node && assign.Parent is InitializerExpressionSyntax => true,
                _ => false,
            };
        }
    }
}
