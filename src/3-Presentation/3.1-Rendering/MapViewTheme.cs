// MapViewTheme.cs (subset 3.1 Rendering)
//
// WHAT: the part of MapView that follows the theme of the interface: what
// the empty parts, the provinces without a value, the rivers and the second
// map mode look like.
//
// WHY HERE AND NOT IN THE PAINTER ALONE: a theme can change while the app
// runs. Avalonia tells a control (not a painter) when that happens, and the
// map is then painted again.

using System;
using Avalonia;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Rendering;

public sealed partial class MapView
{
    /// <summary>The property behind <see cref="EmptyBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> EmptyBrushProperty = AvaloniaProperty.Register<MapView, IBrush?>(nameof(EmptyBrush));

    /// <summary>The property behind <see cref="RiverBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> RiverBrushProperty = AvaloniaProperty.Register<MapView, IBrush?>(nameof(RiverBrush));

    /// <summary>The property behind <see cref="ReferenceBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> ReferenceBrushProperty = AvaloniaProperty.Register<MapView, IBrush?>(nameof(ReferenceBrush));

    /// <summary>The property behind <see cref="NoValueBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> NoValueBrushProperty = AvaloniaProperty.Register<MapView, IBrush?>(nameof(NoValueBrush));

    /// <summary>What the parts of the view without a province look like; the interface gives the theme's (null: a pale grey).</summary>
    public IBrush? EmptyBrush
    {
        get { return GetValue(EmptyBrushProperty); }
        set { SetValue(EmptyBrushProperty, value); }
    }

    /// <summary>The flat colour of provinces without a value; the interface gives the theme's (null: a light grey).</summary>
    public IBrush? NoValueBrush
    {
        get { return GetValue(NoValueBrushProperty); }
        set { SetValue(NoValueBrushProperty, value); }
    }

    /// <summary>The flat colour of rivers; the interface gives the theme's (null: a bright blue).</summary>
    public IBrush? RiverBrush
    {
        get { return GetValue(RiverBrushProperty); }
        set { SetValue(RiverBrushProperty, value); }
    }

    /// <summary>The flat colour of the second map mode's borders and names; the interface gives the theme's (null: purple).</summary>
    public IBrush? ReferenceBrush
    {
        get { return GetValue(ReferenceBrushProperty); }
        set { SetValue(ReferenceBrushProperty, value); }
    }

    /// <summary>Paints again when the theme changes one of the four.</summary>
    /// <param name="change">The property that changed.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == TextElement.FontFamilyProperty)
        {
            RedrawMap();  // the names of cities follow the theme's letters
        }

        if (change.Property == EmptyBrushProperty || change.Property == NoValueBrushProperty
            || change.Property == RiverBrushProperty || change.Property == ReferenceBrushProperty)
        {
            painter.EmptyBrush = EmptyBrush;
            painter.NoValueColour = (NoValueBrush as ISolidColorBrush)?.Color;
            painter.RiverInk = (RiverBrush as ISolidColorBrush)?.Color ?? FeaturePainter.RiverColour;
            painter.ReferenceInk = (ReferenceBrush as ISolidColorBrush)?.Color ?? MapPainter.ReferenceColour;
            RedrawMap();
        }
    }
}
