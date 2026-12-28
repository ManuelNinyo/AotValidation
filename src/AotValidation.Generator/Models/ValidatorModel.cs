namespace AotValidation.Generator.Models;

internal enum PropertyTypeKind
{
    Reference,
    Object,
    String,
    Array,
    List,
    GenericCollection,
    ReadOnlyCollection,
    NonGenericCollection,
    GenericEnumerable,
    NonGenericEnumerable,
    PrimitiveValueType,
    EnumValueType,
    OtherValueType,
    NullablePrimitive,
    NullableEnum,
    NullableOtherValueType,
}

internal enum RuleKind
{
    NotNull,
    Null,
    NotEmpty,
    Empty,
    Length,
    MinimumLength,
    MaximumLength,
    ExactLength,
    InclusiveBetween,
    ExclusiveBetween,
    Equal,
    NotEqual,
    GreaterThan,
    GreaterThanOrEqualTo,
    LessThan,
    LessThanOrEqualTo,
    EmailAddress,
    CreditCard,
    Matches,
    PrecisionScale,
    IsInEnum,
    IsEnumName,
}

internal enum OperandKind
{
    None,
    Constant,
    Property,
    StaticExpr,
    HoistedStatic,
}

internal sealed record RuleOperand(
    OperandKind Kind,
    string Expression,
    string TypeFullyQualifiedName);

internal sealed record RuleCallModel(
    RuleKind Kind,
    RuleOperand? FirstOperand,
    RuleOperand? SecondOperand,
    RuleOperand? ComparerOperand,
    ComparisonRuleModel? Comparison = null,
    StringFormatRuleModel? StringFormat = null,
    NumericEnumRuleModel? NumericEnum = null);

internal sealed record PropertyRuleModel(
    string PropertyName,
    string DisplayName,
    string ValueAccessExpression,
    PropertyTypeKind TypeKind,
    string TypeFullyQualifiedName,
    string? ElementOrUnderlyingTypeName,
    bool SupportsDirectComparison,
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
