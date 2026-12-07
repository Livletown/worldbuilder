// NameCsv.cs
//
// WHAT: reads names out of a pasted CSV text ("comma-separated values"),
// for the "Paste a list..." button of the Name lists window. A CSV text is
// rows of fields; this class:
//   1. finds the separator: comma, semicolon or tab (FindSeparator);
//   2. cuts the text into rows and fields (ReadRows), following the usual
//      CSV rules: a field may be written between double quotes, so that it
//      can hold the separator ("Smith, John"), and "" inside quotes stands
//      for one double quote;
//   3. takes the names of one column, or of all columns (Names).
//
// WHY THE SEPARATOR IS GUESSED: names come from many places. A list copied
// from a spreadsheet (Excel, LibreOffice) arrives with tabs between the
// cells; a CSV file saved in English uses commas, one saved in French or
// German usually uses semicolons (because the comma is their decimal
// mark); a list from a web page is often one name per line. The separator
// that cuts the first row into the most fields is taken; when none cuts
// it, each line is one name.
//
// SOURCE: the quoting rules are those of RFC 4180 ("Common Format and MIME
// Type for Comma-Separated Values (CSV) Files", 2005), section 2, with any
// separator instead of the comma only.

using System;
using System.Collections.Generic;
using System.Text;

namespace Worldbuilder.Model.Generators;

/// <summary>
/// Reads names from a pasted CSV text (see the file header).
/// Example: <c>NameCsv.Names(NameCsv.ReadRows("Aldric;Edwin\nBran;Cedric"), NameCsv.AllColumns, false)</c>
/// gives Aldric, Edwin, Bran, Cedric.
/// </summary>
public static class NameCsv
{
    /// <summary>The column number that means "every column" in <see cref="Names"/>.</summary>
    public const int AllColumns = -1;

    // The separators looked for, in the order preferred when two appear equally often.
    private static readonly char[] Separators = { '\t', ';', ',' };

    // Words that say a row is a heading (English and French).
    private static readonly string[] HeadingWords = { "name", "names", "firstname", "surname", "lastname", "nom", "noms", "prénom", "prénoms", "prenom" };

    /// <summary>Finds the separator of a CSV text: the one that cuts its first row into the most fields.</summary>
    /// <param name="text">The pasted text.</param>
    /// <returns>A tab, a semicolon or a comma; or '\n' when none of them cuts the first row (one name per line).</returns>
    public static char FindSeparator(string? text)
    {
        // Each separator is tried with the same reading as ReadRows, so a
        // separator inside quotes ("Smith, John") is never counted.
        char best = '\n';
        int bestCount = 1;
        foreach (char separator in Separators)
        {
            List<List<string>> rows = Cut(text ?? "", separator);
            int count = rows.Count > 0 ? rows[0].Count : 0;
            if (count > bestCount)
            {
                best = separator;
                bestCount = count;
            }
        }

        return best;
    }

    /// <summary>Cuts a CSV text into rows of fields (the separator is found with <see cref="FindSeparator"/>).</summary>
    /// <param name="text">The pasted text; lines may end with "\n", "\r\n" or "\r".</param>
    /// <returns>The rows, empty lines left out; each field is trimmed and its quotes removed.</returns>
    public static List<List<string>> ReadRows(string? text)
    {
        string all = text ?? "";
        return Cut(all, FindSeparator(all));
    }

    // Cuts the text with a given separator. When a quote is never closed
    // (a typing slip such as "Aldric<line>Bran), the text is cut again with
    // quotes read as ordinary letters, so that the rest of the text does
    // not become one long name.
    private static List<List<string>> Cut(string text, char separator)
    {
        // All line ends become "\n": Windows writes "\r\n", old Macs "\r".
        string all = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        List<List<string>> rows = CutOnce(all, separator, true, out bool quoteLeftOpen);
        if (quoteLeftOpen)
        {
            rows = CutOnce(all, separator, false, out _);
        }

        return rows;
    }

    // Reads the text letter by letter. A quote opens only at the start of a
    // field (RFC 4180, rule 5); inside quotes, "" is one quote (rule 7) and
    // a separator or a line break belongs to the field (rule 6).
    private static List<List<string>> CutOnce(string all, char separator, bool readQuotes, out bool quoteLeftOpen)
    {
        List<List<string>> rows = new List<List<string>>();
        List<string> row = new List<string>();
        StringBuilder field = new StringBuilder();
        bool inQuotes = false;
        bool fieldStarted = false;  // true once a letter other than a space is in the field
        int i = 0;
        while (i < all.Length)
        {
            char c = all[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < all.Length && all[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    inQuotes = false;
                }
                else
                {
                    field.Append(c);
                }
            }
            else if (readQuotes && c == '"' && !fieldStarted)
            {
                inQuotes = true;
                fieldStarted = true;
                field.Clear();  // spaces before the quote are not part of the name
            }
            else if (c == separator && separator != '\n')
            {
                row.Add(field.ToString().Trim());
                field.Clear();
                fieldStarted = false;
            }
            else if (c == '\n')
            {
                EndRow(rows, row, field);
                row = new List<string>();
                fieldStarted = false;
            }
            else
            {
                field.Append(c);
                if (c != ' ')
                {
                    fieldStarted = true;
                }
            }

            i++;
        }

        quoteLeftOpen = inQuotes;
        EndRow(rows, row, field);
        return rows;
    }

    /// <summary>How many columns the widest row has.</summary>
    /// <param name="rows">Rows made by <see cref="ReadRows"/>.</param>
    /// <returns>The number of columns (0 when there are no rows).</returns>
    public static int ColumnCount(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        int widest = 0;
        foreach (IReadOnlyList<string> row in rows)
        {
            widest = Math.Max(widest, row.Count);
        }

        return widest;
    }

    /// <summary>Takes the names of one column (or of all columns, row by row).</summary>
    /// <param name="rows">Rows made by <see cref="ReadRows"/>.</param>
    /// <param name="column">The column, from 0; or <see cref="AllColumns"/>.</param>
    /// <param name="skipFirstRow">True when the first row is a heading ("First name;Family name"), not names.</param>
    /// <returns>The names in the order met; empty fields left out; a name met twice is kept once.</returns>
    public static List<string> Names(IReadOnlyList<IReadOnlyList<string>> rows, int column, bool skipFirstRow)
    {
        ArgumentNullException.ThrowIfNull(rows);
        List<string> names = new List<string>();
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int r = skipFirstRow ? 1 : 0; r < rows.Count; r++)
        {
            IReadOnlyList<string> row = rows[r];
            for (int c = 0; c < row.Count; c++)
            {
                if (column == AllColumns || c == column)
                {
                    // A quoted field may hold line breaks; a name list keeps
                    // one name per line, so each line is a name of its own.
                    foreach (string line in row[c].Split('\n'))
                    {
                        string name = line.Trim();
                        if (name.Length > 0 && seen.Add(name))
                        {
                            names.Add(name);
                        }
                    }
                }
            }
        }

        return names;
    }

    /// <summary>Guesses whether the first row is a heading: one of its words is "name", "names", "nom", "noms", "prénom" or "surname" (case ignored).</summary>
    /// <param name="rows">Rows made by <see cref="ReadRows"/>.</param>
    /// <returns>True when the first row looks like a heading; the window only ticks a box with it, the user decides.</returns>
    public static bool LooksLikeHeading(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count < 2)
        {
            return false;  // a single row is the names themselves
        }

        // Whole words only: "First name" is a heading, a name such as
        // "Nomvula" or "Namir" is not.
        foreach (string field in rows[0])
        {
            string[] words = field.ToLowerInvariant().Split(new[] { ' ', '_', '-', '.', '(', ')' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string word in words)
            {
                if (Array.IndexOf(HeadingWords, word) >= 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    // Closes the field and the row being read; a row with only empty
    // fields (an empty line) is left out.
    private static void EndRow(List<List<string>> rows, List<string> row, StringBuilder field)
    {
        row.Add(field.ToString().Trim());  // Trim also removes the "\r" of Windows line ends
        field.Clear();
        bool hasText = false;
        foreach (string value in row)
        {
            if (value.Length > 0)
            {
                hasText = true;
            }
        }

        if (hasText)
        {
            rows.Add(row);
        }
    }
}
