#pragma warning disable CA1303, MA0048 // Minimal Native AOT smoke-test sample.
using AotValidation;
using AotValidation.Sample.Aot;

var validator = new OrderValidator();

var validOrder = new Order { CustomerName = "Ada Lovelace", ReferenceCode = "ORD-2026-001" };
var validResult = validator.Validate(validOrder);
Console.WriteLine($"Valid order IsValid={validResult.IsValid}, Errors={validResult.Errors.Count}");

var invalidOrder = new Order { CustomerName = "A", ReferenceCode = "   " };
var invalidResult = validator.Validate(invalidOrder);
Console.WriteLine($"Invalid order IsValid={invalidResult.IsValid}, Errors={invalidResult.Errors.Count}");
foreach (var error in invalidResult.Errors)
{
    Console.WriteLine($"  - {error.PropertyName}: {error.ErrorMessage}");
}

if (!validResult.IsValid || invalidResult.IsValid || invalidResult.Errors.Count != 2)
{
    return 1;
}

Console.WriteLine("AotValidation Native AOT smoke test passed.");
return 0;

namespace AotValidation.Sample.Aot
{
    internal sealed class Order
    {
        public string? CustomerName { get; set; }

        public string? ReferenceCode { get; set; }
    }

    internal sealed class OrderValidator : AbstractValidator<Order>
    {
        public OrderValidator()
        {
            RuleFor(o => o.CustomerName).NotNull().NotEmpty().MinimumLength(2).MaximumLength(100);
            RuleFor(o => o.ReferenceCode).NotEmpty();
        }
    }
}
