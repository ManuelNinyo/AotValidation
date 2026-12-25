#pragma warning disable MA0048 // Test fixtures colocated with test class.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using AotValidation;
using AotValidation.Results;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AotValidation.Tests.DependencyInjectionExtensions;

public sealed class ServiceCollectionExtensionsTests
{
    [Fact]
    public void Should_register_validators_as_individual_service_types()
    {
        var services = new ServiceCollection().AddValidatorsFromAssemblyContaining(GetType(), filter: ValidatorsFromThisFile);

        Assert.Single(services, static service => service.ServiceType == typeof(FirstDummyValidator));
        Assert.Single(services, static service => service.ServiceType == typeof(SecondDummyValidator));
    }

    [Fact]
    public void Should_register_validator_service_types_only_once()
    {
        var services = new ServiceCollection()
            .AddValidatorsFromAssemblyContaining(GetType(), filter: ValidatorsFromThisFile)
            .AddValidatorsFromAssemblyContaining(GetType(), filter: ValidatorsFromThisFile)
            .AddValidatorsFromAssemblyContaining(GetType(), filter: ValidatorsFromThisFile);

        Assert.Single(services, static service => service.ImplementationType == typeof(FirstDummyValidator) && service.ServiceType == typeof(FirstDummyValidator));
    }

    [Fact]
    public void Should_register_validators_as_enumerable_interface_type()
    {
        var services = new ServiceCollection().AddValidatorsFromAssemblyContaining(GetType(), filter: ValidatorsFromThisFile);

        var validatorServices = services.Where(static s => s.ServiceType == typeof(IValidator<DummyModel>));
        Assert.Collection(
            validatorServices,
            static first => Assert.Equal(typeof(FirstDummyValidator), first.ImplementationType),
            static second => Assert.Equal(typeof(SecondDummyValidator), second.ImplementationType));
    }

    [Fact]
    public void Should_register_validators_as_enumerable_interface_type_only_once()
    {
        var services = new ServiceCollection()
            .AddValidatorsFromAssemblyContaining(GetType(), filter: ValidatorsFromThisFile)
            .AddValidatorsFromAssemblyContaining(GetType(), filter: ValidatorsFromThisFile)
            .AddValidatorsFromAssemblyContaining(GetType(), filter: ValidatorsFromThisFile);

        var validatorServices = services.Where(static s => s.ServiceType == typeof(IValidator<DummyModel>));
        Assert.Collection(
            validatorServices,
            static first => Assert.Equal(typeof(FirstDummyValidator), first.ImplementationType),
            static second => Assert.Equal(typeof(SecondDummyValidator), second.ImplementationType));
    }

    [Fact]
    public void AddValidatorsFromAssemblyContainingGeneric_RegistersExpectedValidatorsAndLifetime()
    {
        var services = new ServiceCollection()
            .AddValidatorsFromAssemblyContaining<DummyModel>(
                lifetime: ServiceLifetime.Singleton,
                filter: ValidatorsFromThisFile);

        var concrete = Assert.Single(services, static s => s.ServiceType == typeof(FirstDummyValidator));
        Assert.Equal(ServiceLifetime.Singleton, concrete.Lifetime);
        Assert.Equal(typeof(FirstDummyValidator), concrete.ImplementationType);

        var interfaceDescriptors = services.Where(static s => s.ServiceType == typeof(IValidator<DummyModel>)).ToList();
        Assert.Equal(2, interfaceDescriptors.Count);
        Assert.All(interfaceDescriptors, static d => Assert.Equal(ServiceLifetime.Singleton, d.Lifetime));
    }

    [Fact]
    public void AddValidatorsFromAssemblyContainingTypeOf_RegistersValidators()
    {
        var services = new ServiceCollection()
            .AddValidatorsFromAssemblyContaining(typeof(DummyModel), filter: ValidatorsFromThisFile);

        Assert.Single(services, static s => s.ServiceType == typeof(FirstDummyValidator));
        Assert.Single(services, static s => s.ServiceType == typeof(SecondDummyValidator));
    }

    [Fact]
    public void AddValidatorsFromAssembly_TypeOfAssembly_And_GetExecutingAssembly_RegisterValidators()
    {
        var servicesFromTypeOf = new ServiceCollection()
            .AddValidatorsFromAssembly(typeof(DummyModel).Assembly, ServiceLifetime.Transient, ValidatorsFromThisFile);

        var servicesFromExecuting = new ServiceCollection()
            .AddValidatorsFromAssembly(Assembly.GetExecutingAssembly(), ServiceLifetime.Scoped, ValidatorsFromThisFile);

        var transientDesc = Assert.Single(servicesFromTypeOf, static s => s.ServiceType == typeof(FirstDummyValidator));
        Assert.Equal(ServiceLifetime.Transient, transientDesc.Lifetime);

        var scopedDesc = Assert.Single(servicesFromExecuting, static s => s.ServiceType == typeof(FirstDummyValidator));
        Assert.Equal(ServiceLifetime.Scoped, scopedDesc.Lifetime);
    }

    [Fact]
    public void AddValidatorsFromAssemblies_StaticArrayAndCollectionExpression_RegisterValidators()
    {
        var servicesFromArray = new ServiceCollection()
            .AddValidatorsFromAssemblies(new[] { typeof(DummyModel).Assembly }, filter: ValidatorsFromThisFile);

        var servicesFromCollection = new ServiceCollection()
            .AddValidatorsFromAssemblies([typeof(DummyModel).Assembly, Assembly.GetExecutingAssembly()], filter: ValidatorsFromThisFile);

        Assert.Single(servicesFromArray, static s => s.ServiceType == typeof(FirstDummyValidator));
        Assert.Single(servicesFromCollection, static s => s.ServiceType == typeof(FirstDummyValidator));
        Assert.Equal(2, servicesFromCollection.Count(static s => s.ServiceType == typeof(IValidator<DummyModel>)));
    }

    [Fact]
    public void IncludeInternalTypes_FalseByDefault_TrueIncludesInternalValidators()
    {
        var withoutInternals = new ServiceCollection()
            .AddValidatorsFromAssemblyContaining<DummyModel>(
                filter: static r => r.ValidatorType == typeof(InternalDummyValidator));

        var withInternals = new ServiceCollection()
            .AddValidatorsFromAssemblyContaining<DummyModel>(
                filter: static r => r.ValidatorType == typeof(InternalDummyValidator),
                includeInternalTypes: true);

        Assert.DoesNotContain(withoutInternals, static s => s.ServiceType == typeof(InternalDummyValidator));
        Assert.Single(withInternals, static s => s.ServiceType == typeof(InternalDummyValidator));
        Assert.Single(withInternals, static s => s.ServiceType == typeof(IValidator<DummyModel>) && s.ImplementationType == typeof(InternalDummyValidator));

        using var provider = withInternals.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var internalValidator = scope.ServiceProvider.GetRequiredService<InternalDummyValidator>();
        Assert.True(internalValidator.Validate(new DummyModel()).IsValid);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IncludeInternalTypes_RuntimeFlag_RespectsValueWithoutReflection(bool includeInternal)
    {
        var services = new ServiceCollection()
            .AddValidatorsFromAssemblyContaining<DummyModel>(
                filter: static r => r.ValidatorType == typeof(InternalDummyValidator),
                includeInternalTypes: includeInternal);

        if (includeInternal)
        {
            Assert.Single(services, static s => s.ServiceType == typeof(InternalDummyValidator));
        }
        else
        {
            Assert.DoesNotContain(services, static s => s.ServiceType == typeof(InternalDummyValidator));
        }
    }

    [Fact]
    public void ResolvedIValidator_ExecutesCompiledValidationLogic_WithZeroReflection()
    {
        var services = new ServiceCollection();
        services.AddValidatorsFromAssemblyContaining<DiOrderValidator>(
            filter: static r => r.ValidatorType == typeof(DiOrderValidator));

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var validator = scope.ServiceProvider.GetRequiredService<IValidator<DiOrder>>();

        var validResult = validator.Validate(new DiOrder { Code = "ORD-100", CustomerName = "Ada" });
        Assert.True(validResult.IsValid);
        Assert.Same(ValidationResult.Valid, validResult);

        var invalidResult = validator.Validate(new DiOrder { Code = "X", CustomerName = "   " });
        Assert.False(invalidResult.IsValid);
        Assert.Equal(2, invalidResult.Errors.Count);
        Assert.Equal("Code", invalidResult.Errors[0].PropertyName);
        Assert.Equal("CustomerName", invalidResult.Errors[1].PropertyName);
    }

    [Fact]
    public void ResolvedIValidator_ValidateAndThrow_ThrowsValidationExceptionOnInvalidModel()
    {
        var services = new ServiceCollection();
        services.AddValidatorsFromAssemblyContaining<DiOrderValidator>(
            filter: static r => r.ValidatorType == typeof(DiOrderValidator));

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var validator = scope.ServiceProvider.GetRequiredService<IValidator<DiOrder>>();

        validator.ValidateAndThrow(new DiOrder { Code = "ORD-200", CustomerName = "Grace" });

        var ex = Assert.Throws<ValidationException>(() => validator.ValidateAndThrow(new DiOrder { Code = "", CustomerName = "" }));
        Assert.NotEmpty(ex.Errors);
    }

    [Fact]
    public void ResolvedIValidator_HappyPath_AllocatesZeroBytes()
    {
        var services = new ServiceCollection();
        services.AddValidatorsFromAssemblyContaining<DiOrderValidator>(
            lifetime: ServiceLifetime.Singleton,
            filter: static r => r.ValidatorType == typeof(DiOrderValidator));

        using var provider = services.BuildServiceProvider();
        var validator = provider.GetRequiredService<IValidator<DiOrder>>();
        var order = new DiOrder { Code = "ORD-300", CustomerName = "Linus" };

        // Warm up JIT and static dispatch cache
        _ = validator.Validate(order);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = validator.Validate(order);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(result.IsValid);
        Assert.Same(ValidationResult.Valid, result);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void ResolvedMultipleValidators_AllExecuteViaStaticDispatch()
    {
        var services = new ServiceCollection();
        services.AddValidatorsFromAssemblyContaining<DummyModel>(filter: ValidatorsFromThisFile);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var validators = scope.ServiceProvider.GetServices<IValidator<DummyModel>>().ToList();
        Assert.Equal(2, validators.Count);
        Assert.IsType<FirstDummyValidator>(validators[0]);
        Assert.IsType<SecondDummyValidator>(validators[1]);

        var model = new DummyModel();
        foreach (var validator in validators)
        {
            var result = validator.Validate(model);
            Assert.True(result.IsValid);
        }
    }

    [Fact]
    public void ResolvedValidatorWithConstructorDependency_InjectsDependencyAndValidates()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDiMarkerDependency, DiMarkerDependency>();
        services.AddValidatorsFromAssemblyContaining<DiOrderWithDependencyValidator>(
            filter: static r => r.ValidatorType == typeof(DiOrderWithDependencyValidator));

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var concrete = scope.ServiceProvider.GetRequiredService<DiOrderWithDependencyValidator>();
        Assert.Equal("injected", concrete.Dependency.Tag);

        var iface = scope.ServiceProvider.GetRequiredService<IValidator<DiOrder>>();
        var invalid = iface.Validate(new DiOrder { Code = "", CustomerName = "Ada" });
        Assert.False(invalid.IsValid);
        Assert.Single(invalid.Errors);
    }

    [Fact]
    public void ServiceLifetime_RespectsScopedTransientAndSingletonSemantics()
    {
        var singletonServices = new ServiceCollection()
            .AddValidatorsFromAssemblyContaining<DiOrderValidator>(
                ServiceLifetime.Singleton,
                static r => r.ValidatorType == typeof(DiOrderValidator));

        using (var provider = singletonServices.BuildServiceProvider())
        {
            var a = provider.GetRequiredService<IValidator<DiOrder>>();
            var b = provider.GetRequiredService<IValidator<DiOrder>>();
            Assert.Same(a, b);
        }

        var transientServices = new ServiceCollection()
            .AddValidatorsFromAssemblyContaining<DiOrderValidator>(
                ServiceLifetime.Transient,
                static r => r.ValidatorType == typeof(DiOrderValidator));

        using (var provider = transientServices.BuildServiceProvider())
        {
            var a = provider.GetRequiredService<IValidator<DiOrder>>();
            var b = provider.GetRequiredService<IValidator<DiOrder>>();
            Assert.NotSame(a, b);
        }

        var scopedServices = new ServiceCollection()
            .AddValidatorsFromAssemblyContaining<DiOrderValidator>(
                ServiceLifetime.Scoped,
                static r => r.ValidatorType == typeof(DiOrderValidator));

        using (var provider = scopedServices.BuildServiceProvider())
        {
            using var scope1 = provider.CreateScope();
            using var scope2 = provider.CreateScope();
            var a1 = scope1.ServiceProvider.GetRequiredService<IValidator<DiOrder>>();
            var a2 = scope1.ServiceProvider.GetRequiredService<IValidator<DiOrder>>();
            var b1 = scope2.ServiceProvider.GetRequiredService<IValidator<DiOrder>>();
            Assert.Same(a1, a2);
            Assert.NotSame(a1, b1);
        }
    }

    private static bool ValidatorsFromThisFile(AssemblyScanner.AssemblyScanResult result)
        => result.ValidatorType == typeof(FirstDummyValidator)
            || result.ValidatorType == typeof(SecondDummyValidator);
}

public sealed record DummyModel(string? Label = null);

public sealed class FirstDummyValidator : AbstractValidator<DummyModel>;

public sealed class SecondDummyValidator : AbstractValidator<DummyModel>;

[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated via Dependency Injection registration.")]
internal sealed class InternalDummyValidator : AbstractValidator<DummyModel>;

public sealed class DiOrder
{
    public string? Code { get; set; }

    public string? CustomerName { get; set; }
}

public sealed class DiOrderValidator : AbstractValidator<DiOrder>
{
    public DiOrderValidator()
    {
        RuleFor(o => o.Code).NotEmpty().MinimumLength(3);
        RuleFor(o => o.CustomerName).NotEmpty();
    }
}

public interface IDiMarkerDependency
{
    string Tag { get; }
}

public sealed class DiMarkerDependency : IDiMarkerDependency
{
    public string Tag => "injected";
}

public sealed class DiOrderWithDependencyValidator : AbstractValidator<DiOrder>
{
    public DiOrderWithDependencyValidator(IDiMarkerDependency dependency)
    {
        Dependency = dependency;
        RuleFor(o => o.Code).NotEmpty();
    }

    public IDiMarkerDependency Dependency { get; }
}
