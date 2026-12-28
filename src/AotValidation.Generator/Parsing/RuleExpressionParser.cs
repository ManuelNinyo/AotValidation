using AotValidation.Generator.Models;
using AotValidation.Generator.Rules;
using Microsoft.CodeAnalysis;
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
            var diag = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, rootCall, ct: ct);
            if (diag is not null)
            {
                diagnostics.Add(diag);
            }

            return;
        }

        var ruleCalls = ParseRuleCalls(calls, targetInfo.LeafType, semanticModel, diagnostics, ct);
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
                new EquatableArray<RuleCallModel>(ruleCalls.ToArray())));
        }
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
        ITypeSymbol propertyType,
        SemanticModel semanticModel,
        List<DiagnosticInfo> diagnostics,
        CancellationToken ct)
    {
        var ruleCalls = new List<RuleCallModel>();
        for (var i = 1; i < calls.Count; i++)
        {
            var call = calls[i];
            if (call.Expression is not MemberAccessExpressionSyntax ma)
            {
                var diag = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, call, ct: ct);
                if (diag is not null)
                {
                    diagnostics.Add(diag);
                }

                continue;
            }

            var methodName = ma.Name.Identifier.ValueText;
            RuleCallModel? ruleCall;
            bool parsed;
            if (ComparisonRuleParser.IsComparisonRuleMethod(methodName))
            {
                parsed = ComparisonRuleParser.TryParse(call, methodName, propertyType, semanticModel, ct, out ruleCall);
            }
            else if (StringFormatRuleParser.IsStringFormatRuleMethod(methodName))
            {
                parsed = StringFormatRuleParser.TryParse(call, methodName, semanticModel, ct, out ruleCall);
            }
            else if (NumericEnumRuleParser.IsNumericEnumRuleMethod(methodName))
            {
                parsed = NumericEnumRuleParser.TryParse(call, methodName, propertyType, semanticModel, ct, out ruleCall);
            }
            else
            {
                parsed = NullRangeRuleParser.TryParseRuleCall(call, methodName, semanticModel, ct, out ruleCall);
            }

            if (!parsed)
            {
                var diag = DiagnosticInfo.FromNodeIfNotSuppressed(DiagnosticKind.UnsupportedExpression, call, ct: ct);
                if (diag is not null)
                {
                    diagnostics.Add(diag);
                }

                continue;
            }

            ruleCalls.Add(ruleCall!);
        }

        return ruleCalls;
    }
}
