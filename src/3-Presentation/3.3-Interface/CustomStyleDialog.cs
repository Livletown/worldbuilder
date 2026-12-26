// CustomStyleDialog.cs (subset 3.3 Interface)
//
// WHAT: the window to make or change a custom border style (step 6c): its
// name, the big layer, the small layer, rounded corners, river twist and
// fjords, each setting on a slider with its value, and a live preview of a
// long (700 km) and a short (140 km) line drawn with the style.
// OK checks the settings and closes; MainWindowStyleBar.cs then runs the
// SaveCustomStyleCommand.
//
// WHY THESE WORDS: the project owner asked for setting names people can
// understand ("You may need to rephrase the name of the settings"), so each
// slider says what it does in plain words, with its unit.
//
// WHY BUILT IN CODE (no .axaml file): the same slider row is made about 20
// times, which is shorter and clearer as one method.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes or changes a custom border style (see the file header). Example: <c>await CustomStyleDialog.AskAsync(window, draft, false)</c>.</summary>
public sealed partial class CustomStyleDialog : Window
{
    private const double PreviewWidth = 520;
    private const double PreviewHeight = 170;

    private static readonly string[] BigShapeNames =
    {
        "Square: straight pieces, corners near 90°", "Smooth: only wide turns", "Few turns: long straight pieces (ruler)", "None: follow my stroke",
    };

    private static readonly LayerShape[] BigShapes = { LayerShape.Square, LayerShape.Smooth, LayerShape.FewTurns, LayerShape.None };

    private static readonly string[] SmallShapeNames = { "Square: straight pieces, corners near 90°", "Smooth: only wide turns", "None: no small detail" };

    private static readonly LayerShape[] SmallShapes = { LayerShape.Square, LayerShape.Smooth, LayerShape.None };

    private readonly CustomStyleDraft draft;
    private readonly Canvas preview = new Canvas { Width = PreviewWidth, Height = PreviewHeight, [!Canvas.BackgroundProperty] = UiColours.Live(UiColours.CardBrush) };
    private readonly TextBlock problemText = new TextBlock { Classes = { "problem" }, TextWrapping = TextWrapping.Wrap };

    // The lines that only some shapes use: they are hidden with the others.
    private readonly List<(Control Row, Func<bool> Applies)> choosyRows = new List<(Control Row, Func<bool> Applies)>();

    // The preview is redrawn 200 ms after the last change, not on every
    // slider tick: a detailed style can take most of a second to draw, and
    // the window must not freeze while a slider is dragged.
    private readonly DispatcherTimer previewDelay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };

    /// <summary>Builds the window (use <see cref="AskAsync"/> to show it and wait; tests build it directly for a picture).</summary>
    /// <param name="draft">The values to start from; changed by the window.</param>
    /// <param name="isEditing">True to change an existing style (only the title differs).</param>
    public CustomStyleDialog(CustomStyleDraft draft, bool isEditing)
    {
        ArgumentNullException.ThrowIfNull(draft);
        this.draft = draft;
        Title = isEditing ? "Change border style" : "New border style";
        Width = 620;
        SizeToContent = SizeToContent.Height;
        MaxHeight = 820;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 6 };
        content.Children.Add(new TextBlock { Text = "Name of the style" });
        TextBox nameBox = new TextBox { Text = draft.DisplayName, PlaceholderText = "For example Desert border" };
        nameBox.TextChanged += (sender, e) => draft.DisplayName = nameBox.Text ?? "";
        content.Children.Add(nameBox);
        content.Children.Add(InfoButton.Line("Preview", "The straighter line is your stroke, the other the border made from it. The bar is 100 km long."));
        content.Children.Add(new Avalonia.Controls.Border { [!Avalonia.Controls.Border.BorderBrushProperty] = UiColours.Live(UiColours.CardLineBrush), BorderThickness = new Thickness(1), Child = preview, HorizontalAlignment = HorizontalAlignment.Left });

        AddHeading(content, "Large bends", "They follow your stroke.");
        AddShapeChoice(content, BigShapeNames, BigShapes, draft.Big.Shape, shape => draft.Big = draft.Big with { Shape = shape });
        AddLayerSliders(content, true);

        AddHeading(content, "Fine detail", "It follows the large bends.");
        AddShapeChoice(content, SmallShapeNames, SmallShapes, draft.Small.Shape, shape => draft.Small = draft.Small with { Shape = shape });
        AddLayerSliders(content, false);

        AddHeading(content, "Extras", "");
        AddSwitch(content, "Round corners", "Rounds every corner into a curve, like a river.", draft.RoundCorners, on => draft.RoundCorners = on);
        AddSwitch(content, "River twist", "Only for Square large bends.", draft.UseTwist, on => draft.UseTwist = on, IsSquare);
        AddSlider(content, "Twist", "0 = straight river, 1 = very winding (meanders).", 0, 1, draft.Twist.Twist, v => draft.Twist = draft.Twist with { Twist = v }, HasTwist);
        AddSlider(content, "Twist change along one river", "0 = the same twist from the source to the sea.", 0, 1, draft.Twist.ChangeAlongRiver, v => draft.Twist = draft.Twist with { ChangeAlongRiver = v }, HasTwist);
        AddSlider(content, "Twist change between rivers", "0 = every river has the same twist.", 0, 1, draft.Twist.ChangeBetweenRivers, v => draft.Twist = draft.Twist with { ChangeBetweenRivers = v }, HasTwist);
        AddSwitch(content, "Fjords", "They cut into the land on the RIGHT of your stroke. Only for Square large bends.", draft.UseFjords, on => draft.UseFjords = on, IsSquare);
        AddSlider(content, "How often a fjord starts", "Where the coast is far enough out: 0 = never, 1 = always.", 0, 1, draft.Fjords.Chance, v => draft.Fjords = draft.Fjords with { Chance = v }, HasFjords);
        AddSlider(content, "How far out it starts", "How far out to sea the coast must be before a fjord starts, as a share of the farthest distance of the large bends.", 0, 1, draft.Fjords.StartsFrom, v => draft.Fjords = draft.Fjords with { StartsFrom = v }, HasFjords);
        AddSlider(content, "Fjord length", "In times the farthest distance of the large bends.", 0.2, 6, draft.Fjords.Length, v => draft.Fjords = draft.Fjords with { Length = v }, HasFjords);
        AddSlider(content, "Fjord mouth width (km)", "", 3, 60, draft.Fjords.MouthWidth, v => draft.Fjords = draft.Fjords with { MouthWidth = v }, HasFjords);
        AddSlider(content, "Fjord bends (degrees)", "How much a fjord bends at each turn.", 0, 70, draft.Fjords.Bend, v => draft.Fjords = draft.Fjords with { Bend = v }, HasFjords);

        content.Children.Add(problemText);
        content.Children.Add(MakeButtons());
        Content = new ScrollViewer { Content = content };
        previewDelay.Tick += (sender, e) =>
        {
            previewDelay.Stop();
            DrawPreview();
        };
        Closed += (sender, e) => previewDelay.Stop();
        DrawPreview();
    }

    /// <summary>Shows the window and waits for OK or Cancel.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="draft">The values to start from; changed by the window.</param>
    /// <param name="isEditing">True to change an existing style, false for a new one (only the title differs).</param>
    /// <returns>True after OK (the draft then holds checked values), false after Cancel.</returns>
    public static async Task<bool> AskAsync(Window owner, CustomStyleDraft draft, bool isEditing)
    {
        CustomStyleDialog dialog = new CustomStyleDialog(draft, isEditing);
        bool? ok = await ToolWindows.AskAsync<bool?>(dialog, owner);
        return ok == true;
    }

    /// <summary>
    /// The problem with the current values, or null when they can be saved.
    /// Public so tests can check the same rule the OK button uses.
    /// </summary>
    /// <param name="draft">The values.</param>
    /// <returns>A plain message, or null.</returns>
    public static string? Problem(CustomStyleDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (draft.DisplayName.Trim().Length == 0)
        {
            return "Please give the style a name.";
        }

        try
        {
            draft.ToSettings().Check();
            return null;
        }
        catch (ArgumentException problem)
        {
            return problem.Message;
        }
    }

    // The sliders of one layer.
    private void AddLayerSliders(StackPanel content, bool big)
    {
        LayerSettings layer = LayerOf(big);
        string follows = big ? "your stroke" : "the large bends";
        AddSlider(content, "Piece length (km)", "The length of one straight piece; with a shape of few turns, the distance between two turns.", big ? 1 : 0.5, big ? 1000 : 100, layer.PieceLength,
            v => SetLayer(big, l => l with { PieceLength = v }), () => LayerOf(big).Shape != LayerShape.None);
        AddSlider(content, "Farthest distance (km)", "How far the line may stray from " + follows + ".", 0, big ? 200 : 30, layer.MaxDistance,
            v => SetLayer(big, l => l with { MaxDistance = v }), () => LayerOf(big).Shape != LayerShape.None);
        AddSlider(content, "Corner variety (degrees)", "Square: how much corners may differ from 90°. Smooth: how much each piece may turn.", 0, 80, layer.CornerVariety,
            v => SetLayer(big, l => l with { CornerVariety = v }), () => LayerOf(big).Shape is LayerShape.Square or LayerShape.Smooth);
        AddSlider(content, "Sharp corners", "Their share, from 0 (none) to 1 (all of them) below 90°.", 0, 1, layer.AcuteShare,
            v => SetLayer(big, l => l with { AcuteShare = v }), () => LayerOf(big).Shape == LayerShape.Square);
        AddSlider(content, "Widest turn", "The widest turn from one piece to the next, in degrees.", 0, 80, layer.WidestTurn,
            v => SetLayer(big, l => l with { WidestTurn = v }), () => LayerOf(big).Shape == LayerShape.Smooth);
    }

    private LayerSettings LayerOf(bool big)
    {
        return big ? draft.Big : draft.Small;
    }

    private bool IsSquare()
    {
        return draft.Big.Shape == LayerShape.Square;
    }

    private bool HasTwist()
    {
        return IsSquare() && draft.UseTwist;
    }

    private bool HasFjords()
    {
        return IsSquare() && draft.UseFjords;
    }

    private void SetLayer(bool big, Func<LayerSettings, LayerSettings> change)
    {
        if (big)
        {
            draft.Big = change(draft.Big);
        }
        else
        {
            draft.Small = change(draft.Small);
        }
    }

    private static void AddHeading(StackPanel content, string text, string info)
    {
        Control heading = InfoButton.Beside(new TextBlock { Text = text, FontWeight = FontWeight.Bold }, info);
        heading.Margin = new Thickness(0, 10, 0, 0);
        content.Children.Add(heading);
    }

    private void AddShapeChoice(StackPanel content, string[] names, LayerShape[] shapes, LayerShape current, Action<LayerShape> set)
    {
        ComboBox box = new ComboBox { ItemsSource = names, Width = 330, SelectedIndex = Math.Max(0, Array.IndexOf(shapes, current)) };
        box.SelectionChanged += (sender, e) =>
        {
            set(shapes[Math.Max(0, box.SelectedIndex)]);
            RefreshPreview();
        };
        content.Children.Add(box);
    }

    private void AddSwitch(StackPanel content, string text, string info, bool current, Action<bool> set, Func<bool>? applies = null)
    {
        CheckBox box = new CheckBox { Content = text, IsChecked = current };
        box.IsCheckedChanged += (sender, e) =>
        {
            set(box.IsChecked == true);
            RefreshPreview();
        };
        AddRow(content, InfoButton.Beside(box, info), applies);
    }

    // One row: the label with its "i" (none for ""), the slider, and its value.
    private void AddSlider(StackPanel content, string label, string info, double minimum, double maximum, double value, Action<double> set, Func<bool> applies)
    {
        TextBlock valueText = new TextBlock { Text = Show(value), Width = 50, VerticalAlignment = VerticalAlignment.Center };
        Slider slider = new Slider { Minimum = minimum, Maximum = maximum, Value = Math.Clamp(value, minimum, maximum), Width = 200 };
        slider.PropertyChanged += (sender, e) =>
        {
            if (e.Property == RangeBase.ValueProperty)
            {
                // Rounded so the saved numbers stay short and readable.
                double rounded = Math.Round(slider.Value, maximum > 10 ? 1 : 2);
                valueText.Text = Show(rounded);
                set(rounded);
                RefreshPreview();
            }
        };
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        Control labelled = InfoButton.Line(label, info);
        labelled.Width = 240;
        row.Children.Add(labelled);
        row.Children.Add(slider);
        row.Children.Add(valueText);
        AddRow(content, row, applies);
    }

    // Adds a line; "applies" says whether it has an effect with the choices made now (null: always).
    private void AddRow(StackPanel content, Control row, Func<bool>? applies)
    {
        content.Children.Add(row);
        if (applies != null)
        {
            row.IsVisible = applies();
            choosyRows.Add((row, applies));
        }
    }

    private static string Show(double value)
    {
        return value.ToString("0.##", CultureInfo.CurrentCulture);
    }

    // After a change: show the problem at once, redraw the preview a little later.
    private void RefreshPreview()
    {
        foreach ((Control row, Func<bool> applies) in choosyRows)
        {
            row.IsVisible = applies();
        }

        problemText.Text = Problem(draft) ?? "";
        previewDelay.Stop();
        previewDelay.Start();
    }

    private Control MakeButtons()
    {
        Button ok = new Button { Content = "OK", IsDefault = true };
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        ok.Click += (sender, e) =>
        {
            string? problem = Problem(draft);
            if (problem == null)
            {
                Close(true);
            }
            else
            {
                problemText.Text = problem;
            }
        };
        cancel.Click += (sender, e) => Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        return buttons;
    }
}
