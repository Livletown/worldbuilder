// AttributePanelSpan.cs (subset 3.3 Interface)
//
// WHAT: the fourth part of the attribute panel ("partial class"): the
// button "Set a value over dates..." under the selected provinces' values
// (step 10). It opens SpanDialog.cs, then runs ValueOverSpanCommand (one
// undo step) on the provinces that were selected when the button was made.
// Example: select 40 provinces, pick "Owner = Realm of Ash, from Year 1066
// until Year 1204": they belong to the Realm of Ash for that span only.
//
// WHY ONLY WITH DATES: a span runs from one date to another; a map with no
// date has nothing to choose, so the panel says to add dates first.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "Set a value over dates" part of the attribute panel (see the file header).</summary>
public sealed partial class AttributePanel
{
    /// <summary>
    /// Gives the selected provinces one value from a date until another, as one undoable command
    /// (changes already planned in between are replaced).
    /// </summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="value">The value, or null for none.</param>
    /// <param name="fromDateId">The first date's ID.</param>
    /// <param name="untilDateId">The end date's ID (the old values come back there), or null for no end.</param>
    /// <returns>What happened, or null when nothing is selected.</returns>
    public CommandResult? SetValueOverSpanForSelection(string attributeId, AttributeValue? value, string fromDateId,
        string? untilDateId)
    {
        if (session == null || session.Selection.Selected.Count == 0)
        {
            return null;
        }

        return RunSpan(new List<string>(session.Selection.Selected), new SpanDialogResult(attributeId, value, fromDateId, untilDateId));
    }

    private Control MakeSpanArea(List<string> selected)
    {
        StackPanel area = new StackPanel { Spacing = 4, Margin = new Avalonia.Thickness(0, 8, 0, 0) };
        bool hasDates = session!.Editor.Timed.Timeline.Dates.Count > 0;
        bool hasAttribute = SpanDraft.Attributes(session.Editor.Timed.Starting).Count > 0;
        Button button = new Button { Content = "Set a value over dates...", IsEnabled = hasDates && hasAttribute };
        button.Click += async (sender, e) => await AskSpanAsync(selected);
        area.Children.Add(button);
        if (!hasDates || !hasAttribute)
        {
            area.Children.Add(new TextBlock
            {
                Text = !hasDates
                    ? "Add dates first (New date...): a value can then hold from one date until another."
                    : "Group families cannot be set over dates. Create a category, number, text or yes/no attribute to use this.",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.7,
            });
        }

        return area;
    }

    private async System.Threading.Tasks.Task AskSpanAsync(List<string> selected)
    {
        if (session == null || TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        SpanDialogResult? chosen = await SpanDialog.AskAsync(owner, session.Editor.Timed, selected, session.Editor.ShownDateId);
        if (chosen != null)
        {
            RunSpan(selected, chosen);
        }
    }

    private CommandResult? RunSpan(List<string> provinceIds, SpanDialogResult chosen)
    {
        if (session == null)
        {
            return null;
        }

        // Only provinces that still exist (a change may have removed one
        // while the window was open).
        List<string> existing = new List<string>();
        foreach (string provinceId in provinceIds)
        {
            if (session.Editor.Map.HasProvince(provinceId))
            {
                existing.Add(provinceId);
            }
        }

        if (existing.Count == 0)
        {
            StatusMessage?.Invoke(this, "Set value over dates: the selected provinces no longer exist.");
            return null;
        }

        // The editor's change notice refreshes the panel (OnMapOrSelectionChanged).
        ValueOverSpanCommand command = new ValueOverSpanCommand(chosen.AttributeId, existing, chosen.Value,
            chosen.FromDateId, chosen.UntilDateId);
        CommandResult result = session.Editor.Execute(command);
        StatusMessage?.Invoke(this, result.WasDone
            ? command.Name + ": done (Ctrl+Z to undo)."
            : command.Name + ": " + result.RefusalReason);
        return result;
    }
}
