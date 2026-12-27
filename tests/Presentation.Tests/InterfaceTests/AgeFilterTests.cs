// AgeFilterTests.cs
//
// WHAT: the filter of the Characters window by age (AgeFilterLine), in the
// real window, on the small family of CharacterSelectionTests: at which date
// ages are counted, who is left out, and the sentences shown when an age
// cannot be used.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class AgeFilterTests
{
    [AvaloniaFact]
    public void Ages_are_counted_at_the_date_asked_for_or_shown()
    {
        CharacterSelectionTests.WithWindow(null, (editor, characters) =>
        {
            // Odo: born 1010, dies 1070. Hugh: born 1040. The others: no birth number, so no age.
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("odo")! with { Death = new CharacterDate(1070, "") }));
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("hugh")! with { Birth = new CharacterDate(1040, "") }));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1060", "Year 1060", 1060)));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1075", "Year 1075", 1075)));
            Dispatcher.UIThread.RunJobs();

            // No date shown: ages cannot be told, nothing is left out, and it is said.
            Type(characters, "youngest", "18");
            Assert.Equal(6, CharacterSelectionTests.Shown(characters).Length);
            Assert.Contains("No date is shown on the map: choose one beside Alive.", CharactersWindowTests.Texts(characters));

            editor.ShowDate("dt-1060");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "hugh", "odo" }, CharacterSelectionTests.Shown(characters));
            Assert.Contains(CharactersWindowTests.Texts(characters), text => text.EndsWith("ages at 1060"));
            Type(characters, "oldest", "20");  // included
            Assert.Equal(new[] { "hugh" }, CharacterSelectionTests.Shown(characters));
            Type(characters, "youngest", "21");
            Assert.Empty(CharacterSelectionTests.Shown(characters));
            Assert.Contains("The first age is above the second: nobody fits.", CharactersWindowTests.Texts(characters));

            // Another date: Odo is dead by then, although he would be 65.
            Type(characters, "oldest", "");
            editor.ShowDate("dt-1075");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "hugh" }, CharacterSelectionTests.Shown(characters));

            // The date of the "Alive" line comes first.
            CharacterSelectionTests.AliveBox(characters).SelectedIndex = 3;  // at Year 1060
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "odo" }, CharacterSelectionTests.Shown(characters));
            Type(characters, "youngest", "old");
            Assert.Contains("Not a number: no limit there.", CharactersWindowTests.Texts(characters));
            CharactersWindowTests.Press(characters, "Clear");
            Assert.Equal("", CharactersWindowTests.FindBox(characters, "youngest").Text);
            Assert.Equal(6, CharacterSelectionTests.Shown(characters).Length);
        });
    }

    [AvaloniaFact]
    public void The_person_selected_leaves_when_the_date_moves_past_the_ages_asked_for()
    {
        CharacterSelectionTests.WithWindow(null, (editor, characters) =>
        {
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1020", "Year 1020", 1020)));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1060", "Year 1060", 1060)));
            editor.ShowDate("dt-1020");
            Dispatcher.UIThread.RunJobs();
            Type(characters, "oldest", "12");
            CharacterSelectionTests.Click(characters, "odo", RawInputModifiers.None);
            Assert.Equal(new[] { "odo" }, CharacterSelectionTests.Browser(characters).SelectedIds);
            editor.ShowDate("dt-1060");
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(CharacterSelectionTests.Shown(characters));  // Odo is 50 now
            Assert.Empty(CharacterSelectionTests.Browser(characters).SelectedIds);
        });
    }

    [AvaloniaFact]
    public void While_a_year_is_awaited_beside_Alive_the_ages_still_count_at_the_date_shown()
    {
        CharacterSelectionTests.WithWindow(null, (editor, characters) =>
        {
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1060", "Year 1060", 1060)));
            editor.ShowDate("dt-1060");
            Dispatcher.UIThread.RunJobs();
            Type(characters, "youngest", "18");
            CharacterSelectionTests.AliveBox(characters).SelectedIndex = 2;  // at a number...
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "odo" }, CharacterSelectionTests.Shown(characters));
            List<string> texts = CharactersWindowTests.Texts(characters);
            Assert.Contains("Type a number: this line leaves nothing out until then.", texts);
            Assert.Contains(texts, text => text.EndsWith("ages at 1060"));
        });
    }

    internal static void Type(Window window, string placeholder, string text)
    {
        CharactersWindowTests.FindBox(window, placeholder).Text = text;
        Dispatcher.UIThread.RunJobs();
    }
}
