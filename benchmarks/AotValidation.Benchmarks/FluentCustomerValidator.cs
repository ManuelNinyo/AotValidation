using FluentValidation;

namespace AotValidation.Benchmarks;

public sealed class FluentCustomerValidator : AbstractValidator<Customer>
{
    public FluentCustomerValidator()
    {
        RuleFor(c => c.Name).NotNull().NotEmpty().MinimumLength(2).MaximumLength(50);
        RuleFor(c => c.Code).NotEmpty();
    }
}
