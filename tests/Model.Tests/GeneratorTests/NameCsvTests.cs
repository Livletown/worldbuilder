// NameCsvTests.cs
//
// WHAT: reading names from a pasted CSV text (subset 1.10, NameCsv) and
// adding them to a list (NameList.WithAdded): the separator is found
// (comma, semicolon, tab, or one name per line), quoted fields may hold
// the separator and "" stands for one quote, Windows line ends and empty
// lines are fine, one column or all columns can be taken, a heading row
// is recognised and can be skipped, a name met twice is kept once, and a
// name already in the list is not added again.

using System.Collections.Generic;
using Worldbuilder.Model.Generators;
using Xunit;

namespace Worldbuilder.Model.Tests.GeneratorTests;

public sealed class NameCsvTests
{
    [Fact]
    public void The_separator_is_the_one_met_most_often_in_the_first_line()
    {
        Assert.Equal(',', NameCsv.FindSeparator("Aldric, Edwin, Bran"));
        Assert.Equal(';', NameCsv.FindSeparator("\n\nAldric;Edwin;Bran"));
        Assert.Equal('\t', NameCsv.FindSeparator("Aldric\tEdwin"));
        Assert.Equal(';', NameCsv.FindSeparator("\"Smith, John\";\"Doe, Jane\""));  // commas inside quotes do not count
        Assert.Equal('\n', NameCsv.FindSeparator("Aldric\nEdwin"));
        Assert.Equal('\n', NameCsv.FindSeparator(""));
    }

    [Fact]
    public void Rows_follow_the_csv_quoting_rules()
    {
        List<List<string>> rows = NameCsv.ReadRows("first;family\r\n\"Aldric\"; \"Smith; of Runia\"\r\n\r\nEdwin;\"O\"\"Brien\"\r\n");
        Assert.Equal(3, rows.Count);  // the empty line is left out
        Assert.Equal(new[] { "first", "family" }, rows[0]);
        Assert.Equal(new[] { "Aldric", "Smith; of Runia" }, rows[1]);
        Assert.Equal(new[] { "Edwin", "O\"Brien" }, rows[2]);
        Assert.Equal(2, NameCsv.ColumnCount(rows));

        // A line break inside quotes stays in the field.
        Assert.Equal(new[] { "A\nB", "C" }, NameCsv.ReadRows("\"A\nB\",C")[0]);

        // One name per line: one column.
        List<List<string>> lines = NameCsv.ReadRows("Aldric\r\n  Edwin  \n\nBran");
        Assert.Equal(1, NameCsv.ColumnCount(lines));
        Assert.Equal(new[] { "Aldric", "Edwin", "Bran" }, NameCsv.Names(lines, NameCsv.AllColumns, false));
        Assert.Empty(NameCsv.ReadRows("  \n \r\n"));

        // Old Mac line ends ("\r" alone) end rows too.
        Assert.Equal(new[] { "Aldric", "Edwin" }, NameCsv.Names(NameCsv.ReadRows("Aldric\rEdwin"), NameCsv.AllColumns, false));

        // A quote inside a name is a letter: O"Brien, Smith has two fields.
        Assert.Equal(',', NameCsv.FindSeparator("O\"Brien, Smith"));
        Assert.Equal(new[] { "O\"Brien", "Smith" }, NameCsv.ReadRows("O\"Brien, Smith")[0]);

        // A quote never closed does not swallow the rest of the text.
        Assert.Equal(new[] { "\"Aldric", "Bran", "Cedric" }, NameCsv.Names(NameCsv.ReadRows("\"Aldric\nBran\nCedric"), NameCsv.AllColumns, false));

        // A quoted field with a line break gives one name per line.
        Assert.Equal(new[] { "A", "B", "C" }, NameCsv.Names(NameCsv.ReadRows("\"A\nB\",C"), NameCsv.AllColumns, false));
    }

    [Fact]
    public void Names_come_from_one_column_or_all_without_the_heading_and_once_each()
    {
        List<List<string>> rows = NameCsv.ReadRows("First name,Family name\nAldric,Smith\nEdwin,Brook\naldric,\n");
        Assert.True(NameCsv.LooksLikeHeading(rows));
        Assert.Equal(new[] { "Aldric", "Edwin" }, NameCsv.Names(rows, 0, true));  // "aldric" is the same name
        Assert.Equal(new[] { "Smith", "Brook" }, NameCsv.Names(rows, 1, true));
        Assert.Equal(new[] { "Aldric", "Smith", "Edwin", "Brook" }, NameCsv.Names(rows, NameCsv.AllColumns, true));
        Assert.Equal(new[] { "First name", "Family name", "Aldric", "Smith", "Edwin", "Brook" }, NameCsv.Names(rows, NameCsv.AllColumns, false));
        Assert.Empty(NameCsv.Names(rows, 5, true));

        // No heading: names only, or a single row.
        Assert.False(NameCsv.LooksLikeHeading(NameCsv.ReadRows("Aldric\nEdwin")));
        Assert.False(NameCsv.LooksLikeHeading(NameCsv.ReadRows("Name1,Name2")));
        Assert.True(NameCsv.LooksLikeHeading(NameCsv.ReadRows("Prénom;Nom\nAlbert;Dupont")));
        Assert.False(NameCsv.LooksLikeHeading(NameCsv.ReadRows("Nomvula,Namir\nAda,Bea")));  // whole words only
    }

    [Fact]
    public void Added_names_go_at_the_end_and_a_known_name_is_not_added_again()
    {
        NameList list = NameList.Empty("Runian names").With(NameKind.LineageName, new[] { "Smith" });
        NameList changed = list.WithAdded(NameKind.LineageName, new[] { "brook", " SMITH ", "", "Brook", "Ash" }, out int added);
        Assert.Equal(2, added);
        Assert.Equal(new[] { "Smith", "brook", "Ash" }, changed.Names(NameKind.LineageName));
        Assert.Equal(new[] { "Smith" }, list.Names(NameKind.LineageName));  // the old list is unchanged
        Assert.Empty(changed.Names(NameKind.MaleFirstName));
    }
}
