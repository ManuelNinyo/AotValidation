using System.Collections.Immutable;
using System.Text;
using AotValidation.Generator.Diagnostics;
using AotValidation.Generator.Emission;
using AotValidation.Generator.Models;
using AotValidation.Generator.Parsing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AotValidation.Generator;

/// <summary>
/// Incremental Roslyn source generator that lowers AbstractValidator&lt;T&gt; rules
/// into zero-reflection static validation methods and C# Interceptors.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class AotValidationGenerator : IIncrementalGenerator
{
    private const string CoreAbstractValidatorDisplay = "AotValidation.AbstractValidator<T>";
    private const string BridgeAbstractValidatorDisplay = "FluentValidation.AbstractValidator<T>";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var validatorsProvider = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is ClassDeclarationSyntax { BaseList: not null },
                transform: static (ctx, ct) => TransformValidator(ctx, ct))
            .Where(static m => m is not null)!;

        var sitesProvider = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is InvocationExpressionSyntax
                {
                    Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Validate" },
                    ArgumentList.Arguments.Count: 1,
                },
                transform: static (ctx, ct) => TransformInterceptorSite(ctx, ct))
            .Where(static m => m is not null)!;

        var combined = validatorsProvider.Collect().Combine(sitesProvider.Collect());

        context.RegisterSourceOutput(combined, static (spc, pair) => EmitCode(spc, pair.Left!, pair.Right!));
    }

    private sealed record ValidatorExtraction(
        ValidatorModel Model,
        EquatableArray<DiagnosticInfo> Diagnostics);

    private sealed record DiagnosticInfo(string ExpressionText, string FilePath, TextSpan Span, LinePositionSpan LineSpan);

    private static ValidatorExtraction? TransformValidator(GeneratorSyntaxContext context, CancellationToken ct)
    {
        var classDecl = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(classDecl, ct) is not INamedTypeSymbol classSymbol || classSymbol.IsAbstract)
        {
            return null;
        }

        if (!TryGetBaseValidator(classSymbol, out var targetType, out var isBridge))
        {
            return null;
        }

        var propertyRules = new List<PropertyRuleModel>();
        var diagnostics = new List<DiagnosticInfo>();

        foreach (var member in classDecl.Members)
        {
            if (member is not ConstructorDeclarationSyntax ctor || ctor.Body is null)
            {
                continue;
            }

            foreach (var statement in ctor.Body.Statements)
            {
                if (statement is ExpressionStatementSyntax exprStmt)
                {
                    ExtractRuleChain(exprStmt.Expression, context.SemanticModel, propertyRules, diagnostics, ct);
                }
            }
        }

        var model = new ValidatorModel(
            FullyQualifiedName: classSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            SafeIdentifier: MakeSafeIdentifier(classSymbol.ToDisplayString()),
            TargetTypeFullyQualifiedName: targetType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            IsBridge: isBridge,
            PropertyRules: new EquatableArray<PropertyRuleModel>(propertyRules.ToArray()));

        return new ValidatorExtraction(model, new EquatableArray<DiagnosticInfo>(diagnostics.ToArray()));
    }

    private static bool TryGetBaseValidator(INamedTypeSymbol symbol, out ITypeSymbol? targetType, out bool isBridge)
    {
        var current = symbol.BaseType;
        while (current is not null)
        {
            if (current.IsGenericType)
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

    private static void ExtractRuleChain(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        List<PropertyRuleModel> propertyRules,
        List<DiagnosticInfo> diagnostics,
        CancellationToken ct)
    {
        var calls = CollectInvocationChain(expression);
        if (calls.Count == 0)
        {
            return;
        }

        var rootCall = calls[0];
        if (!IsRuleForCall(rootCall))
        {
            return;
        }

        var lambdaExpr = rootCall.ArgumentList.Arguments[0].Expression;
        if (lambdaExpr is not SimpleLambdaExpressionSyntax { Body: MemberAccessExpressionSyntax memberBody } ||
            semanticModel.GetSymbolInfo(memberBody, ct).Symbol is not IPropertySymbol propSymbol)
        {
            AddDiag(diagnostics, rootCall);
            return;
        }

        var ruleCalls = ParseRuleCalls(calls, propSymbol, semanticModel, diagnostics, ct);
        if (ruleCalls.Count > 0)
        {
            var isString = propSymbol.Type.SpecialType == SpecialType.System_String;
            propertyRules.Add(new PropertyRuleModel(
                propSymbol.Name,
                isString,
                new EquatableArray<RuleCallModel>(ruleCalls.ToArray())));
        }
    }

    private static List<InvocationExpressionSyntax> CollectInvocationChain(ExpressionSyntax expression)
    {
        var calls = new List<InvocationExpressionSyntax>();
        var current = expression;
        while (current is InvocationExpressionSyntax inv)
        {
            calls.Add(inv);
            if (inv.Expression is MemberAccessExpressionSyntax memberAccess)
            {
                current = memberAccess.Expression;
            }
            else
            {
                break;
            }
        }

        calls.Reverse();
        return calls;
    }

    private static bool IsRuleForCall(InvocationExpressionSyntax rootCall)
    {
        var rootName = rootCall.Expression switch
        {
            IdentifierNameSyntax id => id.Identifier.ValueText,
            GenericNameSyntax gen => gen.Identifier.ValueText,
            MemberAccessExpressionSyntax ma => ma.Name.Identifier.ValueText,
            _ => null,
        };

        return string.Equals(rootName, "RuleFor", StringComparison.Ordinal) &&
            rootCall.ArgumentList.Arguments.Count == 1;
    }

    private static List<RuleCallModel> ParseRuleCalls(
        List<InvocationExpressionSyntax> calls,
        IPropertySymbol propSymbol,
        SemanticModel semanticModel,
        List<DiagnosticInfo> diagnostics,
        CancellationToken ct)
    {
        var ruleCalls = new List<RuleCallModel>();
        for (var i = 1; i < calls.Count; i++)
        {
            var call = calls[i];
            if (call.Expression is not MemberAccessExpressionSyntax ma)
            {
                AddDiag(diagnostics, call);
                continue;
            }

            var methodName = ma.Name.Identifier.ValueText;
            if (ComparisonRuleParser.IsComparisonRuleMethod(methodName))
            {
                if (ComparisonRuleParser.TryParse(call, methodName, propSymbol, semanticModel, ct, out var comparisonRule) &&
                    comparisonRule is not null)
                {
                    ruleCalls.Add(comparisonRule);
                }
                else
                {
                    AddDiag(diagnostics, call);
                }

                continue;
            }

            switch (methodName)
            {
                case "NotNull":
                    ruleCalls.Add(new RuleCallModel(RuleKind.NotNull, 0));
                    break;
                case "NotEmpty":
                    ruleCalls.Add(new RuleCallModel(RuleKind.NotEmpty, 0));
                    break;
                case "MinimumLength" when TryGetIntConstant(call, semanticModel, out var minLen, ct):
                    ruleCalls.Add(new RuleCallModel(RuleKind.MinimumLength, minLen));
                    break;
                case "MaximumLength" when TryGetIntConstant(call, semanticModel, out var maxLen, ct):
                    ruleCalls.Add(new RuleCallModel(RuleKind.MaximumLength, maxLen));
                    break;
                default:
                    AddDiag(diagnostics, call);
                    break;
            }
        }

        return ruleCalls;
    }

    private static bool TryGetIntConstant(
        InvocationExpressionSyntax call,
        SemanticModel semanticModel,
        out int value,
        CancellationToken ct)
    {
        if (call.ArgumentList.Arguments.Count == 1)
        {
            var opt = semanticModel.GetConstantValue(call.ArgumentList.Arguments[0].Expression, ct);
            if (opt.HasValue && opt.Value is int intVal)
            {
                value = intVal;
                return true;
            }
        }

        value = 0;
        return false;
    }

    private static void AddDiag(List<DiagnosticInfo> diagnostics, SyntaxNode node)
    {
        var loc = node.GetLocation();
        diagnostics.Add(new DiagnosticInfo(
            node.ToString(),
            loc.SourceTree?.FilePath ?? string.Empty,
            loc.SourceSpan,
            loc.GetLineSpan().Span));
    }

    private static InterceptorSiteModel? TransformInterceptorSite(GeneratorSyntaxContext context, CancellationToken ct)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
        {
            return null;
        }

        var receiverType = context.SemanticModel.GetTypeInfo(memberAccess.Expression, ct).Type as INamedTypeSymbol;
        if (receiverType is null || receiverType.IsAbstract)
        {
            return null;
        }

        if (!TryGetBaseValidator(receiverType, out var targetType, out var isBridge))
        {
            return null;
        }

#pragma warning disable RSEXPERIMENTAL002
        var interceptableLocation = context.SemanticModel.GetInterceptableLocation(invocation, ct);
#pragma warning restore RSEXPERIMENTAL002
        if (interceptableLocation is null)
        {
            return null;
        }

        return new InterceptorSiteModel(
            ValidatorFullyQualifiedName: receiverType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            TargetTypeFullyQualifiedName: targetType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            IsBridge: isBridge,
            Version: interceptableLocation.Version,
            Data: interceptableLocation.Data);
    }

    private static void EmitCode(
        SourceProductionContext context,
        ImmutableArray<ValidatorExtraction> validators,
        ImmutableArray<InterceptorSiteModel> sites)
    {
        ReportDiagnostics(context, validators);

        if (validators.IsDefaultOrEmpty && sites.IsDefaultOrEmpty)
        {
            return;
        }

        var sb = new StringBuilder();
        AppendFileHeader(sb);

        var validatorMap = EmitValidators(sb, validators);
        EmitInterceptorSites(sb, validatorMap, sites);

        sb.AppendLine("    }");
        sb.AppendLine("}");

        context.AddSource("AotValidationInterceptors.g.cs", SourceText.From(sb.ToString(), Encoding.UTF8));
    }

    private static void ReportDiagnostics(
        SourceProductionContext context,
        ImmutableArray<ValidatorExtraction> validators)
    {
        foreach (var extraction in validators)
        {
            foreach (var diag in extraction.Diagnostics)
            {
                var location = Location.Create(diag.FilePath, diag.Span, diag.LineSpan);
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.UnsupportedExpression,
                    location,
                    diag.ExpressionText));
            }
        }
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
        sb.AppendLine("    internal static class AotValidationInterceptors");
        sb.AppendLine("    {");
    }

    private static Dictionary<string, ValidatorModel> EmitValidators(
        StringBuilder sb,
        ImmutableArray<ValidatorExtraction> validators)
    {
        var validatorMap = new Dictionary<string, ValidatorModel>(StringComparer.Ordinal);
        foreach (var v in validators.Select(static extraction => extraction.Model))
        {
            if (!validatorMap.ContainsKey(v.FullyQualifiedName))
            {
                validatorMap[v.FullyQualifiedName] = v;
                ComparisonRuleEmitter.EmitStaticComparerFields(sb, v);
                EmitValidatorMethod(sb, v);
            }
        }

        return validatorMap;
    }

    private static void EmitInterceptorSites(
        StringBuilder sb,
        Dictionary<string, ValidatorModel> validatorMap,
        ImmutableArray<InterceptorSiteModel> sites)
    {
        var siteIndex = 0;
        foreach (var site in sites)
        {
            if (!validatorMap.TryGetValue(site.ValidatorFullyQualifiedName, out var validator))
            {
                continue;
            }

            var returnType = site.IsBridge
                ? "global::FluentValidation.Results.ValidationResult"
                : "global::AotValidation.Results.ValidationResult";
            var receiverType = site.IsBridge
                ? $"global::FluentValidation.AbstractValidator<{site.TargetTypeFullyQualifiedName}>"
                : $"global::AotValidation.AbstractValidator<{site.TargetTypeFullyQualifiedName}>";

            sb.AppendLine($"        [global::System.Runtime.CompilerServices.InterceptsLocationAttribute({site.Version}, \"{site.Data}\")]");
            sb.AppendLine($"        internal static {returnType} Intercept_{validator.SafeIdentifier}_{siteIndex}(");
            sb.AppendLine($"            this {receiverType} validator,");
            sb.AppendLine($"            {site.TargetTypeFullyQualifiedName} instance)");
            sb.AppendLine($"            => Validate_{validator.SafeIdentifier}(instance);");
            sb.AppendLine();
            siteIndex++;
        }
    }

    private static void EmitValidatorMethod(StringBuilder sb, ValidatorModel validator)
    {
        var resultType = validator.IsBridge
            ? "global::FluentValidation.Results.ValidationResult"
            : "global::AotValidation.Results.ValidationResult";
        var failureType = validator.IsBridge
            ? "global::FluentValidation.Results.ValidationFailure"
            : "global::AotValidation.Results.ValidationFailure";

        sb.AppendLine($"        internal static {resultType} Validate_{validator.SafeIdentifier}({validator.TargetTypeFullyQualifiedName} instance)");
        sb.AppendLine("        {");
        sb.AppendLine("            global::System.ArgumentNullException.ThrowIfNull(instance);");
        sb.AppendLine($"            global::System.Collections.Generic.List<{failureType}>? errors = null;");

        var ruleIndex = 0;
        foreach (var propRule in validator.PropertyRules)
        {
            foreach (var rule in propRule.Rules)
            {
                if (ComparisonRuleEmitter.IsComparisonRuleKind(rule.Kind))
                {
                    ComparisonRuleEmitter.EmitRuleCheck(sb, validator, propRule, rule, ruleIndex, failureType);
                }
                else
                {
                    EmitRuleCheck(sb, propRule, rule, failureType);
                }

                ruleIndex++;
            }
        }

        sb.AppendLine($"            return errors is null ? {resultType}.Valid : new {resultType}(errors);");
        sb.AppendLine("        }");
        sb.AppendLine();
    }

    private static void EmitRuleCheck(StringBuilder sb, PropertyRuleModel propRule, RuleCallModel rule, string failureType)
    {
        var (condition, message) = rule.Kind switch
        {
            RuleKind.NotNull => (
                $"instance.{propRule.PropertyName} is null",
                $"'{propRule.PropertyName}' must not be empty."),
            RuleKind.NotEmpty when propRule.IsString => (
                $"global::AotValidation.Internal.ValidationHelpers.IsNullOrWhiteSpace(instance.{propRule.PropertyName})",
                $"'{propRule.PropertyName}' must not be empty."),
            RuleKind.NotEmpty => (
                $"global::System.Collections.Generic.EqualityComparer<object?>.Default.Equals(instance.{propRule.PropertyName}, null)",
                $"'{propRule.PropertyName}' must not be empty."),
            RuleKind.MinimumLength => (
                $"global::AotValidation.Internal.ValidationHelpers.FailsMinimumLength(instance.{propRule.PropertyName}, {rule.Argument})",
                $"The length of '{propRule.PropertyName}' must be at least {rule.Argument} characters."),
            RuleKind.MaximumLength => (
                $"global::AotValidation.Internal.ValidationHelpers.FailsMaximumLength(instance.{propRule.PropertyName}, {rule.Argument})",
                $"The length of '{propRule.PropertyName}' must be {rule.Argument} characters or fewer."),
            _ => (string.Empty, string.Empty),
        };

        if (condition.Length == 0)
        {
            return;
        }

        sb.AppendLine($"            if ({condition})");
        sb.AppendLine("            {");
        sb.AppendLine($"                errors ??= new global::System.Collections.Generic.List<{failureType}>(4);");
        sb.AppendLine($"                errors.Add(new {failureType}(\"{propRule.PropertyName}\", \"{message}\", instance.{propRule.PropertyName}));");
        sb.AppendLine("            }");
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
