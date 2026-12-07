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
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes or changes a custom border style (see the file header). Example: <c>await CustomStyleDialog.AskAsync(window, draft, false)</c>.</summary>
public sealed class CustomStyleDialog : Window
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
    private readonly Canvas preview = new Canvas { Width = PreviewWidth, Height = PreviewHeight, Background = Brushes.White };
    private readonly TextBlock problemText = new TextBlock { Foreground = Brushes.DarkRed, TextWrapping = TextWrapping.Wrap };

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
        content.Children.Add(new TextBlock { Text = "Name of the style (for example Desert border):" });
        TextBox nameBox = new TextBox { Text = draft.DisplayName };
        nameBox.TextChanged += (sender, e) => draft.DisplayName = nameBox.Text ?? "";
        content.Children.Add(nameBox);
        content.Children.Add(new TextBlock { Text = "Preview (red: a rough stroke; black: the border made from it; 100 km = the bar):", Margin = new Thickness(0, 6, 0, 0) });
        content.Children.Add(new Avalonia.Controls.Border { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1), Child = preview, HorizontalAlignment = HorizontalAlignment.Left });

        AddHeading(content, "Big layer: the large bends, which follow your stroke");
        AddShapeChoice(content, BigShapeNames, BigShapes, draft.Big.Shape, shape => draft.Big = draft.Big with { Shape = shape });
        AddLayerSliders(content, true);

        AddHeading(content, "Small layer: the fine detail, which follows the big layer");
        AddShapeChoice(content, SmallShapeNames, SmallShapes, draft.Small.Shape, shape => draft.Small = draft.Small with { Shape = shape });
        AddLayerSliders(content, false);

        AddHeading(content, "Extras");
        AddSwitch(content, "Round every corner into a curve (like a river)", draft.RoundCorners, on => draft.RoundCorners = on);
        AddSwitch(content, "River twist (needs a Square big layer)", draft.UseTwist, on => draft.UseTwist = on);
        AddSlider(content, "Twist: 0 = straight river, 1 = very winding (meanders)", 0, 1, draft.Twist.Twist, v => draft.Twist = draft.Twist with { Twist = v });
        AddSlider(content, "How much the twist changes along one river (0 = never)", 0, 1, draft.Twist.ChangeAlongRiver, v => draft.Twist = draft.Twist with { ChangeAlongRiver = v });
        AddSlider(content, "How much the twist differs from one river to another (0 = never)", 0, 1, draft.Twist.ChangeBetweenRivers, v => draft.Twist = draft.Twist with { ChangeBetweenRivers = v });
        AddSwitch(content, "Fjords: cut into the land on the RIGHT of your stroke (needs a Square big layer)", draft.UseFjords, on => draft.UseFjords = on);
        AddSlider(content, "How often a fjord starts, where the coast is far enough out (0 = never, 1 = always)", 0, 1, draft.Fjords.Chance, v => draft.Fjords = draft.Fjords with { Chance = v });
        AddSlider(content, "How far out to sea the coast must be first (share of the big layer's farthest distance)", 0, 1, draft.Fjords.StartsFrom, v => draft.Fjords = draft.Fjords with { StartsFrom = v });
        AddSlider(content, "Fjord length (times the big layer's farthest distance)", 0.2, 6, draft.Fjords.Length, v => draft.Fjords = draft.Fjords with { Length = v });
        AddSlider(content, "Width of a fjord's mouth (km)", 3, 60, draft.Fjords.MouthWidth, v => draft.Fjords = draft.Fjords with { MouthWidth = v });
        AddSlider(content, "How much a fjord bends at each turn (degrees)", 0, 70, draft.Fjords.Bend, v => draft.Fjords = draft.Fjords with { Bend = v });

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
        LayerSettings layer = big ? draft.Big : draft.Small;
        string follows = big ? "your stroke" : "the big layer";
        AddSlider(content, "Length of one straight piece, or (few turns) distance between turns (km)", big ? 1 : 0.5, big ? 1000 : 100, layer.PieceLength,
            v => SetLayer(big, l => l with { PieceLength = v }));
        AddSlider(content, "Farthest the line may stray from " + follows + " (km)", 0, big ? 200 : 30, layer.MaxDistance,
            v => SetLayer(big, l => l with { MaxDistance = v }));
        AddSlider(content, "Square: how much corners may differ from 90°; smooth: how much each piece may turn (degrees)", 0, 80, layer.CornerVariety,
            v => SetLayer(big, l => l with { CornerVariety = v }));
        AddSlider(content, "Square only: share of sharp corners (below 90°), 0 to 1", 0, 1, layer.AcuteShare,
            v => SetLayer(big, l => l with { AcuteShare = v }));
        AddSlider(content, "Smooth only: widest turn from one piece to the next (degrees)", 0, 80, layer.WidestTurn,
            v => SetLayer(big, l => l with { WidestTurn = v }));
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

    private static void AddHeading(StackPanel content, string text)
    {
        content.Children.Add(new TextBlock { Text = text, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 10, 0, 0) });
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

    private void AddSwitch(StackPanel content, string text, bool current, Action<bool> set)
    {
        CheckBox box = new CheckBox { Content = text, IsChecked = current };
        box.IsCheckedChanged += (sender, e) =>
        {
            set(box.IsChecked == true);
            RefreshPreview();
        };
        content.Children.Add(box);
    }

    // One row: the plain-words label, the slider, and its value.
    private void AddSlider(StackPanel content, string label, double minimum, double maximum, double value, Action<double> set)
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
        row.Children.Add(new TextBlock { Text = label, Width = 320, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(slider);
        row.Children.Add(valueText);
        content.Children.Add(row);
    }

    private static string Show(double value)
    {
        return value.ToString("0.##", CultureInfo.CurrentCulture);
    }

    // After a change: show the problem at once, redraw the preview a little later.
    private void RefreshPreview()
    {
        problemText.Text = Problem(draft) ?? "";
        previewDelay.Stop();
        previewDelay.Start();
    }

    // Draws a 700 km and a 140 km line with the current values.
    private void DrawPreview()
    {
        preview.Children.Clear();
        problemText.Text = Problem(draft) ?? "";
        List<Position> longStroke = new List<Position>();
        for (int i = 0; i <= 14; i++)
        {
            double x = i * 50;
            longStroke.Add(new Position(x, 40 * Math.Sin((x / 170) + 0.4)));
        }

        List<Position> shortStroke = new List<Position> { new Position(780, 0), new Position(920, 0) };
        double scale = PreviewWidth / 960;
        DrawLine(longStroke, Brushes.IndianRed, scale);
        DrawLine(shortStroke, Brushes.IndianRed, scale);
        preview.Children.Add(new Rectangle { Width = 100 * scale, Height = 3, Fill = Brushes.Black, [Canvas.LeftProperty] = 8.0, [Canvas.TopProperty] = PreviewHeight - 10 });
        // The preview is drawn whenever the settings themselves are valid
        // (a missing name does not stop it).
        WalkSettings settings = draft.ToSettings();
        try
        {
            settings.Check();
        }
        catch (ArgumentException)
        {
            return; // The problem text already says what is wrong.
        }

        WalkStyle style = new WalkStyle("custom-preview", 1, "Preview", settings);
        DrawLine(style.Generate(longStroke, 0.5, 11), Brushes.Black, scale);
        DrawLine(style.Generate(shortStroke, 0.5, 12), Brushes.Black, scale);
    }

    private void DrawLine(List<Position> line, IBrush colour, double scale)
    {
        List<Point> points = new List<Point>();
        foreach (Position p in line)
        {
            points.Add(new Point(((p.X + 20) * scale), (PreviewHeight / 2) + (p.Y * scale)));
        }

        preview.Children.Add(new Polyline { Points = points, Stroke = colour, StrokeThickness = 1.2 });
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
