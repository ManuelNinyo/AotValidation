using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace AotValidation.Internal;

/// <summary>
/// Utility extension methods matching FluentValidation's internal expression and string helpers.
/// </summary>
public static class ExtensionsInternal
{
    /// <summary>
    /// Extracts the <see cref="MemberInfo"/> from a member-access lambda expression, or <see langword="null"/> if not a member access.
    /// </summary>
    public static MemberInfo? GetMember<T, TProperty>(this Expression<Func<T, TProperty>> expression)
    {
        ArgumentNullException.ThrowIfNull(expression);

        var memberExp = RemoveUnary(expression.Body);
        if (memberExp is null)
        {
            return null;
        }

        Expression? currentExpr = memberExp.Expression;
        while (true)
        {
            currentExpr = RemoveUnaryExpression(currentExpr);
            if (currentExpr is not null && currentExpr.NodeType == ExpressionType.MemberAccess)
            {
                currentExpr = ((MemberExpression)currentExpr).Expression;
            }
            else
            {
                break;
            }
        }

        if (currentExpr is null || currentExpr.NodeType != ExpressionType.Parameter)
        {
            return null;
        }

        return memberExp.Member;
    }

    /// <summary>
    /// Splits a PascalCase identifier into words matching FluentValidation's <c>SplitPascalCase</c> behavior.
    /// </summary>
    public static string? SplitPascalCase(this string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var retVal = new StringBuilder(input.Length + 5);

        for (var i = 0; i < input.Length; ++i)
        {
            var currentChar = input[i];
            if (char.IsUpper(currentChar) &&
                ((i > 1 && !char.IsUpper(input[i - 1])) || (i + 1 < input.Length && !char.IsUpper(input[i + 1]))))
            {
                retVal.Append(' ');
            }

            if (currentChar != '.' || i + 1 == input.Length || !char.IsUpper(input[i + 1]))
            {
                retVal.Append(currentChar);
            }
        }

        return retVal.ToString().Trim();
    }

    private static MemberExpression? RemoveUnary(Expression toUnwrap)
    {
        if (toUnwrap is UnaryExpression ue)
        {
            return ue.Operand as MemberExpression;
        }

        return toUnwrap as MemberExpression;
    }

    private static Expression? RemoveUnaryExpression(Expression? toUnwrap)
    {
        if (toUnwrap is UnaryExpression ue)
        {
            return ue.Operand;
        }

        return toUnwrap;
    }
}
