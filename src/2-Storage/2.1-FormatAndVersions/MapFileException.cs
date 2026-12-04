// MapFileException.cs
//
// WHAT: the error raised when a map file cannot be read (or a map cannot be
// saved), carrying the list of every problem found.
//
// WHY A LIST: the design asks for "precise error messages instead of
// crashes". Reporting all problems at once, each with its place in the file
// (for example "borders[3].start"), lets someone fix a hand-edited file in
// one go instead of discovering problems one by one.

using System;
using System.Collections.Generic;
using System.Text;

namespace FantasyMap.Storage.FormatAndVersions;

/// <summary>
/// A map file is not valid. <see cref="Problems"/> lists each problem.
/// Example problem: "borders[2].start: point 'pt-x' does not exist".
/// </summary>
public sealed class MapFileException : Exception
{
    // The message lists at most this many problems, so that a badly broken
    // file does not produce a message thousands of lines long.
    private const int MaxProblemsInMessage = 20;

    /// <summary>Creates the error from its problems.</summary>
    /// <param name="problems">At least one problem, each a full sentence for the user.</param>
    public MapFileException(IReadOnlyList<string> problems)
        : base(BuildMessage(problems))
    {
        Problems = problems;
    }

    /// <summary>Every problem found, in the order found.</summary>
    public IReadOnlyList<string> Problems { get; }

    private static string BuildMessage(IReadOnlyList<string> problems)
    {
        StringBuilder message = new StringBuilder();
        message.Append("The map file has ").Append(problems.Count).Append(" problem(s):");
        for (int i = 0; i < problems.Count && i < MaxProblemsInMessage; i++)
        {
            message.Append('\n').Append("- ").Append(problems[i]);
        }

        if (problems.Count > MaxProblemsInMessage)
        {
            message.Append('\n').Append("- ... and ").Append(problems.Count - MaxProblemsInMessage).Append(" more.");
        }

        return message.ToString();
    }
}
