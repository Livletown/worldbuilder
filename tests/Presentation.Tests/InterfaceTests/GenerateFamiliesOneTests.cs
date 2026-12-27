// GenerateFamiliesOneTests.cs
//
// WHAT: the Generate people window with ONE ancestor (spec 5.2) in the
// real app: "Generate descendants..." in the Characters window opens it with a
// first family in the preview; the seed in the box remakes the same
// family; a locked person survives "Try again"; "Keep" adds everyone as
// one undo step; a number that is not whole is said; presets are saved,
// exported and imported through the store; the preview's order; the
// families of the map ticked to marry into.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class GenerateFamiliesOneTests
{
    // A store "on disk" kept in a dictionary: path -> presets.
    private sealed class PretendStore : ILineagePresetStore
    {
        public Dictionary<string, LineagePresets> Files { get; } = new Dictionary<string, LineagePresets>();

        public LineagePresets Saved { get; private set; } = LineagePresets.Starting;

        public LineagePresets Load(out string? problem)
        {
            problem = null;
            return Saved;
        }

        public void Save(LineagePresets presets)
        {
            Saved = presets;
        }

        public void Export(string path, LineagePresets presets)
        {
            Files[path] = presets;
        }

        public LineagePresets Import(string path)
        {
            return Files.TryGetValue(path, out LineagePresets? presets) ? presets : throw new System.IO.FileNotFoundException("No file " + path);
        }
    }

    private static NameLibrary Lists()
    {
        return NameLibrary.Empty.WithList(NameList.Empty("Runian names")
            .With(NameKind.MaleFirstName, new[] { "Aldric", "Edwin", "Osric" })
            .With(NameKind.FemaleFirstName, new[] { "Matilda", "Wenna" }));
    }

    // Opens the window for "ch-founder" from the Characters window's button.
    private static GeneratePeopleWindow Open(MainWindow window)
    {
        EditingSession session = window.Session!;
        session.Names.Replace(Lists());
        session.Editor.Execute(new AddCharacterCommand(new Character("ch-founder", "Aldric") { Sex = Sex.Male, Birth = new CharacterDate(1000, "") }));
        _ = CharactersWindow.ShowAsync(window, session, "ch-founder", message => { });
        Dispatcher.UIThread.RunJobs();
        CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
        CharactersWindowTests.Press(characters, "Generate descendants...");
        return GeneratorSteps.Opened(window);
    }

    private static List<string> Shape(GeneratedFamily family)
    {
        return family.People.Select(person => family.SlotOf(person.Id) + " " + person.Name + " " + person.Birth.Number + " " + person.Death.Number).ToList();
    }

    [AvaloniaFact]
    public void The_window_shows_a_family_and_the_same_seed_remakes_it()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindow generator = Open(window);
            GeneratedFamily first = GeneratorSteps.Families(generator).Family!;
            Assert.NotEmpty(first.People);
            Assert.Contains(CharactersWindowTests.Texts(generator), text => text.StartsWith("Ancestor: Aldric (1000 –)", System.StringComparison.Ordinal));
            Assert.Equal(first.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture), CharactersWindowTests.FindBox(generator, "Seed").Text);

            GeneratorSteps.Press(generator, "Generate");
            Assert.Equal(Shape(first), Shape(GeneratorSteps.Families(generator).Family!));
            Assert.Single(window.Session!.Editor.Characters.Characters);  // nothing added before Keep
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_locked_person_survives_try_again()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindow generator = Open(window);
            CharactersWindowTests.FindBox(generator, "Children per couple (from)").Text = "2";
            GeneratorSteps.Press(generator, "Generate");
            Character child = GeneratorSteps.Families(generator).Family!.InSlot("1")!;
            CheckBox lockBox = (CheckBox)Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(generator)
                .First(item => item is CheckBox box && box.Tag as string == "1");
            lockBox.IsChecked = true;
            GeneratorSteps.Press(generator, "Try again");
            Assert.Equal(child, GeneratorSteps.Families(generator).Family!.InSlot("1"));
            Assert.Contains("1", GeneratorSteps.Families(generator).Locked);
            Assert.Contains("S", GeneratorSteps.Families(generator).Locked);  // the other parent is kept too
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Keep_adds_everyone_as_one_undo_step()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindow generator = Open(window);
            int made = GeneratorSteps.Families(generator).Family!.People.Count;
            MapEditor editor = window.Session!.Editor;
            CharactersWindowTests.Press(generator, "Keep");
            Assert.Equal(1 + made, editor.Characters.Characters.Count);
            Assert.NotEmpty(editor.Characters.Marriages);
            editor.Undo();
            Assert.Single(editor.Characters.Characters);
            Assert.Empty(editor.Characters.Marriages);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_number_that_is_not_whole_is_said()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindow generator = Open(window);
            CharactersWindowTests.FindBox(generator, "Generations").Text = "many";
            Assert.Equal("'Generations' must be a whole number.", GeneratorSteps.Generate(generator));
            CharactersWindowTests.FindBox(generator, "Seed").Text = "x";
            CharactersWindowTests.FindBox(generator, "Generations").Text = "2";
            Assert.Contains("whole number", GeneratorSteps.Generate(generator));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Presets_are_saved_exported_and_imported()
    {
        PretendStore store = new PretendStore();
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            window.Session!.Presets = new LineagePresetKeeper(store);
            GeneratePeopleWindow generator = Open(window);
            CharactersWindowTests.FindBox(generator, "Generations").Text = "6";
            CharactersWindowTests.FindBox(generator, "Preset name").Text = "Long";
            GeneratorSteps.Press(generator, "Save preset");
            Assert.Equal(new[] { "Medieval", "Elves", "Modern", "Long" }, store.Saved.Names());
            Assert.Equal(6, store.Saved.Find("Long")!.Settings.Generations);

            Assert.Equal("4 presets exported.", generator.Numbers.ExportTo("presets.json"));
            Assert.Equal("4 presets imported.", generator.Numbers.ImportFrom("presets.json"));
            Assert.Equal(new[] { "Medieval", "Elves", "Modern", "Long", "Medieval (2)", "Elves (2)", "Modern (2)", "Long (2)" }, store.Saved.Names());
            Assert.Contains("could not be imported", generator.Numbers.ImportFrom("missing.json"));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Importing_presets_keeps_the_numbers_typed_and_enter_in_the_seed_box_never_keeps()
    {
        PretendStore store = new PretendStore();
        store.Files["presets.json"] = LineagePresets.Starting;
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            window.Session!.Presets = new LineagePresetKeeper(store);
            GeneratePeopleWindow generator = Open(window);
            CharactersWindowTests.FindBox(generator, "Generations").Text = "7";
            generator.Numbers.ImportFrom("presets.json");
            Assert.Equal("7", CharactersWindowTests.FindBox(generator, "Generations").Text);

            TextBox seed = CharactersWindowTests.FindBox(generator, "Seed");
            seed.Text = "99";
            seed.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            GeneratorSteps.Wait(generator);
            Assert.Equal(99, GeneratorSteps.Families(generator).Family!.Seed);
            Assert.Single(window.Session!.Editor.Characters.Characters);  // nothing kept
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Ticked_families_of_the_map_marry_in()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            List<Character> members = new List<Character>();
            for (int year = 1000; year <= 1120; year += 2)
            {
                foreach (Sex sex in new[] { Sex.Male, Sex.Female })
                {
                    members.Add(new Character("ch-" + sex + year, "Beorn") { Sex = sex, Birth = new CharacterDate(year, ""), LineageId = "ln-b" });
                }
            }

            Lineage house = new Lineage("ln-b", "Beorning", new Model.Attributes.MapColour(0, 200, 0)) { Label = "House" };
            Lineage empty = new Lineage("ln-c", "Carrow", new Model.Attributes.MapColour(0, 0, 200)) { Label = "House" };
            MapEditor editor = window.Session!.Editor;
            Assert.True(editor.Execute(new AddFamilyCommand(members, new List<Marriage>(), lineages: new[] { house, empty })).WasDone);
            GeneratePeopleWindow generator = Open(window);
            Assert.Empty(GeneratorSteps.Families(generator).Family!.Joined);  // nothing ticked: only new spouses
            CheckBox BoxOf(string words) => Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(generator).OfType<CheckBox>().Single(box => box.Content as string == words);
            Assert.False(BoxOf("House Carrow (nobody free)").IsEnabled);
            GeneratorSteps.Press(generator, "Tick all");
            Assert.True(BoxOf("House Beorning (122 free)").IsChecked);
            Assert.False(BoxOf("House Carrow (nobody free)").IsChecked);

            TextBox share = CharactersWindowTests.FindBox(generator, "Who marry into these families (%)");
            share.Text = "120";
            Assert.Contains("from 0 to 100", GeneratorSteps.Generate(generator));
            share.Text = "100";
            CharactersWindowTests.FindBox(generator, "Children per couple (from)").Text = "3";
            CharactersWindowTests.FindBox(generator, "Seed").Text = "6";
            GeneratorSteps.Press(generator, "Generate");
            GeneratedFamily family = GeneratorSteps.Families(generator).Family!;
            Assert.NotEmpty(family.Joined);
            Assert.Equal(family.Joined.Count, CharactersWindowTests.Texts(generator).Count(text => text.Contains("already in the map")));

            int before = editor.Characters.Characters.Count;
            CharactersWindowTests.Press(generator, "Keep");
            Assert.Equal(before + family.People.Count, editor.Characters.Characters.Count);
            Assert.Equal(family.Marriages.Count, editor.Characters.Marriages.Count);
            editor.Undo();
            Assert.Empty(editor.Characters.Marriages);
            Assert.Equal(before, editor.Characters.Characters.Count);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void The_preview_lists_each_child_with_spouse_and_children()
    {
        List<string> slots = new List<string> { "10", "2.1", "S", "2s", "1", "2", "9", "2.1s" };
        slots.Sort(FamiliesMakerPart.CompareSlots);
        Assert.Equal(new[] { "S", "1", "2", "2s", "2.1", "2.1s", "9", "10" }, slots);
    }
}
