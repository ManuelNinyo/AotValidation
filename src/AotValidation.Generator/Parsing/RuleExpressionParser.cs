using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AotValidation.Generator.Parsing;

internal static class RuleExpressionParser
{
    public static void ExtractRuleChain(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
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

        if (!TryExtractDirectProperty(rootCall.ArgumentList.Arguments[0].Expression, semanticModel, out var propSymbol, ct))
        {
            diagnostics.Add(DiagnosticInfo.FromNode(DiagnosticKind.UnsupportedExpression, rootCall));
            return;
        }

        var ruleCalls = ParseRuleCalls(calls, semanticModel, diagnostics, ct);
        if (ruleCalls.Count > 0)
        {
            var isString = propSymbol!.Type.SpecialType == SpecialType.System_String;
            propertyRules.Add(new PropertyRuleModel(
                propSymbol.Name,
                isString,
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

    private static bool TryExtractDirectProperty(
        ExpressionSyntax lambdaExpr,
        SemanticModel semanticModel,
        out IPropertySymbol? propertySymbol,
        CancellationToken ct)
    {
        propertySymbol = null;

        string? parameterName;
        CSharpSyntaxNode? body;

        switch (lambdaExpr)
        {
            case SimpleLambdaExpressionSyntax simple:
                parameterName = simple.Parameter.Identifier.ValueText;
                body = simple.Body;
                break;
            case ParenthesizedLambdaExpressionSyntax parenthesized when parenthesized.ParameterList.Parameters.Count == 1:
                parameterName = parenthesized.ParameterList.Parameters[0].Identifier.ValueText;
                body = parenthesized.Body;
                break;
            default:
                return false;
        }

        if (body is not MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax receiverId } memberBody ||
            !string.Equals(receiverId.Identifier.ValueText, parameterName, StringComparison.Ordinal))
        {
            return false;
        }

        if (semanticModel.GetSymbolInfo(memberBody, ct).Symbol is not IPropertySymbol propSymbol)
        {
            return false;
        }

        propertySymbol = propSymbol;
        return true;
    }

    private static List<RuleCallModel> ParseRuleCalls(
        List<InvocationExpressionSyntax> calls,
        SemanticModel semanticModel,
        List<DiagnosticInfo> diagnostics,
        CancellationToken ct)
    {
        var ruleCalls = new List<RuleCallModel>();
        for (var i = 1; i < calls.Count; i++)
        {
            var call = calls[i];
            if (call.Expression is not MemberAccessExpressionSyntax ma ||
                !TryParseRuleCall(call, ma.Name.Identifier.ValueText, semanticModel, out var ruleCall, ct))
            {
                diagnostics.Add(DiagnosticInfo.FromNode(DiagnosticKind.UnsupportedExpression, call));
                continue;
            }

            ruleCalls.Add(ruleCall!);
        }

        return ruleCalls;
    }

    private static bool TryParseRuleCall(
        InvocationExpressionSyntax call,
        string methodName,
        SemanticModel semanticModel,
        out RuleCallModel? ruleCall,
        CancellationToken ct)
    {
        switch (methodName)
        {
            case "NotNull" when call.ArgumentList.Arguments.Count == 0:
                ruleCall = new RuleCallModel(RuleKind.NotNull, 0);
                return true;
            case "NotEmpty" when call.ArgumentList.Arguments.Count == 0:
                ruleCall = new RuleCallModel(RuleKind.NotEmpty, 0);
                return true;
            case "MinimumLength" when TryGetIntConstant(call, semanticModel, out var minLen, ct):
                ruleCall = new RuleCallModel(RuleKind.MinimumLength, minLen);
                return true;
            case "MaximumLength" when TryGetIntConstant(call, semanticModel, out var maxLen, ct):
                ruleCall = new RuleCallModel(RuleKind.MaximumLength, maxLen);
                return true;
            default:
                ruleCall = null;
                return false;
        }
    }

    private static bool TryGetIntConstant(
        InvocationExpressionSyntax call,
        SemanticModel semanticModel,
        out int value,
        CancellationToken ct)
    {
        if (call.ArgumentList.Arguments.Count == 1)
        {
            var opt = semanticModel.GetConstantValue(call.ArgumentList.Arguments[0].Expression, ct);
            if (opt.HasValue && opt.Value is int intVal)
            {
                value = intVal;
                return true;
            }
        }

        value = 0;
        return false;
    }
}
