// ThroneEventRow.cs (subset 3.3 Interface)
//
// WHAT: one event of a throne in "Generate people":
//   [1120]  [Coup v]                                        [×]
//   Who takes the throne   [A dynasty of the map v] [House Alding]
//   The lawful line        [Claims it, returns v]   in [1160]
//   1120: Osric is overthrown by Harold Alding...
// Only the questions that this kind of event asks are shown (ThroneEvent.TakersOf,
// MayLeaveClaims). The last line says what happened, or in red why it could not.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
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
    private static readonly LawfulFate[] Fates = Enum.GetValues<LawfulFate>();
    private static readonly string[] RulerWords = { "Dies", "Lives on" };

    private readonly EditingSession session;
    private readonly Window window;
    private readonly TextBox yearBox = new TextBox { PlaceholderText = "Year", Width = 72 };
    private readonly ComboBox kindBox = new ComboBox { Width = 210 };
    private readonly ComboBox takerBox = new ComboBox { Width = 180 };
    private readonly TextBox dynastyBox = new TextBox { PlaceholderText = "A name", Width = 100 };
    private readonly PickButton dynastyButton;
    private readonly PickButton personButton;
    private readonly TextBox ageBox = new TextBox { PlaceholderText = "Age", Width = 60 };
    private readonly TextBox emptyBox = new TextBox { PlaceholderText = "Year", Width = 72 };
    private readonly ComboBox rulerBox = new ComboBox { Width = 180, ItemsSource = RulerWords };
    private readonly ComboBox fateBox = new ComboBox { Width = 180 };
    private readonly TextBox fateYearBox = new TextBox { PlaceholderText = "Year", Width = 72 };
    private readonly StackPanel fateYearPart = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
    private readonly TextBlock outcomeText = new TextBlock { TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly Control takerLine;
    private readonly Control ageLine;
    private readonly Control emptyLine;
    private readonly Control rulerLine;
    private readonly Control fateLine;
    private IReadOnlyList<ThroneTaker> takers = new List<ThroneTaker>();
    private bool filling;

    /// <summary>Creates the row.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="window">The window it is shown in.</param>
    /// <param name="one">The event to begin with.</param>
    public ThroneEventRow(EditingSession session, Window window, ThroneEvent one)
    {
        this.session = session;
        this.window = window;
        dynastyButton = new PickButton("Choose...", ChooseDynastyAsync);
        personButton = new PickButton("Choose...", ChoosePersonAsync);
        fateYearPart.Children.Add(new TextBlock { Text = "in", VerticalAlignment = VerticalAlignment.Center });
        fateYearPart.Children.Add(fateYearBox);
        fateBox.ItemsSource = Array.ConvertAll(Fates, EventWords.Of);
        takerLine = Line("Who takes the throne", takerBox, dynastyBox, dynastyButton, personButton);
        ageLine = Line("Age of the child", ageBox);
        emptyLine = Line("Somebody rules again in", emptyBox);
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
        lines.Children.AddRange(new[] { first, takerLine, ageLine, emptyLine, rulerLine, fateLine, outcomeText });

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
            ThroneTaker taker = takers.Count == 0 ? ThroneTaker.LawfulHeir : takers[Math.Clamp(takerBox.SelectedIndex, 0, takers.Count - 1)];
            return new ThroneEvent(KindNow, TypedYear.TryRead(yearBox, out double year) ? year : 0)
            {
                Taker = taker,
                TakerDynastyId = taker == ThroneTaker.DynastyOfMap ? dynastyButton.PickedId : null,
                TakerPersonId = taker == ThroneTaker.PersonOfMap ? personButton.PickedId : null,
                NewDynastyName = taker == ThroneTaker.NewDynasty ? (dynastyBox.Text ?? "").Trim() : "",
                HeirAge = int.TryParse((ageBox.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int age) ? age : -1,
                EmptyUntil = KindNow == ThroneEventKind.Interregnum && TypedYear.TryRead(emptyBox, out double again) ? again : null,
                RulerLives = KindNow == ThroneEventKind.Coup && rulerBox.SelectedIndex == 1,
                Fate = Fates[Math.Max(0, fateBox.SelectedIndex)],
                FateYear = TypedYear.TryRead(fateYearBox, out double end) ? end : null,
            };
        }
    }

    /// <summary>Chooses who takes the throne, as the boxes do (for tests).</summary>
    /// <param name="taker">Who.</param>
    /// <param name="id">The dynasty's or the person's ID, or null.</param>
    internal void ChooseTaker(ThroneTaker taker, string? id)
    {
        takerBox.SelectedIndex = new List<ThroneTaker>(takers).IndexOf(taker);
        if (id != null)
        {
            (taker == ThroneTaker.PersonOfMap ? personButton : dynastyButton).Pick(id, id);
        }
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

    /// <summary>Reads the names of the dynasty and the person chosen again.</summary>
    public void Follow()
    {
        CharacterBook book = session.Editor.Characters;
        dynastyButton.Follow(id => book.FindLineage(id)?.FullName);
        personButton.Follow(id => book.Find(id) is Character person ? book.WholeNameOf(person) : null);
    }

    private void Fill(ThroneEvent one)
    {
        filling = true;
        TypedYear.Write(yearBox, one.Year);
        kindBox.SelectedIndex = Array.IndexOf(Kinds, one.Kind);
        ShowTakers(one.Kind, one.Taker);
        dynastyBox.Text = one.NewDynastyName;
        dynastyButton.PickedId = one.TakerDynastyId;
        personButton.PickedId = one.TakerPersonId;
        ageBox.Text = one.HeirAge.ToString(CultureInfo.InvariantCulture);
        TypedYear.Write(emptyBox, one.EmptyUntil);
        rulerBox.SelectedIndex = one.RulerLives ? 1 : 0;
        fateBox.SelectedIndex = Array.IndexOf(Fates, one.Fate);
        TypedYear.Write(fateYearBox, one.FateYear);
        filling = false;
        Follow();
        ShowWhatApplies();
    }

    // The boxes tell the window of their changes by themselves (ToolWindows.WatchEdits).
    private void Listen()
    {
        kindBox.SelectionChanged += (sender, e) => OnKindChosen();
        takerBox.SelectionChanged += (sender, e) => ShowWhatApplies();
        fateBox.SelectionChanged += (sender, e) => ShowWhatApplies();
        dynastyButton.Changed += (sender, e) => Changed?.Invoke(this, EventArgs.Empty);
        personButton.Changed += (sender, e) => Changed?.Invoke(this, EventArgs.Empty);
    }

    // Another kind: the usual answers for it, in the same year.
    private void OnKindChosen()
    {
        if (!filling && kindBox.SelectedIndex >= 0)
        {
            Fill(ThroneEvent.Of(KindNow, TypedYear.TryRead(yearBox, out double year) ? year : 0));
        }
    }

    private void ShowTakers(ThroneEventKind kind, ThroneTaker chosen)
    {
        takers = ThroneEvent.TakersOf(kind);
        List<string> words = new List<string>();
        int place = 0;
        for (int i = 0; i < takers.Count; i++)
        {
            words.Add(EventWords.Of(takers[i]));
            place = takers[i] == chosen ? i : place;
        }

        takerBox.ItemsSource = words;
        takerBox.SelectedIndex = place;
    }

    private void ShowWhatApplies()
    {
        if (filling)
        {
            return;
        }

        ThroneEvent one = Event;
        takerLine.IsVisible = takers.Count > 1;
        dynastyBox.IsVisible = one.Taker == ThroneTaker.NewDynasty;
        dynastyButton.IsVisible = one.Taker == ThroneTaker.DynastyOfMap;
        personButton.IsVisible = one.Taker == ThroneTaker.PersonOfMap;
        ageLine.IsVisible = one.Kind == ThroneEventKind.ChildRuler;
        emptyLine.IsVisible = one.Kind == ThroneEventKind.Interregnum;
        rulerLine.IsVisible = one.Kind == ThroneEventKind.Coup;
        fateLine.IsVisible = one.MayLeaveClaims;
        fateYearPart.IsVisible = one.Fate != LawfulFate.Accepts;
        fateYearBox.PlaceholderText = one.Fate == LawfulFate.DiesOut ? "any year" : "Year";
        ToolTip.SetTip(kindBox, EventWords.Meaning(one.Kind));
    }

    private async Task<(string Id, string Words)?> ChooseDynastyAsync()
    {
        string? id = await CharacterChooserWindow.ChooseAsync(window, "Which dynasty takes the throne?", LineageList.MakeChooser(session));
        Lineage? dynasty = session.Editor.Characters.FindLineage(id);
        return dynasty == null ? null : (dynasty.Id, dynasty.FullName);
    }

    private async Task<(string Id, string Words)?> ChoosePersonAsync()
    {
        CharacterBook book = session.Editor.Characters;
        double year = Event.TakenFrom;
        string? id = await CharacterChooserWindow.ChooseAsync(window, "Who takes the throne?",
            CharacterList.MakeChooser(session, person => book.Find(person) is Character one && LifeSpan.IsAliveAt(one, year)));
        Character? chosen = book.Find(id);
        return chosen == null ? null : (chosen.Id, book.WholeNameOf(chosen));
    }

    private static StackPanel Line(string label, params Control[] controls)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, Width = 140, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        line.Children.AddRange(controls);
        return line;
    }
}
