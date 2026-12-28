// ThroneEventRowLines.cs (subset 3.3 Interface)
//
// WHAT: another part of the ThroneEventRow class ("partial class"): which lines of an
// event are shown. Only the questions that its kind and the answers already given ask for.
// And what a row must be told by its window (EventHelp).

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.ThroneHistories;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What an event cannot know by itself: it depends on the throne, on the other events and on the election simulator.</summary>
/// <param name="Votes">Gives the countries of the election simulator, and the throne.</param>
/// <param name="Usual">Gives the usual answers for a kind of event in a year.</param>
/// <param name="Lines">Gives the lines that an event can bring to the throne.</param>
internal sealed record EventHelp(Func<(ThroneVotes Votes, string OfficeId)> Votes, Func<ThroneEventKind, double, ThroneEvent> Usual,
    Func<ThroneEvent, IReadOnlyList<LineChoice>> Lines);

/// <summary>The lines of an event (see the file header).</summary>
internal sealed partial class ThroneEventRow
{
    private void ShowWhatApplies()
    {
        if (filling)
        {
            return;
        }

        ThroneEvent one = Event;
        bool noThrone = one.Kind == ThroneEventKind.NoThrone;
        takerLine.IsVisible = taker.HasChoice && !double.IsInfinity(one.TakenFrom);
        takerLabel.Text = noThrone ? "Who rules then" : "Who takes the throne";
        vote.IsVisible = one.Taker == ThroneTaker.ElectionWinner;
        ageLine.IsVisible = one.Kind == ThroneEventKind.ChildRuler;
        reasonLine.IsVisible = noThrone;
        reasonNameBox.IsVisible = one.Reason == NoThroneReason.Other;
        emptyLine.IsVisible = MayBeEmpty(one.Kind);
        emptyLabel.Text = noThrone ? "The throne is back in" : "Somebody rules again in";
        emptyBox.PlaceholderText = noThrone ? "never" : "Year";
        rulerLine.IsVisible = noThrone || one.Kind == ThroneEventKind.Coup;
        fateLine.IsVisible = one.MayLeaveClaims && (lawKeepsFamily || !noThrone);  // without a family, nobody claims it
        rulersFateLine.IsVisible = one.MayLeaveClaims && one.Fate == LawfulFate.Returns;
        fateYearPart.IsVisible = one.Fate is not (LawfulFate.Accepts or LawfulFate.GoesOn);
        fateYearBox.PlaceholderText = one.Fate == LawfulFate.DiesOut ? "any year" : "Year";
        ToolTip.SetTip(kindBox, EventWords.Meaning(one.Kind));
    }

    // The kinds that leave the throne empty for some years.
    private static bool MayBeEmpty(ThroneEventKind kind)
    {
        return kind is ThroneEventKind.Interregnum or ThroneEventKind.NoThrone;
    }

    private static StackPanel Line(string label, params Control[] controls)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, Width = ThroneVotePart.LabelWidth, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        line.Children.AddRange(controls);
        return line;
    }
}
