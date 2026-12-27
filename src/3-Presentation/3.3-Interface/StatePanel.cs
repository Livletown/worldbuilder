// StatePanel.cs (subset 3.3 Interface)
//
// WHAT: the STATE PANEL (0.39.0, the project owner's request): a card
// floating in the map's top-right corner about the state of the selected
// province, at the date shown:
//   ┌────────────────────────────────────┐
//   │▔▔▔▔▔▔▔▔ (a band in the state's colour)
//   │ [flag]  Burgundy             ⚙  × │
//   │         Vassal of France           │  (each name shows that state here;
//   │                                    │   for Dijon: "Substate of Burgundy › France")
//   │ 2 states under it · Northern League│
//   │ RULER · DUKE OF BURGUNDY           │
//   │ (PB) Philip the Bold               │  (StatePanelRuler.cs)
//   │      alive, 38 · since 1090        │
//   │      ● House Valois                │
//   │      married to Margaret           │
//   │      Faith         Catholic        │
//   │      [Character] [Family tree] [Lineage]
//   │ STATE                              │
//   │ Political system  ■ Monarchy       │
//   │ ASSEMBLIES                         │  (functions of several seats, 0.44.0)
//   │ Council of Ten  8/10  [Parliament] │  (opens the parliament view)
//   │ [States window]                    │
//   └────────────────────────────────────┘
// A click on a name above ("France") shows that state until the selection
// changes. "⚙" opens the window choosing which attributes are listed
// (StatePanelChoicesWindow.cs), "×" hides the panel (View > "Show the
// state panel" brings it back). Without a selected state, the card only
// says how to get one.
//
// WHY EVENTS AND NOT WINDOWS HERE: the panel only draws. Opening the
// Characters, Lineages, Family tree and States windows needs the main
// window (their owner) and its memory of the last person shown, so the
// panel raises an event and MainWindowStatePanel.cs answers it. The
// content comes from subset 1.9 (StateSummary), tested without a window.
//
// ITS COLOURS are those of a "card" (3.7 Look), as for the legend: a
// background and text colours chosen together per theme.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The state panel over the map (see the file header).</summary>
public sealed partial class StatePanel : UserControl
{
    /// <summary>The card's width, in pixels.</summary>
    public const double PanelWidth = 300;

    /// <summary>The height of the state's flag in the card, in pixels.</summary>
    public const double FlagHeight = 52;

    private readonly StackPanel content = new StackPanel { Spacing = 6 };
    private readonly Border band = new Border { Height = 6, CornerRadius = new CornerRadius(8, 8, 0, 0) };

    /// <summary>Creates an empty, hidden panel.</summary>
    public StatePanel()
    {
        IsVisible = false;
        Width = PanelWidth;
        UiColours.Paint(this, ForegroundProperty, UiColours.CardTextBrush);
        StackPanel inside = new StackPanel();
        inside.Children.Add(band);
        inside.Children.Add(new Border { Padding = new Thickness(12, 8, 12, 12), Child = content });
        Border card = new Border
        {
            [!Border.BackgroundProperty] = UiColours.Live(UiColours.CardBrush),
            [!Border.BorderBrushProperty] = UiColours.Live(UiColours.CardLineBrush),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            BoxShadow = BoxShadows.Parse("0 3 12 0 #38000000"),
            ClipToBounds = true,
            Child = inside,
        };
        Content = card;
    }

    /// <summary>Raised when "×" is clicked: the user wants the panel hidden.</summary>
    public event EventHandler? HideRequested;

    /// <summary>Raised when "⚙" is clicked: the user wants to choose the attributes listed.</summary>
    public event EventHandler? ChoicesRequested;

    /// <summary>Raised with a state's ID when the panel should show that state instead (a click on "France" in "Vassal of France").</summary>
    public event EventHandler<string>? StateRequested;

    /// <summary>Raised with a state's ID when "States window" is clicked.</summary>
    public event EventHandler<string>? StatesWindowRequested;

    /// <summary>Raised with a character's ID when "Character" is clicked.</summary>
    public event EventHandler<string>? CharacterRequested;

    /// <summary>Raised with a character's ID when "Family tree" is clicked.</summary>
    public event EventHandler<string>? FamilyTreeRequested;

    /// <summary>Raised with a function's ID when "Parliament" is clicked beside one of the state's assemblies (0.44.0).</summary>
    public event EventHandler<string>? ParliamentRequested;

    /// <summary>Raised with a lineage's ID when "Lineage" is clicked.</summary>
    public event EventHandler<string>? LineageRequested;

    /// <summary>The state shown now, or null (a hint is shown, or the panel is hidden).</summary>
    public string? ShownStateId { get; private set; }

    /// <summary>Shows only a short hint, such as "In no state of Realms."</summary>
    /// <param name="hint">The hint.</param>
    public void ShowHint(string hint)
    {
        ArgumentNullException.ThrowIfNull(hint);
        ShownStateId = null;
        content.Children.Clear();
        UiColours.Paint(band, Border.BackgroundProperty, UiColours.CardLineBrush);
        DockPanel line = new DockPanel();
        StackPanel buttons = MakeCornerButtons();
        DockPanel.SetDock(buttons, Dock.Right);
        line.Children.Add(buttons);
        line.Children.Add(new TextBlock
        {
            Text = hint,
            TextWrapping = TextWrapping.Wrap,
            [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush),
            VerticalAlignment = VerticalAlignment.Center,
        });
        content.Children.Add(line);
        IsVisible = true;
    }

    /// <summary>Shows a state.</summary>
    /// <param name="summary">What to say about it (subset 1.9).</param>
    /// <param name="linkName">The name of the kind of link to the state above, such as "Vassal", or null for a top state.</param>
    /// <param name="upperStates">The states above it, nearest first (empty for a top state).</param>
    /// <param name="flag">Its flag at the date shown, or null.</param>
    /// <param name="numberText">Turns a number of the history's scale into words, such as "1090".</param>
    public void ShowState(StateSummary summary, string? linkName, IReadOnlyList<PoliticalState> upperStates, IImage? flag,
        Func<double, string> numberText)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(upperStates);
        ArgumentNullException.ThrowIfNull(numberText);
        ShownStateId = summary.State.Id;
        content.Children.Clear();
        band.Background = BrushOf(summary.State.Colour);
        content.Children.Add(MakeHeader(summary.State, MakePlaceLine(linkName, upperStates), flag));

        string facts = FactsInWords(summary);
        if (facts.Length > 0)
        {
            content.Children.Add(new TextBlock { Text = facts, TextWrapping = TextWrapping.Wrap, [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush), [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize) });
        }

        content.Children.Add(MakeRulerPart(summary, numberText));  // StatePanelRuler.cs
        if (summary.Lines.Count > 0)
        {
            content.Children.Add(MakeHeading("State"));
            content.Children.Add(MakeLines(summary.Lines));
        }

        if (summary.Assemblies.Count > 0)
        {
            content.Children.Add(MakeHeading("Assemblies"));
            content.Children.Add(MakeAssemblies(summary.Assemblies));  // StatePanelParts.cs
        }

        string stateId = summary.State.Id;
        content.Children.Add(MakeButtonRow(new[] { ("States window", "Open the States window on this state", (Action)(() => StatesWindowRequested?.Invoke(this, stateId))) }));
        IsVisible = true;
    }

    /// <summary>True for a read-only map: the card is made without its Settings and Close buttons.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Hides the panel.</summary>
    public void HidePanel()
    {
        ShownStateId = null;
        IsVisible = false;
    }

    // The flag, the name and where the state lies, with ⚙ and × on the right.
    private Control MakeHeader(PoliticalState state, Control placeLine, IImage? flag)
    {
        DockPanel header = new DockPanel();
        StackPanel buttons = MakeCornerButtons();
        DockPanel.SetDock(buttons, Dock.Right);
        header.Children.Add(buttons);
        if (flag != null)
        {
            Size size = FlagPictures.SizeAtHeight(flag, FlagHeight);
            Border frame = new Border
            {
                [!Border.BorderBrushProperty] = UiColours.Live(UiColours.CardLineBrush),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Top,
                Child = new Image { Source = flag, Width = size.Width, Height = size.Height },
            };
            DockPanel.SetDock(frame, Dock.Left);
            header.Children.Add(frame);
        }

        StackPanel words = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        words.Children.Add(new TextBlock
        {
            Text = state.LongName.Length > 0 ? state.LongName : "(no name)",  // a title card: the long name
            [!TextBlock.FontFamilyProperty] = UiColours.Live(UiLetters.CardTitleFont),
            FontSize = 20,
            [!TextBlock.FontWeightProperty] = UiColours.Live(UiLetters.TitleWeight),
            TextWrapping = TextWrapping.Wrap,
        });
        words.Children.Add(placeLine);
        header.Children.Add(words);
        return header;
    }

    // "⚙" (choose the attributes) and "×" (hide the panel). Both change the
    // look saved with the map, so a read-only map has neither.
    private StackPanel MakeCornerButtons()
    {
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, IsVisible = !ReadOnly };
        buttons.Children.Add(MakeCornerButton("Settings", "Choose which state and ruler attributes the panel shows (saved with the map)",
            () => ChoicesRequested?.Invoke(this, EventArgs.Empty)));
        buttons.Children.Add(MakeCornerButton("Close", "Hide (View > State card brings it back)",
            () => HideRequested?.Invoke(this, EventArgs.Empty)));
        return buttons;
    }

    private static Button MakeCornerButton(string icon, string tip, Action click)
    {
        Button button = UiIcon.ButtonWith(icon, tip);
        UiColours.Paint(button, Button.ForegroundProperty, UiColours.CardSoftTextBrush);
        button.Click += (sender, e) => click();
        return button;
    }

    // Where the state lies: "Top state", or "Vassal of France", or for a
    // deeper chain "Substate of Burgundy › France". Each name shows that
    // state in the panel.
    private Control MakePlaceLine(string? linkName, IReadOnlyList<PoliticalState> upperStates)
    {
        if (upperStates.Count == 0)
        {
            return new TextBlock { Text = "Top state", [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush), [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize) };
        }

        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal };
        string kind = string.IsNullOrWhiteSpace(linkName) ? "Under" : linkName.Trim() + " of";
        line.Children.Add(new TextBlock { Text = kind + " ", [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush), [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize), VerticalAlignment = VerticalAlignment.Center });
        for (int i = 0; i < upperStates.Count; i++)
        {
            string id = upperStates[i].Id;
            Button name = MakeLink(upperStates[i].Name.Length > 0 ? upperStates[i].Name : "(no name)", "Show this state in the panel",
                () => StateRequested?.Invoke(this, id));
            name[!TemplatedControl.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize);
            line.Children.Add(name);
            if (i < upperStates.Count - 1)
            {
                line.Children.Add(new TextBlock { Text = " › ", [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush), [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize), VerticalAlignment = VerticalAlignment.Center });
            }
        }

        return line;
    }

    /// <summary>"2 states under it · Northern League" ("" when there is nothing to say).</summary>
    /// <param name="summary">The state's summary.</param>
    /// <returns>The words.</returns>
    public static string FactsInWords(StateSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        List<string> parts = new List<string>();
        if (summary.SubstateCount > 0)
        {
            parts.Add(summary.SubstateCount + (summary.SubstateCount == 1 ? " state" : " states") + " under it");
        }

        parts.AddRange(summary.Leagues);
        return string.Join(" · ", parts);
    }
}
