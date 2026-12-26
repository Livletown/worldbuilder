// StatePanelRuler.cs (subset 3.3 Interface)
//
// WHAT: another part of the StatePanel class ("partial class"): the RULER
// part of the card. Under the heading "RULER · DUKE OF BURGUNDY", one block
// per holder of the state's head-of-state function at the date shown
// (co-rulers each get theirs, at most StateSummary.MostRulers):
//   (PB)  Philip the Bold                 a round badge with the initials,
//         alive, 38 · since 1090          in the person's own colour
//         ● House Valois                  (the lineage's colour)
//         married to Margaret
//         Faith      Catholic             the ruler attributes the user chose
//         [Character] [Family tree] [Lineage]
// A state without a head-of-state function, or nobody holding it then,
// says so in one grey line.
//
// A ruler with a portrait (format 1.29) has it in the round badge, larger.
//
// WHY INITIALS WITHOUT A PORTRAIT: letters on the person's colour
// (CharacterColours, the colour of the "Rulers" map mode) make each ruler
// recognisable at a glance and match the map.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The ruler part of the state panel (see the file header).</summary>
public sealed partial class StatePanel
{
    // The diameter of a ruler's round badge, in pixels.
    private const double BadgeSize = 38;

    // The same with a portrait: a face needs more room than two letters.
    private const double PortraitBadgeSize = 56;

    /// <summary>Gives the portrait of a character's ID (null for none); set by the main window.</summary>
    public Func<string, Bitmap?> PortraitOf { get; set; } = characterId => null;

    // The heading, then one block per ruler, or a line saying there is none.
    private Control MakeRulerPart(StateSummary summary, Func<double, string> numberText)
    {
        StackPanel part = new StackPanel { Spacing = 8 };
        string heading = summary.Rulers.Count > 1 ? "Rulers" : "Ruler";
        part.Children.Add(MakeHeading(summary.HeadFunctionName == null ? heading : heading + " · " + summary.HeadFunctionName));
        if (summary.HeadFunctionName == null)
        {
            part.Children.Add(new TextBlock
            {
                Text = "No head of state: add an office in the States window.",
                [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush),
                [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize),
                TextWrapping = TextWrapping.Wrap,
            });
            return part;
        }

        if (summary.Rulers.Count == 0)
        {
            part.Children.Add(new TextBlock { Text = "Nobody holds it at this date.", [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush), [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize) });
            return part;
        }

        foreach (RulerSummary ruler in summary.Rulers)
        {
            part.Children.Add(MakeRulerBlock(ruler, numberText));
        }

        if (summary.MoreRulers > 0)
        {
            part.Children.Add(new TextBlock { Text = "and " + summary.MoreRulers + " more", [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush), [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize) });
        }

        return part;
    }

    // The badge on the left, the words and buttons on the right.
    private Control MakeRulerBlock(RulerSummary ruler, Func<double, string> numberText)
    {
        DockPanel block = new DockPanel();
        Control badge = MakeBadge(ruler.Name, ruler.Colour, PortraitOf(ruler.CharacterId));
        DockPanel.SetDock(badge, Dock.Left);
        block.Children.Add(badge);

        StackPanel words = new StackPanel { Spacing = 1 };
        words.Children.Add(new TextBlock { Text = ruler.Name, FontWeight = FontWeight.Bold, FontSize = 14, TextWrapping = TextWrapping.Wrap });
        string life = ruler.Since == null ? ruler.LifeInWords : ruler.LifeInWords + " · since " + numberText(ruler.Since.Value);
        words.Children.Add(new TextBlock { Text = life, [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush), [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize), TextWrapping = TextWrapping.Wrap });
        if (ruler.LineageName != null)
        {
            words.Children.Add(MakeLineageLine(ruler.LineageName, ruler.LineageColour));
        }

        if (ruler.Spouses.Count > 0)
        {
            words.Children.Add(new TextBlock
            {
                Text = "married to " + string.Join(", ", ruler.Spouses),
                [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush),
                [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize),
                TextWrapping = TextWrapping.Wrap,
            });
        }

        if (ruler.Lines.Count > 0)
        {
            words.Children.Add(MakeLines(ruler.Lines));
        }

        words.Children.Add(MakeButtonRow(RulerButtons(ruler)));
        block.Children.Add(words);
        return block;
    }

    // "Character", "Family tree" and, when the ruler has one, "Lineage".
    private List<(string Text, string Tip, Action Click)> RulerButtons(RulerSummary ruler)
    {
        string characterId = ruler.CharacterId;
        List<(string, string, Action)> buttons = new List<(string, string, Action)>
        {
            ("Character", "Open the Characters window on this person", () => CharacterRequested?.Invoke(this, characterId)),
            ("Family tree", "Open the family tree around this person", () => FamilyTreeRequested?.Invoke(this, characterId)),
        };
        if (ruler.LineageId != null)
        {
            string lineageId = ruler.LineageId;
            buttons.Add(("Dynasty", "Open the Dynasties window on this person's dynasty", () => LineageRequested?.Invoke(this, lineageId)));
        }

        return buttons;
    }

    // "● House Valois", the dot in the lineage's colour.
    private static Control MakeLineageLine(string name, MapColour? colour)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        if (colour is MapColour dot)
        {
            line.Children.Add(new Ellipse { Width = 9, Height = 9, Fill = BrushOf(dot), VerticalAlignment = VerticalAlignment.Center });
        }

        line.Children.Add(new TextBlock { Text = name, [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize), TextWrapping = TextWrapping.Wrap });
        return line;
    }

    // A round badge with the person's portrait, or else their initials, white or dark after the colour's lightness.
    private static Control MakeBadge(string name, MapColour colour, Bitmap? portrait)
    {
        double size = portrait == null ? BadgeSize : PortraitBadgeSize;
        Grid badge = new Grid { Width = size, Height = size, Margin = new Thickness(0, 2, 10, 0), VerticalAlignment = VerticalAlignment.Top };
        badge.Children.Add(new Ellipse { Fill = portrait == null ? BrushOf(colour) : FamilyTreeDrawing.PortraitBrush(portrait), [!Shape.StrokeProperty] = UiColours.Live(UiColours.SwatchLineBrush), StrokeThickness = 1 });
        if (portrait != null)
        {
            return badge;
        }

        badge.Children.Add(new TextBlock
        {
            Text = InitialsOf(name),
            FontWeight = FontWeight.Bold,
            FontSize = 14,
            Foreground = IsLight(colour) ? UiColours.DarkInk : UiColours.LightInk,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        });
        return badge;
    }

    /// <summary>
    /// The initials shown on a ruler's badge: the first letters of the first
    /// and last words that start with a capital, so small words such as
    /// "the" or "of" are skipped. Example: "Philip the Bold" gives "PB",
    /// "Aldric" gives "A", "edith" gives "E", "(no name)" gives "?".
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>One or two letters, or "?".</returns>
    public static string InitialsOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        List<char> capitals = new List<char>();
        foreach (string word in name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (char.IsUpper(word[0]))
            {
                capitals.Add(word[0]);
            }
        }

        if (capitals.Count == 0)
        {
            // No capital at all (a name typed in small letters): its first letter,
            // when it starts with one ("(no name)" gives "?").
            string trimmed = name.Trim();
            return trimmed.Length > 0 && char.IsLetter(trimmed[0]) ? char.ToUpperInvariant(trimmed[0]).ToString() : "?";
        }

        return capitals.Count == 1 ? capitals[0].ToString() : capitals[0].ToString() + capitals[capitals.Count - 1];
    }

    // True for a light colour, on which dark text reads better than white
    // (the usual weights of red, green and blue in perceived lightness).
    private static bool IsLight(MapColour colour)
    {
        return (0.299 * colour.Red) + (0.587 * colour.Green) + (0.114 * colour.Blue) > 160;
    }
}
