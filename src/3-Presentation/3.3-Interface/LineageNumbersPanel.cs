// LineageNumbersPanel.cs (subset 3.3 Interface)
//
// WHAT: the presets and the numbers of the family generators
// (LineageSettings, spec 5.2), the part "Lives" of the Generate
// people window (GeneratePeopleWindow.cs):
//   - the numbers, one box each;
//   - the presets: pick one to fill the boxes; "Save preset" keeps the
//     boxes under the name typed (replacing a preset of that name);
//     "Remove preset"; "Export presets..." writes every preset to a file,
//     "Import presets..." adds a file's presets (a name already used gets
//     " (2)"); presets are app settings, saved at once, not undone by Ctrl+Z;
//     (the file buttons are in LineageNumbersPanelFiles.cs).
//
// WHY ITS OWN CONTROL: the window has many choices already, and presets
// have their own buttons and files.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The presets and numbers of the family generators (see the file header).</summary>
public sealed partial class LineageNumbersPanel : StackPanel
{
    // Each number: its label, its field ("Min"/"Max" pairs share a line).
    private static readonly (string Label, string First, string? Second)[] NumberLines =
    {
        ("Generations", "generations", null),
        ("Children per couple", "childrenMin", "childrenMax"),
        ("Lifespan (years)", "lifespanMin", "lifespanMax"),
        ("Marriage age", "marriageAgeMin", "marriageAgeMax"),
        ("Years between children", "gapMin", "gapMax"),
        ("Mother's last child at age", "lastChildAge", null),
        ("Who marry (%)", "marry", null),
        ("Children dying young (%)", "childDeath", null),
        ("Born out of wedlock (%)", "outOfWedlock", null),
        ("Adopted (%)", "adoption", null),
    };

    private readonly EditingSession session;
    private readonly Action<string> show;
    private readonly Dictionary<string, TextBox> numberBoxes = new Dictionary<string, TextBox>();
    private readonly ComboBox presetChoice = new ComboBox { Width = 200 };
    private readonly TextBox presetName = new TextBox { PlaceholderText = "Preset name", Width = 200 };
    private readonly LineageSettings startingNumbers;
    private readonly Control? generationsLine;
    private bool fillingPresets;  // true while the drop-down is refilled: its selection then must not touch the boxes

    /// <summary>Makes the panel, filled with the first preset.</summary>
    /// <param name="session">The open map's editing session (it keeps the presets).</param>
    /// <param name="show">Shows a message in the window ("Preset saved").</param>
    public LineageNumbersPanel(EditingSession session, Action<string> show)
    {
        this.session = session ?? throw new ArgumentNullException(nameof(session));
        this.show = show ?? throw new ArgumentNullException(nameof(show));
        Spacing = 6;
        Children.Add(new TextBlock { Text = "Preset", FontWeight = FontWeight.SemiBold });
        presetChoice.SelectionChanged += (sender, e) =>
        {
            if (fillingPresets)
            {
                return;  // refilled after Save or Import: the numbers typed stay
            }

            LineagePreset? preset = session.Presets.Presets.Find(presetChoice.SelectedItem as string);
            if (preset != null)
            {
                FillNumbers(preset.Settings);
                presetName.Text = preset.Name;
            }
        };
        Children.Add(presetChoice);
        Children.Add(MakePresetButtons());

        Children.Add(new TextBlock { Text = "Numbers", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        foreach ((string label, string first, string? second) in NumberLines)
        {
            StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            line.Children.Add(new TextBlock { Text = label, Width = 190, VerticalAlignment = VerticalAlignment.Center });
            line.Children.Add(NumberBox(first, label + (second == null ? "" : " (from)")));
            if (second != null)
            {
                line.Children.Add(new TextBlock { Text = "to", VerticalAlignment = VerticalAlignment.Center });
                line.Children.Add(NumberBox(second, label + " (to)"));
            }

            Children.Add(line);
            generationsLine ??= line;  // the first one
        }

        startingNumbers = session.Presets.Presets.Presets.Count > 0 ? session.Presets.Presets.Presets[0].Settings : LineageSettings.Medieval;
        FillNumbers(startingNumbers);
        FillPresetChoice(session.Presets.Presets.Presets.Count > 0 ? session.Presets.Presets.Presets[0].Name : null);
    }

    /// <summary>Puts other numbers in the boxes; no preset is picked then, unless it holds the same ones.</summary>
    /// <param name="settings">The numbers.</param>
    internal void Fill(LineageSettings settings)
    {
        FillNumbers(settings);
        LineagePreset? same = null;
        foreach (LineagePreset preset in session.Presets.Presets.Presets)
        {
            same = same ?? (preset.Settings == settings ? preset : null);
        }

        FillPresetChoice(same?.Name);
    }

    /// <summary>Shows or hides "Generations": rulers and houses last as long as their years say, not a number of generations.</summary>
    /// <param name="shown">True to show it.</param>
    internal void ShowGenerations(bool shown)
    {
        generationsLine!.IsVisible = shown;
    }

    // Shows a message in the window and returns it (tests read it).
    private string Say(string message)
    {
        show(message);
        return message;
    }

    private TextBox NumberBox(string field, string placeholder)
    {
        TextBox box = new TextBox { Width = 70, PlaceholderText = placeholder };
        ToolTip.SetTip(box, placeholder);
        numberBoxes[field] = box;
        return box;
    }

    /// <summary>A label in front of a control, aligned with the numbers' labels.</summary>
    /// <param name="label">The label.</param>
    /// <param name="control">The control.</param>
    /// <param name="info">An explanation shown by an "i" after the control (InfoButton.cs), or "".</param>
    /// <returns>The line.</returns>
    internal static Control Line(string label, Control control, string info = "")
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, Width = 190, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(control);
        line.Children.Add(new InfoButton(info));  // hidden without explanation
        return line;
    }

    private Control MakePresetButtons()
    {
        Button save = new Button { Content = "Save preset" };
        ToolTip.SetTip(save, "Keep these numbers under the name typed (a preset of that name is replaced). Saved on this computer for every map.");
        save.Click += (sender, e) => SavePreset();
        Button remove = new Button { Content = "Remove preset" };
        remove.Click += (sender, e) => RemovePreset();
        Button export = new Button { Content = "Export presets..." };
        ToolTip.SetTip(export, "Write every preset to a file, to give to a friend or another computer.");
        export.Click += async (sender, e) => await ExportWithDialogAsync();
        Button import = new Button { Content = "Import presets..." };
        ToolTip.SetTip(import, "Add the presets of a file made by Export. A name already used is kept beside yours, as 'name (2)'.");
        import.Click += async (sender, e) => await ImportWithDialogAsync();
        WrapPanel buttons = new WrapPanel();
        buttons.Children.Add(presetName);
        foreach (Button button in new[] { save, remove, export, import })
        {
            button.Margin = new Thickness(0, 0, 6, 6);
            buttons.Children.Add(button);
        }

        presetName.Margin = new Thickness(0, 0, 6, 6);
        return buttons;
    }

    // The preset drop-down, with one preset selected (or none).
    private void FillPresetChoice(string? select)
    {
        fillingPresets = true;
        List<string> names = session.Presets.Presets.Names();
        presetChoice.ItemsSource = names;
        LineagePreset? found = session.Presets.Presets.Find(select);
        presetChoice.SelectedItem = found == null ? null : found.Name;
        fillingPresets = false;
    }

    /// <summary>"Save preset": keeps the numbers in the boxes under the name typed.</summary>
    /// <returns>The message shown in the window.</returns>
    internal string SavePreset()
    {
        LineageSettings? settings = ReadSettings(out string? problem);
        string name = (presetName.Text ?? "").Trim();
        if (settings == null || name.Length == 0)
        {
            return Say(problem ?? "Type the preset's name first.");
        }

        string? saveProblem = session.Presets.Replace(session.Presets.Presets.WithSaved(name, settings));
        FillPresetChoice(name);
        return Say(saveProblem ?? "Preset '" + name + "' saved.");
    }

    private void RemovePreset()
    {
        string? name = presetChoice.SelectedItem as string;
        if (name == null)
        {
            Say("Pick the preset to remove first.");
            return;
        }

        string? problem = session.Presets.Replace(session.Presets.Presets.Without(name));
        FillPresetChoice(null);
        Say(problem ?? "Preset '" + name + "' removed.");
    }

    /// <summary>
    /// Starts with larger families, for several ancestors who should share
    /// their descendants: a marriage between two families joins two children
    /// into one couple, so with the usual number of children the families
    /// shrink and soon nobody is left to marry (tried on 20 seeds; the
    /// numbers are inferred). No preset is picked then. Numbers the user has
    /// changed already are left as they are.
    /// </summary>
    internal void StartWithLargeFamilies()
    {
        if (ReadSettings(out _) == startingNumbers)
        {
            FillNumbers(startingNumbers with { Generations = 5, ChildrenMin = 3, ChildrenMax = 6 });
            FillPresetChoice(null);
        }
    }

    // Fills the number boxes from settings.
    private void FillNumbers(LineageSettings settings)
    {
        Dictionary<string, int> numbers = new Dictionary<string, int>
        {
            ["generations"] = settings.Generations,
            ["childrenMin"] = settings.ChildrenMin,
            ["childrenMax"] = settings.ChildrenMax,
            ["lifespanMin"] = settings.LifespanMin,
            ["lifespanMax"] = settings.LifespanMax,
            ["marriageAgeMin"] = settings.MarriageAgeMin,
            ["marriageAgeMax"] = settings.MarriageAgeMax,
            ["gapMin"] = settings.YearsBetweenChildrenMin,
            ["gapMax"] = settings.YearsBetweenChildrenMax,
            ["lastChildAge"] = settings.LastChildAge,
            ["marry"] = settings.MarryPercent,
            ["childDeath"] = settings.ChildDeathPercent,
            ["outOfWedlock"] = settings.OutOfWedlockPercent,
            ["adoption"] = settings.AdoptionPercent,
        };
        foreach (KeyValuePair<string, int> pair in numbers)
        {
            numberBoxes[pair.Key].Text = pair.Value.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>The numbers in the boxes, checked.</summary>
    /// <param name="problem">The problem in words when a box does not hold a whole number, else null.</param>
    /// <returns>The numbers, or null when there is a problem.</returns>
    public LineageSettings? ReadSettings(out string? problem)
    {
        problem = null;
        Dictionary<string, int> numbers = new Dictionary<string, int>();
        foreach (KeyValuePair<string, TextBox> pair in numberBoxes)
        {
            if (!int.TryParse((pair.Value.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
            {
                problem = "'" + pair.Value.PlaceholderText + "' must be a whole number.";
                return null;
            }

            numbers[pair.Key] = number;
        }

        return new LineageSettings
        {
            Generations = numbers["generations"],
            ChildrenMin = numbers["childrenMin"],
            ChildrenMax = numbers["childrenMax"],
            LifespanMin = numbers["lifespanMin"],
            LifespanMax = numbers["lifespanMax"],
            MarriageAgeMin = numbers["marriageAgeMin"],
            MarriageAgeMax = numbers["marriageAgeMax"],
            YearsBetweenChildrenMin = numbers["gapMin"],
            YearsBetweenChildrenMax = numbers["gapMax"],
            LastChildAge = numbers["lastChildAge"],
            MarryPercent = numbers["marry"],
            ChildDeathPercent = numbers["childDeath"],
            OutOfWedlockPercent = numbers["outOfWedlock"],
            AdoptionPercent = numbers["adoption"],
        }.Checked();
    }
}
