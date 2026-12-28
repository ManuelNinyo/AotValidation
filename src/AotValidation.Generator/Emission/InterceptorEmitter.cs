using System.Collections.Immutable;
using System.Text;
using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AotValidation.Generator.Emission;

internal static class InterceptorEmitter
{
    public static void Emit(
        SourceProductionContext context,
        ImmutableArray<ValidatorExtraction> validators,
        ImmutableArray<InterceptorSiteExtraction> sites,
        bool hasDiRegistrations)
    {
        ReportDiagnostics(context, validators, sites, hasDiRegistrations);

        var mergedValidators = MergeValidators(validators);
        var validSites = ExtractSortedSites(sites);

        if (mergedValidators.Count == 0 && validSites.Count == 0)
        {
            return;
        }

        var validateAndThrowValidators = new HashSet<string>(StringComparer.Ordinal);
        foreach (var site in validSites)
        {
            if (site.MethodKind == InterceptedMethodKind.ValidateAndThrow)
            {
                validateAndThrowValidators.Add(site.ValidatorFullyQualifiedName);
            }
        }

        var sb = new StringBuilder();
        AppendFileHeader(sb);

        var validatorMap = EmitValidators(sb, mergedValidators, validateAndThrowValidators);
        EmitInterceptorSites(sb, validatorMap, validSites);

        sb.AppendLine("    }");
        sb.AppendLine("}");

        context.AddSource("AotValidationInterceptors.g.cs", SourceText.From(sb.ToString(), Encoding.UTF8));
    }

    private static void ReportDiagnostics(
        SourceProductionContext context,
        ImmutableArray<ValidatorExtraction> validators,
        ImmutableArray<InterceptorSiteExtraction> sites,
        bool hasDiRegistrations)
    {
        var diagnostics = new List<DiagnosticInfo>();

        foreach (var diag in validators.SelectMany(static extraction => extraction.Diagnostics))
        {
            diagnostics.Add(diag);
        }

        foreach (var diag in sites
            .Select(static extraction => extraction.Diagnostic)
            .Where(static diag => diag is not null))
        {
            if (hasDiRegistrations && diag!.Kind == DiagnosticKind.NonInterceptableInterfaceCallSite)
            {
                continue;
            }

            diagnostics.Add(diag!);
        }

        diagnostics.Sort(static (a, b) =>
        {
            var pathCmp = string.CompareOrdinal(a.FilePath, b.FilePath);
            if (pathCmp != 0)
            {
                return pathCmp;
            }

            var startCmp = a.Span.Start.CompareTo(b.Span.Start);
            return startCmp != 0 ? startCmp : a.Span.Length.CompareTo(b.Span.Length);
        });

        foreach (var diag in diagnostics)
        {
            context.ReportDiagnostic(diag.ToDiagnostic());
        }
    }

    private static List<ValidatorModel> MergeValidators(ImmutableArray<ValidatorExtraction> validators)
    {
        if (validators.IsDefaultOrEmpty)
        {
            return new List<ValidatorModel>();
        }

        var grouped = new Dictionary<string, (ValidatorModel BaseModel, List<PropertyRuleModel> Rules, CascadeModeKind ClassCascade, CascadeModeKind RuleCascade)>(StringComparer.Ordinal);
        foreach (var model in validators.Select(static extraction => extraction.Model))
        {
            if (!grouped.TryGetValue(model.FullyQualifiedName, out var entry))
            {
                var rules = new List<PropertyRuleModel>(model.PropertyRules.Length);
                foreach (var rule in model.PropertyRules)
                {
                    rules.Add(rule);
                }

                grouped[model.FullyQualifiedName] = (model, rules, model.ClassLevelCascadeMode, model.RuleLevelCascadeMode);
            }
            else
            {
                foreach (var rule in model.PropertyRules)
                {
                    entry.Rules.Add(rule);
                }

                var classCascade = model.ClassLevelCascadeMode != CascadeModeKind.Unspecified
                    ? model.ClassLevelCascadeMode
                    : entry.ClassCascade;
                var ruleCascade = model.RuleLevelCascadeMode != CascadeModeKind.Unspecified
                    ? model.RuleLevelCascadeMode
                    : entry.RuleCascade;

                grouped[model.FullyQualifiedName] = (entry.BaseModel, entry.Rules, classCascade, ruleCascade);
            }
        }

        var sortedNames = new List<string>(grouped.Keys);
        sortedNames.Sort(StringComparer.Ordinal);

        var usedSafeIds = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<ValidatorModel>(sortedNames.Count);
        foreach (var fqn in sortedNames)
        {
            var (baseModel, rules, classCascade, ruleCascade) = grouped[fqn];
            var safeId = EnsureUniqueIdentifier(baseModel.SafeIdentifier, usedSafeIds);
            result.Add(baseModel with
            {
                SafeIdentifier = safeId,
                PropertyRules = rules.Count == 0
                    ? EquatableArray<PropertyRuleModel>.Empty
                    : new EquatableArray<PropertyRuleModel>(rules.ToArray()),
                ClassLevelCascadeMode = classCascade,
                RuleLevelCascadeMode = ruleCascade,
            });
        }

        return result;
    }

    private static string EnsureUniqueIdentifier(string candidate, HashSet<string> used)
    {
        if (used.Add(candidate))
        {
            return candidate;
        }

        var suffix = 2;
        while (true)
        {
            var next = $"{candidate}_{suffix}";
            if (used.Add(next))
            {
                return next;
            }

            suffix++;
        }
    }

    private static List<InterceptorSiteModel> ExtractSortedSites(ImmutableArray<InterceptorSiteExtraction> sites)
    {
        var result = new List<InterceptorSiteModel>();
        if (sites.IsDefaultOrEmpty)
        {
            return result;
        }

        foreach (var site in sites
            .Select(static extraction => extraction.Site)
            .Where(static site => site is not null))
        {
            result.Add(site!);
        }

        result.Sort(static (a, b) =>
        {
            var fqnCmp = string.CompareOrdinal(a.ValidatorFullyQualifiedName, b.ValidatorFullyQualifiedName);
            if (fqnCmp != 0)
            {
                return fqnCmp;
            }

            var kindCmp = a.MethodKind.CompareTo(b.MethodKind);
            if (kindCmp != 0)
            {
                return kindCmp;
            }

            var verCmp = a.Version.CompareTo(b.Version);
            return verCmp != 0 ? verCmp : string.CompareOrdinal(a.Data, b.Data);
        });

        return result;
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
        List<ValidatorModel> validators,
        HashSet<string> validateAndThrowValidators)
    {
        var validatorMap = new Dictionary<string, ValidatorModel>(validators.Count, StringComparer.Ordinal);
        foreach (var validator in validators)
        {
            validatorMap[validator.FullyQualifiedName] = validator;
            EmitValidatorMethod(sb, validator);

            if (validateAndThrowValidators.Contains(validator.FullyQualifiedName))
            {
                EmitValidateAndThrowMethod(sb, validator);
            }
        }

        return validatorMap;
    }

    private static void EmitValidatorMethod(StringBuilder sb, ValidatorModel validator)
    {
        var resultType = validator.IsBridge
            ? "global::FluentValidation.Results.ValidationResult"
            : "global::AotValidation.Results.ValidationResult";
        var failureType = validator.IsBridge
            ? "global::FluentValidation.Results.ValidationFailure"
            : "global::AotValidation.Results.ValidationFailure";

        var hoistedNames = RuleEmitter.EmitHoistedFields(sb, validator);
        var hasRuntimeCascadeParams = !validator.IsBridge;

        if (hasRuntimeCascadeParams)
        {
            var defaultClassCascade = FormatDefaultCascadeExpr(validator.ClassLevelCascadeMode, isClassLevel: true);
            var defaultRuleCascade = FormatDefaultCascadeExpr(validator.RuleLevelCascadeMode, isClassLevel: false);

            sb.AppendLine($"        internal static {resultType} Validate_{validator.SafeIdentifier}({validator.TargetTypeFullyQualifiedName} instance)");
            sb.AppendLine($"            => Validate_{validator.SafeIdentifier}(instance, {defaultClassCascade}, {defaultRuleCascade});");
            sb.AppendLine();
            sb.AppendLine($"        internal static {resultType} Validate_{validator.SafeIdentifier}(");
            sb.AppendLine($"            {validator.TargetTypeFullyQualifiedName} instance,");
            sb.AppendLine("            global::AotValidation.CascadeMode __classCascade,");
            sb.AppendLine("            global::AotValidation.CascadeMode __ruleCascade)");
        }
        else
        {
            sb.AppendLine($"        internal static {resultType} Validate_{validator.SafeIdentifier}({validator.TargetTypeFullyQualifiedName} instance)");
        }

        sb.AppendLine("        {");
        sb.AppendLine("            global::System.ArgumentNullException.ThrowIfNull(instance);");
        sb.AppendLine($"            global::System.Collections.Generic.List<{failureType}>? errors = null;");

        var propertyIndex = 0;
        var ruleIndex = 0;
        RuleEmitter.EmitPropertyRuleList(
            sb,
            "            ",
            validator,
            validator.PropertyRules,
            ref propertyIndex,
            ref ruleIndex,
            resultType,
            failureType,
            hoistedNames,
            hasRuntimeCascadeParams);

        sb.AppendLine($"            return errors is null ? {resultType}.Valid : new {resultType}(errors);");
        sb.AppendLine("        }");
        sb.AppendLine();
    }

    private static string FormatDefaultCascadeExpr(CascadeModeKind kind, bool isClassLevel)
    {
        return kind switch
        {
            CascadeModeKind.Continue => "global::AotValidation.CascadeMode.Continue",
            CascadeModeKind.Stop => "global::AotValidation.CascadeMode.Stop",
            _ => isClassLevel
                ? "global::AotValidation.ValidatorOptions.Global.DefaultClassLevelCascadeMode"
                : "global::AotValidation.ValidatorOptions.Global.DefaultRuleLevelCascadeMode",
        };
    }

    private static void EmitValidateAndThrowMethod(StringBuilder sb, ValidatorModel validator)
    {
        var exceptionType = validator.IsBridge
            ? "global::FluentValidation.ValidationException"
            : "global::AotValidation.ValidationException";

        if (!validator.IsBridge)
        {
            sb.AppendLine($"        internal static void ValidateAndThrow_{validator.SafeIdentifier}({validator.TargetTypeFullyQualifiedName} instance)");
            sb.AppendLine("        {");
            sb.AppendLine($"            var result = Validate_{validator.SafeIdentifier}(instance);");
            sb.AppendLine("            if (!result.IsValid)");
            sb.AppendLine("            {");
            sb.AppendLine($"                throw new {exceptionType}(result.Errors);");
            sb.AppendLine("            }");
            sb.AppendLine("        }");
            sb.AppendLine();

            sb.AppendLine($"        internal static void ValidateAndThrow_{validator.SafeIdentifier}(");
            sb.AppendLine($"            {validator.TargetTypeFullyQualifiedName} instance,");
            sb.AppendLine("            global::AotValidation.CascadeMode __classCascade,");
            sb.AppendLine("            global::AotValidation.CascadeMode __ruleCascade)");
            sb.AppendLine("        {");
            sb.AppendLine($"            var result = Validate_{validator.SafeIdentifier}(instance, __classCascade, __ruleCascade);");
            sb.AppendLine("            if (!result.IsValid)");
            sb.AppendLine("            {");
            sb.AppendLine($"                throw new {exceptionType}(result.Errors);");
            sb.AppendLine("            }");
            sb.AppendLine("        }");
            sb.AppendLine();
            return;
        }

        sb.AppendLine($"        internal static void ValidateAndThrow_{validator.SafeIdentifier}({validator.TargetTypeFullyQualifiedName} instance)");
        sb.AppendLine("        {");
        sb.AppendLine($"            var result = Validate_{validator.SafeIdentifier}(instance);");
        sb.AppendLine("            if (!result.IsValid)");
        sb.AppendLine("            {");
        sb.AppendLine($"                throw new {exceptionType}(result.Errors);");
        sb.AppendLine("            }");
        sb.AppendLine("        }");
        sb.AppendLine();
    }

    private static void EmitInterceptorSites(
        StringBuilder sb,
        Dictionary<string, ValidatorModel> validatorMap,
        List<InterceptorSiteModel> sites)
    {
        var siteIndex = 0;
        foreach (var site in sites)
        {
            if (!validatorMap.TryGetValue(site.ValidatorFullyQualifiedName, out var validator))
            {
                continue;
            }

            var dataLiteral = SymbolDisplay.FormatLiteral(site.Data, quote: true);
            sb.AppendLine($"        [global::System.Runtime.CompilerServices.InterceptsLocationAttribute({site.Version}, {dataLiteral})]");

            if (site.MethodKind == InterceptedMethodKind.ValidateAndThrow)
            {
                sb.AppendLine($"        internal static void Intercept_ValidateAndThrow_{validator.SafeIdentifier}_{siteIndex}(");
                sb.AppendLine($"            this {site.DeclaringReceiverTypeFullyQualifiedName} validator,");
                sb.AppendLine($"            {site.TargetTypeFullyQualifiedName} instance)");
                if (!validator.IsBridge)
                {
                    sb.AppendLine($"            => ValidateAndThrow_{validator.SafeIdentifier}(instance, validator.ClassLevelCascadeMode, validator.RuleLevelCascadeMode);");
                }
                else
                {
                    sb.AppendLine($"            => ValidateAndThrow_{validator.SafeIdentifier}(instance);");
                }
            }
            else
            {
                var returnType = site.IsBridge
                    ? "global::FluentValidation.Results.ValidationResult"
                    : "global::AotValidation.Results.ValidationResult";

                sb.AppendLine($"        internal static {returnType} Intercept_{validator.SafeIdentifier}_{siteIndex}(");
                sb.AppendLine($"            this {site.DeclaringReceiverTypeFullyQualifiedName} validator,");
                sb.AppendLine($"            {site.TargetTypeFullyQualifiedName} instance)");
                if (!validator.IsBridge)
                {
                    sb.AppendLine($"            => Validate_{validator.SafeIdentifier}(instance, validator.ClassLevelCascadeMode, validator.RuleLevelCascadeMode);");
                }
                else
                {
                    sb.AppendLine($"            => Validate_{validator.SafeIdentifier}(instance);");
                }
            }

            sb.AppendLine();
            siteIndex++;
        }
    }
}
