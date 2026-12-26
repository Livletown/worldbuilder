// CartographyPanelSheet.cs
//
// WHAT: the part of the Cartography panel for the whole layer: paper, ink,
// coasts, sea, how strongly the map mode shows, frame, wind lines, size of
// everything, and which provinces are water.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Cartography;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The look of the layer, in the panel.</summary>
public sealed partial class CartographyPanel
{
    private readonly ComboBox paperBox = Choice("Parchment", "White");
    private readonly ComboBox inkBox = Choice("Brown", "Black");
    private readonly ComboBox coastBox = Choice("Coastline only", "Level lines", "Short strokes", "Ripples");
    private readonly ComboBox seaBox = Choice("Empty", "Waves", "Dots");
    private readonly ComboBox frameBox = Choice("None", "Lines", "Degrees", "Leaves and flowers");
    private readonly ComboBox waterAttributeBox = Choice();
    private readonly ComboBox waterValueBox = Choice();
    private readonly SliderRow strengthRow = new SliderRow("Map colours", 0, 100, 5, percent => percent + " %");
    private readonly SliderRow scaleRow = new SliderRow("Scale", 0.3, 3, 0.1, AsPercent);
    private readonly CheckBox colouredCheck = new CheckBox { Content = "Coloured" };
    private readonly CheckBox windCheck = new CheckBox { Content = "Wind lines" };
    private readonly CheckBox featuresCheck = new CheckBox { Content = "Cities and rivers in ink" };

    // The attributes and values listed in the two water boxes, in order; the first line of each is "none".
    private readonly List<string?> waterAttributes = new List<string?>();
    private readonly List<string?> waterValues = new List<string?>();

    // The usual size of symbols on this map: "Scale" is compared with it.
    private double usualUnit = 25;

    private static ComboBox Choice(params string[] names)
    {
        return new ComboBox { ItemsSource = names, SelectedIndex = names.Length > 0 ? 0 : -1, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
    }

    private Control MakeSheetPart()
    {
        StackPanel part = new StackPanel { Spacing = 6 };
        part.Children.Add(new Avalonia.Controls.Border { Height = 1, Background = Avalonia.Media.Brushes.Gray, Opacity = 0.4 });
        part.Children.Add(Title("Whole layer"));
        part.Children.Add(strengthRow);
        part.Children.Add(scaleRow);
        part.Children.Add(Line("Paper", paperBox));
        part.Children.Add(Line("Ink", inkBox));
        part.Children.Add(Line("Coasts", coastBox));
        part.Children.Add(Line("Open sea", seaBox));
        part.Children.Add(Line("Frame", frameBox));
        WrapPanel ticks = new WrapPanel();
        foreach (CheckBox check in new[] { colouredCheck, windCheck, featuresCheck })
        {
            check.Margin = new Avalonia.Thickness(0, 0, 12, 0);
            check.Click += (sender, e) => GiveLook();
            ticks.Children.Add(check);
        }

        ToolTip.SetTip(windCheck, "Lines leaving each compass rose");
        part.Children.Add(ticks);
        part.Children.Add(InfoButton.Beside(Title("Water provinces"),
            "If your seas or lakes are provinces, choose the attribute and the value that say so. They are then drawn as water. Without a choice, every province is land."));
        part.Children.Add(waterAttributeBox);
        part.Children.Add(waterValueBox);
        foreach (ComboBox box in new[] { paperBox, inkBox, coastBox, seaBox, frameBox, waterValueBox })
        {
            box.SelectionChanged += (sender, e) => GiveLook();
        }

        waterAttributeBox.SelectionChanged += (sender, e) =>
        {
            if (!filling)
            {
                FillWaterValues(null);
                GiveLook();
            }
        };
        strengthRow.Changed += (sender, e) => GiveLook();
        scaleRow.Changed += (sender, e) => GiveLook();
        return part;
    }

    private static Control Line(string word, Control control)
    {
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("88,*") };
        line.Children.Add(new TextBlock { Text = word, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
        Grid.SetColumn(control, 1);
        line.Children.Add(control);
        return line;
    }

    // Shows the layer's present look. Skipped while the layer is off: its size would have to be worked out.
    private void FillSheet()
    {
        if (session == null || !session.ShowsCartography)
        {
            return;
        }

        CartographyLook look = session.Editor.Cartography.Look;
        filling = true;
        usualUnit = UsualUnit();
        paperBox.SelectedIndex = (int)look.Paper;
        inkBox.SelectedIndex = (int)look.Ink;
        coastBox.SelectedIndex = (int)look.Coast;
        seaBox.SelectedIndex = (int)look.Sea;
        strengthRow.Value = look.MapStrength;
        scaleRow.Value = look.UnitSize > 0 ? look.UnitSize / usualUnit : 1;
        colouredCheck.IsChecked = look.Coloured;
        frameBox.SelectedIndex = (int)look.Frame;
        windCheck.IsChecked = look.WindLines;
        featuresCheck.IsChecked = look.InkFeatures;
        FillWaterAttributes(look.WaterAttributeId);
        FillWaterValues(look.WaterValueId);
        filling = false;
    }

    private double UsualUnit()
    {
        Model.Geometry.BoundingBox? box = null;
        foreach (Model.Geometry.MapPoint point in session!.Editor.Map.Points)
        {
            Model.Geometry.Position at = point.Position;
            box = box == null
                ? new Model.Geometry.BoundingBox(at.X, at.Y, at.X, at.Y)
                : new Model.Geometry.BoundingBox(Math.Min(box.Value.MinX, at.X), Math.Min(box.Value.MinY, at.Y), Math.Max(box.Value.MaxX, at.X), Math.Max(box.Value.MaxY, at.Y));
        }

        return CartographyLook.UnitSizeFor(box ?? new Model.Geometry.BoundingBox(0, 0, 0, 0));
    }

    private void FillWaterAttributes(string? chosen)
    {
        waterAttributes.Clear();
        waterAttributes.Add(null);
        List<string> names = new List<string> { "None" };
        foreach (AttributeDefinition attribute in session!.Editor.Attributes.Attributes)
        {
            if (attribute.Kind == AttributeKind.Category || attribute.Kind == AttributeKind.Groups)
            {
                waterAttributes.Add(attribute.Id);
                names.Add(attribute.Name);
            }
        }

        waterAttributeBox.ItemsSource = names;
        waterAttributeBox.SelectedIndex = Math.Max(0, waterAttributes.IndexOf(chosen));
    }

    private void FillWaterValues(string? chosen)
    {
        bool before = filling;
        filling = true;
        string? attributeId = Listed(waterAttributes, waterAttributeBox);
        AttributeDefinition? attribute = attributeId == null ? null : session!.Editor.Attributes.Find(attributeId);
        waterValues.Clear();
        waterValues.Add(null);
        List<string> names = new List<string> { "Choose the value..." };
        foreach (CategoryChoice choice in attribute?.Choices ?? Array.Empty<CategoryChoice>())
        {
            waterValues.Add(choice.Id);
            names.Add(choice.Name);
        }

        foreach (ProvinceGroup group in attribute?.Groups ?? Array.Empty<ProvinceGroup>())
        {
            waterValues.Add(group.Id);
            names.Add(group.Name);
        }

        waterValueBox.ItemsSource = names;
        waterValueBox.SelectedIndex = Math.Max(0, waterValues.IndexOf(chosen));
        waterValueBox.IsVisible = attribute != null;
        filling = before;
    }

    private static string? Listed(List<string?> ids, ComboBox box)
    {
        return box.SelectedIndex >= 0 && box.SelectedIndex < ids.Count ? ids[box.SelectedIndex] : null;
    }

    // Writes the boxes into the map's look.
    private void GiveLook()
    {
        if (filling || session == null)
        {
            return;
        }

        CartographyLook before = session.Editor.Cartography.Look;
        double unit = before.UnitSize;
        if (Math.Abs(scaleRow.Value - (unit > 0 ? unit / usualUnit : 1)) > 0.051)
        {
            unit = scaleRow.Value * usualUnit;
        }

        session.Editor.SetCartographyLook(before with
        {
            Paper = (PaperChoice)paperBox.SelectedIndex,
            Ink = (InkChoice)inkBox.SelectedIndex,
            Coast = (CoastChoice)coastBox.SelectedIndex,
            Sea = (SeaChoice)seaBox.SelectedIndex,
            MapStrength = strengthRow.Value,
            UnitSize = unit,
            Coloured = colouredCheck.IsChecked == true,
            Frame = (FrameChoice)frameBox.SelectedIndex,
            WindLines = windCheck.IsChecked == true,
            InkFeatures = featuresCheck.IsChecked == true,
            WaterAttributeId = Listed(waterAttributes, waterAttributeBox),
            WaterValueId = Listed(waterValues, waterValueBox),
        });
    }
}
