// OfficeClaimantsTests.cs
//
// WHAT: in the Functions window, the claimants of an office (added, changed, removed), and several
// holders added at once: they follow each other in an office with one seat. In the
// Lineages window, several members added at once.

using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class OfficeClaimantsTests
{
    private static MapEditor Prepare(MainWindow window)
    {
        MapEditor editor = window.Session!.Editor;
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0],
            new[] { new PoliticalState("st-a", "Arles", new MapColour(1, 2, 3), null, null) }))).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-a", "King"))).WasDone);
        foreach ((string id, int birth) in new[] { ("ch-b", 1030), ("ch-a", 1000), ("ch-c", 1060) })
        {
            editor.Execute(new AddCharacterCommand(new Character(id, id) { Birth = new CharacterDate(birth, ""), Death = new CharacterDate(birth + 50, "") }));
        }

        return editor;
    }

    [AvaloniaFact]
    public void Claimants_are_added_changed_and_removed()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = Prepare(window);
            FunctionsWindow offices = FunctionsWindow.Open(window, window.Session!, "st-a", "Arles", "fn-king", message => { });
            Dispatcher.UIThread.RunJobs();
            offices.AddClaimants(editor.Characters.FindFunction("fn-king")!, new[] { "ch-a", "ch-b" });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, editor.Characters.ClaimsOn("fn-king").Count);
            Expander part = offices.GetLogicalDescendants().OfType<Expander>().Single(one => one.Header is string words && words.StartsWith("Claimants", System.StringComparison.Ordinal));
            Assert.Equal("Claimants (2)", part.Header);
            Assert.True(part.IsExpanded);

            part.GetLogicalDescendants().OfType<TextBox>().First().Text = "1020";
            part.GetLogicalDescendants().OfType<CheckBox>().First().IsChecked = true;
            CharactersWindowTests.Press(part, "Save");
            Claim changed = editor.Characters.ClaimsOn("fn-king").Single(claim => claim.Start == 1020);
            Assert.True(changed.IsLawful);

            Assert.True(editor.Execute(new RemoveClaimCommand(changed.Id)).WasDone);
            Assert.Single(editor.Characters.ClaimsOn("fn-king"));
            editor.Undo();
            editor.Undo();
            editor.Undo();
            Assert.Empty(editor.Characters.Claims);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Several_holders_of_one_seat_follow_each_other_by_age_in_one_step()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = Prepare(window);
            FunctionsWindow offices = FunctionsWindow.Open(window, window.Session!, "st-a", "Arles", "fn-king", message => { });
            offices.AddHolders(editor.Characters.FindFunction("fn-king")!, new[] { "ch-b", "ch-c", "ch-a" });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "ch-a null", "ch-b 1050", "ch-c 1080" },
                editor.Characters.HoldingsInOrder("fn-king").Select(holding => holding.CharacterId + " " + (holding.Start?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null")));
            editor.Undo();
            Assert.Empty(editor.Characters.Holdings);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Several_people_join_a_dynasty_in_one_step()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = Prepare(window);
            editor.Execute(new AddLineageCommand(new Lineage("ln-1", "Alding", new MapColour(1, 2, 3))));
            _ = LineagesWindow.ShowAsync(window, window.Session!, "ln-1", message => { });
            Dispatcher.UIThread.RunJobs();
            window.OwnedWindows.OfType<LineagesWindow>().Single().AddMembers(new[] { "ch-a", "ch-c" }, "ln-1");
            Assert.Equal(2, editor.Characters.MembersOf("ln-1").Count);
            editor.Undo();
            Assert.Empty(editor.Characters.MembersOf("ln-1"));
        }
        finally
        {
            window.Close();
        }
    }
}
