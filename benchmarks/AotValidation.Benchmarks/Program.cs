#pragma warning disable MA0048 // BenchmarkDotNet single-file runner.
using AotValidation;
using AotValidation.Benchmarks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using FV = FluentValidation;

BenchmarkRunner.Run<ValidationBenchmarks>();

namespace AotValidation.Benchmarks
{
    [MemoryDiagnoser]
    public class ValidationBenchmarks
    {
        private readonly AotCustomerValidator _aotValidator = new();
        private readonly FluentCustomerValidator _fluentValidator = new();

        private readonly Customer _valid = new() { Name = "Ada Lovelace", Code = "C001" };
        private readonly Customer _invalid = new() { Name = "A", Code = "   " };

        [Benchmark(Baseline = true)]
        public bool FluentValidation_Valid() => _fluentValidator.Validate(_valid).IsValid;

        [Benchmark]
        public bool AotValidation_Valid() => _aotValidator.Validate(_valid).IsValid;

        [Benchmark]
        public int FluentValidation_Invalid() => _fluentValidator.Validate(_invalid).Errors.Count;

        [Benchmark]
        public int AotValidation_Invalid() => _aotValidator.Validate(_invalid).Errors.Count;
    }

    public sealed class Customer
    {
        public string? Name { get; set; }

        public string? Code { get; set; }
    }

    public sealed class AotCustomerValidator : AbstractValidator<Customer>
    {
        public AotCustomerValidator()
        {
            RuleFor(c => c.Name).NotNull().NotEmpty().MinimumLength(2).MaximumLength(50);
            RuleFor(c => c.Code).NotEmpty();
        }
    }
}
