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
    Must,
    Custom,
}

internal enum OperandKind
{
    None,
    Constant,
    Property,
    StaticExpr,
    HoistedStatic,
}

internal enum CascadeModeKind
{
    Unspecified = 0,
    Continue = 1,
    Stop = 2,
}

internal enum OptionExpressionKind
{
    None = 0,
    ConstantString = 1,
    ConstantSeverity = 2,
    InlineExpression = 3,
    BlockLambda = 4,
}

internal sealed record LambdaExpressionModel(
    OptionExpressionKind Kind,
    string Code,
    int ParameterCount = 0,
    string? Parameter0Name = null,
    string? Parameter1Name = null,
    string? Parameter2Name = null,
    string? ReturnTypeFqn = null);

internal sealed record RuleOptionsModel(
    LambdaExpressionModel? CustomMessage = null,
    string? CustomErrorCode = null,
    LambdaExpressionModel? CustomSeverity = null,
    LambdaExpressionModel? CustomState = null,
    EquatableArray<LambdaExpressionModel> OnFailureCallbacks = default);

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
    RuleOptionsModel? Options = null,
    StringFormatRuleModel? StringFormat = null,
    NumericEnumRuleModel? NumericEnum = null,
    PredicateRuleModel? Predicate = null);

internal sealed record PropertyRuleModel(
    string PropertyName,
    string DisplayName,
    string ValueAccessExpression,
    PropertyTypeKind TypeKind,
    string TypeFullyQualifiedName,
    string? ElementOrUnderlyingTypeName,
    bool SupportsDirectComparison,
    EquatableArray<RuleCallModel> Rules,
    LambdaExpressionModel? CustomDisplayName = null,
    string? OverridePropertyName = null,
    CascadeModeKind CascadeModeOverride = CascadeModeKind.Unspecified,
    EquatableArray<PropertyRuleModel> DependentRules = default);

internal sealed record ValidatorModel(
    string FullyQualifiedName,
    string SafeIdentifier,
    string TargetTypeFullyQualifiedName,
    bool IsBridge,
    EquatableArray<PropertyRuleModel> PropertyRules,
    CascadeModeKind ClassLevelCascadeMode = CascadeModeKind.Unspecified,
    CascadeModeKind RuleLevelCascadeMode = CascadeModeKind.Unspecified);

internal sealed record ValidatorExtraction(
    ValidatorModel Model,
    EquatableArray<DiagnosticInfo> Diagnostics);
