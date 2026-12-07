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
// WHY A FIXED TEXT COLOUR AND A LIGHT THEME: as for the legend
// (LegendBox.cs), the card is nearly white in any theme, so its text must
// not take the theme's colour (white text on white in dark mode). Its
// buttons also change colour under the mouse through the theme, so the
// card asks for the LIGHT theme for everything inside it (ThemeVariantScope),
// whatever the computer uses.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The state panel over the map (see the file header).</summary>
public sealed partial class StatePanel : UserControl
{
    /// <summary>The card's width, in pixels.</summary>
    public const double PanelWidth = 300;

    /// <summary>The height of the state's flag in the card, in pixels.</summary>
    public const double FlagHeight = 52;

    /// <summary>The dark text colour (the legend's, see "WHY A FIXED TEXT COLOUR").</summary>
    public static readonly Color TextColour = LegendBox.TextColour;

    // The grey of small headings and second lines.
    private static readonly IBrush SoftText = new SolidColorBrush(Color.FromRgb(0x5F, 0x66, 0x6E));

    // The blue of names that can be clicked.
    private static readonly IBrush LinkText = new SolidColorBrush(Color.FromRgb(0x2F, 0x5F, 0x9E));

    private readonly StackPanel content = new StackPanel { Spacing = 6 };
    private readonly Border band = new Border { Height = 6, CornerRadius = new CornerRadius(8, 8, 0, 0) };

    /// <summary>Creates an empty, hidden panel.</summary>
    public StatePanel()
    {
        IsVisible = false;
        Width = PanelWidth;
        Foreground = new SolidColorBrush(TextColour);
        StackPanel inside = new StackPanel();
        inside.Children.Add(band);
        inside.Children.Add(new Border { Padding = new Thickness(12, 8, 12, 12), Child = content });
        Border card = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xF2, 0xFF, 0xFF, 0xFF)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xC8, 0xCD, 0xD2)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            BoxShadow = BoxShadows.Parse("0 3 12 0 #38000000"),
            ClipToBounds = true,
            Child = inside,
        };
        Content = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = card };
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

    /// <summary>Shows only a short hint, such as "Select a province to see its state."</summary>
    /// <param name="hint">The hint.</param>
    public void ShowHint(string hint)
    {
        ArgumentNullException.ThrowIfNull(hint);
        ShownStateId = null;
        content.Children.Clear();
        band.Background = new SolidColorBrush(Color.FromRgb(0xC8, 0xCD, 0xD2));
        DockPanel line = new DockPanel();
        StackPanel buttons = MakeCornerButtons();
        DockPanel.SetDock(buttons, Dock.Right);
        line.Children.Add(buttons);
        line.Children.Add(new TextBlock
        {
            Text = hint,
            TextWrapping = TextWrapping.Wrap,
            Foreground = SoftText,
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
            content.Children.Add(new TextBlock { Text = facts, TextWrapping = TextWrapping.Wrap, Foreground = SoftText, FontSize = 12 });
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
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x9A, 0xA0, 0xA6)),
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
            Text = state.Name.Length > 0 ? state.Name : "(no name)",
            FontFamily = new FontFamily("Georgia, Times New Roman, serif"),
            FontSize = 20,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap,
        });
        words.Children.Add(placeLine);
        header.Children.Add(words);
        return header;
    }

    // "⚙" (choose the attributes) and "×" (hide the panel).
    private StackPanel MakeCornerButtons()
    {
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        buttons.Children.Add(MakeCornerButton("⚙", "Choose which state and ruler attributes the panel shows (saved with the map)",
            () => ChoicesRequested?.Invoke(this, EventArgs.Empty)));
        buttons.Children.Add(MakeCornerButton("×", "Hide the state panel (View > Show the state panel brings it back)",
            () => HideRequested?.Invoke(this, EventArgs.Empty)));
        return buttons;
    }

    private Button MakeCornerButton(string text, string tip, Action click)
    {
        Button button = new Button
        {
            Content = text,
            FontSize = 15,
            Padding = new Thickness(5, 0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = SoftText,
        };
        ToolTip.SetTip(button, tip);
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
            return new TextBlock { Text = "Top state", Foreground = SoftText, FontSize = 12 };
        }

        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal };
        string kind = string.IsNullOrWhiteSpace(linkName) ? "Under" : linkName.Trim() + " of";
        line.Children.Add(new TextBlock { Text = kind + " ", Foreground = SoftText, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
        for (int i = 0; i < upperStates.Count; i++)
        {
            string id = upperStates[i].Id;
            Button name = MakeLink(upperStates[i].Name.Length > 0 ? upperStates[i].Name : "(no name)", "Show this state in the panel",
                () => StateRequested?.Invoke(this, id));
            name.FontSize = 12;
            line.Children.Add(name);
            if (i < upperStates.Count - 1)
            {
                line.Children.Add(new TextBlock { Text = " › ", Foreground = SoftText, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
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
