using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AotValidation.Generator.Tests;

internal static class GeneratorTestHelper
{
    public static CSharpCompilation CreateCompilation(params (string Path, string Source)[] sources)
    {
        var syntaxTrees = sources
            .Select(static pair => CSharpSyntaxTree.ParseText(
                pair.Source.Replace("\r\n", "\n", StringComparison.Ordinal),
                path: pair.Path))
            .ToArray();

        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(static a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
            .Select(static a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToList();

        AddUniqueReference(references, typeof(AbstractValidator<>).Assembly.Location);
        AddUniqueReference(references, typeof(FluentValidation.AbstractValidator<>).Assembly.Location);

        return CSharpCompilation.Create(
            assemblyName: "GeneratorTestAssembly",
            syntaxTrees: syntaxTrees,
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    public static CSharpCompilation CreateCompilation(string source, string path = "Test.cs") =>
        CreateCompilation((path, source));

    private static void AddUniqueReference(List<MetadataReference> references, string location)
    {
        if (!references.OfType<PortableExecutableReference>().Any(r => string.Equals(r.FilePath, location, StringComparison.OrdinalIgnoreCase)))
        {
            references.Add(MetadataReference.CreateFromFile(location));
        }
    }
}
