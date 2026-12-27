// GenerateFamiliesSeveralTests.cs
//
// WHAT: the Generate families window with several families in the real app: "Generate
// families..." in the Characters window opens it with a first set in the
// preview; the seed remakes it; "Avoid consanguinity" keeps relatives
// apart; every member is listed once; wrong numbers are said; "Keep" adds
// people and lineages as one undo step and selects the first founder.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class GenerateFamiliesSeveralTests
{
    private static NameLibrary Lists()
    {
        return NameLibrary.Empty.WithList(NameList.Empty("Runian names")
            .With(NameKind.MaleFirstName, new[] { "Aldric", "Edwin", "Osric", "Godric", "Leofric", "Harold", "Cedric", "Wulfstan" })
            .With(NameKind.FemaleFirstName, new[] { "Matilda", "Wenna", "Edith", "Godiva", "Hilda", "Mildred", "Rowena" })
            .With(NameKind.LineageName, new[] { "Alding", "Beorning", "Carrow", "Dunmore", "Estmere" }));
    }

    // Opens the window from the Characters window's button.
    private static GenerateFamiliesWindow Open(MainWindow window, out CharactersWindow characters)
    {
        EditingSession session = window.Session!;
        session.Names.Replace(Lists());
        session.Editor.Execute(new AddCharacterAttributeCommand(Model.Attributes.AttributeDefinition.MakeCategory("at-culture", "Culture", new[]
        {
            new Model.Attributes.CategoryChoice("cu-1", "Runian", new Model.Attributes.MapColour(200, 0, 0)),
            new Model.Attributes.CategoryChoice("cu-2", "Norman", new Model.Attributes.MapColour(0, 0, 200)),
        })));
        _ = CharactersWindow.ShowAsync(window, session, null, message => { });
        Dispatcher.UIThread.RunJobs();
        characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
        CharactersWindowTests.Press(characters, "Generate families...");
        return Assert.IsType<GenerateFamiliesWindow>(Assert.Single(characters.OwnedWindows));
    }

    private static List<string> Shape(FamilySet set)
    {
        return set.People.Select(person => person.Name + " " + person.Birth.Number + " " + person.Death.Number).ToList();
    }

    [AvaloniaFact]
    public void The_window_shows_families_and_the_same_seed_remakes_them()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GenerateFamiliesWindow generator = Open(window, out _);
            FamilySet first = generator.Families!;
            Assert.Equal(4, first.Families.Count);
            CharactersWindowTests.Press(generator, "Generate");
            Assert.Equal(Shape(first), Shape(generator.Families!));
            Assert.Empty(window.Session!.Editor.Characters.Characters);  // nothing added before Keep

            // One title for each family, then one line for each member.
            List<string> texts = CharactersWindowTests.Texts(generator);
            foreach (FamilyOfSet family in generator.Families!.Families)
            {
                int members = generator.Families!.Preview.MembersOf(family.Lineage!.Id).Count;
                Assert.Contains(family.Lineage!.FullName + ", " + members + " members", texts);
            }

            int lines = generator.GetLogicalDescendants().OfType<TextBlock>().Count(text => text.Parent is StackPanel panel && panel.Spacing == 3);
            Assert.Equal(first.People.Count(person => person.LineageId != null), lines);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_choices_reach_the_generator()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GenerateFamiliesWindow generator = Open(window, out _);
            CharactersWindowTests.FindBox(generator, "New families").Text = "3";
            CharactersWindowTests.FindBox(generator, "Generations").Text = "6";
            CharactersWindowTests.FindBox(generator, "Children per couple (from)").Text = "3";
            CharactersWindowTests.FindBox(generator, "Who marry into another family (%)").Text = "100";
            CharactersWindowTests.FindBox(generator, "First weddings in").Text = "1100";
            CharactersWindowTests.FindBox(generator, "Seed").Text = "12";
            Boxes(generator).First(box => box.ItemsSource!.Cast<string>().Contains("Runian")).SelectedIndex = 2;
            Boxes(generator).First(box => box.ItemsSource!.Cast<string>().Contains("The mother's")).SelectedIndex = 1;
            generator.GenerateFromSeedBox();
            FamilySet free = generator.Families!;
            Assert.Equal(3, free.Families.Count);
            Assert.True(free.CountBetweenRelatives() > 0);
            Assert.Contains(CharactersWindowTests.Texts(generator), text => text.Contains("(they share a"));
            Assert.All(free.Marriages, marriage => Assert.True(marriage.Married.Number >= 1100));
            Assert.All(free.People, person => Assert.Equal("cu-1", person.ValueAt("at-culture", 2000)!.ChoiceId));
            Assert.All(free.Lineages(), lineage => Assert.Equal(LineageRule.Mother, lineage.Rule));

            CheckBox avoid = generator.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Content as string == "No marriages between relatives");
            avoid.IsChecked = true;
            Boxes(generator).First(box => box.ItemsSource!.Cast<string>().Contains("Any common ancestor")).SelectedIndex = 3;
            generator.GenerateFromSeedBox();
            Assert.NotEmpty(generator.Families!.Between);
            Assert.Equal(0, generator.Families!.CountBetweenRelatives());
            RenderingTests.MapImages.Save(generator.CaptureRenderedFrame()!, "generate-families.png");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Wrong_numbers_are_said()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GenerateFamiliesWindow generator = Open(window, out _);
            CharactersWindowTests.FindBox(generator, "New families").Text = "51";
            Assert.Equal("'New families' must be a whole number from 0 to 50.", generator.GenerateFromSeedBox());
            CharactersWindowTests.FindBox(generator, "New families").Text = "2";
            CharactersWindowTests.FindBox(generator, "First weddings in").Text = "long ago";
            Assert.Contains("must be a number", generator.GenerateFromSeedBox());
            CharactersWindowTests.FindBox(generator, "First weddings in").Text = "1000";
            CharactersWindowTests.FindBox(generator, "Seed").Text = "x";
            Assert.Contains("whole number", generator.GenerateFromSeedBox());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Keep_adds_people_and_lineages_as_one_undo_step()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GenerateFamiliesWindow generator = Open(window, out CharactersWindow characters);
            FamilySet set = generator.Families!;
            MapEditor editor = window.Session!.Editor;
            CharactersWindowTests.Press(generator, "Keep");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(set.People.Count, editor.Characters.Characters.Count);
            Assert.Equal(4, editor.Characters.Lineages.Count);
            Assert.Equal(4, editor.Characters.Lineages.Select(lineage => lineage.Colour).Distinct().Count());
            Assert.Equal(set.Families[0].FounderId, characters.SelectedId);
            editor.Undo();
            Assert.Empty(editor.Characters.Characters);
            Assert.Empty(editor.Characters.Lineages);
        }
        finally
        {
            window.Close();
        }
    }

    // The project owner's example: the lords of an oligarchy share their ancestors.
    [AvaloniaFact]
    public void The_people_selected_in_the_list_become_the_ancestors()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            session.Names.Replace(Lists());
            List<Character> men = new[] { "Ada", "Bela", "Ciro", "Dag" }
                .Select((name, place) => new Character("ch-" + name, name) { Sex = Sex.Male, Birth = new CharacterDate(1000 + place, "") }).ToList();
            Assert.True(session.Editor.Execute(new AddFamilyCommand(men, new List<Marriage>())).WasDone);
            _ = CharactersWindow.ShowAsync(window, session, "ch-Ada", message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            characters.GetLogicalDescendants().OfType<Presentation.ObjectLists.ObjectBrowser>().First().SelectRows(men.Take(3).Select(person => person.Id).ToHashSet());
            Dispatcher.UIThread.RunJobs();
            CharactersWindowTests.Press(characters, "Generate descendants...");
            GenerateFamiliesWindow generator = Assert.IsType<GenerateFamiliesWindow>(Assert.Single(characters.OwnedWindows));
            Assert.Null(generator.Family);
            Assert.Equal(new[] { "ch-Ada", "ch-Bela", "ch-Ciro" }, generator.Families!.Families.Select(family => family.FounderId));
            Assert.All(generator.Families.Families, family => Assert.NotNull(family.Lineage));  // each founds a dynasty

            generator.AddAncestors(new[] { "ch-Dag" });
            Assert.Equal(4, generator.Families!.Families.Count);
            CharactersWindowTests.FindBox(generator, "Children per couple (from)").Text = "3";
            CharactersWindowTests.FindBox(generator, "Seed").Text = "5";
            CharactersWindowTests.Press(generator, "Generate");
            FamilySet set = generator.Families!;
            Assert.True(set.Ancestry.FromAll > 0);
            Assert.Contains(CharactersWindowTests.Texts(generator), text => text.Contains(" from all 4 families"));
            Assert.Contains(CharactersWindowTests.Texts(generator), text => text.EndsWith(" descendants of Dag"));

            CharactersWindowTests.Press(generator, "Keep");
            Assert.Equal(4 + set.People.Count, session.Editor.Characters.Characters.Count);
            Assert.Equal(4, session.Editor.Characters.Lineages.Count);
            session.Editor.Undo();
            Assert.Equal(4, session.Editor.Characters.Characters.Count);
            Assert.Empty(session.Editor.Characters.Lineages);
            Assert.Null(session.Editor.Characters.Find("ch-Ada")!.LineageId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Taking_out_ancestors_goes_from_several_families_to_one_and_to_none()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GenerateFamiliesWindow generator = Open(window, out _);
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new AddFamilyCommand(new[] { "a", "b" }.Select(id => new Character(id, id) { Sex = Sex.Female }).ToList(), new List<Marriage>()));
            CharactersWindowTests.FindBox(generator, "New families").Text = "0";
            CharactersWindowTests.FindBox(generator, "Ancestors born in").Text = "1200";
            generator.AddAncestors(new[] { "a" });
            Assert.NotNull(generator.Family);
            Assert.All(generator.Family!.People, person => Assert.True(person.Birth.Number > 1150));
            Assert.Equal("1", CharactersWindowTests.FindBox(generator, "Children per couple (from)").Text);
            generator.AddAncestors(new[] { "b" });
            Assert.Equal(2, generator.Families!.Families.Count);
            Assert.Equal("3", CharactersWindowTests.FindBox(generator, "Children per couple (from)").Text);
            Assert.Equal("100", CharactersWindowTests.FindBox(generator, "Who marry into another family (%)").Text);
            CharactersWindowTests.Press(generator, "Remove");
            Assert.Equal("b", generator.Family!.FounderId);
            CharactersWindowTests.Press(generator, "Remove");
            Assert.Contains("from 1 to 50", generator.GenerateFromSeedBox());
            Assert.Contains("nobody to add", generator.Keep());  // the family of the one taken out is gone
        }
        finally
        {
            window.Close();
        }
    }

    private static IEnumerable<ComboBox> Boxes(GenerateFamiliesWindow generator)
    {
        return generator.GetLogicalDescendants().OfType<ComboBox>().Where(box => box.ItemsSource is IEnumerable<string>);
    }
}
