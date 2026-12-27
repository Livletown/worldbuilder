// NextHolderWindowTests.cs
//
// WHAT: the Next holder window and "See succession", both opened from the
// Offices window: the line of succession, "Appoint" for one or several holders,
// the new person, the law's boxes, and the tree of the holders that follows.

using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class NextHolderWindowTests
{
    // King Robert (1000 to 1050) of Arles, his daughter Ada (1022) and his son Hugh (1025).
    private static FunctionsWindow OpenOffices(MainWindow window)
    {
        MapEditor editor = window.Session!.Editor;
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0],
            new[] { new PoliticalState("st-a", "Arles", new MapColour(1, 2, 3), null, null) }))).WasDone);
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-a", "King") { IsHeadOfState = true }));
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-bishop", "st-a", "Bishop")));
        editor.Execute(new AddCharacterCommand(new Character("robert", "Robert") { Sex = Sex.Male, Birth = new CharacterDate(1000, ""), Death = new CharacterDate(1050, "") }));
        editor.Execute(new AddCharacterCommand(new Character("ada", "Ada") { Sex = Sex.Female, FatherId = "robert", Birth = new CharacterDate(1022, ""), Death = new CharacterDate(1090, "") }));
        editor.Execute(new AddCharacterCommand(new Character("hugh", "Hugh") { Sex = Sex.Male, FatherId = "robert", Birth = new CharacterDate(1025, ""), Death = new CharacterDate(1080, "") }));
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "robert", "fn-king") { Start = 1020 })).WasDone);
        FunctionsWindow offices = FunctionsWindow.Open(window, window.Session!, "st-a", "Arles", "fn-king", message => { });
        Dispatcher.UIThread.RunJobs();
        return offices;
    }

    private static T Opened<T>(MainWindow window) where T : Window
    {
        return window.OwnedWindows.OfType<T>().Single();
    }

    [AvaloniaFact]
    public void The_first_in_line_is_appointed_then_the_window_goes_on()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            CharactersWindowTests.Press(OpenOffices(window), "Next holder...");
            NextHolderWindow next = Opened<NextHolderWindow>(window);
            MapEditor editor = window.Session!.Editor;
            Assert.Contains("After Robert, from 1050", next.TextShown);
            Assert.Equal("1. Hugh, son, aged 25 (1025 – 1080)", next.LineShown[0]);
            Assert.Equal("2. Ada, daughter, aged 28 (1022 – 1090)", next.LineShown[1]);
            Assert.StartsWith("New person: ", next.LineShown[2]);
            next.LawBoxes.SexBox.SelectedIndex = (int)SuccessionSexes.Alike;
            Assert.StartsWith("1. Ada", next.LineShown[0]);
            next.LawBoxes.SexBox.SelectedIndex = (int)SuccessionSexes.MenFirst;

            CharactersWindowTests.Press(next, "Appoint");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1050, editor.Characters.HoldingsOfCharacter("hugh").Single().Start);
            Assert.Contains("After Hugh, from 1080", next.TextShown);
            Assert.Contains("Hugh takes the office", next.TextShown);
            Assert.StartsWith("1. Ada, sister", next.LineShown[0]);

            // An undo elsewhere: the window follows, and no longer says that Hugh was appointed.
            editor.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("After Robert", next.TextShown);
            Assert.DoesNotContain("takes the office", next.TextShown);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_new_person_shown_is_the_one_added_and_several_follow_in_one_step()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            // No name lists, and nobody named after a parent or grandparent: otherwise
            // one new son in ten is called Robert by chance, and the test fails.
            window.Session!.Names.Replace(NameLibrary.Empty.WithNameShares(0, 0));
            CharactersWindowTests.Press(OpenOffices(window), "Next holder...");
            NextHolderWindow next = Opened<NextHolderWindow>(window);
            MapEditor editor = window.Session!.Editor;
            Assert.Contains("The new person has no name", next.TextShown);  // no name lists in this test
            next.SelectLine(2);
            string words = next.LineShown[2];
            editor.Execute(new AddCharacterCommand(new Character("other", "Other")));  // a change elsewhere draws nobody else
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(words, next.LineShown[2]);

            next.CountBox.Value = 10;
            CharactersWindowTests.Press(next, "Appoint");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(11, editor.Characters.HoldingsOf("fn-king").Count);
            Character heir = editor.Characters.Find(editor.Characters.HoldingsInOrder("fn-king")[1].CharacterId)!;
            Assert.Contains(heir.YearsText, words);
            Assert.Equal("robert", heir.FatherId);
            Assert.Contains("10 holders appointed", next.TextShown);
            editor.Undo();
            Assert.Single(editor.Characters.HoldingsOf("fn-king"));
            Assert.Equal(4, editor.Characters.Characters.Count);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Another_office_starts_again_at_its_own_first_in_line()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            FunctionsWindow offices = OpenOffices(window);
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new AddCharacterCommand(new Character("odo", "Odo") { Sex = Sex.Male, Birth = new CharacterDate(970, ""), Death = new CharacterDate(1049, "") }));
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("robert")! with { FatherId = "odo" }));
            editor.Execute(new AddCharacterCommand(new Character("bran", "Bran") { Sex = Sex.Male, FatherId = "odo", Birth = new CharacterDate(1002, ""), Death = new CharacterDate(1050, "") }));
            editor.Execute(new AddCharacterCommand(new Character("cole", "Cole") { Sex = Sex.Male, FatherId = "bran", Birth = new CharacterDate(1030, ""), Death = new CharacterDate(1085, "") }));
            Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-b", "bran", "fn-bishop") { Start = 1030 })).WasDone);
            CharactersWindowTests.Press(offices, "Next holder...");
            NextHolderWindow next = Opened<NextHolderWindow>(window);
            next.SelectLine(1);  // Ada, on purpose

            // A change elsewhere keeps a line chosen on purpose, even when it moves.
            editor.Execute(new AddCharacterCommand(new Character("gale", "Gale") { Sex = Sex.Male, FatherId = "robert", Birth = new CharacterDate(1027, ""), Death = new CharacterDate(1070, "") }));
            Dispatcher.UIThread.RunJobs();
            Assert.StartsWith("3. Ada", next.LineSelected);

            offices.ShowFunctionOf("fn-bishop");
            Dispatcher.UIThread.RunJobs();
            CharactersWindowTests.Press(offices, "Next holder...");
            Assert.Contains("After Bran", next.TextShown);
            Assert.StartsWith("1. Cole", next.LineSelected);

            // An elder son: the first in line is selected, not the one who was first.
            editor.Execute(new AddCharacterCommand(new Character("dirk", "Dirk") { Sex = Sex.Male, FatherId = "bran", Birth = new CharacterDate(1025, ""), Death = new CharacterDate(1085, "") }));
            Dispatcher.UIThread.RunJobs();
            Assert.StartsWith("1. Dirk", next.LineSelected);

            // Ctrl+Z works in this window too.
            CharactersWindowTests.Press(next, "Appoint");
            Assert.Equal(2, editor.Characters.HoldingsOf("fn-bishop").Count);
            next.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Z, KeyModifiers = KeyModifiers.Control });
            Assert.Single(editor.Characters.HoldingsOf("fn-bishop"));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_youngest_age_follows_the_rule_until_it_is_typed()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            FunctionsWindow offices = OpenOffices(window);
            CharactersWindowTests.Press(offices, "Next holder...");
            NextHolderWindow next = Opened<NextHolderWindow>(window);
            next.LawBoxes.RuleBox.SelectedIndex = (int)SuccessionRule.ElectedFromEveryone;
            Assert.Equal(16, next.LawBoxes.AgeBox.Value);
            next.LawBoxes.RuleBox.SelectedIndex = (int)SuccessionRule.EldestChild;
            Assert.Equal(0, next.LawBoxes.AgeBox.Value);
            next.LawBoxes.AgeBox.Value = 26;
            Assert.StartsWith("1. Ada", next.LineShown[0]);  // Hugh is 25
            next.LawBoxes.RuleBox.SelectedIndex = (int)SuccessionRule.EldestOfDynasty;
            Assert.Equal(26, next.LawBoxes.AgeBox.Value);
            Assert.Contains("Robert has no dynasty", next.TextShown);

            // The same window shows another office, where nobody can be followed.
            offices.ShowFunctionOf("fn-bishop");
            Dispatcher.UIThread.RunJobs();
            CharactersWindowTests.Press(offices, "Next holder...");
            Assert.Same(next, Opened<NextHolderWindow>(window));
            Assert.Contains("Nobody has held this office yet", next.TextShown);
            Assert.Empty(next.LineShown);
        }
        finally
        {
            window.Close();
        }
    }

    // The buttons of the small window that asks for a law, opened by a button of another window.
    private static void AnswerLaw(MainWindow window, Window opener, string answer, SuccessionSexes? sexes = null)
    {
        CharactersWindowTests.Press(opener, "Succession law...");
        Dispatcher.UIThread.RunJobs();
        SuccessionLawWindow asked = opener.OwnedWindows.OfType<SuccessionLawWindow>().Single();
        Assert.False(window.IsEnabled);
        if (sexes != null)
        {
            asked.Boxes.SexBox.SelectedIndex = (int)sexes.Value;
        }

        CharactersWindowTests.Press(asked, answer);
        Dispatcher.UIThread.RunJobs();
        Assert.True(window.IsEnabled);
    }

    [AvaloniaFact]
    public void The_law_is_kept_with_the_office_and_Next_holder_starts_from_it()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            FunctionsWindow offices = OpenOffices(window);
            MapEditor editor = window.Session!.Editor;
            Assert.Contains("None chosen yet", CharactersWindowTests.Texts(offices));
            AnswerLaw(window, offices, "Cancel", SuccessionSexes.WomenOnly);
            Assert.Null(editor.Characters.FindFunction("fn-king")!.Law);
            AnswerLaw(window, offices, "OK", SuccessionSexes.WomenFirst);
            Assert.Equal(SuccessionSexes.WomenFirst, editor.Characters.FindFunction("fn-king")!.Law!.Sexes);
            Assert.Contains("Eldest child, women first", CharactersWindowTests.Texts(offices));

            CharactersWindowTests.Press(offices, "Next holder...");
            NextHolderWindow next = Opened<NextHolderWindow>(window);
            Assert.StartsWith("1. Ada", next.LineShown[0]);
            Assert.Contains("This is the law of the office.", CharactersWindowTests.Texts(next));

            // Another choice is only tried out, until it is saved.
            next.LawBoxes.SexBox.SelectedIndex = (int)SuccessionSexes.MenOnly;
            Assert.StartsWith("1. Hugh", next.LineShown[0]);
            Assert.Contains("Tried out. The law of the office: Eldest child, women first.", CharactersWindowTests.Texts(next));
            Assert.Equal(SuccessionSexes.WomenFirst, editor.Characters.FindFunction("fn-king")!.Law!.Sexes);
            CharactersWindowTests.Press(next, "Save this law");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(SuccessionSexes.MenOnly, editor.Characters.FindFunction("fn-king")!.Law!.Sexes);
            Assert.Contains("This is the law of the office.", CharactersWindowTests.Texts(next));

            // Nobody typed an age: that of the rule still follows, after saving too.
            next.LawBoxes.RuleBox.SelectedIndex = (int)SuccessionRule.ElectedFromEveryone;
            Assert.Equal(16, next.LawBoxes.AgeBox.Value);
            next.LawBoxes.RuleBox.SelectedIndex = (int)SuccessionRule.EldestChild;

            // Undone, or changed in the other window: the boxes follow.
            editor.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.StartsWith("1. Ada", next.LineShown[0]);

            // Another office without a law starts on the usual one.
            offices.ShowFunctionOf("fn-bishop");
            Dispatcher.UIThread.RunJobs();
            CharactersWindowTests.Press(offices, "Next holder...");
            Assert.Equal((int)SuccessionSexes.MenFirst, next.LawBoxes.SexBox.SelectedIndex);

            offices.ShowFunctionOf("fn-king");
            Dispatcher.UIThread.RunJobs();
            AnswerLaw(window, offices, "No law of its own");
            Assert.Null(editor.Characters.FindFunction("fn-king")!.Law);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_succession_is_a_family_tree_that_follows_the_holders()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            FunctionsWindow offices = OpenOffices(window);
            MapEditor editor = window.Session!.Editor;
            CharactersWindowTests.Press(offices, "See succession");
            FamilyTreeWindow tree = Opened<FamilyTreeWindow>(window);
            Assert.Equal("Succession: King", tree.Title);
            Assert.Equal("robert", Assert.Single(tree.Grown.Tree.Boxes).CharacterId);

            editor.Execute(new AddHoldingCommand(new Holding("hd-2", "hugh", "fn-king") { Start = 1050 }));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, tree.Grown.Tree.Boxes.Count);
            Assert.Contains("2 · 1050 to 1080", CharactersWindowTests.Texts(tree));
            tree.OpenPerson("robert");
            Assert.True(tree.Grown.Shows("ada"));

            // Asked for a person from another window: their own tree; "Back" returns to the succession.
            tree.ShowPerson("hugh");
            Assert.Equal("Family tree: Hugh", tree.Title);
            Assert.Null(tree.OfficeId);
            CharactersWindowTests.Press(tree, "Back");
            Assert.Equal("fn-king", tree.OfficeId);
            Assert.True(tree.Grown.Shows("ada"));

            // To the dynasties and back is refused politely (there are none); a removed office leaves an empty tree.
            CharactersWindowTests.Press(tree, "Dynasties");
            editor.Execute(new RemoveFunctionCommand("fn-king"));
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(tree.Grown.Tree.Boxes);
            Assert.Contains(CharactersWindowTests.Texts(tree), text => text.StartsWith("This office is no longer", System.StringComparison.Ordinal));
        }
        finally
        {
            window.Close();
        }
    }
}
