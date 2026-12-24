using System.Text;
using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis.CSharp;

namespace AotValidation.Generator.Emission;

internal static class RuleEmitter
{
    public static void EmitRuleCheck(
        StringBuilder sb,
        PropertyRuleModel propRule,
        RuleCallModel rule,
        string failureType)
    {
        var propAccess = EscapeIdentifier(propRule.PropertyName);
        var (condition, message) = rule.Kind switch
        {
            RuleKind.NotNull => (
                $"instance.{propAccess} is null",
                $"'{propRule.PropertyName}' must not be empty."),
            RuleKind.NotEmpty when propRule.IsString => (
                $"global::AotValidation.Internal.ValidationHelpers.IsNullOrWhiteSpace(instance.{propAccess})",
                $"'{propRule.PropertyName}' must not be empty."),
            RuleKind.NotEmpty => (
                $"global::System.Collections.Generic.EqualityComparer<object?>.Default.Equals(instance.{propAccess}, null)",
                $"'{propRule.PropertyName}' must not be empty."),
            RuleKind.MinimumLength => (
                $"global::AotValidation.Internal.ValidationHelpers.FailsMinimumLength(instance.{propAccess}, {rule.Argument})",
                $"The length of '{propRule.PropertyName}' must be at least {rule.Argument} characters."),
            RuleKind.MaximumLength => (
                $"global::AotValidation.Internal.ValidationHelpers.FailsMaximumLength(instance.{propAccess}, {rule.Argument})",
                $"The length of '{propRule.PropertyName}' must be {rule.Argument} characters or fewer."),
            _ => (string.Empty, string.Empty),
        };

        if (condition.Length == 0)
        {
            return;
        }

        var propNameLiteral = SymbolDisplay.FormatLiteral(propRule.PropertyName, quote: true);
        var messageLiteral = SymbolDisplay.FormatLiteral(message, quote: true);

        sb.AppendLine($"            if ({condition})");
        sb.AppendLine("            {");
        sb.AppendLine($"                errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
        sb.AppendLine($"                errors.Add(new {failureType}({propNameLiteral}, {messageLiteral}, instance.{propAccess}));");
        sb.AppendLine("            }");
    }

    private static string EscapeIdentifier(string identifier) =>
        SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None
            ? "@" + identifier
            : identifier;
}
