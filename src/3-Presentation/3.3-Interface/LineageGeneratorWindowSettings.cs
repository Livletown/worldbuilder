// LineageGeneratorWindowSettings.cs (subset 3.3 Interface)
//
// WHAT: another part of the LineageGeneratorWindow class ("partial
// class"): the left side, with
//   - the numbers of the generator (LineageSettings), one box each;
//   - the presets: pick one to fill the boxes; "Save preset" keeps the
//     boxes under the name typed (replacing a preset of that name);
//     "Remove preset"; "Export presets..." writes every preset to a file,
//     "Import presets..." adds a file's presets (a name already used gets
//     " (2)"); presets are app settings, saved at once, not undone by Ctrl+Z;
//     (the file buttons are in LineageGeneratorWindowFiles.cs);
//   - the founder's birth when it is not known (the generator needs a start);
//   - the lineage given to new spouses (none by default, spec 5.2);
//   - "Names from": the name list for everyone made (NameListChooser.cs).

using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The settings side of the Generate family window (see the file header).</summary>
public sealed partial class LineageGeneratorWindow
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

    private readonly Dictionary<string, TextBox> numberBoxes = new Dictionary<string, TextBox>();
    private readonly ComboBox presetChoice = new ComboBox { Width = 200 };
    private readonly TextBox presetName = new TextBox { PlaceholderText = "Preset name", Width = 200 };
    private readonly ComboBox spouseLineage = new ComboBox { Width = 200 };
    private readonly TextBox founderBirth = new TextBox { PlaceholderText = "Founder born in", Width = 90 };
    private readonly List<string?> spouseLineageIds = new List<string?>();
    private bool fillingPresets;  // true while the drop-down is refilled: its selection then must not touch the boxes

    private Control MakeSettingsArea()
    {
        StackPanel area = new StackPanel { Spacing = 6 };
        area.Children.Add(new TextBlock { Text = "Preset", FontWeight = FontWeight.SemiBold });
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
        area.Children.Add(presetChoice);
        area.Children.Add(MakePresetButtons());

        area.Children.Add(new TextBlock { Text = "Numbers", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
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

            area.Children.Add(line);
        }

        if (founder.Birth.Number == null)
        {
            double shown = CharactersWindow.ShownNumber(session.Editor) ?? 0;
            founderBirth.Text = shown.ToString(CultureInfo.InvariantCulture);
            area.Children.Add(Line(founder.ShownName + " has no birth year; born in", founderBirth));
        }

        area.Children.Add(MakeSpouseLineageLine());
        area.Children.Add(new NameListChooser(session.Names));
        FillNumbers(session.Presets.Presets.Presets.Count > 0 ? session.Presets.Presets.Presets[0].Settings : LineageSettings.Medieval);
        FillPresetChoice(session.Presets.Presets.Presets.Count > 0 ? session.Presets.Presets.Presets[0].Name : null);
        return area;
    }

    // "New spouses' lineage": None, or one of the map's lineages.
    private Control MakeSpouseLineageLine()
    {
        spouseLineageIds.Add(null);
        List<string> lineageNames = new List<string> { "None" };
        foreach (Lineage lineage in session.Editor.Characters.Lineages)
        {
            spouseLineageIds.Add(lineage.Id);
            lineageNames.Add(lineage.FullName);
        }

        spouseLineage.ItemsSource = lineageNames;
        spouseLineage.SelectedIndex = 0;
        return Line("New spouses' lineage", spouseLineage);
    }

    private TextBox NumberBox(string field, string placeholder)
    {
        TextBox box = new TextBox { Width = 70, PlaceholderText = placeholder };
        ToolTip.SetTip(box, placeholder);
        numberBoxes[field] = box;
        return box;
    }

    private static Control Line(string label, Control control)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, Width = 190, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(control);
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
            statusText.Text = problem ?? "Type the preset's name first.";
            return statusText.Text;
        }

        string? saveProblem = session.Presets.Replace(session.Presets.Presets.WithSaved(name, settings));
        FillPresetChoice(name);
        statusText.Text = saveProblem ?? "Preset '" + name + "' saved.";
        return statusText.Text;
    }

    private void RemovePreset()
    {
        string? name = presetChoice.SelectedItem as string;
        if (name == null)
        {
            statusText.Text = "Pick the preset to remove first.";
            return;
        }

        string? problem = session.Presets.Replace(session.Presets.Presets.Without(name));
        FillPresetChoice(null);
        statusText.Text = problem ?? "Preset '" + name + "' removed.";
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

    // The numbers in the boxes (checked), or null with the problem when one is not a whole number.
    private LineageSettings? ReadSettings(out string? problem)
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

    // The founder's birth typed in the box (used only when the founder has
    // none; it is part of what remakes a family, so a wrong one is said).
    private double? ReadFounderBirth(out string? problem)
    {
        problem = null;
        if (founder.Birth.Number != null)
        {
            return founder.Birth.Number;
        }

        string typed = (founderBirth.Text ?? "").Trim();
        if (double.TryParse(typed, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number))
        {
            return number;
        }

        problem = "The founder's birth year must be a number, for example 1032.";
        return null;
    }

    private string? SpouseLineageId()
    {
        int index = spouseLineage.SelectedIndex;
        return index >= 0 && index < spouseLineageIds.Count ? spouseLineageIds[index] : null;
    }
}
