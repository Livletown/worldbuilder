// ParliamentWindow.cs (subset 3.3 Interface)
//
// WHAT: the PARLIAMENT VIEW of a function with several seats (format
// 1.24, the project owner's request): its seats drawn as a half circle
// (or a horseshoe, a round table, straight rows), each seat in the colour
// of its member's party, faith, house... like a map mode, with a legend.
//   ┌───────────────────────────────────────────────────────────────┐
//   │ Function [Council of Ten ▾]   8 of 10 seats filled, at 1100    │
//   │ Colour by [Faith ▾] Layout [Half circle ▾] Rows [Auto ▾] [● ▾] │
//   │ ┌───────────────────────────────┐ ┌─────────────────────┐      │
//   │ │        ● ● ● ● ●              │ │ Faith               │      │
//   │ │     ● ●         ● ●           │ │ ■ Old Gods     4    │      │
//   │ │    ●               ○          │ │ ■ Sun Church   3    │      │
//   │ └───────────────────────────────┘ │ □ Empty seats  2    │      │
//   │ Anna, Sun Church (click: open in the Characters window)        │
//   └───────────────────────────────────────────────────────────────┘
// The choices of the second line are saved in the function
// (ParliamentLook), each as one undo step ("Change parliament view"), so
// the view looks the same the next time and on a friend's computer.
// "Colour by" lists the PARLIAMENT MODES (ParliamentModes, subset 1.11):
// members, lineages, and each character attribute.
//
// It opens from the state panel ("Parliament" beside each function of
// several seats) and from the Functions window, WITHOUT BLOCKING the map
// (ToolWindows.ShowBeside): it follows the date shown and every change
// (a new member, a value changed in the Characters window, Ctrl+Z).
//
// WHY THE WORK IS ELSEWHERE: who sits where and in which colour is
// worked out in subset 1.11 (tested without a window); ParliamentCanvas.cs
// paints the seats; ParliamentWindowChoices.cs makes the choice lines.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Parliaments;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The parliament view of a function (see the file header).</summary>
public sealed partial class ParliamentWindow : Window
{
    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly ParliamentCanvas canvas = new ParliamentCanvas();
    private readonly StackPanel legend = new StackPanel { Spacing = 4 };
    private readonly TextBlock summary = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock pointedText = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
    private string functionId;

    private ParliamentWindow(EditingSession session, string functionId, Action<string> status)
    {
        this.session = session;
        this.functionId = functionId;
        this.status = status;
        Width = 960;
        Height = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        canvas.SeatPointed += (sender, seat) => pointedText.Text = SeatInWords(seat);
        canvas.MemberClicked += async (sender, member) =>
            await CharactersWindow.ShowAsync(this, session, member.Id, status);
        Content = MakeLayout();
        KeyDown += OnUndoKeys;  // ParliamentWindowChoices.cs
    }

    /// <summary>The ID of the function shown.</summary>
    public string FunctionId
    {
        get { return functionId; }
    }

    /// <summary>The seats painted now (tests read them).</summary>
    public ParliamentCanvas Canvas
    {
        get { return canvas; }
    }

    /// <summary>The legend's lines in words, such as "Sun Church: 3" (tests read them).</summary>
    public List<string> LegendLines
    {
        get
        {
            List<string> lines = new List<string>();
            foreach (Control line in legend.Children)
            {
                if (line.Tag is string words)
                {
                    lines.Add(words);
                }
            }

            return lines;
        }
    }

    /// <summary>The line above the seats, such as "8 of 10 seats filled, at 1100".</summary>
    public string SummaryText
    {
        get { return summary.Text ?? ""; }
    }

    /// <summary>Shows another function, as the "Function" list does.</summary>
    /// <param name="id">The function's ID.</param>
    public void ShowFunction(string id)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        functionId = id;
        Refresh();
    }

    // Two lines of choices at the top, the seats and the legend, the pointed seat and Close at the bottom.
    private Control MakeLayout()
    {
        DockPanel content = new DockPanel { Margin = new Thickness(12) };

        DockPanel bottom = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        Button close = new Button { Content = "Close", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (sender, e) => Close();
        DockPanel.SetDock(close, Dock.Right);
        bottom.Children.Add(close);
        bottom.Children.Add(pointedText);
        DockPanel.SetDock(bottom, Dock.Bottom);
        content.Children.Add(bottom);

        StackPanel top = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 10) };
        top.Children.Add(MakeFunctionLine());   // ParliamentWindowChoices.cs
        top.Children.Add(MakeLookLine());       // ParliamentWindowChoices.cs
        DockPanel.SetDock(top, Dock.Top);
        content.Children.Add(top);

        Border legendCard = new Border
        {
            Width = 240,
            Margin = new Thickness(10, 0, 0, 0),
            Padding = new Thickness(12, 10),
            [!Border.BackgroundProperty] = UiColours.Live(UiColours.CardBrush),
            [!Border.BorderBrushProperty] = UiColours.Live(UiColours.CardLineBrush),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = new ScrollViewer { Content = legend },
        };

        DockPanel.SetDock(legendCard, Dock.Right);
        content.Children.Add(legendCard);
        content.Children.Add(canvas);
        return content;
    }

    /// <summary>Reads the map again and shows the function as it is now at the date shown.</summary>
    internal void Refresh()
    {
        CharacterBook book = session.Editor.Characters;
        StateFunction? function = book.FindFunction(functionId);
        FillChoices(book, function);  // ParliamentWindowChoices.cs
        pointedText.Text = "";        // the seats are painted again: no seat is under the mouse any more
        if (function == null)
        {
            Title = "Parliament";
            summary.Text = "This office no longer exists.";
            canvas.Show(ParliamentPicture.Empty, ParliamentLook.Default);
            legend.Children.Clear();
            return;
        }

        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(session.Editor));
        ParliamentPicture picture = ParliamentPicture.Make(book, function, at);
        Title = "Parliament: " + function.ShownName;
        int seats = picture.Seats.Count;
        summary.Text = picture.MemberCount + " of " + seats + (seats == 1 ? " seat" : " seats") + " filled, at " + DateInWords();
        canvas.Show(picture, function.Parliament);
        ShowLegend(picture);
    }

    // The legend: the mode's name, one line per group with its number of seats, then the empty seats.
    private void ShowLegend(ParliamentPicture picture)
    {
        legend.Children.Clear();
        legend.Children.Add(new TextBlock { Text = picture.ModeName, [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        foreach (SeatGroup group in picture.Groups)
        {
            legend.Children.Add(MakeLegendLine(group.Label, group.Colour, group.Members.Count, ParliamentCanvas.ThemeColourOf(false, group.Key == ParliamentPicture.NoValueKey)));
        }

        if (picture.EmptySeats > 0)
        {
            legend.Children.Add(MakeLegendLine("Empty seats", ParliamentPicture.EmptyColour, picture.EmptySeats, UiColours.EmptySeatBrush));
        }

        if (picture.Seats.Count == 0)
        {
            legend.Children.Add(new TextBlock { Text = "No seats.", [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), TextWrapping = TextWrapping.Wrap });
        }
    }

    // One line of the legend. themeColour: the theme's colour instead of the group's, for empty seats and "no value".
    private Control MakeLegendLine(string label, Model.Attributes.MapColour colour, int count, string? themeColour)
    {
        DockPanel line = new DockPanel { Tag = label + ": " + count };
        TextBlock number = new TextBlock { Text = count.ToString(System.Globalization.CultureInfo.CurrentCulture), [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), Margin = new Thickness(8, 0, 0, 0) };
        DockPanel.SetDock(number, Dock.Right);
        line.Children.Add(number);
        Border square = new Border
        {
            Width = 12,
            Height = 12,
            CornerRadius = new CornerRadius(themeColour == UiColours.EmptySeatBrush ? 6 : 2),
            Background = new SolidColorBrush(Color.FromRgb(colour.Red, colour.Green, colour.Blue)),
            [!Border.BorderBrushProperty] = UiColours.Live(UiColours.SwatchLineBrush),
            BorderThickness = new Thickness(0.8),
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (themeColour != null)
        {
            UiColours.Paint(square, Border.BackgroundProperty, themeColour);  // follows a change of theme, as the seats do
        }

        DockPanel.SetDock(square, Dock.Left);
        line.Children.Add(square);
        line.Children.Add(new TextBlock { Text = label, [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), TextWrapping = TextWrapping.Wrap });
        return line;
    }

    // "Anna, Sun Church (click to open her in the Characters window)", or a hint.
    private string SeatInWords(FilledSeat? seat)
    {
        if (seat == null)
        {
            return "";
        }

        if (seat.Member == null)
        {
            return "An empty seat.";
        }

        return session.Editor.Characters.WholeNameOf(seat.Member, functionId) + ", " + seat.Label + "  (click to open this person in the Characters window)";
    }

    // The date shown in words: its label, else its number; "the starting values" without one.
    private string DateInWords()
    {
        HistoryDate? date = session.Editor.Timed.Timeline.Find(session.Editor.ShownDateId);
        if (date == null)
        {
            return "the start";
        }

        return date.Label.Length > 0 ? date.Label : CharacterDate.NumberText(date.Order);
    }
}
