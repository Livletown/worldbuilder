// LayerRulesTests.cs
//
// WHAT: checks, on the compiled code, that each subset only uses the subsets
// the architecture tree allows (see ArchitectureTree.cs).
//
// HOW: the NetArchTest library reads the compiled program and lists which
// namespaces each type depends on. For every subset we compute the namespaces
// it must NOT use (all subsets, minus itself, minus the allowed ones) and ask
// NetArchTest whether any type breaks that.

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NetArchTest.Rules;
using Xunit;

namespace Worldbuilder.Architecture.Tests;

/// <summary>Checks the compiled code against the architecture tree.</summary>
public sealed class LayerRulesTests
{
    // The compiled program of each set (1 Model, 2 Storage, 3 Presentation, 4 AppHost).
    // Sets 1 and 2 are loaded by name: it works whatever types they contain.
    private static readonly Assembly[] AllSets =
    {
        Assembly.Load("Worldbuilder.Model"),
        Assembly.Load("Worldbuilder.Storage"),
        typeof(Worldbuilder.Presentation.Interface.App).Assembly,
        typeof(Worldbuilder.AppHost.StartupAndWiring.Program).Assembly,
    };

    /// <summary>Gives xunit one test case per subset, so a failure names the subset.</summary>
    public static IEnumerable<object[]> SubsetNamespaces()
    {
        return ArchitectureTree.Subsets.Select(s => new object[] { s.Namespace });
    }

    [Theory]
    [MemberData(nameof(SubsetNamespaces))]
    public void Subset_uses_only_allowed_subsets(string subsetNamespace)
    {
        Subset subset = ArchitectureTree.Subsets.Single(s => s.Namespace == subsetNamespace);

        string[] forbidden = ArchitectureTree.Subsets
            .Select(s => s.Namespace)
            .Where(ns => ns != subset.Namespace && !subset.MayUse.Contains(ns))
            .ToArray();

        NetArchTest.Rules.TestResult result = Types.InAssemblies(AllSets)
            .That().ResideInNamespace(subset.Namespace)
            .ShouldNot().HaveDependencyOnAny(forbidden)
            .GetResult();

        IEnumerable<string> offenders = result.FailingTypeNames ?? Enumerable.Empty<string>();
        Assert.True(result.IsSuccessful,
            subset.Folder + " uses a subset it may not. Offending types: " + string.Join(", ", offenders));
    }

    [Fact]
    public void Presentation_never_references_Storage()
    {
        // The design's strongest rule: screens never touch files directly.
        Assembly presentation = typeof(Worldbuilder.Presentation.Interface.App).Assembly;
        bool referencesStorage = presentation.GetReferencedAssemblies()
            .Any(a => a.Name == "Worldbuilder.Storage");
        Assert.False(referencesStorage, "Worldbuilder.Presentation must not reference Worldbuilder.Storage.");
    }

    [Fact]
    public void Model_uses_no_user_interface_library()
    {
        // The model is pure C#: it must stay usable without any screen.
        Assembly model = AllSets[0];
        string[] names = model.GetReferencedAssemblies().Select(a => a.Name ?? "").ToArray();
        Assert.DoesNotContain(names, n => n.StartsWith("Avalonia") || n.StartsWith("Worldbuilder."));
    }

    [Fact]
    public void Every_app_type_lives_in_a_known_subset()
    {
        // A type outside every subset would escape all the rules above.
        string[] known = ArchitectureTree.Subsets.Select(s => s.Namespace).ToArray();

        // Avalonia generates some helper types at build time (not written by us); only
        string[] strays = Types.InAssemblies(AllSets).GetTypes()
        // types whose namespace starts with "Worldbuilder" are ours. A type with NO
        // namespace at all is also reported, since it would dodge every rule.
        // (Compiler-made helper types have names starting with "<" and are
        // skipped, with the types nested in them, such as
        // "<PrivateImplementationDetails>+__StaticArrayInitTypeSize=16",
        // made for a constant array since step 7.)
            .Where(t => !t.Name.StartsWith("<") && !(t.FullName ?? "").StartsWith("<"))
            .Where(t => t.Namespace == null || t.Namespace.StartsWith("Worldbuilder"))
            .Where(t => t.Namespace == null || !known.Any(ns => t.Namespace == ns || t.Namespace.StartsWith(ns + ".")))
            .Select(t => t.FullName ?? t.Name)
            .ToArray();

        Assert.True(strays.Length == 0, "Types outside the architecture tree: " + string.Join(", ", strays));
    }
}
