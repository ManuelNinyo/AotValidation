using AotValidation.Generator.Models;
using AotValidation.Generator.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AotValidation.Generator.Parsing;

internal static class RuleExpressionParser
{
    public static void ExtractRuleChain(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        ITypeSymbol targetType,
        List<PropertyRuleModel> propertyRules,
        List<DiagnosticInfo> diagnostics,
        CancellationToken ct)
    {
        var calls = CollectInvocationChain(expression);
        if (calls.Count == 0)
        {
            return;
        }

        var rootCall = calls[0];
        if (!IsRuleForCall(rootCall))
        {
            return;
        }

        if (!NullRangeRuleParser.TryParseTargetProperty(
                rootCall.ArgumentList.Arguments[0].Expression,
                semanticModel,
                targetType,
                ct,
                out var targetInfo))
        {
            ReportUnsupported(rootCall, diagnostics, ct);
            return;
        }

        LambdaExpressionModel? customDisplayName = null;
        string? overridePropertyName = null;
        var cascadeModeOverride = CascadeModeKind.Unspecified;
        var dependentRules = new List<PropertyRuleModel>();

        var ruleCalls = ParseRuleCalls(
            calls,
            targetType,
            targetInfo.LeafType,
            semanticModel,
            diagnostics,
            ref customDisplayName,
            ref overridePropertyName,
            ref cascadeModeOverride,
            dependentRules,
            ct);
        if (ruleCalls.Count > 0)
        {
            propertyRules.Add(new PropertyRuleModel(
                targetInfo.PropertyName,
                targetInfo.DisplayName,
                targetInfo.ValueAccessExpression,
                targetInfo.TypeKind,
                targetInfo.TypeFullyQualifiedName,
                targetInfo.ElementOrUnderlyingTypeName,
                targetInfo.SupportsDirectComparison,
                new EquatableArray<RuleCallModel>(ruleCalls.ToArray()),
                CustomDisplayName: customDisplayName,
                OverridePropertyName: overridePropertyName,
                CascadeModeOverride: cascadeModeOverride,
                DependentRules: dependentRules.Count == 0
                    ? EquatableArray<PropertyRuleModel>.Empty
                    : new EquatableArray<PropertyRuleModel>(dependentRules.ToArray())));
        }
    }

    internal static bool TryParseCascadeModeConstant(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out CascadeModeKind mode)
    {
        mode = CascadeModeKind.Unspecified;
        var constant = semanticModel.GetConstantValue(expr, ct);
        if (!constant.HasValue || constant.Value is null)
        {
            return false;
        }

        if (constant.Value is int intVal)
        {
            if (intVal == 0)
            {
                mode = CascadeModeKind.Continue;
                return true;
            }

            if (intVal == 2)
            {
                mode = CascadeModeKind.Stop;
                return true;
            }
        }

        return false;
    }

    private static List<InvocationExpressionSyntax> CollectInvocationChain(ExpressionSyntax expression)
    {
        var calls = new List<InvocationExpressionSyntax>();
        var current = expression;
        while (current is InvocationExpressionSyntax inv)
        {
            calls.Add(inv);
            if (inv.Expression is MemberAccessExpressionSyntax memberAccess)
            {
                current = memberAccess.Expression;
            }
            else
            {
                break;
            }
        }

        calls.Reverse();
        return calls;
    }

    private static bool IsRuleForCall(InvocationExpressionSyntax rootCall)
    {
        var rootName = rootCall.Expression switch
        {
            IdentifierNameSyntax id => id.Identifier.ValueText,
            GenericNameSyntax gen => gen.Identifier.ValueText,
            MemberAccessExpressionSyntax ma => ma.Name.Identifier.ValueText,
            _ => null,
        };

        return string.Equals(rootName, "RuleFor", StringComparison.Ordinal) &&
            rootCall.ArgumentList.Arguments.Count == 1;
    }

    private static List<RuleCallModel> ParseRuleCalls(
        List<InvocationExpressionSyntax> calls,
        ITypeSymbol targetType,
        ITypeSymbol propertyType,
        SemanticModel semanticModel,
        List<DiagnosticInfo> diagnostics,
        ref LambdaExpressionModel? customDisplayName,
        ref string? overridePropertyName,
        ref CascadeModeKind cascadeModeOverride,
        List<PropertyRuleModel> dependentRules,
        CancellationToken ct)
    {
        var ruleCalls = new List<RuleCallModel>();
        for (var i = 1; i < calls.Count; i++)
        {
            var call = calls[i];
            if (call.Expression is not MemberAccessExpressionSyntax ma)
            {
                ReportUnsupported(call, diagnostics, ct);
                continue;
            }

            var methodName = ma.Name.Identifier.ValueText;
            if (TryParseRuleOptionCall(
                    call,
                    methodName,
                    targetType,
                    ruleCalls,
                    semanticModel,
                    diagnostics,
                    ref customDisplayName,
                    ref overridePropertyName,
                    ref cascadeModeOverride,
                    dependentRules,
                    ct))
            {
                continue;
            }

            if (PredicateRuleParser.IsPredicateRuleMethod(methodName))
            {
                if (PredicateRuleParser.TryParse(call, methodName, targetType, propertyType, semanticModel, ct, out var predCall, out var predDiag))
                {
                    ruleCalls.Add(predCall!);
                }
                else if (predDiag is not null)
                {
                    diagnostics.Add(predDiag);
                }

                continue;
            }

            if (!TryParseBuiltInRuleCall(call, methodName, propertyType, semanticModel, ct, out var ruleCall))
            {
                ReportUnsupported(call, diagnostics, ct);
                continue;
            }

            ruleCalls.Add(ruleCall!);
        }

        return ruleCalls;
    }

    private static bool TryParseBuiltInRuleCall(
        InvocationExpressionSyntax call,
        string methodName,
        ITypeSymbol propertyType,
        SemanticModel semanticModel,
        CancellationToken ct,
        out RuleCallModel? ruleCall)
    {
        if (ComparisonRuleParser.IsComparisonRuleMethod(methodName))
        {
            return ComparisonRuleParser.TryParse(call, methodName, propertyType, semanticModel, ct, out ruleCall);
        }

        if (StringFormatRuleParser.IsStringFormatRuleMethod(methodName))
        {
            return StringFormatRuleParser.TryParse(call, methodName, semanticModel, ct, out ruleCall);
        }

        if (NumericEnumRuleParser.IsNumericEnumRuleMethod(methodName))
        {
            return NumericEnumRuleParser.TryParse(call, methodName, propertyType, semanticModel, ct, out ruleCall);
        }

        return NullRangeRuleParser.TryParseRuleCall(call, methodName, semanticModel, ct, out ruleCall);
    }

    private static bool TryParseRuleOptionCall(
        InvocationExpressionSyntax call,
        string methodName,
        ITypeSymbol targetType,
        List<RuleCallModel> ruleCalls,
        SemanticModel semanticModel,
        List<DiagnosticInfo> diagnostics,
        ref LambdaExpressionModel? customDisplayName,
        ref string? overridePropertyName,
        ref CascadeModeKind cascadeModeOverride,
        List<PropertyRuleModel> dependentRules,
        CancellationToken ct)
    {
        var args = call.ArgumentList.Arguments;
        if (args.Count != 1)
        {
            return false;
        }

        var argExpr = args[0].Expression;

        switch (methodName)
        {
            case "Cascade":
                if (TryParseCascadeModeConstant(argExpr, semanticModel, ct, out var mode))
                {
                    cascadeModeOverride = mode;
                }
                else
                {
                    ReportUnsupported(call, diagnostics, ct);
                }

                return true;

            case "WithName":
                if (TryParseStringOrLambda(argExpr, semanticModel, ct, out var nameModel))
                {
                    customDisplayName = nameModel;
                }
                else
                {
                    ReportUnsupported(call, diagnostics, ct);
                }

                return true;

            case "OverridePropertyName":
                if (TryParseOverridePropertyName(argExpr, targetType, semanticModel, ct, out var propName))
                {
                    overridePropertyName = propName;
                }
                else
                {
                    ReportUnsupported(call, diagnostics, ct);
                }

                return true;

            case "DependentRules":
                if (!TryParseDependentRules(argExpr, semanticModel, targetType, dependentRules, diagnostics, ct))
                {
                    ReportUnsupported(call, diagnostics, ct);
                }

                return true;

            default:
                return TryParseValidatorScopedOption(call, methodName, argExpr, ruleCalls, semanticModel, diagnostics, ct);
        }
    }

    private static bool TryParseValidatorScopedOption(
        InvocationExpressionSyntax call,
        string methodName,
        ExpressionSyntax argExpr,
        List<RuleCallModel> ruleCalls,
        SemanticModel semanticModel,
        List<DiagnosticInfo> diagnostics,
        CancellationToken ct)
    {
        switch (methodName)
        {
            case "WithMessage":
                ApplyOptionOrReport(call, ruleCalls, diagnostics, TryParseStringOrLambda(argExpr, semanticModel, ct, out var msgModel), static (opt, m) => opt with { CustomMessage = m }, msgModel, ct);
                return true;

            case "WithErrorCode":
                var errCodeConst = semanticModel.GetConstantValue(argExpr, ct);
                ApplyOptionOrReport(call, ruleCalls, diagnostics, errCodeConst.HasValue && errCodeConst.Value is string, static (opt, c) => opt with { CustomErrorCode = c }, errCodeConst.Value as string, ct);
                return true;

            case "WithSeverity":
                ApplyOptionOrReport(call, ruleCalls, diagnostics, TryParseSeverityOption(argExpr, semanticModel, ct, out var sevModel), static (opt, s) => opt with { CustomSeverity = s }, sevModel, ct);
                return true;

            case "WithState":
                ApplyOptionOrReport(call, ruleCalls, diagnostics, LambdaQualificationRewriter.TryLowerLambda(argExpr, semanticModel, "object?", ct, out var stateModel), static (opt, s) => opt with { CustomState = s }, stateModel, ct);
                return true;

            case "OnFailure":
                ApplyOptionOrReport(call, ruleCalls, diagnostics, LambdaQualificationRewriter.TryLowerLambda(argExpr, semanticModel, null, ct, out var onFailureModel), AppendOnFailureCallback, onFailureModel!, ct);
                return true;

            default:
                return false;
        }
    }

    private static void ApplyOptionOrReport<TArg>(
        InvocationExpressionSyntax call,
        List<RuleCallModel> ruleCalls,
        List<DiagnosticInfo> diagnostics,
        bool parsed,
        Func<RuleOptionsModel, TArg, RuleOptionsModel> updater,
        TArg arg,
        CancellationToken ct)
    {
        if (ruleCalls.Count == 0 || !parsed)
        {
            ReportUnsupported(call, diagnostics, ct);
            return;
        }

        UpdateLastRuleOptions(ruleCalls, updater, arg);
    }

    private static RuleOptionsModel AppendOnFailureCallback(RuleOptionsModel opt, LambdaExpressionModel callback)
    {
        var existing = opt.OnFailureCallbacks;
        var next = new LambdaExpressionModel[existing.Length + 1];
        for (var j = 0; j < existing.Length; j++)
        {
            next[j] = existing[j];
        }

        next[existing.Length] = callback;
        return opt with { OnFailureCallbacks = new EquatableArray<LambdaExpressionModel>(next) };
    }

    private static void UpdateLastRuleOptions<TArg>(
        List<RuleCallModel> ruleCalls,
        Func<RuleOptionsModel, TArg, RuleOptionsModel> updater,
        TArg arg)
    {
        var lastIndex = ruleCalls.Count - 1;
        var last = ruleCalls[lastIndex];
        var options = last.Options ?? new RuleOptionsModel();
        ruleCalls[lastIndex] = last with { Options = updater(options, arg) };
    }

    private static bool TryParseStringOrLambda(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out LambdaExpressionModel? model)
    {
        model = null;
        var constant = semanticModel.GetConstantValue(expr, ct);
        if (constant.HasValue && constant.Value is string strVal)
        {
            model = new LambdaExpressionModel(OptionExpressionKind.ConstantString, strVal);
            return true;
        }

        return LambdaQualificationRewriter.TryLowerLambda(expr, semanticModel, "string", ct, out model);
    }

    private static bool TryParseSeverityOption(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        CancellationToken ct,
        out LambdaExpressionModel? model)
    {
        model = null;
        var constant = semanticModel.GetConstantValue(expr, ct);
        if (constant.HasValue && constant.Value is int intVal)
        {
            var sevName = intVal switch
            {
                0 => "global::AotValidation.Severity.Error",
                1 => "global::AotValidation.Severity.Warning",
                2 => "global::AotValidation.Severity.Info",
                _ => null,
            };

            if (sevName is not null)
            {
                model = new LambdaExpressionModel(OptionExpressionKind.ConstantSeverity, sevName);
                return true;
            }
        }

        return LambdaQualificationRewriter.TryLowerLambda(expr, semanticModel, "global::AotValidation.Severity", ct, out model);
    }

    private static bool TryParseOverridePropertyName(
        ExpressionSyntax expr,
        ITypeSymbol targetType,
        SemanticModel semanticModel,
        CancellationToken ct,
        out string? propertyName)
    {
        propertyName = null;
        var constant = semanticModel.GetConstantValue(expr, ct);
        if (constant.HasValue && constant.Value is string strVal)
        {
            propertyName = strVal;
            return true;
        }

        if (NullRangeRuleParser.TryParseTargetProperty(expr, semanticModel, targetType, ct, out var targetInfo))
        {
            propertyName = targetInfo.PropertyName;
            return true;
        }

        return false;
    }

    private static bool TryParseDependentRules(
        ExpressionSyntax expr,
        SemanticModel semanticModel,
        ITypeSymbol targetType,
        List<PropertyRuleModel> dependentRules,
        List<DiagnosticInfo> diagnostics,
        CancellationToken ct)
    {
        if (expr is not ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 0 } lambda)
        {
            return false;
        }

        if (lambda.Body is BlockSyntax block)
        {
            foreach (var stmt in block.Statements)
            {
                if (stmt is ExpressionStatementSyntax exprStmt)
                {
                    ExtractRuleChain(exprStmt.Expression, semanticModel, targetType, dependentRules, diagnostics, ct);
                }
            }

            return true;
        }

        if (lambda.Body is ExpressionSyntax bodyExpr)
        {
            ExtractRuleChain(bodyExpr, semanticModel, targetType, dependentRules, diagnostics, ct);
            return true;
        }

        return false;
    }

    private static void ReportUnsupported(SyntaxNode node, List<DiagnosticInfo> diagnostics, CancellationToken ct)
    {
        var diag = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, node, ct: ct);
        if (diag is not null)
        {
            diagnostics.Add(diag);
        }
    }
}
