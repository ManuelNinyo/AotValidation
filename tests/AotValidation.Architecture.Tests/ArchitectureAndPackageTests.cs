#pragma warning disable CA2007 // xUnit tests must not use ConfigureAwait(false) per xUnit1030.
using System.Diagnostics;
using System.IO.Compression;
using System.Xml.Linq;
using NetArchTest.Rules;
using Xunit;

namespace AotValidation.Architecture.Tests;

public sealed class ArchitectureAndPackageTests
{
    [Fact]
    public void RuntimeLibrary_MustNotDependOnReflectionEmitOrRoslyn()
    {
        var assembly = typeof(AbstractValidator<>).Assembly;

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny("System.Reflection.Emit", "Microsoft.CodeAnalysis")
            .GetResult();

        Assert.True(result.IsSuccessful, $"Forbidden dependencies found: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void BridgeLibrary_MustNotDependOnReflectionEmitOrRoslyn()
    {
        var assembly = typeof(FluentValidation.AbstractValidator<>).Assembly;

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny("System.Reflection.Emit", "Microsoft.CodeAnalysis")
            .GetResult();

        Assert.True(result.IsSuccessful, $"Forbidden dependencies found: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void DependencyInjectionLibrary_MustNotDependOnReflectionEmitOrRoslyn()
    {
        var assembly = typeof(ServiceCollectionExtensions).Assembly;

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny("System.Reflection.Emit", "Microsoft.CodeAnalysis")
            .GetResult();

        Assert.True(result.IsSuccessful, $"Forbidden dependencies found: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public async Task PackedNupkg_ContainsGeneratorPropsAllTfmsAndNoRoslynDependencies()
    {
        var repoRoot = FindRepoRoot();
        var projectPath = Path.Combine(repoRoot, "src", "AotValidation", "AotValidation.csproj");
        var outDir = Path.Combine(Path.GetTempPath(), $"aotv-pack-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outDir);

        try
        {
            var psi = new ProcessStartInfo("dotnet", $"pack \"{projectPath}\" -c Release --no-build --no-restore -p:UseSharedCompilation=false -nodeReuse:false -o \"{outDir}\"")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };

            using var process = Process.Start(psi)!;
            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            var stderrTask = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync().ConfigureAwait(true);
            var stdout = await stdoutTask.ConfigureAwait(true);
            var stderr = await stderrTask.ConfigureAwait(true);
            Assert.True(process.ExitCode == 0, $"dotnet pack failed:\n{stdout}\n{stderr}");

            var nupkgPath = Directory.GetFiles(outDir, "AotValidation.*.nupkg")
                .Single(static f => !f.EndsWith(".symbols.nupkg", StringComparison.OrdinalIgnoreCase));

            await using var zip = await ZipFile.OpenReadAsync(nupkgPath).ConfigureAwait(true);
            var entries = zip.Entries.Select(static e => e.FullName.Replace('\\', '/')).ToHashSet(StringComparer.OrdinalIgnoreCase);

            Assert.Contains("analyzers/dotnet/cs/AotValidation.Generator.dll", entries);
            Assert.Contains("buildTransitive/AotValidation.props", entries);
            Assert.Contains("lib/net8.0/AotValidation.dll", entries);
            Assert.Contains("lib/net9.0/AotValidation.dll", entries);
            Assert.Contains("lib/net10.0/AotValidation.dll", entries);

            var nuspecEntry = zip.Entries.Single(static e => e.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
            await using var nuspecStream = await nuspecEntry.OpenAsync().ConfigureAwait(true);
            var doc = XDocument.Load(nuspecStream);
            var depIds = doc.Descendants()
                .Where(static e => string.Equals(e.Name.LocalName, "dependency", StringComparison.Ordinal))
                .Select(static e => e.Attribute("id")?.Value ?? string.Empty)
                .ToList();

            Assert.DoesNotContain(depIds, static id => id.StartsWith("Microsoft.CodeAnalysis", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            if (Directory.Exists(outDir))
            {
                Directory.Delete(outDir, recursive: true);
            }
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "AotValidation.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate AotValidation.slnx");
    }
}
