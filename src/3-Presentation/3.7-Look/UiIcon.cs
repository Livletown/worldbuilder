// UiIcon.cs (subset 3.7 Look)
//
// WHAT: one icon of the interface, drawn from its name. The shapes are in
// Icons.axaml, on a 20 x 20 square; the "Cartographer" theme has its own, in
// ink and colours (CartographerIcons.axaml).
//   In a layout:  <look:UiIcon Kind="Save" />
//   In code:      new UiIcon("Save")   or   UiIcon.ButtonWith("Save", "Save the map")
//
// WHY NOT A LETTER SUCH AS "★" OR "×": such symbols come from the
// computer's fonts, look different on Windows and macOS, and cannot be
// changed by a theme. A shape of our own can.
//
// THE COLOUR is the colour of the text around it, so an icon is greyed out
// with its button and follows light and dark themes without more code. The
// tints of the "Cartographer" icons fade when their button is greyed out.
//
// WHY IT DRAWS ITSELF: Avalonia's own Path shows one shape in one colour.

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Look;

/// <summary>One icon of the interface (see the file header).</summary>
public sealed class UiIcon : Control
{
    /// <summary>The side of the square the icons are drawn on.</summary>
    public const double FullSize = 20;

    /// <summary>What an icon's key starts with in Icons.axaml ("Icon.Save").</summary>
    public const string KeyStart = "Icon.";

    /// <summary>The property behind <see cref="Kind"/>.</summary>
    public static readonly StyledProperty<string> KindProperty = AvaloniaProperty.Register<UiIcon, string>(nameof(Kind), "");

    /// <summary>The property behind <see cref="IsFilled"/>.</summary>
    public static readonly StyledProperty<bool> IsFilledProperty = AvaloniaProperty.Register<UiIcon, bool>(nameof(IsFilled));

    // What the theme gives for the icon's name: a Geometry, an InkIcon, or nothing.
    private static readonly StyledProperty<object?> ShapeProperty = AvaloniaProperty.Register<UiIcon, object?>("Shape");

    // The colour of the text around the icon.
    private static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<UiIcon>();

    private const double LineWidth = 1.5;
    private const double InkWidth = 1.1;        // thinner: the ink icons have more lines
    private const double GreyedOutTint = 0.35;  // how strong the tints stay when the button cannot be used

    static UiIcon()
    {
        AffectsRender<UiIcon>(ShapeProperty, ForegroundProperty, IsFilledProperty);
    }

    /// <summary>Creates an icon without a shape yet (used by the layout files).</summary>
    public UiIcon()
    {
        Width = FullSize;
        Height = FullSize;
        ActualThemeVariantChanged += (sender, e) => InvalidateVisual();  // the tints are read while drawing
    }

    /// <summary>Creates an icon.</summary>
    /// <param name="kind">Its name in Icons.axaml without "Icon.", for example "Save".</param>
    public UiIcon(string kind)
        : this()
    {
        Kind = kind;
    }

    /// <summary>The icon's name in Icons.axaml, without "Icon." at the start.</summary>
    public string Kind
    {
        get { return GetValue(KindProperty); }
        set { SetValue(KindProperty, value); }
    }

    /// <summary>True to fill the shape too (the star of a favourite).</summary>
    public bool IsFilled
    {
        get { return GetValue(IsFilledProperty); }
        set { SetValue(IsFilledProperty, value); }
    }

    /// <summary>An icon made smaller, to stand beside a line of text.</summary>
    /// <param name="kind">Its name.</param>
    /// <param name="size">The side of its square.</param>
    /// <returns>The icon in a box of that size.</returns>
    public static Viewbox Small(string kind, double size = 14)
    {
        return new Viewbox { Width = size, Height = size, Child = new UiIcon(kind), VerticalAlignment = VerticalAlignment.Center };
    }

    /// <summary>A frameless button showing only an icon.</summary>
    /// <param name="kind">The icon's name.</param>
    /// <param name="tip">What the button does: its hover text, and its name for screen readers.</param>
    /// <param name="size">The side of the icon.</param>
    /// <returns>The button, without a click yet.</returns>
    public static Button ButtonWith(string kind, string tip, double size = 14)
    {
        Button button = new Button { Content = Small(kind, size), VerticalAlignment = VerticalAlignment.Center };
        button.Classes.Add("icon");
        ToolTip.SetTip(button, tip);
        AutomationProperties.SetName(button, tip);
        return button;
    }

    /// <summary>A small icon followed by words, for the content of a button.</summary>
    /// <param name="kind">The icon's name.</param>
    /// <param name="words">The words.</param>
    /// <returns>Both, side by side.</returns>
    public static StackPanel WithWords(string kind, string words)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        line.Children.Add(Small(kind));
        line.Children.Add(new TextBlock { Text = words, VerticalAlignment = VerticalAlignment.Center });
        return line;
    }

    /// <summary>Words followed by a small arrow, for a button that opens a list of actions.</summary>
    /// <param name="words">The words.</param>
    /// <param name="arrow">The arrow: "Down", or "Up" for a column sorted upwards.</param>
    /// <returns>Both, side by side.</returns>
    public static StackPanel WordsWithArrow(string words, string arrow = "Down")
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        line.Children.Add(new TextBlock { Text = words, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(Small(arrow, 9));
        return line;
    }

    /// <summary>The star that makes something a favourite: filled when it is one.</summary>
    /// <param name="isFavourite">True for a favourite.</param>
    /// <returns>The button, without a click yet.</returns>
    public static Button StarButton(bool isFavourite)
    {
        Button button = ButtonWith("Star", isFavourite ? "Remove from favourites" : "Add to favourites (shown first)");
        ((UiIcon)((Viewbox)button.Content!).Child!).IsFilled = isFavourite;
        UiColours.Paint(button, Button.ForegroundProperty, isFavourite ? UiColours.StarBrush : UiColours.TreeLineBrush);
        return button;
    }

    /// <summary>Draws the icon.</summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        System.ArgumentNullException.ThrowIfNull(context);
        IBrush colour = GetValue(ForegroundProperty) ?? Brushes.Gray;
        object? shape = GetValue(ShapeProperty);
        if (shape is Geometry line)
        {
            context.DrawGeometry(IsFilled ? colour : null, RoundPen(colour, LineWidth), line);
        }
        else if (shape is InkIcon drawing)
        {
            using (context.PushOpacity(IsEffectivelyEnabled ? 1 : GreyedOutTint))
            {
                foreach ((Geometry part, string tint) in drawing.Washes())
                {
                    context.DrawGeometry(UiColours.BrushOf(this, tint), null, part);
                }
            }

            if (drawing.Solid != null)
            {
                context.DrawGeometry(colour, null, drawing.Solid);
            }

            if (drawing.Ink != null)
            {
                context.DrawGeometry(IsFilled ? colour : null, RoundPen(colour, InkWidth), drawing.Ink);
            }
        }
    }

    /// <summary>Follows its properties: the shape of its name, and whether its button can be used.</summary>
    /// <param name="change">The property that changed.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        System.ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == KindProperty)
        {
            this[!ShapeProperty] = new DynamicResourceExtension(KeyStart + Kind);
        }
        else if (change.Property == IsEffectivelyEnabledProperty)
        {
            InvalidateVisual();
        }
    }

    private static Pen RoundPen(IBrush colour, double width)
    {
        return new Pen(colour, width, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
    }
}
