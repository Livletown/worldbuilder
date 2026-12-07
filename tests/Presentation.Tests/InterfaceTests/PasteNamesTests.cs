// PasteNamesTests.cs
//
// WHAT: "Paste a list..." in the Name lists window, in the real windows:
//   - the paste window finds the columns of a pasted CSV text, ticks
//     "heading" by itself when the first line says "name", shows how many
//     names it found, and gives the parts chosen ("First names (both)" =
//     the male and the female first names);
//   - pressing "Paste a list..." then "Add" adds the names at the end of
//     the shown list's box, keeps what was typed in the boxes, does not add
//     a name twice, and the lists are saved when the window closes;
//   - "Cancel" adds nothing.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Worldbuilder.Model.Generators;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class PasteNamesTests
{
    private static NameLibrary OneList()
    {
        return NameLibrary.Empty.WithList(NameList.Empty("Runian names").With(NameKind.MaleFirstName, new[] { "Aldric" }));
    }

    [AvaloniaFact]
    public void The_paste_window_reads_columns_and_a_heading_and_shows_what_it_found()
    {
        PasteNamesWindow paste = new PasteNamesWindow("Runian names");
        try
        {
            paste.Show();
            Assert.Equal("No names pasted yet.", paste.Preview);

            paste.PastedText = "First name;Family name\r\nAldric;Smith\r\nEdwin;Brook\r\n";
            Assert.True(paste.SkipFirstRow);  // "name" in the first line
            Assert.Equal(NameCsv.AllColumns, paste.Column);
            Assert.Equal(new[] { "Aldric", "Smith", "Edwin", "Brook" }, paste.ChosenNames());
            paste.Column = 1;
            Assert.Equal(new[] { "Smith", "Brook" }, paste.ChosenNames());
            Assert.StartsWith("2 names: Smith, Brook", paste.Preview);

            paste.TargetIndex = 3;
            Assert.Equal("Family names (lineage names)", PasteNamesWindow.TargetWords[3]);
            Assert.Equal(new[] { NameKind.LineageName }, paste.ChosenKinds);
            paste.TargetIndex = 2;
            Assert.Equal(new[] { NameKind.MaleFirstName, NameKind.FemaleFirstName }, paste.ChosenKinds);

            // A new text: one column, no heading; the column choice goes back to all.
            paste.PastedText = "Aldric, Edwin, Bran";
            Assert.False(paste.SkipFirstRow);
            Assert.Equal(NameCsv.AllColumns, paste.Column);
            Assert.Equal(new[] { "Aldric", "Edwin", "Bran" }, paste.ChosenNames());
            Assert.StartsWith("3 names: Aldric, Edwin, Bran", paste.Preview);

            // An unticked heading box stays unticked while a later row is corrected.
            paste.PastedText = "Name\nAldric\nEdwin";
            Assert.True(paste.SkipFirstRow);
            paste.SkipFirstRow = false;
            paste.PastedText = "Name\nAldric\nEdwyn";
            Assert.False(paste.SkipFirstRow);
            Assert.Equal(new[] { "Name", "Aldric", "Edwyn" }, paste.ChosenNames());
        }
        finally
        {
            paste.Close();
        }
    }

    [AvaloniaFact]
    public void Pasted_names_are_added_to_the_shown_list_and_saved_when_the_window_closes()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            NameListsInMemory store = new NameListsInMemory(OneList());
            NameListKeeper keeper = new NameListKeeper(store);
            _ = NameListsWindow.ShowAsync(window, keeper, message => { });
            Dispatcher.UIThread.RunJobs();
            NameListsWindow lists = Assert.IsType<NameListsWindow>(Assert.Single(window.OwnedWindows));
            CharactersWindowTests.FindBox(lists, "Female first names").Text = "Ada";  // typed, not yet read back

            // Paste a list... > first names for both sexes > Add.
            CharactersWindowTests.Press(lists, "Paste a list...");
            PasteNamesWindow paste = Assert.IsType<PasteNamesWindow>(Assert.Single(lists.OwnedWindows));
            paste.PastedText = "aldric\nEdwin\nAda\nBran";
            paste.TargetIndex = 2;
            CharactersWindowTests.Press(paste, "Add");
            Assert.Equal(new[] { "Aldric", "Edwin", "Ada", "Bran" }, lists.Working.Find("Runian names")!.Names(NameKind.MaleFirstName));
            Assert.Equal(new[] { "Ada", "aldric", "Edwin", "Bran" }, lists.Working.Find("Runian names")!.Names(NameKind.FemaleFirstName));
            Assert.Equal("Aldric\nEdwin\nAda\nBran", CharactersWindowTests.FindBox(lists, "Male first names").Text);

            // Cancel adds nothing.
            CharactersWindowTests.Press(lists, "Paste a list...");
            paste = Assert.IsType<PasteNamesWindow>(Assert.Single(lists.OwnedWindows));
            paste.PastedText = "Smith";
            CharactersWindowTests.Press(paste, "Cancel");
            Assert.Equal(4, lists.Working.Find("Runian names")!.Names(NameKind.MaleFirstName).Count);

            // Without its window: family names.
            string message = lists.AddNames(new List<NameKind> { NameKind.LineageName }, new[] { "Smith", "Brook" });
            Assert.Equal("Names added: 2 to Lineage names (dynasties, houses) (names already there are not added twice).", message);

            CharactersWindowTests.Press(lists, "Close");
            Assert.Equal(new[] { "Smith", "Brook" }, keeper.Library.Find("Runian names")!.Names(NameKind.LineageName));
        }
        finally
        {
            window.Close();
        }
    }
}
