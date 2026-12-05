// MainWindowStyleBar.cs
//
// WHAT: the "line style" row of the main window: a list of terrain styles
// ("Exact (as drawn)" first, then the built-in styles, then the map's own
// custom styles), the buttons New style / Edit style / Delete style, and a
// roughness slider. The pen tool uses the choice for every new line, and
// (step 7b) the River tool for every new river.
//
// WHY: step 5 (terrain style lab) and step 6c (custom border styles): the
// user draws a rough line, picks a style, and gets a natural-looking
// border; or makes a style of their own with CustomStyleDialog. Custom
// styles are saved in the map (MapFeatures), through undoable commands.
// Kept in its own file (a part of the MainWindow class) so each file
// stays short.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The line style row of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The styles in the list, in the same order, after "Exact".
    private readonly List<TerrainStyle> listedStyles = new List<TerrainStyle>();

    // The editor whose custom styles are listed, and the notice handler given to it.
    private MapEditor? styleEditor;
    private System.EventHandler? styleHandler;

    // The custom styles last listed (to skip rebuilding the list when a river or city changes).
    private IReadOnlyList<WalkStyle>? listedCustomStyles;

    // Fills the list once, when the window opens.
    private void FillStyleBox()
    {
        StyleBox.SelectionChanged += (sender, e) => ApplyStyleChoice();
        RoughnessSlider.PropertyChanged += OnRoughnessChanged;
        RefreshStyleList();
        StyleBox.SelectedIndex = 0;
        ApplyStyleChoice();
    }

    // Called for each new session: its custom styles join the list, and the
    // list follows every later change (new, edited or deleted style, undo).
    private void ConnectCustomStyles(MapEditor editor)
    {
        if (styleEditor != null && styleHandler != null)
        {
            styleEditor.FeaturesChanged -= styleHandler;
        }

        styleEditor = editor;
        styleHandler = (sender, e) =>
        {
            if (!SameStyles(listedCustomStyles, editor.Features.CustomStyles))
            {
                RefreshStyleList();
            }
        };
        editor.FeaturesChanged += styleHandler;
        RefreshStyleList();
    }

    // True when two lists hold the same style versions (the same objects, in order).
    private static bool SameStyles(IReadOnlyList<WalkStyle>? first, IReadOnlyList<WalkStyle> second)
    {
        if (first == null || first.Count != second.Count)
        {
            return false;
        }

        for (int i = 0; i < first.Count; i++)
        {
            if (!ReferenceEquals(first[i], second[i]))
            {
                return false;
            }
        }

        return true;
    }

    // Rebuilds the list, keeping the chosen style when it still exists.
    private void RefreshStyleList()
    {
        string? chosenName = ChosenStyle()?.Name;
        listedStyles.Clear();
        listedStyles.AddRange(StyleRegistry.Newest());
        if (session != null)
        {
            listedStyles.AddRange(session.Editor.Features.NewestCustomStyles());
            listedCustomStyles = session.Editor.Features.CustomStyles;
        }

        List<string> names = new List<string> { "Exact (as drawn)" };
        int chosenIndex = 0;
        for (int i = 0; i < listedStyles.Count; i++)
        {
            bool custom = listedStyles[i].Name.StartsWith(MapFeatures.CustomNamePrefix, System.StringComparison.Ordinal);
            names.Add(custom ? listedStyles[i].DisplayName + " (custom)" : listedStyles[i].DisplayName);
            if (listedStyles[i].Name == chosenName)
            {
                chosenIndex = i + 1;
            }
        }

        StyleBox.ItemsSource = names;
        StyleBox.SelectedIndex = chosenIndex;
        ApplyStyleChoice();
        RefreshSplitStyles();
        RefreshIslandStyles();
    }

    private void OnRoughnessChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == RangeBase.ValueProperty)
        {
            ApplyStyleChoice();
            if (SplitRow.IsVisible)
            {
                OnSplitSettingChanged(true); // the Split preview uses this roughness too
            }

            if (IslandControls.IsVisible)
            {
                OnIslandSliderMoved(); // and so does the Island preview
            }
        }
    }

    /// <summary>The styles offered in the list after "Exact (as drawn)", in order (built-in, then the map's custom styles).</summary>
    public IReadOnlyList<TerrainStyle> ListedStyles
    {
        get { return listedStyles; }
    }

    /// <summary>The style picked in the list, or null for "Exact (as drawn)".</summary>
    /// <returns>The style.</returns>
    public TerrainStyle? ChosenStyle()
    {
        int index = StyleBox.SelectedIndex;
        return index >= 1 && index <= listedStyles.Count ? listedStyles[index - 1] : null;
    }

    // Gives the current choice to the pen and explains it in a short hint.
    private void ApplyStyleChoice()
    {
        TerrainStyle? style = ChosenStyle();
        if (session != null)
        {
            session.Pen.Style = style;
            session.Pen.Roughness = RoughnessSlider.Value;
            session.Rivers.Style = style;
            session.Rivers.Roughness = RoughnessSlider.Value;
        }

        bool custom = style != null && style.Name.StartsWith(MapFeatures.CustomNamePrefix, System.StringComparison.Ordinal);
        EditStyleButton.IsEnabled = custom && session != null;
        DeleteStyleButton.IsEnabled = custom && session != null;
        NewStyleButton.IsEnabled = session != null;
        // Split and Island choose their styles in their own lists, so they always use the roughness.
        ToolChoice tool = session?.CurrentTool ?? ToolChoice.Pan;
        RoughnessSlider.IsEnabled = style != null || tool == ToolChoice.Split || tool == ToolChoice.Island;
        if (style == null)
        {
            StyleHint.Text = "Lines are kept exactly as drawn.";
        }
        else if (style.Name == "fjord-coast" || (style is WalkStyle walk && walk.Settings.Fjords != null))
        {
            StyleHint.Text = "Fjords cut into the land on the RIGHT of your stroke's direction.";
        }
        else
        {
            StyleHint.Text = "Draw roughly; the border is generated when you release the button.";
        }
    }

    // New style: starts from the chosen style's settings (or rough steps).
    private async void OnNewStyleClick(object? sender, RoutedEventArgs e)
    {
        WalkStyle? start = ChosenStyle() as WalkStyle;
        WalkSettings settings = start?.Settings ?? WalkStyles.NoisyFractured;
        string name = start == null ? "My border style" : start.DisplayName + " (my version)";
        CustomStyleDraft draft = CustomStyleDraft.From(settings, name);
        if (await CustomStyleDialog.AskAsync(this, draft, false))
        {
            RunStyleCommand(new SaveCustomStyleCommand(null, draft.DisplayName, draft.ToSettings()));
        }
    }

    private async void OnEditStyleClick(object? sender, RoutedEventArgs e)
    {
        if (ChosenStyle() is not WalkStyle chosen)
        {
            return;
        }

        CustomStyleDraft draft = CustomStyleDraft.From(chosen.Settings, chosen.DisplayName);
        if (await CustomStyleDialog.AskAsync(this, draft, true))
        {
            RunStyleCommand(new SaveCustomStyleCommand(chosen.Name, draft.DisplayName, draft.ToSettings()));
        }
    }

    private async void OnDeleteStyleClick(object? sender, RoutedEventArgs e)
    {
        TerrainStyle? chosen = ChosenStyle();
        if (chosen == null)
        {
            return;
        }

        int answer = await ChoiceDialog.AskAsync(this, "Delete border style",
            "Delete \"" + chosen.DisplayName + "\"? Lines already drawn with it keep their shape. (Undo brings the style back.)", "Delete", "Cancel");
        if (answer == 0)
        {
            RunStyleCommand(new DeleteCustomStyleCommand(chosen.Name));
        }
    }

    // Runs a style command; after a new or edited style, that style is chosen.
    private void RunStyleCommand(IFeatureCommand command)
    {
        if (session == null)
        {
            return;
        }

        CommandResult result = session.Editor.Execute(command);
        if (!result.WasDone)
        {
            MessageText.Text = result.CommandName + " not done: " + result.RefusalReason;
            return;
        }

        if (command is SaveCustomStyleCommand save && save.Made != null)
        {
            int index = listedStyles.FindIndex(style => style.Name == save.Made.Name);
            StyleBox.SelectedIndex = index + 1;
            MessageText.Text = "Border style \"" + save.Made.DisplayName + "\" saved in this map.";
        }
        else
        {
            MessageText.Text = "Border style deleted.";
        }
    }
}
