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
        ExtractConstructorRules(classDecl, context.SemanticModel, targetType!, propertyRules, diagnostics, ct);

        var model = new ValidatorModel(
            FullyQualifiedName: classSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            SafeIdentifier: ValidatorSymbolHelper.MakeSafeIdentifier(classSymbol.ToDisplayString()),
            TargetTypeFullyQualifiedName: targetType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            IsBridge: isBridge,
            PropertyRules: propertyRules.Count == 0
                ? EquatableArray<PropertyRuleModel>.Empty
                : new EquatableArray<PropertyRuleModel>(propertyRules.ToArray()));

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
        CancellationToken ct)
    {
        foreach (var ctor in classDecl.Members.OfType<ConstructorDeclarationSyntax>())
        {
            if (ctor.Body is not null)
            {
                foreach (var exprStmt in ctor.Body.Statements.OfType<ExpressionStatementSyntax>())
                {
                    RuleExpressionParser.ExtractRuleChain(
                        exprStmt.Expression,
                        semanticModel,
                        targetType,
                        propertyRules,
                        diagnostics,
                        ct);
                }
            }
            else if (ctor.ExpressionBody is not null)
            {
                RuleExpressionParser.ExtractRuleChain(
                    ctor.ExpressionBody.Expression,
                    semanticModel,
                    targetType,
                    propertyRules,
                    diagnostics,
                    ct);
            }
        }
    }
}
