namespace AotValidation.Generator.Models;

internal enum PredicateInvocationKind
{
    InlineExpression,
    GeneratedStaticHelper,
    StaticMethodGroup,
}

internal sealed record PredicateRuleModel(
    PredicateInvocationKind InvocationKind,
    int Arity,
    bool UsesContext,
    string BodyOrMethodExpression,
    EquatableArray<string> ParameterTypes,
    EquatableArray<string> ParameterNames,
    bool IsBlockBody);
