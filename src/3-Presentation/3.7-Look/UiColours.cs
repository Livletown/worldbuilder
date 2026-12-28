// UiColours.cs (subset 3.7 Look)
//
// WHAT: the names of the interface's colours (the keys of Colours.axaml),
// and the helpers that give one of them to a control made in C# code.
//
// WHY: a colour written in the code ("#C8CDD2") stays the same in every
// theme. A NAME is looked up in the theme in use, and looked up again when
// the user changes the theme while the app runs.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Worldbuilder.Presentation.Look;

/// <summary>Names of the interface's colours, and how to use them in code (see the file header).</summary>
public static class UiColours
{
    /// <summary>Behind everything in the main window: the table the sheets lie on.</summary>
    public const string TableBrush = "TableBrush";

    /// <summary>The empty parts of the map view, where there is no province.</summary>
    public const string MapBrush = "MapBrush";

    /// <summary>The menu, the bars and the toolbox.</summary>
    public const string BarBrush = "BarBrush";

    /// <summary>The panels on the right and under the map.</summary>
    public const string PanelBrush = "PanelBrush";

    /// <summary>The thin lines between bars, panels and groups of buttons.</summary>
    public const string LineBrush = "LineBrush";

    /// <summary>Behind a button or a line the mouse is on.</summary>
    public const string HoverBrush = "HoverBrush";

    /// <summary>Behind the tool in use or a marked line.</summary>
    public const string ChosenBrush = "ChosenBrush";

    /// <summary>The frame of the tool in use, and of a selected thing.</summary>
    public const string ChosenLineBrush = "ChosenLineBrush";

    /// <summary>Cards lying on the map or on a drawing: legend, state card, boxes of the family tree.</summary>
    public const string CardBrush = "CardBrush";

    /// <summary>The frame of a card.</summary>
    public const string CardLineBrush = "CardLineBrush";

    /// <summary>Text on a card.</summary>
    public const string CardTextBrush = "CardTextBrush";

    /// <summary>Less important text on a card.</summary>
    public const string CardSoftTextBrush = "CardSoftTextBrush";

    /// <summary>A name on a card that opens something when clicked.</summary>
    public const string CardLinkBrush = "CardLinkBrush";

    /// <summary>A name in a window that opens something when clicked.</summary>
    public const string LinkBrush = "LinkBrush";

    /// <summary>A text that says what is wrong.</summary>
    public const string ProblemTextBrush = "ProblemTextBrush";

    /// <summary>The star of a favourite.</summary>
    public const string StarBrush = "StarBrush";

    /// <summary>Lines of trees (family tree, dynasty tree).</summary>
    public const string TreeLineBrush = "TreeLineBrush";

    /// <summary>Marriages in the family tree.</summary>
    public const string MarriageBrush = "MarriageBrush";

    /// <summary>The second parent dynasty in the dynasty tree.</summary>
    public const string SecondLineBrush = "SecondLineBrush";

    /// <summary>The frame of the person or dynasty a tree is drawn around.</summary>
    public const string FocusLineBrush = "FocusLineBrush";

    /// <summary>The thin frame of a small square or disc showing a colour of the map.</summary>
    public const string SwatchLineBrush = "SwatchLineBrush";

    /// <summary>A province without a value in the map mode shown, and its square in the legend.</summary>
    public const string NoValueBrush = "NoValueBrush";

    /// <summary>The outline of what is selected on the map.</summary>
    public const string MapSelectionBrush = "MapSelectionBrush";

    /// <summary>Rivers on the map.</summary>
    public const string RiverBrush = "RiverBrush";

    /// <summary>What is laid over the map as a remark: the second map mode, pins with their own style.</summary>
    public const string ReferenceBrush = "ReferenceBrush";

    /// <summary>The inside of the points and handles to drag on the map.</summary>
    public const string MapHandleBrush = "MapHandleBrush";

    /// <summary>An empty seat of a parliament.</summary>
    public const string EmptySeatBrush = "EmptySeatBrush";

    /// <summary>A seat whose holder has no value in the colours shown.</summary>
    public const string NoAnswerSeatBrush = "NoAnswerSeatBrush";

    /// <summary>The blocks of "who can vote" that ask a question (white writing on it is readable).</summary>
    public const string BlockBrush = "BlockBrush";

    /// <summary>The blocks of "who can vote" that join others: and, or, not.</summary>
    public const string OperatorBlockBrush = "OperatorBlockBrush";

    /// <summary>The block of "who can vote" that holds the whole rule.</summary>
    public const string RuleBlockBrush = "RuleBlockBrush";

    /// <summary>How much people like a party: the bar to the right.</summary>
    public const string LikeBrush = "LikeBrush";

    /// <summary>How much people dislike a party: the bar to the left.</summary>
    public const string DislikeBrush = "DislikeBrush";

    /// <summary>Dark writing on a light colour of the map (the same in every theme, as the map's colours are).</summary>
    public static readonly IBrush DarkInk = new ImmutableSolidColorBrush(Color.FromRgb(0x1E, 0x22, 0x26));

    /// <summary>Light writing on a dark colour of the map.</summary>
    public static readonly IBrush LightInk = Brushes.White;

    /// <summary>What is filled in on a coloured block (a chosen value, a box): dark writing is read on it.</summary>
    public static readonly IBrush LightFill = Brushes.White;

    /// <summary>
    /// A colour of the theme for the braces of a new control; it follows theme changes.
    /// Example: <c>new TextBlock { [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.LinkBrush) }</c>.
    /// </summary>
    /// <param name="name">One of the names above.</param>
    /// <returns>The live colour.</returns>
    public static DynamicResourceExtension Live(string name)
    {
        return new DynamicResourceExtension(name);
    }

    /// <summary>
    /// Gives a control's property a colour of the theme; it follows theme changes.
    /// Example: <c>UiColours.Paint(border, Border.BackgroundProperty, UiColours.CardBrush)</c>.
    /// </summary>
    /// <param name="control">The control.</param>
    /// <param name="property">The property to colour, for example its background.</param>
    /// <param name="name">One of the names above.</param>
    public static void Paint(StyledElement control, AvaloniaProperty property, string name)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(property);
        control[!property] = new DynamicResourceExtension(name);
    }

    /// <summary>
    /// The plain colour a name has now in the app's theme, for what is drawn
    /// on the map by something that is not a control (the editing tools).
    /// </summary>
    /// <param name="name">One of the names above that is one flat colour, for example <see cref="MapSelectionBrush"/>.</param>
    /// <param name="otherwise">The colour when no app is running (tests of the tools alone).</param>
    /// <returns>The colour.</returns>
    public static Color ColourNow(string name, Color otherwise)
    {
        Application? app = Application.Current;
        return app != null && app.TryGetResource(name, app.ActualThemeVariant, out object? found) && found is ISolidColorBrush brush ? brush.Color : otherwise;
    }

    /// <summary>
    /// The colour a name has now, for controls that draw themselves (they
    /// must draw again when ActualThemeVariant changes).
    /// </summary>
    /// <param name="control">The control that draws.</param>
    /// <param name="name">One of the names above.</param>
    /// <returns>The brush; grey when the name is unknown, so a drawing never fails.</returns>
    public static IBrush BrushOf(Control control, string name)
    {
        ArgumentNullException.ThrowIfNull(control);
        return control.TryFindResource(name, control.ActualThemeVariant, out object? found) && found is IBrush brush ? brush : Brushes.Gray;
    }
}
