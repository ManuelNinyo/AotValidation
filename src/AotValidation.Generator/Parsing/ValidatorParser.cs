using AotValidation.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AotValidation.Generator.Parsing;

internal static class ValidatorParser
{
    public static bool IsCandidateClass(SyntaxNode node) =>
        node is ClassDeclarationSyntax cls &&
        (cls.BaseList is not null || cls.Modifiers.Any(SyntaxKind.PartialKeyword));

    public static ValidatorExtraction? Transform(GeneratorSyntaxContext context, CancellationToken ct)
    {
        var classDecl = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(classDecl, ct) is not INamedTypeSymbol classSymbol ||
            classSymbol.IsAbstract ||
            classSymbol.IsGenericType)
        {
            return null;
        }

        if (!ValidatorSymbolHelper.TryGetValidatorBaseType(classSymbol, includeSelf: false, out var targetType, out var isBridge))
        {
            return null;
        }

        var propertyRules = new List<PropertyRuleModel>();
        var diagnostics = new List<DiagnosticInfo>();
        var classLevelCascadeMode = CascadeModeKind.Unspecified;
        var ruleLevelCascadeMode = CascadeModeKind.Unspecified;

        ExtractConstructorRules(
            classDecl,
            context.SemanticModel,
            targetType!,
            propertyRules,
            diagnostics,
            ref classLevelCascadeMode,
            ref ruleLevelCascadeMode,
            ct);

        var model = new ValidatorModel(
            FullyQualifiedName: classSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            SafeIdentifier: ValidatorSymbolHelper.MakeSafeIdentifier(classSymbol.ToDisplayString()),
            TargetTypeFullyQualifiedName: targetType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            IsBridge: isBridge,
            PropertyRules: propertyRules.Count == 0
                ? EquatableArray<PropertyRuleModel>.Empty
                : new EquatableArray<PropertyRuleModel>(propertyRules.ToArray()),
            ClassLevelCascadeMode: classLevelCascadeMode,
            RuleLevelCascadeMode: ruleLevelCascadeMode);

        return new ValidatorExtraction(
            model,
            diagnostics.Count == 0
                ? EquatableArray<DiagnosticInfo>.Empty
                : new EquatableArray<DiagnosticInfo>(diagnostics.ToArray()));
    }

    private static void ExtractConstructorRules(
        ClassDeclarationSyntax classDecl,
        SemanticModel semanticModel,
        ITypeSymbol targetType,
        List<PropertyRuleModel> propertyRules,
        List<DiagnosticInfo> diagnostics,
        ref CascadeModeKind classLevelCascadeMode,
        ref CascadeModeKind ruleLevelCascadeMode,
        CancellationToken ct)
    {
        foreach (var ctor in classDecl.Members.OfType<ConstructorDeclarationSyntax>())
        {
            if (ctor.Body is not null)
            {
                foreach (var expression in ctor.Body.Statements.OfType<ExpressionStatementSyntax>().Select(static s => s.Expression))
                {
                    ProcessConstructorExpression(
                        expression,
                        semanticModel,
                        targetType,
                        propertyRules,
                        diagnostics,
                        ref classLevelCascadeMode,
                        ref ruleLevelCascadeMode,
                        ct);
                }
            }
            else if (ctor.ExpressionBody is not null)
            {
                ProcessConstructorExpression(
                    ctor.ExpressionBody.Expression,
                    semanticModel,
                    targetType,
                    propertyRules,
                    diagnostics,
                    ref classLevelCascadeMode,
                    ref ruleLevelCascadeMode,
                    ct);
            }
        }
    }

    private static void ProcessConstructorExpression(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        ITypeSymbol targetType,
        List<PropertyRuleModel> propertyRules,
        List<DiagnosticInfo> diagnostics,
        ref CascadeModeKind classLevelCascadeMode,
        ref CascadeModeKind ruleLevelCascadeMode,
        CancellationToken ct)
    {
        if (TryExtractCascadeAssignment(
                expression,
                semanticModel,
                ref classLevelCascadeMode,
                ref ruleLevelCascadeMode,
                ct))
        {
            return;
        }

        RuleExpressionParser.ExtractRuleChain(
            expression,
            semanticModel,
            targetType,
            propertyRules,
            diagnostics,
            ct);
    }

    private static bool TryExtractCascadeAssignment(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        ref CascadeModeKind classLevelCascadeMode,
        ref CascadeModeKind ruleLevelCascadeMode,
        CancellationToken ct)
    {
        if (expression is not AssignmentExpressionSyntax assignment ||
            !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
        {
            return false;
        }

        var propName = assignment.Left switch
        {
            IdentifierNameSyntax id => id.Identifier.ValueText,
            MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } ma => ma.Name.Identifier.ValueText,
            _ => null,
        };

        if (propName is not ("ClassLevelCascadeMode" or "RuleLevelCascadeMode"))
        {
            return false;
        }

        if (RuleExpressionParser.TryParseCascadeModeConstant(assignment.Right, semanticModel, ct, out var mode))
        {
            if (string.Equals(propName, "ClassLevelCascadeMode", StringComparison.Ordinal))
            {
                classLevelCascadeMode = mode;
            }
            else
            {
                ruleLevelCascadeMode = mode;
            }
        }

        return true;
    }
}
