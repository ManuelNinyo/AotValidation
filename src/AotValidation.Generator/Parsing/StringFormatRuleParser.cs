using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AotValidation.Generator.Parsing;

/// <summary>
/// Parses <c>EmailAddress</c>, <c>CreditCard</c>, and <c>Matches</c> rule invocations into value-equatable models.
/// </summary>
internal static class StringFormatRuleParser
{
    public static bool IsStringFormatRuleMethod(string methodName)
    {
        return string.Equals(methodName, "EmailAddress", StringComparison.Ordinal) ||
            string.Equals(methodName, "CreditCard", StringComparison.Ordinal) ||
            string.Equals(methodName, "Matches", StringComparison.Ordinal);
    }

    public static bool TryParse(
        InvocationExpressionSyntax call,
        string methodName,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall)
    {
        ruleCall = null;
        var args = call.ArgumentList.Arguments;

        return methodName switch
        {
            "EmailAddress" => TryParseEmailAddress(args, semanticModel, ct, out ruleCall),
            "CreditCard" when args.Count == 0 => TryParseCreditCard(out ruleCall),
            "Matches" => TryParseMatches(args, semanticModel, ct, out ruleCall),
            _ => false,
        };
    }

    private static bool TryParseEmailAddress(
        SeparatedSyntaxList<ArgumentSyntax> args,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall)
    {
        ruleCall = null;

        if (args.Count == 0)
        {
            ruleCall = new RuleCallModel(
                RuleKind.EmailAddress,
                null,
                null,
                null,
                StringFormat: new StringFormatRuleModel(EmailModeKind.AspNetCoreCompatible, RegexSourceKind.None, null, 0));
            return true;
        }

        if (args.Count != 1)
        {
            return false;
        }

        var constant = semanticModel.GetConstantValue(args[0].Expression, ct);
        if (!constant.HasValue || constant.Value is not int modeValue)
        {
            return false;
        }

        var mode = modeValue switch
        {
            0 => EmailModeKind.Net4xRegex,
            1 => EmailModeKind.AspNetCoreCompatible,
            _ => (EmailModeKind?)null,
        };

        if (mode is null)
        {
            return false;
        }

        ruleCall = new RuleCallModel(
            RuleKind.EmailAddress,
            null,
            null,
            null,
            StringFormat: new StringFormatRuleModel(mode.Value, RegexSourceKind.None, null, 0));
        return true;
    }

    private static bool TryParseCreditCard(out RuleCallModel? ruleCall)
    {
        ruleCall = new RuleCallModel(
            RuleKind.CreditCard,
            null,
            null,
            null,
            StringFormat: new StringFormatRuleModel(EmailModeKind.AspNetCoreCompatible, RegexSourceKind.None, null, 0));
        return true;
    }

    private static bool TryParseMatches(
        SeparatedSyntaxList<ArgumentSyntax> args,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall)
    {
        ruleCall = null;

        if (args.Count is < 1 or > 2)
        {
            return false;
        }

        if (!TryParseRegexOptionsArgument(args, semanticModel, ct, out var regexOptions))
        {
            return false;
        }

        var firstExpr = args[0].Expression;

        var patternConst = semanticModel.GetConstantValue(firstExpr, ct);
        if (patternConst.HasValue && patternConst.Value is string patternStr)
        {
            ruleCall = CreateMatchesRule(RegexSourceKind.ConstantPattern, patternStr, regexOptions);
            return true;
        }

        if (TryExtractLambda(firstExpr, out var paramName, out var lambdaBody))
        {
            return TryParseMatchesLambda(lambdaBody, paramName, args.Count, regexOptions, semanticModel, ct, out ruleCall);
        }

        if (args.Count == 1 && TryParseStaticRegexExpression(firstExpr, semanticModel, ct, out var regexModel))
        {
            ruleCall = new RuleCallModel(RuleKind.Matches, null, null, null, StringFormat: regexModel);
            return true;
        }

        return false;
    }

    private static bool TryParseRegexOptionsArgument(
        SeparatedSyntaxList<ArgumentSyntax> args,
        SemanticModel semanticModel,
        CancellationToken ct,
        out int regexOptions)
    {
        regexOptions = 0;
        if (args.Count != 2)
        {
            return true;
        }

        var optConst = semanticModel.GetConstantValue(args[1].Expression, ct);
        if (!optConst.HasValue || optConst.Value is not int optInt)
        {
            return false;
        }

        regexOptions = optInt;
        return true;
    }

    private static bool TryParseMatchesLambda(
        ExpressionSyntax lambdaBody,
        string paramName,
        int argCount,
        int regexOptions,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall)
    {
        ruleCall = null;

        var lambdaConst = semanticModel.GetConstantValue(lambdaBody, ct);
        if (lambdaConst.HasValue && lambdaConst.Value is string lambdaPattern)
        {
            ruleCall = CreateMatchesRule(RegexSourceKind.ConstantPattern, lambdaPattern, regexOptions);
            return true;
        }

        if (!TryExtractPropertyAccess(lambdaBody, paramName, semanticModel, ct, out var memberPath, out var memberType))
        {
            return false;
        }

        if (memberType.SpecialType == SpecialType.System_String)
        {
            ruleCall = CreateMatchesRule(RegexSourceKind.PropertyPattern, memberPath, regexOptions);
            return true;
        }

        if (IsRegexType(memberType) && argCount == 1)
        {
            ruleCall = CreateMatchesRule(RegexSourceKind.PropertyRegex, memberPath, 0);
            return true;
        }

        return false;
    }

    private static RuleCallModel CreateMatchesRule(RegexSourceKind source, string patternOrExpr, int regexOptions)
    {
        return new RuleCallModel(
            RuleKind.Matches,
            null,
            null,
            null,
            StringFormat: new StringFormatRuleModel(EmailModeKind.AspNetCoreCompatible, source, patternOrExpr, regexOptions));
    }

    private static bool TryParseStaticRegexExpression(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out StringFormatRuleModel? model)
    {
        model = null;

        var typeInfo = semanticModel.GetTypeInfo(expr, ct);
        if (!IsRegexType(typeInfo.Type))
        {
            return false;
        }

        if (expr is BaseObjectCreationExpressionSyntax creation)
        {
            return TryParseRegexCreation(creation, semanticModel, ct, out model);
        }

        var symbol = semanticModel.GetSymbolInfo(expr, ct).Symbol;
        return TryParseStaticRegexMemberOrCall(expr, symbol, out model);
    }

    private static bool TryParseRegexCreation(
        BaseObjectCreationExpressionSyntax creation,
        SemanticModel semanticModel,
        CancellationToken ct,
        out StringFormatRuleModel? model)
    {
        model = null;
        if (creation.ArgumentList is null)
        {
            return false;
        }

        var ctorArgs = creation.ArgumentList.Arguments;
        if (ctorArgs.Count is < 1 or > 2)
        {
            return false;
        }

        var pConst = semanticModel.GetConstantValue(ctorArgs[0].Expression, ct);
        if (!pConst.HasValue || pConst.Value is not string pattern)
        {
            return false;
        }

        if (!TryParseRegexOptionsArgument(ctorArgs, semanticModel, ct, out var opts))
        {
            return false;
        }

        model = new StringFormatRuleModel(EmailModeKind.AspNetCoreCompatible, RegexSourceKind.ConstantPattern, pattern, opts);
        return true;
    }

    private static bool TryParseStaticRegexMemberOrCall(
        ExpressionSyntax expr,
        ISymbol? symbol,
        out StringFormatRuleModel? model)
    {
        model = null;

        if (symbol is IFieldSymbol field && field.IsStatic && IsAccessibleOutsideContainingType(field))
        {
            var containing = field.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            model = new StringFormatRuleModel(EmailModeKind.AspNetCoreCompatible, RegexSourceKind.StaticRegexExpression, $"{containing}.{field.Name}", 0);
            return true;
        }

        if (symbol is IPropertySymbol prop && prop.IsStatic && IsAccessibleOutsideContainingType(prop))
        {
            var containing = prop.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            model = new StringFormatRuleModel(EmailModeKind.AspNetCoreCompatible, RegexSourceKind.StaticRegexExpression, $"{containing}.{prop.Name}", 0);
            return true;
        }

        if (expr is InvocationExpressionSyntax inv &&
            inv.ArgumentList.Arguments.Count == 0 &&
            symbol is IMethodSymbol method &&
            method.IsStatic &&
            method.Parameters.Length == 0 &&
            IsAccessibleOutsideContainingType(method))
        {
            var containing = method.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            model = new StringFormatRuleModel(EmailModeKind.AspNetCoreCompatible, RegexSourceKind.StaticRegexExpression, $"{containing}.{method.Name}()", 0);
            return true;
        }

        return false;
    }

    private static bool IsRegexType(ITypeSymbol? type)
    {
        return type is INamedTypeSymbol named &&
            string.Equals(named.Name, "Regex", StringComparison.Ordinal) &&
            string.Equals(named.ContainingNamespace?.ToDisplayString(), "System.Text.RegularExpressions", StringComparison.Ordinal);
    }

    private static bool IsAccessibleOutsideContainingType(ISymbol symbol)
    {
        if (symbol.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected)
        {
            return false;
        }

        var current = symbol.ContainingType;
        while (current is not null)
        {
            if (current.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected)
            {
                return false;
            }

            current = current.ContainingType;
        }

        return true;
    }

    private static bool TryExtractLambda(ExpressionSyntax expr, out string paramName, out ExpressionSyntax body)
    {
        paramName = string.Empty;
        body = null!;

        if (expr is SimpleLambdaExpressionSyntax simple && simple.ExpressionBody is not null)
        {
            paramName = simple.Parameter.Identifier.ValueText;
            body = simple.ExpressionBody;
            return true;
        }

        if (expr is ParenthesizedLambdaExpressionSyntax paren &&
            paren.ParameterList.Parameters.Count == 1 &&
            paren.ExpressionBody is not null)
        {
            paramName = paren.ParameterList.Parameters[0].Identifier.ValueText;
            body = paren.ExpressionBody;
            return true;
        }

        return false;
    }

    private static bool TryExtractPropertyAccess(
        ExpressionSyntax body,
        string paramName,
        SemanticModel semanticModel,
        CancellationToken ct,
        out string memberPath,
        out ITypeSymbol leafType)
    {
        memberPath = string.Empty;
        leafType = null!;

        if (body is not MemberAccessExpressionSyntax)
        {
            return false;
        }

        var segments = new List<string>();
        var current = body;
        ITypeSymbol? resolvedLeaf = null;

        while (current is MemberAccessExpressionSyntax ma)
        {
            var symbol = semanticModel.GetSymbolInfo(ma, ct).Symbol;
            if (symbol is IPropertySymbol prop)
            {
                resolvedLeaf ??= prop.Type;
                segments.Add(prop.Name);
            }
            else if (symbol is IFieldSymbol field)
            {
                resolvedLeaf ??= field.Type;
                segments.Add(field.Name);
            }
            else
            {
                return false;
            }

            current = ma.Expression;
        }

        if (current is not IdentifierNameSyntax rootId ||
            !string.Equals(rootId.Identifier.ValueText, paramName, StringComparison.Ordinal) ||
            resolvedLeaf is null ||
            segments.Count == 0)
        {
            return false;
        }

        segments.Reverse();
        memberPath = string.Join(".", segments);
        leafType = resolvedLeaf;
        return true;
    }
}
