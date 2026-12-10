// TimelineItemDialog.cs (subset 3.3 Interface)
//
// WHAT: the form of a period or an event of the timeline (0.47.0):
//   Period:            Name, From, To, Row (main band or rows 1-4 under it), Colour, Text
//   Event at a date:   Title, Date, Colour, Text
//   Event over a span: Title, From, To, Colour, Text
// Dates are typed d/m/y, m/y or a year alone (the project owner's
// "event at d/m/y (or m/y or y)"). OK checks the fields (TimelineDraft.cs);
// an existing period or event also gets a "Delete" button.
//
// WHY BUILT IN CODE (no .axaml file): a few boxes and buttons, like
// DateDialog.cs. It blocks the main window while open (a question window,
// ToolWindows.AskAsync).

using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the form gives back.</summary>
public enum TimelineFormAnswer
{
    /// <summary>Closed without a change.</summary>
    Cancel,

    /// <summary>OK: the draft is checked and ready.</summary>
    Save,

    /// <summary>Delete: the period or event is to be removed.</summary>
    Delete,
}

/// <summary>The form of a period or an event (see the file header).</summary>
public sealed class TimelineItemDialog : Window
{
    private readonly TimelineDraft draft;
    private readonly System.Func<TimelineDraft, string?> check;
    private readonly TextBlock problemText = new TextBlock { Classes = { "problem" }, TextWrapping = TextWrapping.Wrap };

    private TimelineItemDialog(TimelineDraft draft, bool existing, System.Func<TimelineDraft, string?> check)
    {
        this.draft = draft;
        this.check = check;
        Title = TitleOf(draft.Kind, existing);
        Width = 460;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 8 };
        bool period = draft.Kind == TimelineFormKind.Period;
        content.Children.Add(Row(period ? "Name:" : "Title:", Box(draft.Name, text => draft.Name = text, "")));
        string startLabel = draft.Kind == TimelineFormKind.EventAt ? "Date:" : "From:";
        content.Children.Add(Row(startLabel, Box(draft.StartText, text => draft.StartText = text, "day/month/year, month/year or year")));
        if (draft.HasEnd)
        {
            content.Children.Add(Row("To:", Box(draft.EndText, text => draft.EndText = text, "day/month/year, month/year or year")));
        }

        if (period)
        {
            content.Children.Add(Row("Row:", MakeRowChooser()));
        }

        content.Children.Add(Row("Colour:", AttributeDialog.MakeColourEditor(draft.ColourText, text => draft.ColourText = text)));
        TextBox textBox = new TextBox { Text = draft.Text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 70 };
        textBox.TextChanged += (sender, e) => draft.Text = textBox.Text ?? "";
        content.Children.Add(new TextBlock { Text = period ? "Text written in the band (optional):" : "Text (optional):" });
        content.Children.Add(textBox);
        content.Children.Add(problemText);
        content.Children.Add(MakeButtons(existing));
        Content = content;
    }

    /// <summary>
    /// Shows the form and waits for OK, Delete or Cancel.
    /// Example: <c>await TimelineItemDialog.AskAsync(window, draft, false, d => d.CheckEvent(id, ExtraFields.None, out _))</c>.
    /// </summary>
    /// <param name="owner">The main window.</param>
    /// <param name="draft">The fields to start with; changed by the typing.</param>
    /// <param name="existing">True to change an existing period or event (adds "Delete").</param>
    /// <param name="check">Checks the draft on OK: null when it is right, else the problem shown.</param>
    /// <returns>The answer.</returns>
    public static async Task<TimelineFormAnswer> AskAsync(Window owner, TimelineDraft draft, bool existing, System.Func<TimelineDraft, string?> check)
    {
        TimelineItemDialog dialog = new TimelineItemDialog(draft, existing, check);
        return await ToolWindows.AskAsync<TimelineFormAnswer>(dialog, owner);
    }

    /// <summary>The form's title.</summary>
    /// <param name="kind">What is made or changed.</param>
    /// <param name="existing">True for a change.</param>
    /// <returns>For example "New event at a date".</returns>
    public static string TitleOf(TimelineFormKind kind, bool existing)
    {
        string what = kind switch
        {
            TimelineFormKind.Period => "period",
            TimelineFormKind.EventAt => "event at a date",
            _ => "event from a date to a date",
        };
        return (existing ? "Change " : "New ") + what;
    }

    private Control MakeRowChooser()
    {
        ComboBox rows = new ComboBox { Width = 220 };
        rows.Items.Add("Main band (row 0)");
        for (int row = 1; row <= Worldbuilder.Model.Chronicle.TimelinePeriod.MaxRow; row++)
        {
            rows.Items.Add("Under it, row " + row);
        }

        rows.SelectedIndex = draft.Row;
        rows.SelectionChanged += (sender, e) => draft.Row = rows.SelectedIndex < 0 ? 0 : rows.SelectedIndex;
        ToolTip.SetTip(rows, "Sub-periods go in the rows under the main band, like the reigns inside an era");
        return rows;
    }

    private Control MakeButtons(bool existing)
    {
        DockPanel row = new DockPanel();
        if (existing)
        {
            Button delete = new Button { Content = "Delete" };
            delete.Click += (sender, e) => Close(TimelineFormAnswer.Delete);
            DockPanel.SetDock(delete, Dock.Left);
            row.Children.Add(delete);
        }

        StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        Button ok = new Button { Content = "OK", IsDefault = true };
        ok.Click += (sender, e) => TryClose();
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close(TimelineFormAnswer.Cancel);
        right.Children.Add(ok);
        right.Children.Add(cancel);
        row.Children.Add(right);
        return row;
    }

    private void TryClose()
    {
        string? problem = check(draft);
        if (problem != null)
        {
            problemText.Text = problem;
            return;
        }

        Close(TimelineFormAnswer.Save);
    }

    private static TextBox Box(string text, System.Action<string> changed, string hint)
    {
        TextBox box = new TextBox { Text = text, PlaceholderText = hint, Width = 300 };
        box.TextChanged += (sender, e) => changed(box.Text ?? "");
        return box;
    }

    private static Control Row(string label, Control field)
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        row.Children.Add(new TextBlock { Text = label, Width = 70, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(field);
        return row;
    }
}
