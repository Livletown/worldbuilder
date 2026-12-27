// PaintNewValueTests.cs
//
// WHAT: the Paint row's "New value..." (after 0.23.0, the project owner's
// request): NewValueDraft's defaults and checks without a window, and in
// the real main window: the button follows the map mode, and a value made
// from it is added (one undo step) and becomes the value painted.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class PaintNewValueTests
{
    private static readonly MapColour Blue = new MapColour(58, 123, 213);

    // Areas inside regions; the region "Brittany" holds the area "Léon".
    private static AttributeDefinition Geography()
    {
        return AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region") },
            new[]
            {
                new ProvinceGroup("gr-brittany", "Brittany", Blue, "lv-region", null),
                new ProvinceGroup("gr-leon", "Léon", Blue, "lv-area", "gr-brittany"),
            });
    }

    [AvaloniaFact]
    public void Only_categories_group_levels_and_states_get_a_draft()
    {
        Assert.Null(NewValueDraft.For(null, null, null, false));
        Assert.Null(NewValueDraft.For(AttributeDefinition.MakeText("at-t", "Notes"), null, null, false));
        Assert.Null(NewValueDraft.For(AttributeDefinition.MakeYesNo("at-y", "Coast", Blue, Blue), null, null, false));
        Assert.Null(NewValueDraft.For(Geography(), null, null, false));  // a family needs a level
        Assert.Equal("value", NewValueDraft.For(AttributeDefinition.MakeCategory("at-c", "Culture", new CategoryChoice[0]), null, null, false)!.What);
        Assert.Equal("state", NewValueDraft.For(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0], new PoliticalState[0]), null, null, false)!.What);
        Assert.Equal("area", NewValueDraft.For(Geography(), "lv-area", null, false)!.What);
    }

    [AvaloniaFact]
    public void A_new_area_goes_in_the_region_of_the_area_painted_with()
    {
        NewValueDraft area = NewValueDraft.For(Geography(), "lv-area", AttributeValue.FromGroup("gr-leon"), false)!;
        Assert.Equal("gr-brittany", area.LargerGroupId);
        Assert.Equal("lv-region", area.LargerLevel!.Id);
        Assert.Single(area.LargerGroupRows());

        // Painting with nothing: no larger group; a region has no level above.
        Assert.Null(NewValueDraft.For(Geography(), "lv-area", null, false)!.LargerGroupId);
        Assert.Null(NewValueDraft.For(Geography(), "lv-region", null, false)!.LargerLevel);
    }

    [AvaloniaFact]
    public void The_draft_refuses_an_empty_name_a_wrong_colour_and_a_name_already_there()
    {
        NewValueDraft area = NewValueDraft.For(Geography(), "lv-area", AttributeValue.FromGroup("gr-leon"), false)!;
        Assert.NotNull(area.FindProblem());  // no name yet
        area.Name = "  léon ";
        Assert.Contains("already", area.FindProblem());  // the same name in the same region
        area.LargerGroupId = null;
        Assert.Null(area.FindProblem());  // another Léon outside Brittany is fine
        area.ColourText = "#zz0000";
        Assert.Contains("not a colour", area.FindProblem());
    }

    [AvaloniaTheory]
    [InlineData("france")]
    [InlineData("Kingdom of France")]
    public void The_draft_accepts_the_short_and_the_long_name_of_a_state_already_there(string name)
    {
        PoliticalState france = new PoliticalState("st-1", "France", new MapColour(1, 2, 3), null, null, title: "Kingdom of");
        AttributeDefinition states = AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0], new[] { france });
        NewValueDraft draft = NewValueDraft.For(states, null, null, false)!;
        draft.Name = name;
        Assert.Null(draft.FindProblem());
    }

    [AvaloniaFact]
    public void Two_states_with_the_same_name_can_each_be_picked_to_paint_with()
    {
        MainWindow window = new MainWindow();
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        try
        {
            window.StartEmptyMap();
            MapEditor editor = window.Session!.Editor;
            PoliticalState first = new PoliticalState("st-1", "Pouille", Blue, null, null);
            editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0], new[] { first })));
            window.PickTool(ToolChoice.Paint);
            window.ShowMapMode("at-s");

            NewValueDraft draft = window.NewPaintValueDraft()!;
            draft.Name = "Pouille";
            Assert.True(window.AddPaintValue(draft)!.WasDone);
            Assert.Equal(2, editor.Attributes.Find("at-s")!.States.Count);
            string secondId = window.Session.Painter.Value!.ChoiceId!;
            Assert.NotEqual("st-1", secondId);

            // The list shows "(none)", then the two equal names: each line paints with its own state.
            ComboBox list = window.FindControl<ComboBox>("PaintValueBox")!;
            Assert.Equal(2, list.SelectedIndex);
            list.SelectedIndex = 1;
            Assert.Equal("st-1", window.Session.Painter.Value!.ChoiceId);
            list.SelectedIndex = 2;
            Assert.Equal(secondId, window.Session.Painter.Value!.ChoiceId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Build_gives_a_command_and_the_value_to_paint()
    {
        NewValueDraft area = NewValueDraft.For(Geography(), "lv-area", AttributeValue.FromGroup("gr-leon"), true)!;
        area.Name = "Cornouaille";
        IAttributeCommand command = area.Build(out AttributeValue value);
        AttributeEdit edit = command.Apply(AttributeBook.Empty.WithNewAttribute(Geography()), new ProvinceMap());
        Assert.True(edit.Book != null, edit.RefusalReason);
        ProvinceGroup made = edit.Book!.Find("at-geo")!.FindGroup(value.ChoiceId!)!;
        Assert.Equal("Cornouaille", made.Name);
        Assert.Equal("gr-brittany", made.ParentId);
        Assert.True(made.Favourite);
    }

    [AvaloniaFact]
    public void A_value_made_from_the_paint_row_is_painted_with_at_once()
    {
        MainWindow window = new MainWindow();
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);  // else it can arrive in the middle of the test and close the map's windows
        try
        {
            window.StartEmptyMap();
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-c", "Culture", new[] { new CategoryChoice("ch-1", "Norman", Blue) })));
            editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeText("at-t", "Notes")));
            window.PickTool(ToolChoice.Paint);
            Button newValue = window.FindControl<Button>("PaintNewValueButton")!;
            Assert.False(newValue.IsVisible);  // plain provinces
            Assert.True(window.FindControl<Button>("PaintNewAttributeButton")!.IsVisible);

            window.ShowMapMode("at-t");
            Assert.False(newValue.IsVisible);  // text is typed in the row
            window.ShowMapMode("at-c");
            Assert.True(newValue.IsVisible);
            Assert.Equal("New value...", newValue.Content);

            NewValueDraft draft = window.NewPaintValueDraft()!;
            Assert.False(draft.Favourite);  // only 2 values: every one is listed
            draft.Name = "Breton";
            Assert.True(window.AddPaintValue(draft)!.WasDone);
            Assert.Equal("New value", editor.History.NextUndoName);
            CategoryChoice breton = editor.Attributes.Find("at-c")!.Choices[1];
            Assert.True(window.Session.Painter.ValueChosen);
            Assert.Equal(breton.Id, window.Session.Painter.Value!.ChoiceId);
            ComboBox values = window.FindControl<ComboBox>("PaintValueBox")!;
            Assert.Equal("Breton", ((List<string>)values.ItemsSource!)[values.SelectedIndex]);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_button_is_named_after_the_level_and_stars_when_only_favourites_are_listed()
    {
        MainWindow window = new MainWindow();
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);  // else it can arrive in the middle of the test and close the map's windows
        try
        {
            window.StartEmptyMap();
            MapEditor editor = window.Session!.Editor;
            List<CategoryChoice> ten = new List<CategoryChoice>();
            for (int i = 0; i < 10; i++)
            {
                ten.Add(new CategoryChoice("ch-" + i, "Value " + i, Blue));
            }

            editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-c", "Religion", ten)));
            editor.Execute(new CreateAttributeCommand(Geography()));
            window.PickTool(ToolChoice.Paint);
            window.ShowMapMode("at-geo", "lv-area");
            Assert.Equal("New area...", window.FindControl<Button>("PaintNewValueButton")!.Content);

            // The eleventh value: the list will hold only favourites, so it is starred.
            window.ShowMapMode("at-c");
            Assert.True(window.NewPaintValueDraft()!.Favourite);
            window.FindControl<CheckBox>("PaintAllCheck")!.IsChecked = true;
            Assert.False(window.NewPaintValueDraft()!.Favourite);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_new_value_window_opens_with_its_defaults_and_is_saved_as_a_picture()
    {
        MainWindow window = new MainWindow();
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);  // else it can arrive in the middle of the test and close the map's windows
        try
        {
            window.StartEmptyMap();
            window.Session!.Editor.Execute(new CreateAttributeCommand(Geography()));
            window.PickTool(ToolChoice.Paint);
            window.ShowMapMode("at-geo", "lv-area");
            window.Session.Painter.Value = AttributeValue.FromGroup("gr-leon");
            window.Session.Painter.ValueChosen = true;
            window.ShowMapMode("at-geo", "lv-area");
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "paint-new-value-row.png");

            NewValueDraft draft = window.NewPaintValueDraft()!;
            draft.Name = "Cornouaille";
            System.Threading.Tasks.Task<bool> asking = NewValueDialog.AskAsync(window, draft, null);
            Window dialog = Assert.Single(window.OwnedWindows);
            Assert.Equal("New area", dialog.Title);
            RenderingTests.MapImages.Save(dialog.CaptureRenderedFrame()!, "paint-new-value-window.png");
            dialog.Close();
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            // Not .Result: waiting would stop the window thread that finishes the task.
            Assert.True(asking.IsCompleted);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_new_area_is_painted_with_and_undo_stops_painting_with_it()
    {
        MainWindow window = new MainWindow();
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);  // else it can arrive in the middle of the test and close the map's windows
        try
        {
            window.StartEmptyMap();
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new CreateAttributeCommand(Geography()));
            window.PickTool(ToolChoice.Paint);
            window.ShowMapMode("at-geo", "lv-area");
            window.Session.Painter.Value = AttributeValue.FromGroup("gr-leon");
            window.Session.Painter.ValueChosen = true;

            NewValueDraft draft = window.NewPaintValueDraft()!;
            draft.Name = "Trégor";
            Assert.True(window.AddPaintValue(draft)!.WasDone);
            ProvinceGroup tregor = editor.Attributes.Find("at-geo")!.Groups[2];
            Assert.Equal("gr-brittany", tregor.ParentId);
            Assert.Equal(tregor.Id, window.Session.Painter.Value!.ChoiceId);

            // Ctrl+Z takes the area away: Paint no longer paints with it.
            editor.Undo();
            Assert.False(window.Session.Painter.ValueChosen);
            Assert.Null(window.Session.Painter.Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_hidden_area_with_the_same_name_is_named_as_hidden()
    {
        ProvinceGroup hidden = new ProvinceGroup("gr-1", "Burgundy", Blue, "lv-area", null, hidden: true);
        AttributeDefinition family = AttributeDefinition.MakeGroups("at-geo", "Geography", new[] { new GroupLevel("lv-area", "Area") }, new[] { hidden });
        NewValueDraft area = NewValueDraft.For(family, "lv-area", null, false)!;
        area.Name = "burgundy";
        Assert.Contains("hidden", area.FindProblem());
    }
}
