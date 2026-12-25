using System.Collections.Immutable;
using System.Text;
using AotValidation.Generator.Diagnostics;
using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace AotValidation.Generator;

/// <summary>
/// Incremental Roslyn source generator that intercepts <c>ServiceCollectionExtensions.AddValidatorsFrom*</c>
/// calls at compile time with zero reflection, wires static dispatch for DI-resolved validators,
/// and reports <c>AOTV002</c> when a registration target cannot be statically resolved.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class DiRegistrationGenerator : IIncrementalGenerator
{
    private const string DiExtensionsAssemblyName = "AotValidation.DependencyInjection";
    private const string DiExtensionsTypeDisplay = "AotValidation.ServiceCollectionExtensions";
    private const string CoreAbstractValidatorDisplay = "AotValidation.AbstractValidator<T>";
    private const string BridgeAbstractValidatorDisplay = "FluentValidation.AbstractValidator<T>";
    private const string CoreValidatorInterfaceDisplay = "AotValidation.IValidator<T>";
    private const string BridgeValidatorInterfaceDisplay = "FluentValidation.IValidator<T>";
    private const string CoreNonGenericValidatorDisplay = "AotValidation.IValidator";
    private const string BridgeNonGenericValidatorDisplay = "FluentValidation.IValidator";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var sitesProvider = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => IsPotentialDiInvocation(node),
                transform: static (ctx, ct) => TransformDiCallSite(ctx, ct))
            .Where(static r => r is not null)!;

        context.RegisterSourceOutput(
            sitesProvider.Collect(),
            static (spc, results) => EmitCode(spc, results!));
    }

    private static bool IsPotentialDiInvocation(SyntaxNode node)
    {
        if (node is not InvocationExpressionSyntax invocation)
        {
            return false;
        }

        var name = invocation.Expression switch
        {
            MemberAccessExpressionSyntax ma => ma.Name.Identifier.ValueText,
            GenericNameSyntax gn => gn.Identifier.ValueText,
            IdentifierNameSyntax id => id.Identifier.ValueText,
            _ => null,
        };

        return name is "AddValidatorsFromAssemblyContaining"
            or "AddValidatorsFromAssembly"
            or "AddValidatorsFromAssemblies";
    }

    private static DiCallSiteResult? TransformDiCallSite(GeneratorSyntaxContext context, CancellationToken ct)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (context.SemanticModel.GetOperation(invocation, ct) is not IInvocationOperation operation)
        {
            return null;
        }

        var method = operation.TargetMethod;
        var containingType = method.ContainingType;
        if (containingType is null ||
            !string.Equals(containingType.ContainingAssembly?.Name, DiExtensionsAssemblyName, StringComparison.Ordinal) ||
            !string.Equals(containingType.ToDisplayString(), DiExtensionsTypeDisplay, StringComparison.Ordinal))
        {
            return null;
        }

        var methodKind = ClassifyMethod(method);
        if (methodKind is null)
        {
            return null;
        }

        var compilation = context.SemanticModel.Compilation;
        if (!TryResolveTargetAssemblies(methodKind.Value, operation, compilation, out var assemblies))
        {
            return new DiCallSiteResult(null, CreateDiagnosticInfo(invocation));
        }

#pragma warning disable RSEXPERIMENTAL002
        var interceptableLocation = context.SemanticModel.GetInterceptableLocation(invocation, ct);
#pragma warning restore RSEXPERIMENTAL002
        if (interceptableLocation is null)
        {
            return new DiCallSiteResult(null, CreateDiagnosticInfo(invocation));
        }

        var includeInternalMode = ResolveIncludeInternalTypesMode(operation);
        var validators = DiscoverValidators(assemblies, compilation, includeInternalMode);

        var site = new DiRegistrationSiteModel(
            MethodKind: methodKind.Value,
            Version: interceptableLocation.Version,
            Data: interceptableLocation.Data,
            IncludeInternalTypes: includeInternalMode,
            Validators: new EquatableArray<DiValidatorDescriptor>(validators));

        return new DiCallSiteResult(site, null);
    }

    private static DiRegistrationMethodKind? ClassifyMethod(IMethodSymbol method)
    {
        return method.Name switch
        {
            "AddValidatorsFromAssemblyContaining" when method.IsGenericMethod && method.TypeArguments.Length == 1
                => DiRegistrationMethodKind.FromAssemblyContainingGeneric,
            "AddValidatorsFromAssemblyContaining" when !method.IsGenericMethod
                => DiRegistrationMethodKind.FromAssemblyContainingType,
            "AddValidatorsFromAssembly" => DiRegistrationMethodKind.FromAssembly,
            "AddValidatorsFromAssemblies" => DiRegistrationMethodKind.FromAssemblies,
            _ => null,
        };
    }

    private static bool TryResolveTargetAssemblies(
        DiRegistrationMethodKind kind,
        IInvocationOperation operation,
        Compilation compilation,
        out List<IAssemblySymbol> assemblies)
    {
        assemblies = new List<IAssemblySymbol>();

        switch (kind)
        {
            case DiRegistrationMethodKind.FromAssemblyContainingGeneric:
                {
                    var typeArg = operation.TargetMethod.TypeArguments[0];
                    if (typeArg is ITypeParameterSymbol or IErrorTypeSymbol || typeArg.ContainingAssembly is null)
                    {
                        return false;
                    }

                    assemblies.Add(typeArg.ContainingAssembly);
                    return true;
                }

            case DiRegistrationMethodKind.FromAssemblyContainingType:
                {
                    var typeArg = FindArgument(operation, "type");
                    if (typeArg is null || !TryResolveStaticTypeAssembly(typeArg.Value, out var assembly))
                    {
                        return false;
                    }

                    assemblies.Add(assembly!);
                    return true;
                }

            case DiRegistrationMethodKind.FromAssembly:
                {
                    var asmArg = FindArgument(operation, "assembly");
                    if (asmArg is null || !TryResolveStaticAssembly(asmArg.Value, compilation, out var assembly))
                    {
                        return false;
                    }

                    assemblies.Add(assembly!);
                    return true;
                }

            case DiRegistrationMethodKind.FromAssemblies:
                {
                    var asmsArg = FindArgument(operation, "assemblies");
                    if (asmsArg is null)
                    {
                        return false;
                    }

                    return TryResolveStaticAssemblies(asmsArg.Value, compilation, assemblies);
                }

            default:
                return false;
        }
    }

    private static IArgumentOperation? FindArgument(IInvocationOperation operation, string parameterName)
    {
        return operation.Arguments.FirstOrDefault(
            arg => string.Equals(arg.Parameter?.Name, parameterName, StringComparison.Ordinal));
    }

    private static IOperation UnwrapConversions(IOperation operation)
    {
        var current = operation;
        while (current is IConversionOperation conv)
        {
            current = conv.Operand;
        }

        return current;
    }

    private static bool TryResolveStaticTypeAssembly(IOperation operation, out IAssemblySymbol? assembly)
    {
        var unwrapped = UnwrapConversions(operation);

        if (unwrapped is ITypeOfOperation typeOfOp)
        {
            var typeOperand = typeOfOp.TypeOperand;
            if (typeOperand is ITypeParameterSymbol or IErrorTypeSymbol || typeOperand.ContainingAssembly is null)
            {
                assembly = null;
                return false;
            }

            assembly = typeOperand.ContainingAssembly;
            return true;
        }

        // Allow this.GetType() / GetType() only when the enclosing class is sealed,
        // guaranteeing the runtime type matches the compile-time type's assembly.
        if (unwrapped is IInvocationOperation { TargetMethod: { Name: "GetType", ContainingType.SpecialType: SpecialType.System_Object } } callOp &&
            callOp.Instance is not null)
        {
            var instance = UnwrapConversions(callOp.Instance);
            if (instance is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } &&
                instance.Type is INamedTypeSymbol { IsSealed: true, ContainingAssembly: not null } sealedType)
            {
                assembly = sealedType.ContainingAssembly;
                return true;
            }
        }

        assembly = null;
        return false;
    }

    private static bool TryResolveStaticAssembly(
        IOperation operation,
        Compilation compilation,
        out IAssemblySymbol? assembly)
    {
        var unwrapped = UnwrapConversions(operation);

        // typeof(T).Assembly or sealed-class GetType().Assembly
        if (unwrapped is IPropertyReferenceOperation { Property.Name: "Assembly", Instance: not null } propOp &&
            string.Equals(propOp.Property.ContainingType?.ToDisplayString(), "System.Type", StringComparison.Ordinal))
        {
            return TryResolveStaticTypeAssembly(propOp.Instance, out assembly);
        }

        // Assembly.GetExecutingAssembly()
        if (unwrapped is IInvocationOperation { TargetMethod.Name: "GetExecutingAssembly" } callOp &&
            string.Equals(callOp.TargetMethod.ContainingType?.ToDisplayString(), "System.Reflection.Assembly", StringComparison.Ordinal))
        {
            assembly = compilation.Assembly;
            return true;
        }

        assembly = null;
        return false;
    }

    private static bool TryResolveStaticAssemblies(
        IOperation operation,
        Compilation compilation,
        List<IAssemblySymbol> assemblies)
    {
        var unwrapped = UnwrapConversions(operation);

        if (unwrapped is IArrayCreationOperation { Initializer: not null } arrayCreation)
        {
            foreach (var elem in arrayCreation.Initializer.ElementValues)
            {
                if (!TryResolveStaticAssembly(elem, compilation, out var asm))
                {
                    return false;
                }

                AddUniqueAssembly(assemblies, asm!);
            }

            return true;
        }

        if (unwrapped is ICollectionExpressionOperation collectionExpr)
        {
            foreach (var elem in collectionExpr.Elements)
            {
                if (elem is ISpreadOperation || !TryResolveStaticAssembly(elem, compilation, out var asm))
                {
                    return false;
                }

                AddUniqueAssembly(assemblies, asm!);
            }

            return true;
        }

        if (unwrapped is IInvocationOperation { TargetMethod.Name: "Empty" } callOp &&
            string.Equals(callOp.TargetMethod.ContainingType?.ToDisplayString(), "System.Array", StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }

    private static void AddUniqueAssembly(List<IAssemblySymbol> assemblies, IAssemblySymbol assembly)
    {
        for (var i = 0; i < assemblies.Count; i++)
        {
            if (SymbolEqualityComparer.Default.Equals(assemblies[i], assembly))
            {
                return;
            }
        }

        assemblies.Add(assembly);
    }

    private static IncludeInternalTypesMode ResolveIncludeInternalTypesMode(IInvocationOperation operation)
    {
        var arg = FindArgument(operation, "includeInternalTypes");
        if (arg is null || arg.ArgumentKind == ArgumentKind.DefaultValue)
        {
            return IncludeInternalTypesMode.False;
        }

        var constant = arg.Value.ConstantValue;
        if (constant.HasValue && constant.Value is bool boolVal)
        {
            return boolVal ? IncludeInternalTypesMode.True : IncludeInternalTypesMode.False;
        }

        return IncludeInternalTypesMode.Runtime;
    }

    private static DiValidatorDescriptor[] DiscoverValidators(
        List<IAssemblySymbol> assemblies,
        Compilation compilation,
        IncludeInternalTypesMode includeInternalMode)
    {
        var discovered = new List<DiValidatorDescriptor>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var assembly in assemblies)
        {
            var stack = new Stack<INamespaceOrTypeSymbol>();
            stack.Push(assembly.GlobalNamespace);

            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (current is INamespaceSymbol ns)
                {
                    foreach (var member in ns.GetMembers())
                    {
                        stack.Push(member);
                    }

                    continue;
                }

                if (current is not INamedTypeSymbol type)
                {
                    continue;
                }

                foreach (var nested in type.GetTypeMembers())
                {
                    stack.Push(nested);
                }

                if (!IsConcreteDiscoverableClass(type, compilation, includeInternalMode, out var isPublic))
                {
                    continue;
                }

                CollectDescriptorsForType(type, isPublic, compilation, discovered, seen);
            }
        }

        discovered.Sort(static (a, b) =>
        {
            var cmp = string.CompareOrdinal(a.ValidatorFullyQualifiedName, b.ValidatorFullyQualifiedName);
            return cmp != 0 ? cmp : string.CompareOrdinal(a.InterfaceFullyQualifiedName, b.InterfaceFullyQualifiedName);
        });

        return discovered.ToArray();
    }

    private static bool IsConcreteDiscoverableClass(
        INamedTypeSymbol type,
        Compilation compilation,
        IncludeInternalTypesMode includeInternalMode,
        out bool isPublic)
    {
        isPublic = false;

        if (type.TypeKind != TypeKind.Class || type.IsAbstract || type.IsStatic || IsOpenGeneric(type))
        {
            return false;
        }

        isPublic = IsEffectivelyPublic(type);
        if (!isPublic && includeInternalMode == IncludeInternalTypesMode.False)
        {
            return false;
        }

        return compilation.IsSymbolAccessibleWithin(type, compilation.Assembly);
    }

    private static bool IsOpenGeneric(INamedTypeSymbol type)
    {
        var current = type;
        while (current is not null)
        {
            if (current.TypeParameters.Length > 0)
            {
                return true;
            }

            current = current.ContainingType;
        }

        return false;
    }

    private static bool IsEffectivelyPublic(INamedTypeSymbol type)
    {
        var current = type;
        while (current is not null)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
                return false;
            }

            current = current.ContainingType;
        }

        return true;
    }

    private static void CollectDescriptorsForType(
        INamedTypeSymbol type,
        bool isPublic,
        Compilation compilation,
        List<DiValidatorDescriptor> discovered,
        HashSet<string> seen)
    {
        var hasAbstractBase = TryGetAbstractValidatorBase(type, out var baseTargetType, out var isBridgeBase);
        var validatorFqn = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var safeId = MakeSafeIdentifier(type.ToDisplayString());
        var isCurrentAssembly = SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly);
        var nonGenericCore = ImplementsNonGenericValidator(type, "AotValidation", CoreNonGenericValidatorDisplay);
        var nonGenericBridge = ImplementsNonGenericValidator(type, "AotValidation.FluentValidation", BridgeNonGenericValidatorDisplay);

        var addedAnyInterface = CollectInterfaceDescriptors(
            type,
            isPublic,
            validatorFqn,
            safeId,
            hasAbstractBase,
            baseTargetType,
            isBridgeBase,
            isCurrentAssembly,
            nonGenericCore,
            nonGenericBridge,
            discovered,
            seen);

        // Fallback for bridge validators whose AbstractValidator<T> does not yet implement FluentValidation.IValidator<T>.
        if (!addedAnyInterface && hasAbstractBase && isBridgeBase && baseTargetType is not null)
        {
            AddBridgeFallbackDescriptor(
                type,
                validatorFqn,
                safeId,
                baseTargetType,
                isPublic,
                isCurrentAssembly,
                nonGenericBridge,
                discovered,
                seen);
        }
    }

    private static bool CollectInterfaceDescriptors(
        INamedTypeSymbol type,
        bool isPublic,
        string validatorFqn,
        string safeId,
        bool hasAbstractBase,
        ITypeSymbol? baseTargetType,
        bool isBridgeBase,
        bool isCurrentAssembly,
        bool nonGenericCore,
        bool nonGenericBridge,
        List<DiValidatorDescriptor> discovered,
        HashSet<string> seen)
    {
        var addedAnyInterface = false;
        foreach (var iface in type.AllInterfaces)
        {
            if (!TryClassifyValidatorInterface(iface, out var isBridgeInterface))
            {
                continue;
            }

            var targetType = iface.TypeArguments[0];
            var ifaceFqn = iface.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            if (!seen.Add($"{validatorFqn}|{ifaceFqn}"))
            {
                continue;
            }

            var hasGeneratedValidate = hasAbstractBase &&
                isCurrentAssembly &&
                isBridgeBase == isBridgeInterface &&
                SymbolEqualityComparer.Default.Equals(baseTargetType, targetType) &&
                !HasExplicitValidateOverride(type);

            discovered.Add(new DiValidatorDescriptor(
                ValidatorFullyQualifiedName: validatorFqn,
                SafeIdentifier: safeId,
                InterfaceFullyQualifiedName: ifaceFqn,
                TargetTypeFullyQualifiedName: targetType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                NonGenericInterfaceFullyQualifiedName: ResolveNonGenericInterface(isBridgeInterface, nonGenericCore, nonGenericBridge),
                IsPublic: isPublic,
                IsBridge: isBridgeInterface,
                HasGeneratedValidateMethod: hasGeneratedValidate));
            addedAnyInterface = true;
        }

        return addedAnyInterface;
    }

    private static bool TryClassifyValidatorInterface(INamedTypeSymbol iface, out bool isBridgeInterface)
    {
        isBridgeInterface = false;
        if (!iface.IsGenericType || iface.TypeArguments.Length != 1)
        {
            return false;
        }

        var asmName = iface.OriginalDefinition.ContainingAssembly?.Name;
        var origDisplay = iface.OriginalDefinition.ToDisplayString();

        if (string.Equals(asmName, "AotValidation", StringComparison.Ordinal) &&
            string.Equals(origDisplay, CoreValidatorInterfaceDisplay, StringComparison.Ordinal))
        {
            return true;
        }

        if (string.Equals(asmName, "AotValidation.FluentValidation", StringComparison.Ordinal) &&
            string.Equals(origDisplay, BridgeValidatorInterfaceDisplay, StringComparison.Ordinal))
        {
            isBridgeInterface = true;
            return true;
        }

        return false;
    }

    private static string? ResolveNonGenericInterface(bool isBridgeInterface, bool nonGenericCore, bool nonGenericBridge)
    {
        if (isBridgeInterface)
        {
            return nonGenericBridge ? "global::FluentValidation.IValidator" : null;
        }

        return nonGenericCore ? "global::AotValidation.IValidator" : null;
    }

    private static void AddBridgeFallbackDescriptor(
        INamedTypeSymbol type,
        string validatorFqn,
        string safeId,
        ITypeSymbol baseTargetType,
        bool isPublic,
        bool isCurrentAssembly,
        bool nonGenericBridge,
        List<DiValidatorDescriptor> discovered,
        HashSet<string> seen)
    {
        var targetFqn = baseTargetType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var ifaceFqn = $"global::FluentValidation.AbstractValidator<{targetFqn}>";
        if (!seen.Add($"{validatorFqn}|{ifaceFqn}"))
        {
            return;
        }

        discovered.Add(new DiValidatorDescriptor(
            ValidatorFullyQualifiedName: validatorFqn,
            SafeIdentifier: safeId,
            InterfaceFullyQualifiedName: ifaceFqn,
            TargetTypeFullyQualifiedName: targetFqn,
            NonGenericInterfaceFullyQualifiedName: nonGenericBridge ? "global::FluentValidation.IValidator" : null,
            IsPublic: isPublic,
            IsBridge: true,
            HasGeneratedValidateMethod: isCurrentAssembly && !HasExplicitValidateOverride(type)));
    }

    private static bool HasExplicitValidateOverride(INamedTypeSymbol type)
    {
        var current = type;
        while (current is not null)
        {
            if (current.IsGenericType && current.TypeArguments.Length == 1)
            {
                var asmName = current.OriginalDefinition.ContainingAssembly?.Name;
                var orig = current.OriginalDefinition.ToDisplayString();
                if ((string.Equals(asmName, "AotValidation", StringComparison.Ordinal) &&
                        string.Equals(orig, CoreAbstractValidatorDisplay, StringComparison.Ordinal)) ||
                    (string.Equals(asmName, "AotValidation.FluentValidation", StringComparison.Ordinal) &&
                        string.Equals(orig, BridgeAbstractValidatorDisplay, StringComparison.Ordinal)))
                {
                    return false;
                }
            }

            if (current.GetMembers("Validate").OfType<IMethodSymbol>().Any(static m => m is { IsOverride: true, Parameters.Length: 1 }))
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }

    private static bool TryGetAbstractValidatorBase(
        INamedTypeSymbol symbol,
        out ITypeSymbol? targetType,
        out bool isBridge)
    {
        var current = symbol.BaseType;
        while (current is not null)
        {
            if (current.IsGenericType && current.TypeArguments.Length == 1)
            {
                var asmName = current.OriginalDefinition.ContainingAssembly?.Name;
                var orig = current.OriginalDefinition.ToDisplayString();

                if (string.Equals(asmName, "AotValidation", StringComparison.Ordinal) &&
                    string.Equals(orig, CoreAbstractValidatorDisplay, StringComparison.Ordinal))
                {
                    targetType = current.TypeArguments[0];
                    isBridge = false;
                    return true;
                }

                if (string.Equals(asmName, "AotValidation.FluentValidation", StringComparison.Ordinal) &&
                    string.Equals(orig, BridgeAbstractValidatorDisplay, StringComparison.Ordinal))
                {
                    targetType = current.TypeArguments[0];
                    isBridge = true;
                    return true;
                }
            }

            current = current.BaseType;
        }

        targetType = null;
        isBridge = false;
        return false;
    }

    private static bool ImplementsNonGenericValidator(
        INamedTypeSymbol symbol,
        string assemblyName,
        string displayName)
    {
        foreach (var iface in symbol.AllInterfaces)
        {
            if (!iface.IsGenericType &&
                string.Equals(iface.ContainingAssembly?.Name, assemblyName, StringComparison.Ordinal) &&
                string.Equals(iface.ToDisplayString(), displayName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static DiDiagnosticInfo CreateDiagnosticInfo(SyntaxNode node)
    {
        var loc = node.GetLocation();
        return new DiDiagnosticInfo(
            node.ToString(),
            loc.SourceTree?.FilePath ?? string.Empty,
            loc.SourceSpan,
            loc.GetLineSpan().Span);
    }

    private static void EmitCode(
        SourceProductionContext context,
        ImmutableArray<DiCallSiteResult> results)
    {
        if (results.IsDefaultOrEmpty)
        {
            return;
        }

        var sites = new List<DiRegistrationSiteModel>();
        foreach (var result in results)
        {
            if (result.Diagnostic is not null)
            {
                var diag = result.Diagnostic;
                var location = Location.Create(diag.FilePath, diag.Span, diag.LineSpan);
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.DynamicDiRegistration,
                    location,
                    diag.ExpressionText));
            }
            else if (result.Site is not null)
            {
                sites.Add(result.Site);
            }
        }

        if (sites.Count == 0)
        {
            return;
        }

        var sb = new StringBuilder();
        AppendFileHeader(sb);

        for (var i = 0; i < sites.Count; i++)
        {
            EmitInterceptorSite(sb, sites[i], i);
        }

        sb.AppendLine("    }");
        sb.AppendLine("}");

        context.AddSource("AotValidationDiInterceptors.g.cs", SourceText.From(sb.ToString(), Encoding.UTF8));
    }

    private static void AppendFileHeader(StringBuilder sb)
    {
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("namespace System.Runtime.CompilerServices");
        sb.AppendLine("{");
        sb.AppendLine("    [global::System.AttributeUsage(global::System.AttributeTargets.Method, AllowMultiple = true)]");
        sb.AppendLine("    file sealed class InterceptsLocationAttribute : global::System.Attribute");
        sb.AppendLine("    {");
        sb.AppendLine("        public InterceptsLocationAttribute(int version, string data)");
        sb.AppendLine("        {");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("namespace AotValidation.Generated");
        sb.AppendLine("{");
        sb.AppendLine("    internal static class AotValidationDiInterceptors");
        sb.AppendLine("    {");
    }

    private static void EmitInterceptorSite(StringBuilder sb, DiRegistrationSiteModel site, int index)
    {
        sb.AppendLine($"        [global::System.Runtime.CompilerServices.InterceptsLocationAttribute({site.Version}, \"{site.Data}\")]");
        EmitInterceptorHeader(sb, site.MethodKind, index);

        foreach (var v in site.Validators)
        {
            EmitValidatorRegistration(sb, v, site.IncludeInternalTypes);
        }

        sb.AppendLine("            return services;");
        sb.AppendLine("        }");
        sb.AppendLine();
    }

    private static void EmitInterceptorHeader(StringBuilder sb, DiRegistrationMethodKind methodKind, int index)
    {
        const string tailParams = """
            global::Microsoft.Extensions.DependencyInjection.ServiceLifetime lifetime = global::Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped,
            global::System.Func<global::AotValidation.AssemblyScanner.AssemblyScanResult, bool>? filter = null,
            bool includeInternalTypes = false)
        {
            global::System.ArgumentNullException.ThrowIfNull(services);
""";

        switch (methodKind)
        {
            case DiRegistrationMethodKind.FromAssemblyContainingGeneric:
                sb.AppendLine($"        internal static global::Microsoft.Extensions.DependencyInjection.IServiceCollection Intercept_AddValidators_{index}<T>(");
                sb.AppendLine("            this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services,");
                sb.AppendLine(tailParams);
                break;

            case DiRegistrationMethodKind.FromAssemblyContainingType:
                sb.AppendLine($"        internal static global::Microsoft.Extensions.DependencyInjection.IServiceCollection Intercept_AddValidators_{index}(");
                sb.AppendLine("            this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services,");
                sb.AppendLine("            global::System.Type type,");
                sb.AppendLine(tailParams);
                sb.AppendLine("            global::System.ArgumentNullException.ThrowIfNull(type);");
                break;

            case DiRegistrationMethodKind.FromAssembly:
                sb.AppendLine($"        internal static global::Microsoft.Extensions.DependencyInjection.IServiceCollection Intercept_AddValidators_{index}(");
                sb.AppendLine("            this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services,");
                sb.AppendLine("            global::System.Reflection.Assembly assembly,");
                sb.AppendLine(tailParams);
                sb.AppendLine("            global::System.ArgumentNullException.ThrowIfNull(assembly);");
                break;

            case DiRegistrationMethodKind.FromAssemblies:
                sb.AppendLine($"        internal static global::Microsoft.Extensions.DependencyInjection.IServiceCollection Intercept_AddValidators_{index}(");
                sb.AppendLine("            this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services,");
                sb.AppendLine("            global::System.Collections.Generic.IEnumerable<global::System.Reflection.Assembly> assemblies,");
                sb.AppendLine(tailParams);
                sb.AppendLine("            global::System.ArgumentNullException.ThrowIfNull(assemblies);");
                break;
        }
    }

    private static void EmitValidatorRegistration(
        StringBuilder sb,
        DiValidatorDescriptor v,
        IncludeInternalTypesMode includeInternalMode)
    {
        var guardInternal = !v.IsPublic && includeInternalMode == IncludeInternalTypesMode.Runtime;
        var indent = guardInternal ? "                " : "            ";

        if (guardInternal)
        {
            sb.AppendLine("            if (includeInternalTypes)");
            sb.AppendLine("            {");
        }

        sb.AppendLine($"{indent}if (filter is null || filter(new global::AotValidation.AssemblyScanner.AssemblyScanResult(typeof({v.InterfaceFullyQualifiedName}), typeof({v.ValidatorFullyQualifiedName}))))");
        sb.AppendLine($"{indent}{{");

        if (v.HasGeneratedValidateMethod)
        {
            var resultType = v.IsBridge
                ? "global::FluentValidation.Results.ValidationResult"
                : "global::AotValidation.Results.ValidationResult";
            sb.AppendLine($"{indent}    global::AotValidation.Internal.ValidatorDispatcher.Register<{v.TargetTypeFullyQualifiedName}, {resultType}>(");
            sb.AppendLine($"{indent}        typeof({v.ValidatorFullyQualifiedName}),");
            sb.AppendLine($"{indent}        static instance => global::AotValidation.Generated.AotValidationInterceptors.Validate_{v.SafeIdentifier}(instance));");
        }

        sb.AppendLine($"{indent}    global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddEnumerable(");
        sb.AppendLine($"{indent}        services,");
        sb.AppendLine($"{indent}        new global::Microsoft.Extensions.DependencyInjection.ServiceDescriptor(typeof({v.InterfaceFullyQualifiedName}), typeof({v.ValidatorFullyQualifiedName}), lifetime));");

        if (v.NonGenericInterfaceFullyQualifiedName is not null)
        {
            sb.AppendLine($"{indent}    global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddEnumerable(");
            sb.AppendLine($"{indent}        services,");
            sb.AppendLine($"{indent}        new global::Microsoft.Extensions.DependencyInjection.ServiceDescriptor(typeof({v.NonGenericInterfaceFullyQualifiedName}), typeof({v.ValidatorFullyQualifiedName}), lifetime));");
        }

        sb.AppendLine($"{indent}    global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAdd(");
        sb.AppendLine($"{indent}        services,");
        sb.AppendLine($"{indent}        new global::Microsoft.Extensions.DependencyInjection.ServiceDescriptor(typeof({v.ValidatorFullyQualifiedName}), typeof({v.ValidatorFullyQualifiedName}), lifetime));");

        sb.AppendLine($"{indent}}}");

        if (guardInternal)
        {
            sb.AppendLine("            }");
        }
    }

    private static string MakeSafeIdentifier(string name)
    {
        var sb = new StringBuilder(name.Length);
        foreach (var ch in name)
        {
            sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
        }

        return sb.ToString();
    }
}
