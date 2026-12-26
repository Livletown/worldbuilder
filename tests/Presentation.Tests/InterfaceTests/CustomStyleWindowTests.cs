// CustomStyleWindowTests.cs
//
// WHAT: the custom border styles in the main window (step 6c): the style
// list shows the six built-in styles, then the map's own styles, and
// follows new, edited and undone styles; the style window refuses a style
// without a name or with impossible values; a picture of the style window
// is saved for people (artifacts/visual-tests/custom-style-window-step-6c.png).

using Avalonia.LogicalTree;
using Avalonia.Controls;
using System.Linq;
using System.Collections.Generic;
using System;
using System.Threading.Tasks;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class CustomStyleWindowTests
{
    [AvaloniaFact]
    public void The_style_list_follows_the_maps_custom_styles()
    {
        MainWindow window = new MainWindow(new PretendFiles(), null);
        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.DontSave);
        window.Show();
        try
        {
            window.StartEmptyMap();
            Assert.Equal(6, window.ListedStyles.Count);
            Assert.Equal("smooth", window.ListedStyles[0].Name);

            MapEditor editor = window.Session!.Editor;
            Assert.True(editor.Execute(new SaveCustomStyleCommand(null, "Desert", WalkStyles.NoisyFractured)).WasDone);
            Assert.Equal(7, window.ListedStyles.Count);
            Assert.Equal("Desert", window.ListedStyles[6].DisplayName);

            Assert.True(editor.Execute(new SaveCustomStyleCommand(window.ListedStyles[6].Name, "Desert sand", WalkStyles.Smooth)).WasDone);
            Assert.Equal(7, window.ListedStyles.Count);
            Assert.Equal(2, window.ListedStyles[6].Version);

            editor.Undo();
            editor.Undo();
            Assert.Equal(6, window.ListedStyles.Count);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void The_style_window_refuses_a_missing_name_or_impossible_values()
    {
        CustomStyleDraft draft = CustomStyleDraft.From(WalkStyles.Fjords, "Coast");
        Assert.Null(CustomStyleDialog.Problem(draft));
        draft.DisplayName = " ";
        Assert.Equal("Please give the style a name.", CustomStyleDialog.Problem(draft));
        draft.DisplayName = "Coast";
        draft.Small = draft.Small with { Shape = LayerShape.FewTurns };
        Assert.NotNull(CustomStyleDialog.Problem(draft));
        draft.Small = draft.Small with { Shape = LayerShape.None };
        draft.UseFjords = false;
        Assert.Null(draft.ToSettings().Fjords);
        Assert.Equal(WalkStyles.Fjords.Big, draft.ToSettings().Big);
    }

    [AvaloniaFact]
    public void The_style_window_draws_its_preview()
    {
        CustomStyleDialog dialog = new CustomStyleDialog(CustomStyleDraft.From(WalkStyles.Fjords, "My fjords"), false);
        dialog.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            using Avalonia.Media.Imaging.WriteableBitmap? frame = dialog.CaptureRenderedFrame();
            Assert.NotNull(frame);
            Worldbuilder.Presentation.Tests.RenderingTests.MapImages.Save(frame!, "custom-style-window-step-6c.png");
        }
        finally
        {
            dialog.Close();
        }
    }

    [AvaloniaFact]
    public void The_style_window_shows_only_the_sliders_of_the_shape_chosen()
    {
        CustomStyleDraft draft = CustomStyleDraft.From(WalkStyles.Fjords, "My fjords");
        CustomStyleDialog dialog = new CustomStyleDialog(draft, false);
        dialog.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("Fjord length", ShownWords(dialog));
            dialog.GetLogicalDescendants().OfType<ComboBox>().First().SelectedIndex = 1;  // Smooth
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("Widest turn", ShownWords(dialog));
            Assert.DoesNotContain("Fjord length", ShownWords(dialog));  // fjords need Square bends
            Assert.Null(draft.ToSettings().Fjords);
        }
        finally
        {
            dialog.Close();
        }
    }

    private static List<string> ShownWords(Window window)
    {
        return window.GetLogicalDescendants().OfType<TextBlock>().Where(block => block.IsEffectivelyVisible).Select(block => block.Text ?? "").ToList();
    }
}
