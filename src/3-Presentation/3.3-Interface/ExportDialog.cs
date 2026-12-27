// ExportDialog.cs (subset 3.3 Interface)
//
// WHAT: the Export window (step 11). It shows what will be exported (the
// map mode and date shown in the main window) and the settings:
//   - format: PNG (one picture) or SVG (layers, values stored);
//   - style: as on screen, or an old map on parchment, with a title and a
//     decorated sea (the project owner's request, 27 December 2026);
//   - width in pixels; whole map or the part on screen;
//   - legend, rivers, cities, city names: on or off;
//   - SVG only: every date as its own layer (or only the shown date), and
//     attribute values stored in the file (or not).
// "Export..." closes it with the choices; the main window then asks where
// to save (MainWindowExport.cs).
//
// WHY: the project owner's answer for step 11 (5 December 2026): "For png,
// one picture. For svg, each date should be one layer, and attributes
// should be stocked in the file. This can be changed in the settings. Add
// settings for both." The choices are remembered until the app closes.
//
// WHY BUILT IN CODE (no .axaml file): a short column of boxes, like DateDialog.cs.

using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// The Export window (see the file header).
/// Example: <c>ExportChoices? choices = await ExportDialog.AskAsync(window, ExportChoices.Default, "Culture, Year 1066");</c>.
/// </summary>
public sealed class ExportDialog : Window
{
    private readonly RadioButton pngButton = new RadioButton { Content = "PNG", GroupName = "Format" };
    private readonly RadioButton svgButton = new RadioButton { Content = "SVG", GroupName = "Format" };
    private readonly NumericUpDown widthBox = new NumericUpDown
    {
        Minimum = ExportChoices.SmallestWidth,
        Maximum = ExportChoices.LargestWidth,
        Increment = 500,
        FormatString = "0",
        Width = 150,
    };

    private readonly RadioButton screenStyleButton = new RadioButton { Content = "As on screen", GroupName = "Style" };
    private readonly RadioButton oldStyleButton = new RadioButton { Content = "Old map on parchment", GroupName = "Style" };
    private readonly TextBox titleBox = new TextBox { Width = 260, MaxLength = ExportChoices.LongestTitle, PlaceholderText = "No title" };
    private readonly CheckBox seaCheck = new CheckBox { Content = "Compass rose and ships" };
    private readonly StackPanel oldStylePanel = new StackPanel { Spacing = 4, Margin = new Thickness(20, 0, 0, 0) };

    private readonly RadioButton wholeMapButton = new RadioButton { Content = "Whole map", GroupName = "Area" };
    private readonly RadioButton shownAreaButton = new RadioButton { Content = "Only the part on screen", GroupName = "Area" };
    private readonly CheckBox legendCheck = new CheckBox { Content = "Legend" };
    private readonly CheckBox riversCheck = new CheckBox { Content = "Rivers" };
    private readonly CheckBox citiesCheck = new CheckBox { Content = "Cities" };
    private readonly CheckBox namesCheck = new CheckBox { Content = "City names" };
    private readonly CheckBox allDatesCheck = new CheckBox { Content = "Every date as its own layer" };
    private readonly CheckBox valuesCheck = new CheckBox { Content = "Store the attribute values" };
    private readonly StackPanel widthRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
    private readonly StackPanel svgPanel = new StackPanel { Spacing = 4, Margin = new Thickness(20, 0, 0, 0) };

    /// <summary>Creates the window with some choices already made (used by AskAsync and by tests).</summary>
    /// <param name="start">The choices shown at first.</param>
    /// <param name="whatIsShown">What will be exported, in words, for example "Map mode: Culture. Date: Year 1066."</param>
    public ExportDialog(ExportChoices start, string whatIsShown)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(whatIsShown);
        Title = "Export a picture";
        Width = 480;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowChoices(start);

        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 6 };
        content.Children.Add(new TextBlock { Text = whatIsShown + " To export another, close this window and pick it in the main window.", TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        content.Children.Add(Heading("Format"));
        content.Children.Add(InfoButton.Beside(pngButton, "One picture made of pixels, readable everywhere."));
        content.Children.Add(InfoButton.Beside(svgButton, "A vector picture for Inkscape, with layers."));
        svgPanel.Children.Add(InfoButton.Beside(allDatesCheck, "Unticked: only the date shown."));
        svgPanel.Children.Add(InfoButton.Beside(valuesCheck, "Writes the attribute values of each province and city in the file."));
        content.Children.Add(svgPanel);
        content.Children.Add(Heading("Style"));
        content.Children.Add(screenStyleButton);
        content.Children.Add(InfoButton.Beside(oldStyleButton, "The colours of the map mode on parchment, with a frame, coasts, rivers and towns in ink, and old letters. "
            + "When the Cartography layer is shown, your drawings and its look are kept, on parchment. Your map is not changed."));
        oldStylePanel.Children.Add(InfoButton.Beside(MakeTitleRow(), "Written in an ornate frame. Not added when you drew a title frame yourself."));
        oldStylePanel.Children.Add(InfoButton.Beside(seaCheck, "Placed where the sea is free. Not added when you drew ships or sea monsters yourself."));
        content.Children.Add(oldStylePanel);
        content.Children.Add(Heading("Size and area"));
        widthRow.Children.Add(new TextBlock { Text = "Width in pixels", VerticalAlignment = VerticalAlignment.Center });
        widthRow.Children.Add(widthBox);
        content.Children.Add(widthRow);
        content.Children.Add(wholeMapButton);
        content.Children.Add(shownAreaButton);
        content.Children.Add(Heading("Shown on the picture"));
        content.Children.Add(legendCheck);
        content.Children.Add(riversCheck);
        content.Children.Add(citiesCheck);
        content.Children.Add(namesCheck);
        content.Children.Add(MakeButtons());
        Content = content;

        // The SVG settings and the city names only matter when they apply.
        pngButton.IsCheckedChanged += (sender, e) => UpdateEnabled();
        svgButton.IsCheckedChanged += (sender, e) => UpdateEnabled();
        oldStyleButton.IsCheckedChanged += (sender, e) => UpdateEnabled();
        citiesCheck.IsCheckedChanged += (sender, e) => UpdateEnabled();
        UpdateEnabled();
    }

    /// <summary>Shows the window and waits for Export or Cancel.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="start">The choices shown at first (the last ones used).</param>
    /// <param name="whatIsShown">What will be exported, in words.</param>
    /// <returns>The choices after Export, or null after Cancel.</returns>
    public static async Task<ExportChoices?> AskAsync(Window owner, ExportChoices start, string whatIsShown)
    {
        ExportDialog dialog = new ExportDialog(start, whatIsShown);
        return await ToolWindows.AskAsync<ExportChoices?>(dialog, owner);
    }

    /// <summary>The choices as the boxes show them now.</summary>
    /// <returns>The choices (the width is kept between ExportChoices.SmallestWidth and LargestWidth; an SVG always has the usual one, because the box is hidden).</returns>
    public ExportChoices ReadChoices()
    {
        decimal typed = widthBox.Value ?? ExportChoices.Default.Width;
        int width = (int)Math.Round(Math.Clamp(typed, ExportChoices.SmallestWidth, ExportChoices.LargestWidth));
        bool svg = svgButton.IsChecked == true;
        return new ExportChoices(
            svg,
            svg ? ExportChoices.Default.Width : width,
            shownAreaButton.IsChecked == true,
            legendCheck.IsChecked == true,
            riversCheck.IsChecked == true,
            citiesCheck.IsChecked == true,
            namesCheck.IsChecked == true,
            allDatesCheck.IsChecked == true,
            valuesCheck.IsChecked == true)
        {
            CartographerStyle = oldStyleButton.IsChecked == true,
            Title = (titleBox.Text ?? "").Trim(),
            SeaDecorations = seaCheck.IsChecked == true,
        };
    }

    /// <summary>Sets every box from some choices.</summary>
    /// <param name="choices">The choices to show.</param>
    public void ShowChoices(ExportChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        svgButton.IsChecked = choices.Svg;
        pngButton.IsChecked = !choices.Svg;
        oldStyleButton.IsChecked = choices.CartographerStyle;
        screenStyleButton.IsChecked = !choices.CartographerStyle;
        titleBox.Text = choices.Title;
        seaCheck.IsChecked = choices.SeaDecorations;
        widthBox.Value = choices.Width;
        shownAreaButton.IsChecked = choices.ShownAreaOnly;
        wholeMapButton.IsChecked = !choices.ShownAreaOnly;
        legendCheck.IsChecked = choices.Legend;
        riversCheck.IsChecked = choices.Rivers;
        citiesCheck.IsChecked = choices.Cities;
        namesCheck.IsChecked = choices.CityNames;
        allDatesCheck.IsChecked = choices.AllDates;
        valuesCheck.IsChecked = choices.StoreValues;
    }

    private void UpdateEnabled()
    {
        oldStylePanel.IsVisible = oldStyleButton.IsChecked == true;
        svgPanel.IsVisible = svgButton.IsChecked == true;
        widthRow.IsVisible = !svgPanel.IsVisible;  // an SVG is as sharp at any size: ReadChoices takes the usual width
        namesCheck.IsEnabled = citiesCheck.IsChecked == true;
    }

    private static TextBlock Heading(string text)
    {
        return new TextBlock { Text = text, FontWeight = Avalonia.Media.FontWeight.Bold, Margin = new Thickness(0, 6, 0, 0) };
    }

    private Control MakeTitleRow()
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        row.Children.Add(new TextBlock { Text = "Title", VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(titleBox);
        return row;
    }

    private Control MakeButtons()
    {
        Button export = new Button { Content = "Export...", IsDefault = true };
        export.Click += (sender, e) => Close(ReadChoices());
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close(null);
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        row.Children.Add(export);
        row.Children.Add(cancel);
        return row;
    }
}
