// RepositoryRoot.cs
//
// WHAT: finds the repository's top folder while tests run.
// WHY: some tests look at the folders on disk (src/...). Tests run from a deep
// bin/ folder, so we walk upwards until we find global.json, which only
// exists at the top of the repository.

using System;
using System.IO;

namespace Worldbuilder.Architecture.Tests;

/// <summary>Locates the repository root folder.</summary>
public static class RepositoryRoot
{
    /// <summary>Returns the full path of the folder that contains global.json.</summary>
    public static string Find()
    {
        DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null)
        {
            if (File.Exists(Path.Combine(folder.FullName, "global.json")))
            {
                return folder.FullName;
            }

            folder = folder.Parent;
        }

        throw new InvalidOperationException("Could not find the repository root (no global.json above " + AppContext.BaseDirectory + ").");
    }
}
