// MapViewTheme.cs (subset 3.1 Rendering)
//
// WHAT: the part of MapView that follows the theme of the interface: what
// the empty parts and the provinces without a value look like.
//
// WHY HERE AND NOT IN THE PAINTER ALONE: a theme can change while the app
// runs. Avalonia tells a control (not a painter) when that happens, and the
// map is then painted again.

using System;
using Avalonia;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Rendering;

public sealed partial class MapView
{
    /// <summary>The property behind <see cref="EmptyBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> EmptyBrushProperty = AvaloniaProperty.Register<MapView, IBrush?>(nameof(EmptyBrush));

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

    /// <summary>Paints again when the theme changes the empty parts.</summary>
    /// <param name="change">The property that changed.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == EmptyBrushProperty || change.Property == NoValueBrushProperty)
        {
            painter.EmptyBrush = EmptyBrush;
            painter.NoValueColour = (NoValueBrush as ISolidColorBrush)?.Color;
            RedrawMap();
        }
    }
}
