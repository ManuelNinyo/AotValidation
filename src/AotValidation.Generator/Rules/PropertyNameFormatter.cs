using System.Text;

namespace AotValidation.Generator.Rules;

/// <summary>
/// Formats property names into display names matching FluentValidation 12.2.0's <c>SplitPascalCase</c> algorithm.
/// </summary>
internal static class PropertyNameFormatter
{
    public static string SplitPascalCase(string input)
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
}
