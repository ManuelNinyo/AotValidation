namespace AotValidation.Generator.Models;

internal enum EmailModeKind
{
    AspNetCoreCompatible,
    Net4xRegex,
}

internal enum RegexSourceKind
{
    None,
    ConstantPattern,
    StaticRegexExpression,
    PropertyPattern,
    PropertyRegex,
}

internal sealed record StringFormatRuleModel(
    EmailModeKind EmailMode,
    RegexSourceKind RegexSource,
    string? PatternOrExpression,
    int RegexOptionsValue);
