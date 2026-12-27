// DateFilterLine.cs (subset 3.3 Interface)
//
// WHAT: the date line of the lists' filter (ObjectFilterPanel.cs), for
// example "Alive [at any time v]" for characters. The list offers:
//   - at any time: no limit;
//   - at the date shown: follows the date of the main window;
//   - at a number...: a box appears, to type any number (a year);
//   - then each date of the map ("Year 1066"), in order.
// What the date means for each kind of object is in FilterSubjects.cs.
//
// WHY BOTH NUMBERS AND THE MAP'S DATES: births and deaths are numbers, and
// most of them fall between the map's dates; but a date's label ("The Long
// Winter") does not tell its number, so it can be picked by name too.
//
// WHEN THE NUMBER CANNOT BE USED (nothing typed yet, a typing mistake, the
// starting values shown instead of a date), everything is kept, and a
// sentence beside the list says so.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Chooses the date the listed objects must fit (see the file header).</summary>
public sealed class DateFilterLine : UserControl
{
    // The first three lines of the list; the map's dates follow.
    private const int AnyTimeIndex = 0;
    private const int DateShownIndex = 1;
    private const int TypedIndex = 2;

    private readonly MapEditor editor;
    private readonly ComboBox whenBox = new ComboBox { MinWidth = 150, MaxWidth = 240, IsTextSearchEnabled = true };
    private readonly TextBox numberBox = new TextBox { PlaceholderText = "a year, such as 1066", Width = 150, IsVisible = false };
    private readonly TextBlock problem = new TextBlock { Classes = { "problem" }, VerticalAlignment = VerticalAlignment.Center };
    private List<string> names = new List<string>();
    private List<string> dateIds = new List<string>();  // in the order of the list, after its first three lines
    private bool filling;  // true while the controls are set by code, not by the user

    /// <summary>Creates the line, asking for nothing at first.</summary>
    /// <param name="editor">The open map.</param>
    /// <param name="label">The words before the list, for example "Alive".</param>
    /// <param name="tip">What the date means, shown when the mouse rests on the list.</param>
    public DateFilterLine(MapEditor editor, string label, string tip)
    {
        ArgumentNullException.ThrowIfNull(editor);
        this.editor = editor;
        ToolTip.SetTip(whenBox, tip);
        whenBox.SelectionChanged += (sender, e) => Tell();
        numberBox.TextChanged += (sender, e) => Tell();
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(whenBox);
        line.Children.Add(numberBox);
        line.Children.Add(problem);
        foreach (Control control in line.Children)
        {
            control.Margin = new Thickness(0, 0, 8, 4);
        }

        Content = line;
        Follow();
    }

    /// <summary>Raised when the user changed the choice.</summary>
    public event EventHandler? Changed;

    /// <summary>True when something else than "at any time" is chosen.</summary>
    public bool IsUsed
    {
        get { return whenBox.SelectedIndex > AnyTimeIndex; }
    }

    /// <summary>The number chosen, or null for no limit (see the file header).</summary>
    public double? Number
    {
        get
        {
            int index = whenBox.SelectedIndex;
            if (index <= AnyTimeIndex)
            {
                return null;
            }

            if (index == DateShownIndex)
            {
                return CharactersWindow.ShownNumber(editor);
            }

            if (index == TypedIndex)
            {
                return CharacterDate.TryReadNumber(numberBox.Text ?? "", out double? typed) ? typed : null;
            }

            return editor.Timed.Timeline.Find(dateIds[index - TypedIndex - 1])?.Order;
        }
    }

    /// <summary>Asks for a number, as if the user had typed it. Does not raise <see cref="Changed"/>.</summary>
    /// <param name="number">The number, for example 1066.</param>
    public void AskFor(double number)
    {
        filling = true;
        whenBox.SelectedIndex = TypedIndex;
        numberBox.Text = CharacterDate.NumberText(number);
        filling = false;
        ShowWhatApplies();
    }

    /// <summary>Asks for nothing again. The caller shows the list again.</summary>
    public void Clear()
    {
        filling = true;
        whenBox.SelectedIndex = AnyTimeIndex;
        numberBox.Text = "";
        filling = false;
        ShowWhatApplies();
    }

    /// <summary>Brings the list up to date with the map's dates. A chosen date that was deleted gives "at any time".</summary>
    public void Follow()
    {
        List<string> newNames = new List<string> { "at any time", "at the date shown", "at a number..." };
        List<string> newIds = new List<string>();
        foreach (HistoryDate date in editor.Timed.Timeline.Dates)
        {
            newNames.Add("at " + date.Label);
            newIds.Add(date.Id);
        }

        if (!ObjectFilterPanel.SameTexts(newNames, names) || !ObjectFilterPanel.SameTexts(newIds, dateIds))
        {
            int index = Math.Max(AnyTimeIndex, whenBox.SelectedIndex);
            if (index > TypedIndex)
            {
                int place = newIds.IndexOf(dateIds[index - TypedIndex - 1]);
                index = place < 0 ? AnyTimeIndex : place + TypedIndex + 1;
            }

            names = newNames;
            dateIds = newIds;
            filling = true;
            whenBox.ItemsSource = newNames;
            whenBox.SelectedIndex = index;
            filling = false;
        }

        ShowWhatApplies();
    }

    // Tells the panel that the user changed the choice.
    private void Tell()
    {
        if (!filling)
        {
            ShowWhatApplies();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // The box only for a typed number, and why the choice has no effect, if so.
    private void ShowWhatApplies()
    {
        int index = whenBox.SelectedIndex;
        numberBox.IsVisible = index == TypedIndex;
        problem.Text = "";
        if (index == DateShownIndex && Number == null)
        {
            problem.Text = "No date is shown on the map: this line leaves nothing out.";
        }
        else if (index == TypedIndex && Number == null)
        {
            problem.Text = (numberBox.Text ?? "").Trim().Length == 0 ? "Type a number: this line leaves nothing out until then." : "Not a number: this line leaves nothing out.";
        }

        problem.IsVisible = problem.Text.Length > 0;
    }
}
