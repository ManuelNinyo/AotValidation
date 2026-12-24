using System.Runtime.CompilerServices;
using VerifyTests;

namespace AotValidation.Generator.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize() => VerifySourceGenerators.Initialize();
}
