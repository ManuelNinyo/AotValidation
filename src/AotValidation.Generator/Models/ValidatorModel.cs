namespace AotValidation.Generator.Models;

internal enum RuleKind
{
    NotNull,
    NotEmpty,
    MinimumLength,
    MaximumLength,
}

internal sealed record RuleCallModel(RuleKind Kind, int Argument);

internal sealed record PropertyRuleModel(
    string PropertyName,
    bool IsString,
    EquatableArray<RuleCallModel> Rules);

internal sealed record ValidatorModel(
    string FullyQualifiedName,
    string SafeIdentifier,
    string TargetTypeFullyQualifiedName,
    bool IsBridge,
    EquatableArray<PropertyRuleModel> PropertyRules);

internal sealed record ValidatorExtraction(
    ValidatorModel Model,
    EquatableArray<DiagnosticInfo> Diagnostics);
