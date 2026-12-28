// TakerChoice.cs (subset 3.3 Interface)
//
// WHAT: the boxes that say who takes a throne in "Generate people":
//   [A dynasty of the map v] [House Alding]
// A list of answers; beside it, what the answer needs: a name for a new dynasty, a
// dynasty or a person of the map. Used by an event (ThroneEventRow.cs) and for
// each party of a vote (ThroneVotePart.cs).

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ThroneHistories;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Who takes the throne (see the file header).</summary>
internal sealed class TakerChoice : StackPanel
{
    private readonly EditingSession session;
    private readonly Window window;
    private readonly Func<double> year;
    private readonly ComboBox takerBox = new ComboBox { Width = 180 };
    private readonly TextBox dynastyBox = new TextBox { PlaceholderText = "A name", Width = 100 };
    private readonly PickButton dynastyButton;
    private readonly PickButton personButton;
    private IReadOnlyList<ThroneTaker> takers = new List<ThroneTaker>();

    /// <summary>Creates the boxes; <see cref="Offer"/> fills them.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="window">The window they are shown in.</param>
    /// <param name="year">Gives the year of the event: only people alive then are offered.</param>
    public TakerChoice(EditingSession session, Window window, Func<double> year)
    {
        this.session = session;
        this.window = window;
        this.year = year;
        dynastyButton = new PickButton("Choose...", ChooseDynastyAsync);
        personButton = new PickButton("Choose...", ChoosePersonAsync);
        Orientation = Orientation.Horizontal;
        Spacing = 6;
        Children.AddRange(new Control[] { takerBox, dynastyBox, dynastyButton, personButton });
        takerBox.SelectionChanged += (sender, e) => ShowWhatApplies();
        dynastyButton.Changed += (sender, e) => Changed?.Invoke(this, EventArgs.Empty);
        personButton.Changed += (sender, e) => Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Raised when a dynasty or a person was chosen in another window (the boxes tell of themselves).</summary>
    public event EventHandler? Changed;

    /// <summary>Raised when another answer of the list was chosen, also by the app itself.</summary>
    public event EventHandler? TakerChanged;

    /// <summary>The answer.</summary>
    public ThroneTaker Taker
    {
        get { return takers.Count == 0 ? ThroneTaker.LawfulHeir : takers[Math.Clamp(takerBox.SelectedIndex, 0, takers.Count - 1)]; }
    }

    /// <summary>The dynasty of the map, or null when the answer is another one or nothing is chosen yet.</summary>
    public string? DynastyId
    {
        get { return Taker == ThroneTaker.DynastyOfMap ? dynastyButton.PickedId : null; }
    }

    /// <summary>The person of the map, or null when the answer is another one or nothing is chosen yet.</summary>
    public string? PersonId
    {
        get { return Taker == ThroneTaker.PersonOfMap ? personButton.PickedId : null; }
    }

    /// <summary>The name typed for a new dynasty, "" for none.</summary>
    public string NewDynastyName
    {
        get { return Taker == ThroneTaker.NewDynasty ? (dynastyBox.Text ?? "").Trim() : ""; }
    }

    /// <summary>True when there is something to choose.</summary>
    public bool HasChoice
    {
        get { return takers.Count > 1; }
    }

    /// <summary>Offers answers and shows one of them.</summary>
    /// <param name="offered">The answers.</param>
    /// <param name="chosen">The one shown; the first one when it is not offered.</param>
    /// <param name="dynastyId">Its dynasty, or null.</param>
    /// <param name="personId">Its person, or null.</param>
    /// <param name="newName">The name of its new dynasty, or "".</param>
    public void Offer(IReadOnlyList<ThroneTaker> offered, ThroneTaker chosen, string? dynastyId, string? personId, string newName)
    {
        takers = offered;
        takerBox.ItemsSource = new List<ThroneTaker>(offered).ConvertAll(EventWords.Of);
        takerBox.SelectedIndex = Math.Max(0, new List<ThroneTaker>(offered).IndexOf(chosen));
        dynastyButton.PickedId = dynastyId;
        personButton.PickedId = personId;
        dynastyBox.Text = newName;
        Follow();
        ShowWhatApplies();
    }

    /// <summary>Chooses an answer, as the boxes do (for tests).</summary>
    /// <param name="taker">Who.</param>
    /// <param name="id">The dynasty's or the person's ID, or null.</param>
    internal void Choose(ThroneTaker taker, string? id)
    {
        takerBox.SelectedIndex = new List<ThroneTaker>(takers).IndexOf(taker);
        if (id != null)
        {
            (taker == ThroneTaker.PersonOfMap ? personButton : dynastyButton).Pick(id, id);
        }
    }

    /// <summary>Reads the names of the dynasty and the person chosen again.</summary>
    public void Follow()
    {
        CharacterBook book = session.Editor.Characters;
        dynastyButton.Follow(id => book.FindLineage(id)?.FullName);
        personButton.Follow(id => book.Find(id) is Character person ? book.WholeNameOf(person) : null);
    }

    private void ShowWhatApplies()
    {
        dynastyBox.IsVisible = Taker == ThroneTaker.NewDynasty;
        dynastyButton.IsVisible = Taker == ThroneTaker.DynastyOfMap;
        personButton.IsVisible = Taker == ThroneTaker.PersonOfMap;
        TakerChanged?.Invoke(this, EventArgs.Empty);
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
        double at = year();
        string? id = await CharacterChooserWindow.ChooseAsync(window, "Who takes the throne?",
            CharacterList.MakeChooser(session, person => book.Find(person) is Character one && LifeSpan.IsAliveAt(one, at)));
        Character? chosen = book.Find(id);
        return chosen == null ? null : (chosen.Id, book.WholeNameOf(chosen));
    }
}
