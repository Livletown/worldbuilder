// SpanDialog.cs (subset 3.3 Interface)
//
// WHAT: the window "Set a value over dates" (step 10): for the provinces
// selected, pick an attribute, a value, a first date and an end date (or
// no end). A sentence under the boxes says what will happen, including how
// many changes already planned in between will be replaced. OK closes and
// gives the choice back; the attribute panel then runs the command
// (ValueOverSpanCommand, one undo step).
//
// WHY BUILT IN CODE (no .axaml file): a few lists and two buttons, like
// DateDialog.cs. The rules (which attributes, which end dates, the
// sentence) are in SpanDraft.cs, where tests can reach them.

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// Asks for an attribute, a value and two dates (see the file header).
/// Example: <c>SpanDialogResult? chosen = await SpanDialog.AskAsync(window, history, selected, "dt-1066");</c>.
/// </summary>
public sealed class SpanDialog : Window
{
    private readonly TimedAttributes history;
    private readonly List<string> provinceIds;
    private readonly List<AttributeDefinition> attributes;
    private readonly ComboBox attributeBox = new ComboBox { MinWidth = 260 };
    private readonly ComboBox pickedValueBox = new ComboBox { MinWidth = 260 };
    private readonly TextBox typedValueBox = new TextBox { PlaceholderText = "(empty: no value)" };
    private readonly ComboBox fromBox = new ComboBox { MinWidth = 260 };
    private readonly ComboBox untilBox = new ComboBox { MinWidth = 260 };
    private readonly TextBlock summaryText = new TextBlock { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock problemText = new TextBlock { Foreground = Brushes.DarkRed, TextWrapping = TextWrapping.Wrap };
    private List<KeyValuePair<string, AttributeValue?>> pickedValues = new List<KeyValuePair<string, AttributeValue?>>();
    private List<HistoryDate> endDates = new List<HistoryDate>();
    private bool filling;

    // Internal (not private) so tests can make the window without showing it.
    internal SpanDialog(TimedAttributes history, List<string> provinceIds, string? shownDateId)
    {
        this.history = history;
        this.provinceIds = provinceIds;
        attributes = SpanDraft.Attributes(history.Starting);
        Title = "Set a value over dates";
        Width = 460;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        List<string> attributeNames = new List<string>();
        foreach (AttributeDefinition attribute in attributes)
        {
            attributeNames.Add(attribute.Name.Length > 0 ? attribute.Name : "(no name)");
        }

        List<string> dateNames = new List<string>();
        foreach (HistoryDate date in history.Timeline.Dates)
        {
            dateNames.Add(DateDraft.Describe(date));
        }

        // The lists' reactions are connected only below, so filling them
        // here runs nothing.
        attributeBox.ItemsSource = attributeNames;
        attributeBox.SelectedIndex = attributeNames.Count > 0 ? 0 : -1;
        fromBox.ItemsSource = dateNames;
        fromBox.SelectedIndex = dateNames.Count > 0 ? System.Math.Max(0, history.Timeline.IndexOf(shownDateId)) : -1;
        FillValues();
        FillEndDates();

        attributeBox.SelectionChanged += (sender, e) => { FillValues(); Refresh(); };
        pickedValueBox.SelectionChanged += (sender, e) => Refresh();
        typedValueBox.TextChanged += (sender, e) => Refresh();
        fromBox.SelectionChanged += (sender, e) => { FillEndDates(); Refresh(); };
        untilBox.SelectionChanged += (sender, e) => Refresh();
        Content = MakeContent();
        Refresh();
    }

    /// <summary>Shows the window and waits for OK or Cancel.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="history">The attributes with their history (at least one date and one attribute that fits).</param>
    /// <param name="provinceIds">The selected provinces.</param>
    /// <param name="shownDateId">The date shown, offered as the first date (null: the first date).</param>
    /// <returns>The choice after OK, or null after Cancel (or when there is no date or no attribute to choose).</returns>
    public static async Task<SpanDialogResult?> AskAsync(Window owner, TimedAttributes history, IEnumerable<string> provinceIds,
        string? shownDateId)
    {
        if (history.Timeline.Dates.Count == 0 || SpanDraft.Attributes(history.Starting).Count == 0)
        {
            return null;
        }

        SpanDialog dialog = new SpanDialog(history, new List<string>(provinceIds), shownDateId);
        return await ToolWindows.AskAsync<SpanDialogResult?>(dialog, owner);
    }

    /// <summary>The sentence shown under the boxes (for tests).</summary>
    internal string SummaryShown
    {
        get { return summaryText.Text ?? ""; }
    }

    /// <summary>What OK would give back now, or null when the value is wrong (for tests).</summary>
    /// <returns>The choice, or null.</returns>
    internal SpanDialogResult? ChoiceNow()
    {
        return Read();
    }

    private Control MakeContent()
    {
        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 8 };
        content.Children.Add(new TextBlock { Text = "Attribute:" });
        content.Children.Add(attributeBox);
        content.Children.Add(new TextBlock { Text = "Value:" });
        content.Children.Add(pickedValueBox);
        content.Children.Add(typedValueBox);
        content.Children.Add(new TextBlock { Text = "From the date:" });
        content.Children.Add(fromBox);
        content.Children.Add(new TextBlock { Text = "Until the date (from it on, the old values come back):", TextWrapping = TextWrapping.Wrap });
        content.Children.Add(untilBox);
        content.Children.Add(summaryText);
        content.Children.Add(problemText);
        Button ok = new Button { Content = "OK", IsDefault = true };
        ok.Click += (sender, e) => TryClose();
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close(null);
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(ok);
        row.Children.Add(cancel);
        content.Children.Add(row);
        return content;
    }

    // The value editor follows the attribute: a list or a box.
    private void FillValues()
    {
        if (!HasChoices())
        {
            return;
        }

        AttributeDefinition attribute = attributes[attributeBox.SelectedIndex];
        bool picked = ValueChoices.IsPicked(attribute);
        pickedValueBox.IsVisible = picked;
        typedValueBox.IsVisible = !picked;
        pickedValues = picked ? ValueChoices.PickedValues(attribute) : new List<KeyValuePair<string, AttributeValue?>>();
        List<string> names = new List<string>();
        foreach (KeyValuePair<string, AttributeValue?> entry in pickedValues)
        {
            names.Add(entry.Key);
        }

        filling = true;
        pickedValueBox.ItemsSource = names;
        pickedValueBox.SelectedIndex = names.Count > 1 ? 1 : 0;
        filling = false;
    }

    // The end-date list follows the first date: "no end", then the later dates.
    private void FillEndDates()
    {
        if (!HasChoices())
        {
            return;
        }

        HistoryDate from = history.Timeline.Dates[fromBox.SelectedIndex];
        endDates = SpanDraft.EndDates(history.Timeline, from.Id);
        List<string> names = new List<string> { SpanDraft.NoEndName };
        foreach (HistoryDate date in endDates)
        {
            names.Add(DateDraft.Describe(date));
        }

        filling = true;
        untilBox.ItemsSource = names;
        untilBox.SelectedIndex = endDates.Count > 0 ? 1 : 0;
        filling = false;
    }

    // Reads the boxes; null (and a message) when the value is wrong.
    private SpanDialogResult? Read()
    {
        if (!HasChoices())
        {
            return null;
        }

        AttributeDefinition attribute = attributes[attributeBox.SelectedIndex];
        AttributeValue? value = null;
        if (ValueChoices.IsPicked(attribute))
        {
            value = pickedValues[System.Math.Max(0, pickedValueBox.SelectedIndex)].Value;
        }
        else
        {
            string? problem = ValueChoices.ReadTyped(attribute, typedValueBox.Text ?? "", out value);
            problemText.Text = problem ?? "";
            if (problem != null)
            {
                return null;
            }
        }

        string fromId = history.Timeline.Dates[fromBox.SelectedIndex].Id;
        string? untilId = untilBox.SelectedIndex >= 1 ? endDates[untilBox.SelectedIndex - 1].Id : null;
        return new SpanDialogResult(attribute.Id, value, fromId, untilId);
    }

    // False when there is no attribute or no date to pick (AskAsync never
    // opens the window then; this keeps the window safe if it is made anyway).
    private bool HasChoices()
    {
        return attributeBox.SelectedIndex >= 0 && fromBox.SelectedIndex >= 0;
    }

    private void Refresh()
    {
        if (filling)
        {
            return;
        }

        problemText.Text = "";
        SpanDialogResult? chosen = Read();
        summaryText.Text = chosen == null
            ? ""
            : SpanDraft.Summary(history, attributes[attributeBox.SelectedIndex], provinceIds, chosen.Value,
                chosen.FromDateId, chosen.UntilDateId);
    }

    private void TryClose()
    {
        SpanDialogResult? chosen = Read();
        if (chosen != null)
        {
            Close(chosen);
        }
    }
}

/// <summary>What the "Set a value over dates" window gives back after OK.</summary>
/// <param name="AttributeId">The attribute's ID.</param>
/// <param name="Value">The value, or null for none.</param>
/// <param name="FromDateId">The first date's ID.</param>
/// <param name="UntilDateId">The end date's ID, or null for no end.</param>
public sealed record SpanDialogResult(string AttributeId, AttributeValue? Value, string FromDateId, string? UntilDateId);
