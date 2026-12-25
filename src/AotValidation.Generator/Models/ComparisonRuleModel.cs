namespace AotValidation.Generator.Models;

internal enum ComparisonOperandKind
{
    StaticExpression,
    Property,
}

internal enum ComparisonStrategy
{
    StringOrdinal,
    DirectOperator,
    GenericHelper,
}

internal sealed record ComparisonRuleModel(
    ComparisonOperandKind OperandKind,
    string OperandExpression,
    string? StaticMessageLiteral,
    bool PropertyIsNullableValueType,
    bool OperandIsNullableValueType,
    string NonNullablePropertyTypeFqn,
    ComparisonStrategy Strategy,
    string? ComparerExpression,
    string? ComparerTypeFqn,
    bool ComparerRequiresStaticField);
