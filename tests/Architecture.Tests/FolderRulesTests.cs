// FolderRulesTests.cs
//
// WHAT: checks the folders on disk against the architecture tree:
//   1. every subset folder in src/ is listed in ArchitectureTree.cs (and the reverse);
//   2. every set and subset folder has a README.md explaining it;
//   3. every C# file declares the namespace that matches its folder.
//
// WHY: the tree only protects the code if the folders, the namespaces and the
// table agree. These checks catch a new folder added without its rules or
// explanation, and a file that claims the wrong namespace to dodge a rule.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Worldbuilder.Architecture.Tests;

/// <summary>Checks the folders and files on disk against the architecture tree.</summary>
public sealed class FolderRulesTests
{
    private static readonly string SrcFolder = Path.Combine(RepositoryRoot.Find(), "src");

    /// <summary>Subset folders on disk, as "set/subset" paths with forward slashes.</summary>
    private static List<string> SubsetFoldersOnDisk()
    {
        return Directory.GetDirectories(SrcFolder)
            .SelectMany(Directory.GetDirectories)
            .Select(path => Path.GetRelativePath(SrcFolder, path).Replace('\\', '/'))
            .Where(path => !path.Contains("/bin") && !path.Contains("/obj"))
            .OrderBy(path => path)
            .ToList();
    }

    [Fact]
    public void Folders_on_disk_match_the_architecture_table()
    {
        List<string> onDisk = SubsetFoldersOnDisk();
        List<string> inTable = ArchitectureTree.Subsets.Select(s => s.Folder).OrderBy(f => f).ToList();
        Assert.Equal(inTable, onDisk);
    }

    [Fact]
    public void The_four_sets_are_exactly_the_four_projects()
    {
        // A fifth set folder would not be covered by any rule, so it must be
        // added to the design, to ArchitectureTree.cs and to this list on purpose.
        string[] expected = { "1-Model", "2-Storage", "3-Presentation", "4-AppHost" };
        string[] onDisk = Directory.GetDirectories(SrcFolder).Select(Path.GetFileName).OfType<string>().OrderBy(n => n).ToArray();
        Assert.Equal(expected, onDisk);
    }

    [Fact]
    public void Every_code_file_sits_inside_a_subset_folder()
    {
        // Files placed directly in a set folder (e.g. src/1-Model/Foo.cs) would
        // escape the namespace check below.
        string[] subsetFolders = ArchitectureTree.Subsets
            // GetFullPath turns the "/" in the table into "\" on Windows, so the
            // comparison below works on every system.
            .Select(s => Path.GetFullPath(Path.Combine(SrcFolder, s.Folder)) + Path.DirectorySeparatorChar)
            .ToArray();
        string[] strays = Directory.GetFiles(SrcFolder, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)
                     && !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
            .Where(f => !subsetFolders.Any(f.StartsWith))
            .Select(f => Path.GetRelativePath(SrcFolder, f))
            .ToArray();
        Assert.True(strays.Length == 0, "Code files outside every subset folder: " + string.Join(", ", strays));
    }

    [Fact]
    public void Every_set_and_subset_folder_has_a_readme()
    {
        IEnumerable<string> sets = Directory.GetDirectories(SrcFolder);
        IEnumerable<string> subsets = ArchitectureTree.Subsets.Select(s => Path.Combine(SrcFolder, s.Folder));
        string[] missing = sets.Concat(subsets)
            .Where(folder => !File.Exists(Path.Combine(folder, "README.md")))
            .ToArray();
        Assert.True(missing.Length == 0, "Folders without README.md: " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_code_file_declares_the_namespace_of_its_folder()
    {
        var wrong = new List<string>();
        foreach (Subset subset in ArchitectureTree.Subsets)
        {
            string folder = Path.Combine(SrcFolder, subset.Folder);
            foreach (string file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                Match match = Regex.Match(File.ReadAllText(file), @"^namespace\s+([\w.]+)", RegexOptions.Multiline);
                bool ok = match.Success
                    && (match.Groups[1].Value == subset.Namespace || match.Groups[1].Value.StartsWith(subset.Namespace + "."));
                if (!ok)
                {
                    wrong.Add(Path.GetRelativePath(SrcFolder, file));
                }
            }
        }

        Assert.True(wrong.Count == 0, "Files with a namespace that does not match their folder: " + string.Join(", ", wrong));
    }
}
