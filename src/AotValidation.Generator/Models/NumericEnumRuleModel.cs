namespace AotValidation.Generator.Models;

internal sealed record NumericEnumRuleModel(
    int Precision,
    int Scale,
    bool IgnoreTrailingZeros,
    string? EnumTypeFullyQualifiedName,
    string? EnumUnderlyingTypeKeyword,
    bool IsFlagsEnum,
    bool HasZeroMember,
    bool CaseSensitive,
    EquatableArray<string> EnumMemberNames,
    EquatableArray<ulong> EnumDistinctRawValues);
