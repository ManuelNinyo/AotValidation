#pragma warning disable MA0048, MA0062, CA1028, CA1711, S1939, S2342, S2344, S2346, S4070 // Test fixtures and enum types intentionally match FluentValidation test suite.
using AotValidation;
using Xunit;

namespace AotValidation.Tests;

internal enum EnumGender
{
    Female = 1,
    Male = 2,
}

[Flags]
internal enum SByteFlagsEnum : sbyte
{
    A = 0,
    B = 1,
    C = 2,
}

[Flags]
internal enum ByteFlagsEnum : byte
{
    A = 0,
    B = 1,
    C = 2,
}

[Flags]
internal enum Int16FlagsEnum : short
{
    A = 0,
    B = 1,
    C = 2,
}

[Flags]
internal enum UInt16FlagsEnum : ushort
{
    A = 0,
    B = 1,
    C = 2,
}

[Flags]
internal enum Int32FlagsEnum : int
{
    A = 0,
    B = 1,
    C = 2,
}

[Flags]
internal enum UInt32FlagsEnum : uint
{
    A = 0,
    B = 1,
    C = 2,
}

[Flags]
internal enum Int64FlagsEnum : long
{
    A = 0,
    B = 1,
    C = 2,
}

[Flags]
internal enum UInt64FlagsEnum : ulong
{
    A = 0,
    B = 1,
    C = 2,
}

[Flags]
internal enum EnumWithNegatives
{
    All = ~0,
    Bar = 1,
    Foo = 2,
}

[Flags]
internal enum EnumWithOverlappingFlags
{
    A = 3,
    B = 4,
    C = 5,
}

internal sealed class EnumPerson
{
    public EnumGender Gender { get; set; }
}

internal sealed class NullableEnumPerson
{
    public EnumGender? Gender { get; set; }
}

internal sealed class FlagsEnumPoco
{
    public SByteFlagsEnum SByteValue { get; set; }

    public ByteFlagsEnum ByteValue { get; set; }

    public Int16FlagsEnum Int16Value { get; set; }

    public UInt16FlagsEnum UInt16Value { get; set; }

    public Int32FlagsEnum Int32Value { get; set; }

    public UInt32FlagsEnum UInt32Value { get; set; }

    public Int64FlagsEnum Int64Value { get; set; }

    public UInt64FlagsEnum UInt64Value { get; set; }

    public EnumWithNegatives EnumWithNegativesValue { get; set; }

    public EnumWithOverlappingFlags EnumWithOverlappingFlagsValue { get; set; }

    public void PopulateWithValidValues()
    {
        SByteValue = SByteFlagsEnum.B | SByteFlagsEnum.C;
        ByteValue = ByteFlagsEnum.B | ByteFlagsEnum.C;
        Int16Value = Int16FlagsEnum.B | Int16FlagsEnum.C;
        UInt16Value = UInt16FlagsEnum.B | UInt16FlagsEnum.C;
        Int32Value = Int32FlagsEnum.B | Int32FlagsEnum.C;
        UInt32Value = UInt32FlagsEnum.B | UInt32FlagsEnum.C;
        Int64Value = Int64FlagsEnum.B | Int64FlagsEnum.C;
        UInt64Value = UInt64FlagsEnum.B | UInt64FlagsEnum.C;
        EnumWithNegativesValue = EnumWithNegatives.Bar;
        EnumWithOverlappingFlagsValue = EnumWithOverlappingFlags.A;
    }

    public void PopulateWithInvalidPositiveValues()
    {
        SByteValue = (SByteFlagsEnum)123;
        ByteValue = (ByteFlagsEnum)123;
        Int16Value = (Int16FlagsEnum)123;
        UInt16Value = (UInt16FlagsEnum)123;
        Int32Value = (Int32FlagsEnum)123;
        UInt32Value = (UInt32FlagsEnum)123;
        Int64Value = (Int64FlagsEnum)123;
        UInt64Value = (UInt64FlagsEnum)123;
        EnumWithNegativesValue = (EnumWithNegatives)123;
        EnumWithOverlappingFlagsValue = (EnumWithOverlappingFlags)123;
    }

    public void PopulateWithInvalidNegativeValues()
    {
        SByteValue = (SByteFlagsEnum)(-123);
        Int16Value = (Int16FlagsEnum)(-123);
        Int32Value = (Int32FlagsEnum)(-123);
        Int64Value = (Int64FlagsEnum)(-123);
        EnumWithNegativesValue = (EnumWithNegatives)(-123);
        EnumWithOverlappingFlagsValue = (EnumWithOverlappingFlags)(-123);
    }
}

internal sealed class GenderEnumValidator : AbstractValidator<EnumPerson>
{
    public GenderEnumValidator()
    {
        RuleFor(x => x.Gender).IsInEnum();
    }
}

internal sealed class NullableGenderEnumValidator : AbstractValidator<NullableEnumPerson>
{
    public NullableGenderEnumValidator()
    {
        RuleFor(x => x.Gender).IsInEnum();
    }
}

internal sealed class OverlappingFlagsValidator : AbstractValidator<FlagsEnumPoco>
{
    public OverlappingFlagsValidator()
    {
        RuleFor(x => x.EnumWithOverlappingFlagsValue).IsInEnum();
    }
}

internal sealed class AllFlagsEnumValidator : AbstractValidator<FlagsEnumPoco>
{
    public AllFlagsEnumValidator()
    {
        RuleFor(x => x.SByteValue).IsInEnum();
        RuleFor(x => x.ByteValue).IsInEnum();
        RuleFor(x => x.Int16Value).IsInEnum();
        RuleFor(x => x.UInt16Value).IsInEnum();
        RuleFor(x => x.Int32Value).IsInEnum();
        RuleFor(x => x.UInt32Value).IsInEnum();
        RuleFor(x => x.Int64Value).IsInEnum();
        RuleFor(x => x.UInt64Value).IsInEnum();
        RuleFor(x => x.EnumWithNegativesValue).IsInEnum();
        RuleFor(x => x.EnumWithOverlappingFlagsValue).IsInEnum();
    }
}

public sealed class EnumValidatorTests
{
    private readonly GenderEnumValidator _validator = new();

    [Fact]
    public void IsValidTests()
    {
        Assert.True(_validator.Validate(new EnumPerson { Gender = EnumGender.Female }).IsValid);
        Assert.True(_validator.Validate(new EnumPerson { Gender = EnumGender.Male }).IsValid);
        Assert.True(_validator.Validate(new EnumPerson { Gender = (EnumGender)1 }).IsValid);
    }

    [Fact]
    public void When_the_enum_is_not_initialized_with_valid_value_then_the_validator_should_fail()
    {
        var result = _validator.Validate(new EnumPerson());
        Assert.False(result.IsValid);
    }

    [Fact]
    public void When_the_enum_is_initialized_with_invalid_value_then_the_validator_should_fail()
    {
        var result = _validator.Validate(new EnumPerson { Gender = (EnumGender)3 });
        Assert.False(result.IsValid);
    }

    [Fact]
    public void When_validation_fails_the_default_error_should_be_set()
    {
        var result = _validator.Validate(new EnumPerson());
        var error = Assert.Single(result.Errors);
        Assert.Equal("'Gender' has a range of values which does not include '0'.", error.ErrorMessage);
        Assert.Equal("EnumValidator", error.ErrorCode);
    }

    [Fact]
    public void Nullable_enum_valid_when_property_value_is_null()
    {
        var validator = new NullableGenderEnumValidator();
        Assert.True(validator.Validate(new NullableEnumPerson()).IsValid);
    }

    [Fact]
    public void Nullable_enum_valid_when_value_specified()
    {
        var validator = new NullableGenderEnumValidator();
        Assert.True(validator.Validate(new NullableEnumPerson { Gender = EnumGender.Male }).IsValid);
    }

    [Fact]
    public void Nullable_enum_invalid_when_bad_value_specified()
    {
        var validator = new NullableGenderEnumValidator();
        Assert.False(validator.Validate(new NullableEnumPerson { Gender = (EnumGender)42 }).IsValid);
    }

    [Fact]
    public void Flags_enum_valid_when_using_bitwise_value()
    {
        var validator = new AllFlagsEnumValidator();
        var poco = new FlagsEnumPoco();
        poco.PopulateWithValidValues();

        Assert.True(validator.Validate(poco).IsValid);

        poco.EnumWithNegativesValue = EnumWithNegatives.All;
        Assert.True(validator.Validate(poco).IsValid);
    }

    [Fact]
    public void Flags_enum_with_overlapping_flags_valid_when_using_bitwise_value()
    {
        var validator = new OverlappingFlagsValidator();
        var poco = new FlagsEnumPoco();

        poco.EnumWithOverlappingFlagsValue = EnumWithOverlappingFlags.A | EnumWithOverlappingFlags.B;
        Assert.True(validator.Validate(poco).IsValid);

        poco.EnumWithOverlappingFlagsValue = EnumWithOverlappingFlags.B | EnumWithOverlappingFlags.C;
        Assert.True(validator.Validate(poco).IsValid);

        poco.EnumWithOverlappingFlagsValue = EnumWithOverlappingFlags.A | EnumWithOverlappingFlags.C;
        Assert.True(validator.Validate(poco).IsValid);

        poco.EnumWithOverlappingFlagsValue = EnumWithOverlappingFlags.A | EnumWithOverlappingFlags.B | EnumWithOverlappingFlags.C;
        Assert.True(validator.Validate(poco).IsValid);
    }

    [Fact]
    public void Flags_enum_validates_correctly_when_using_zero_value()
    {
        var validator = new AllFlagsEnumValidator();
        var result = validator.Validate(new FlagsEnumPoco());

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "EnumWithNegativesValue", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "EnumWithOverlappingFlagsValue", StringComparison.Ordinal));
    }

    [Fact]
    public void Flags_enum_invalid_when_using_outofrange_positive_value()
    {
        var validator = new AllFlagsEnumValidator();
        var poco = new FlagsEnumPoco();
        poco.PopulateWithInvalidPositiveValues();

        var result = validator.Validate(poco);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "ByteValue", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "SByteValue", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "Int16Value", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "UInt16Value", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "Int32Value", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "UInt32Value", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "Int64Value", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "UInt64Value", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "EnumWithNegativesValue", StringComparison.Ordinal));
    }

    [Fact]
    public void Flags_enum_invalid_when_using_outofrange_negative_value()
    {
        var validator = new AllFlagsEnumValidator();
        var poco = new FlagsEnumPoco();
        poco.PopulateWithInvalidNegativeValues();

        var result = validator.Validate(poco);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "SByteValue", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "Int16Value", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "Int32Value", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => string.Equals(e.PropertyName, "Int64Value", StringComparison.Ordinal));
    }

    [Fact]
    public void Happy_path_allocates_zero_bytes()
    {
        var nullableValidator = new NullableGenderEnumValidator();
        var flagsValidator = new AllFlagsEnumValidator();

        var person = new EnumPerson { Gender = EnumGender.Female };
        var nullablePerson = new NullableEnumPerson { Gender = EnumGender.Male };
        var poco = new FlagsEnumPoco();
        poco.PopulateWithValidValues();

        // Warm up JIT.
        Assert.True(_validator.Validate(person).IsValid);
        Assert.True(nullableValidator.Validate(nullablePerson).IsValid);
        Assert.True(flagsValidator.Validate(poco).IsValid);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var r1 = _validator.Validate(person);
        var r2 = nullableValidator.Validate(nullablePerson);
        var r3 = flagsValidator.Validate(poco);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.True(r1.IsValid);
        Assert.True(r2.IsValid);
        Assert.True(r3.IsValid);
        Assert.Equal(0, after - before);
    }
}
