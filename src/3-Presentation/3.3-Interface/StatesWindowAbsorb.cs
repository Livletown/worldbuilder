// StatesWindowAbsorb.cs (subset 3.3 Interface)
//
// WHAT: the part of the States window ("partial class") for ABSORBING and
// RELEASING states (the project owner's characters-and-states spec, 2.3):
//   - "Absorb [state] at [date], which then [ends / becomes a (kind)]
//     [Absorb]": the selected state takes in the chosen one
//     (AbsorbStateCommand);
//   - "Release this state at [date]": the dates at which the selected
//     state lost states or provinces before then are offered (the latest
//     first, usually its absorption); for the one chosen, the states it
//     lost are listed, ALL TICKED (the spec: the user unticks those that
//     stay with the absorber), with a tick box for its lost provinces and
//     cities; "Release" runs ReleaseStateCommand.
// The release list is worked out again whenever a date box changes, so
// it always shows what the button will do. Boxes the user unticked stay
// unticked when the window is rebuilt (for example after a refusal), so
// a second click never gives back what the user meant to leave.
// Absorbing needs a date (never "the start", see StateAbsorption.cs) and
// starts with no state chosen, so one stray click absorbs nothing.
//
// WHY IN THE STATES WINDOW: that is where links are changed already; an
// absorption is many link changes at once.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The absorb and release part of the States window (see the file header).</summary>
public sealed partial class StatesWindow
{
    // The lost states the user unticked in the release list (see the file header).
    private readonly HashSet<string> releaseUnticked = new HashSet<string>(System.StringComparer.Ordinal);

    private Control MakeAbsorbArea(AttributeDefinition attribute, PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(new TextBlock { Text = "Absorb and release:", FontWeight = FontWeight.SemiBold });
        area.Children.Add(MakeAbsorbRow(attribute, state));
        area.Children.Add(MakeReleaseRow(attribute, state));
        return area;
    }

    // "Absorb [state] at [date], which then [ends / becomes a kind] [Absorb]".
    private Control MakeAbsorbRow(AttributeDefinition attribute, PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(new TextBlock
        {
            Text = "Absorb another state: the states under it come under " + Named(state) + ".",
            Opacity = 0.8,
            TextWrapping = TextWrapping.Wrap,
        });

        Timeline timeline = session.Editor.Timed.Timeline;
        if (timeline.Dates.Count == 0)
        {
            area.Children.Add(new TextBlock { Text = "Add dates to the history first: an absorption happens at a date.", TextWrapping = TextWrapping.Wrap, Opacity = 0.8 });
            return area;
        }

        List<string> otherNames = new List<string> { "(choose a state)" };
        List<string?> otherIds = new List<string?> { null };
        foreach (GroupRow row in StateListing.Arrange(StateListing.RowsOf(attribute), "", GroupOrder.NameAToZ))
        {
            if (row.Id != state.Id)
            {
                otherNames.Add(GroupListing.ShortLabel(row));
                otherIds.Add(row.Id);
            }
        }

        ComboBox absorbedBox = new ComboBox { ItemsSource = otherNames, SelectedIndex = 0, MinWidth = 200 };
        (ComboBox dateBox, List<string> dateIds) = MakeDatesOnlyBox(timeline);

        // "ends" first (the spec's default reading), then "becomes a <kind>".
        List<string> fates = new List<string> { "ends: its provinces come here" };
        foreach (LinkKind kind in attribute.LinkKinds)
        {
            fates.Add("becomes a " + (kind.Name.Length > 0 ? kind.Name : "(no name)") + " of " + Named(state));
        }

        ComboBox fateBox = new ComboBox { ItemsSource = fates, SelectedIndex = 0, MinWidth = 200 };
        Button absorb = new Button { Content = "Absorb" };
        ToolTip.SetTip(absorb, "From the date chosen on; earlier dates keep the old situation. A state that ends comes back where the history already gives it something later (a link, provinces). Ctrl+Z takes it back.");
        absorb.Click += (sender, e) =>
        {
            string? absorbedId = absorbedBox.SelectedIndex < 0 ? null : otherIds[absorbedBox.SelectedIndex];
            if (absorbedId == null)
            {
                ShowProblem("Choose the state to absorb.");
                return;
            }

            string? keptKindId = fateBox.SelectedIndex <= 0 ? null : attribute.LinkKinds[fateBox.SelectedIndex - 1].Id;
            Run(new AbsorbStateCommand(attributeId, state.Id, absorbedId, dateIds[dateBox.SelectedIndex], keptKindId));
        };

        area.Children.Add(Pair("Absorb", absorbedBox));
        area.Children.Add(Pair("at", dateBox));
        area.Children.Add(Pair("which", fateBox));
        area.Children.Add(absorb);
        return area;
    }

    // "Release this state at [date]", then what it gets back (worked out again on each change).
    private Control MakeReleaseRow(AttributeDefinition attribute, PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 4, Margin = new Avalonia.Thickness(0, 6, 0, 0) };
        Timeline timeline = session.Editor.Timed.Timeline;
        if (timeline.Dates.Count == 0)
        {
            area.Children.Add(new TextBlock { Text = "Release: add dates to the history first (a release comes after an absorption).", TextWrapping = TextWrapping.Wrap, Opacity = 0.8 });
            return area;
        }

        (ComboBox releaseBox, List<string> dateIds) = MakeDatesOnlyBox(timeline);
        StackPanel offer = new StackPanel { Spacing = 4 };
        releaseBox.SelectionChanged += (sender, e) => FillReleaseOffer(offer, attribute, state, dateIds[releaseBox.SelectedIndex]);
        area.Children.Add(new TextBlock { Text = "Release " + Named(state) + ": it becomes independent and gets back what it lost.", Opacity = 0.8, TextWrapping = TextWrapping.Wrap });
        area.Children.Add(Pair("at", releaseBox));
        area.Children.Add(offer);
        FillReleaseOffer(offer, attribute, state, dateIds[releaseBox.SelectedIndex]);
        return area;
    }

    // The absorption date to undo, the states and provinces offered back (all ticked), and the button.
    private void FillReleaseOffer(StackPanel offer, AttributeDefinition attribute, PoliticalState state, string releaseDateId)
    {
        offer.Children.Clear();
        TimedAttributes history = session.Editor.Timed;
        List<HistoryDate> lossDates = StateLosses.LossDates(history, attributeId, state.Id, releaseDateId);
        if (lossDates.Count == 0)
        {
            offer.Children.Add(new TextBlock { Text = "It lost no state or province before that date: releasing only makes it independent.", TextWrapping = TextWrapping.Wrap, Opacity = 0.8 });
            offer.Children.Add(MakeReleaseButton(state.Id, releaseDateId, null, new List<CheckBox>(), new List<string>(), null));
            return;
        }

        List<string> lossNames = lossDates.ConvertAll(date => date.Label);
        ComboBox lossBox = new ComboBox { ItemsSource = lossNames, SelectedIndex = 0, MinWidth = 140 };
        StackPanel lost = new StackPanel { Spacing = 2 };
        lossBox.SelectionChanged += (sender, e) => FillLosses(lost, attribute, state.Id, releaseDateId, lossDates[lossBox.SelectedIndex].Id);
        offer.Children.Add(Pair("lost at", lossBox));
        offer.Children.Add(lost);
        FillLosses(lost, attribute, state.Id, releaseDateId, lossDates[0].Id);
    }

    private void FillLosses(StackPanel lost, AttributeDefinition attribute, string stateId, string releaseDateId, string lossDateId)
    {
        lost.Children.Clear();
        StateLossesAt losses = StateLosses.Find(session.Editor.Timed, attributeId, stateId, lossDateId, releaseDateId);
        List<CheckBox> ticks = new List<CheckBox>();
        List<string> tickIds = new List<string>();
        foreach (LostSubstate substate in losses.Substates)
        {
            string where = substate.ReceiverId == null ? "independent now" : "now under " + Named(attribute.FindState(substate.ReceiverId));
            string lostId = substate.StateId;
            CheckBox tick = new CheckBox { Content = Named(attribute.FindState(lostId)) + " (" + where + ")", IsChecked = !releaseUnticked.Contains(lostId) };
            tick.IsCheckedChanged += (sender, e) =>
            {
                if (tick.IsChecked == true)
                {
                    releaseUnticked.Remove(lostId);
                }
                else
                {
                    releaseUnticked.Add(lostId);
                }
            };
            ticks.Add(tick);
            tickIds.Add(substate.StateId);
            lost.Children.Add(tick);
        }

        CheckBox? items = null;
        if (losses.ItemIds.Count > 0)
        {
            List<string> holders = new List<string>();
            foreach (string holderId in losses.HolderIds)
            {
                holders.Add(Named(attribute.FindState(holderId)));
            }

            items = new CheckBox
            {
                Content = "Give back its " + losses.ItemIds.Count + " provinces and cities lost then (held now by " + string.Join(", ", holders) + ")",
                IsChecked = true,
            };
            lost.Children.Add(items);
        }

        if (ticks.Count == 0 && items == null)
        {
            lost.Children.Add(new TextBlock { Text = "What it lost then has moved on since: releasing only makes it independent.", TextWrapping = TextWrapping.Wrap, Opacity = 0.8 });
        }

        lost.Children.Add(MakeReleaseButton(stateId, releaseDateId, lossDateId, ticks, tickIds, items));
    }

    private Button MakeReleaseButton(string stateId, string releaseDateId, string? lossDateId, List<CheckBox> ticks, List<string> tickIds, CheckBox? items)
    {
        Button release = new Button { Content = "Release" };
        ToolTip.SetTip(release, "Unticked states and provinces stay where they are. Ctrl+Z takes it back.");
        release.Click += (sender, e) =>
        {
            List<string> chosen = new List<string>();
            for (int i = 0; i < ticks.Count; i++)
            {
                if (ticks[i].IsChecked == true)
                {
                    chosen.Add(tickIds[i]);
                }
            }

            Run(new ReleaseStateCommand(attributeId, stateId, releaseDateId, lossDateId, chosen, items?.IsChecked == true));
        };
        return release;
    }

    // The history's dates (no "the start"); the date shown is picked, else the last date.
    private (ComboBox Box, List<string> Ids) MakeDatesOnlyBox(Timeline timeline)
    {
        List<string> dateNames = new List<string>();
        List<string> dateIds = new List<string>();
        foreach (HistoryDate date in timeline.Dates)
        {
            dateNames.Add(date.Label);
            dateIds.Add(date.Id);
        }

        int shown = session.Editor.ShownDateId == null ? -1 : dateIds.IndexOf(session.Editor.ShownDateId);
        ComboBox box = new ComboBox { ItemsSource = dateNames, SelectedIndex = shown >= 0 ? shown : dateIds.Count - 1, MinWidth = 140 };
        return (box, dateIds);
    }

    private static string Named(PoliticalState? state)
    {
        return state == null ? "(a removed state)" : state.Name.Length > 0 ? state.Name : "(no name)";
    }
}
