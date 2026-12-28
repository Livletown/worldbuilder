// ThroneEventRow.cs (subset 3.3 Interface)
//
// WHAT: one event of a throne in "Generate people":
//   [1120]  [Coup v]                                        [×]
//   Who takes the throne   [A dynasty of the map v] [House Alding]
//   The lawful line        [Claims it, returns v]   in [1160]
//   1120: Osric is overthrown by Harold Alding...
// Only the questions that this kind of event asks are shown (ThroneEvent.TakersOf,
// MayLeaveClaims); who takes the throne is asked by TakerChoice.cs, and a vote by
// ThroneVotePart.cs. The last line says what happened, or in red why it could not.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The boxes of one event (see the file header).</summary>
internal sealed class ThroneEventRow : Border
{
    private static readonly ThroneEventKind[] Kinds = Enum.GetValues<ThroneEventKind>();
    private static readonly NoThroneReason[] Reasons = Enum.GetValues<NoThroneReason>();
    private static readonly string[] RulerWords = { "Dies", "Lives on" };

    private readonly Func<(ThroneVotes Votes, string OfficeId)> votes;
    private readonly TextBox yearBox = new TextBox { PlaceholderText = "Year", Width = 72 };
    private readonly ComboBox kindBox = new ComboBox { Width = 210 };
    private readonly TakerChoice taker;
    private readonly ThroneVotePart vote;
    private readonly TextBox ageBox = new TextBox { PlaceholderText = "Age", Width = 60 };
    private readonly ComboBox reasonBox = new ComboBox { Width = 180, ItemsSource = Array.ConvertAll(Reasons, EventWords.Of) };
    private readonly TextBox reasonNameBox = new TextBox { PlaceholderText = "A name", Width = 140 };
    private readonly TextBox emptyBox = new TextBox { PlaceholderText = "Year", Width = 72 };
    private readonly ComboBox rulerBox = new ComboBox { Width = 180, ItemsSource = RulerWords };
    private readonly ComboBox fateBox = new ComboBox { Width = 180 };
    private readonly TextBox fateYearBox = new TextBox { PlaceholderText = "Year", Width = 72 };
    private readonly StackPanel fateYearPart = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
    private readonly TextBlock outcomeText = new TextBlock { TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly Control takerLine;
    private readonly Control ageLine;
    private readonly Control reasonLine;
    private readonly Control emptyLine;
    private readonly TextBlock emptyLabel;
    private readonly Control rulerLine;
    private readonly Control fateLine;
    private IReadOnlyList<LawfulFate> fates = ThroneEvent.FatesOf(ThroneEventKind.Coup);  // those offered now
    private bool lawKeepsFamily = true;
    private bool filling;

    /// <summary>Creates the row.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="window">The window it is shown in.</param>
    /// <param name="votes">Gives the countries of the election simulator, and the throne.</param>
    /// <param name="one">The event to begin with.</param>
    public ThroneEventRow(EditingSession session, Window window, Func<(ThroneVotes Votes, string OfficeId)> votes, ThroneEvent one)
    {
        this.votes = votes;
        taker = new TakerChoice(session, window, () => Event.TakenFrom);
        vote = new ThroneVotePart(session, window, () => TypedYear.TryRead(yearBox, out double year) ? year : 0);
        fateYearPart.Children.Add(new TextBlock { Text = "in", VerticalAlignment = VerticalAlignment.Center });
        fateYearPart.Children.Add(fateYearBox);
        takerLine = Line("Who takes the throne", taker);
        ageLine = Line("Age of the child", ageBox);
        reasonLine = Line("What comes instead", reasonBox, reasonNameBox);
        StackPanel empty = Line("Somebody rules again in", emptyBox);
        emptyLine = empty;
        emptyLabel = (TextBlock)empty.Children[0];
        rulerLine = Line("The ruler", rulerBox);
        fateLine = Line("The lawful line", fateBox, fateYearPart);

        Button remove = UiIcon.ButtonWith("Close", "Remove this event");
        remove.Click += (sender, e) => RemoveAsked?.Invoke(this, EventArgs.Empty);
        DockPanel first = new DockPanel();
        DockPanel.SetDock(remove, Dock.Right);
        first.Children.Add(remove);
        StackPanel what = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        what.Children.Add(yearBox);
        what.Children.Add(kindBox);
        first.Children.Add(what);
        StackPanel lines = new StackPanel { Spacing = 4 };
        lines.Children.AddRange(new[] { first, takerLine, vote, ageLine, reasonLine, emptyLine, rulerLine, fateLine, outcomeText });

        Classes.Add("eventRow");
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(4);
        Padding = new Thickness(8, 6);
        UiColours.Paint(this, BorderBrushProperty, UiColours.LineBrush);
        Child = lines;
        ShowLaw(new SuccessionLaw());
        Fill(one);
        Listen();
    }

    /// <summary>Raised when a dynasty or a person was chosen in another window (the boxes tell of themselves).</summary>
    public event EventHandler? Changed;

    /// <summary>Raised by the cross.</summary>
    public event EventHandler? RemoveAsked;

    /// <summary>The event as the boxes say. What cannot be read counts as year 0 or age -1: the checks then say which numbers are possible.</summary>
    public ThroneEvent Event
    {
        get
        {
            return new ThroneEvent(KindNow, TypedYear.TryRead(yearBox, out double year) ? year : 0)
            {
                Taker = taker.Taker,
                TakerDynastyId = taker.DynastyId,
                TakerPersonId = taker.PersonId,
                NewDynastyName = taker.NewDynastyName,
                Vote = taker.Taker == ThroneTaker.ElectionWinner ? vote.Vote : null,
                HeirAge = int.TryParse((ageBox.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int age) ? age : -1,
                EmptyUntil = MayBeEmpty(KindNow) ? TypedYear.ReadOptional(emptyBox) : null,
                Reason = Reasons[Math.Max(0, reasonBox.SelectedIndex)],
                ReasonName = reasonNameBox.Text ?? "",
                RulerLives = KindNow is ThroneEventKind.Coup or ThroneEventKind.NoThrone && rulerBox.SelectedIndex == 1,
                Fate = fates[Math.Max(0, fateBox.SelectedIndex)],
                FateYear = TypedYear.ReadOptional(fateYearBox),
            };
        }
    }

    /// <summary>Who takes the throne (for tests).</summary>
    internal TakerChoice Taker
    {
        get { return taker; }
    }

    /// <summary>The boxes of the vote (for tests).</summary>
    internal ThroneVotePart VoteBoxes
    {
        get { return vote; }
    }

    /// <summary>The last line of the row (for tests).</summary>
    internal string OutcomeWords
    {
        get { return outcomeText.Text ?? ""; }
    }

    private ThroneEventKind KindNow
    {
        get { return Kinds[Math.Max(0, kindBox.SelectedIndex)]; }
    }

    /// <summary>Names the kinds by the law: where women come first, it is a son who inherits against the custom.</summary>
    /// <param name="law">The law.</param>
    public void ShowLaw(SuccessionLaw law)
    {
        lawKeepsFamily = law.StaysInFamily;
        ShowWhatApplies();
        List<string> names = new List<string>();
        foreach (ThroneEventKind kind in Kinds)
        {
            names.Add(EventWords.Of(kind, law));
        }

        if (kindBox.ItemsSource is List<string> before && ObjectFilterPanel.SameTexts(before, names))
        {
            return;
        }

        bool fillingBefore = filling;
        filling = true;
        int chosen = kindBox.SelectedIndex;
        kindBox.ItemsSource = names;
        kindBox.SelectedIndex = chosen;
        filling = fillingBefore;
    }

    /// <summary>Writes the last line of the row.</summary>
    /// <param name="words">What happened, or why it could not; "" for nothing yet.</param>
    /// <param name="worked">False to write it as a problem.</param>
    public void ShowOutcome(string words, bool worked)
    {
        outcomeText.Text = words;
        outcomeText.IsVisible = words.Length > 0;
        outcomeText.Classes.Set("problem", !worked);
    }

    /// <summary>Puts the keyboard in the year.</summary>
    public void FocusYear()
    {
        yearBox.Focus();
        yearBox.SelectAll();
    }

    /// <summary>Writes the shares of the parties, for an election by a vote.</summary>
    /// <param name="result">The result, or null to take the numbers away.</param>
    public void ShowVote(VoteResult? result)
    {
        vote.ShowResult(result);
    }

    /// <summary>Reads again what comes from the map: names, and the countries of the election simulator.</summary>
    public void Follow()
    {
        taker.Follow();
        (ThroneVotes now, string officeId) = votes();
        vote.Fill(now, vote.Vote ?? now.Usual(officeId));
    }

    private void Fill(ThroneEvent one)
    {
        filling = true;
        TypedYear.Write(yearBox, one.Year);
        kindBox.SelectedIndex = Array.IndexOf(Kinds, one.Kind);
        taker.Offer(ThroneEvent.TakersOf(one.Kind), one.Taker, one.TakerDynastyId, one.TakerPersonId, one.NewDynastyName);
        ageBox.Text = one.HeirAge.ToString(CultureInfo.InvariantCulture);
        reasonBox.SelectedIndex = Array.IndexOf(Reasons, one.Reason);
        reasonNameBox.Text = one.ReasonName;
        TypedYear.Write(emptyBox, one.EmptyUntil);
        rulerBox.SelectedIndex = one.RulerLives ? 1 : 0;
        fates = ThroneEvent.FatesOf(one.Kind);
        fateBox.ItemsSource = fates.Select(EventWords.Of).ToList();
        fateBox.SelectedIndex = Math.Max(0, fates.ToList().IndexOf(one.Fate));
        TypedYear.Write(fateYearBox, one.FateYear);
        (ThroneVotes now, string officeId) = votes();
        vote.Fill(now, one.Vote ?? now.Usual(officeId));
        filling = false;
        ShowWhatApplies();
    }

    // The boxes tell the window of their changes by themselves (ToolWindows.WatchEdits).
    private void Listen()
    {
        kindBox.SelectionChanged += (sender, e) => OnKindChosen();
        yearBox.TextChanged += (sender, e) => vote.FollowYear();
        taker.TakerChanged += (sender, e) => ShowWhatApplies();
        fateBox.SelectionChanged += (sender, e) => ShowWhatApplies();
        reasonBox.SelectionChanged += (sender, e) => ShowWhatApplies();
        emptyBox.TextChanged += (sender, e) => ShowWhatApplies();  // without a return, the fate of the lawful line is asked
        taker.Changed += (sender, e) => Changed?.Invoke(this, EventArgs.Empty);
        vote.Changed += (sender, e) => Changed?.Invoke(this, EventArgs.Empty);
    }

    // Another kind: the usual answers for it, in the same year.
    private void OnKindChosen()
    {
        if (!filling && kindBox.SelectedIndex >= 0)
        {
            (ThroneVotes now, string officeId) = votes();
            Fill(now.UsualEvent(KindNow, TypedYear.TryRead(yearBox, out double year) ? year : 0, officeId));
        }
    }

    private void ShowWhatApplies()
    {
        if (filling)
        {
            return;
        }

        ThroneEvent one = Event;
        takerLine.IsVisible = taker.HasChoice;
        vote.IsVisible = one.Taker == ThroneTaker.ElectionWinner;
        ageLine.IsVisible = one.Kind == ThroneEventKind.ChildRuler;
        bool noThrone = one.Kind == ThroneEventKind.NoThrone;
        reasonLine.IsVisible = noThrone;
        reasonNameBox.IsVisible = one.Reason == NoThroneReason.Other;
        emptyLine.IsVisible = MayBeEmpty(one.Kind);
        emptyLabel.Text = noThrone ? "The heir returns in" : "Somebody rules again in";
        emptyBox.PlaceholderText = noThrone ? "never" : "Year";
        rulerLine.IsVisible = noThrone || one.Kind == ThroneEventKind.Coup;
        fateLine.IsVisible = one.MayLeaveClaims && (lawKeepsFamily || !noThrone);  // without a family, nobody claims it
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
