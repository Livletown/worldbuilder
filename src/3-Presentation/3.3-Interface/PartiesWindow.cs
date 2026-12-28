// PartiesWindow.cs (subset 3.3 Interface)
//
// WHAT: the Parties window (World menu, 0.99.0, the project owner's request: "there may
// be hundreds of parties... parties should be proper objects like states, characters,
// dynasties"). On the left, the parties of every country, in the list common to all
// objects (PartyList.cs). On the right, the party selected, in four parts:
//   - Party: names, colour, years, tags, notes (PartiesWindowDetails.cs);
//   - Before and after: what it comes from, what it became, and the form that
//     replaces, splits or merges (PartiesWindowSuccession.cs, PartyReplaceForm.cs);
//   - Supporters: how much each kind of people likes it (PartiesWindowDetails.cs);
//   - Results: every election it ran in (PartyResultsView.cs).
//
// WHY IT IS BESIDE THE ELECTIONS WINDOW: there, one sets who votes for whom in one
// year, with the few parties of that year; here, one looks after all of them.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Parties window (see the file header).</summary>
public sealed partial class PartiesWindow : Window, IHoldsTypedText
{
    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly ObjectBrowser browser;
    private readonly SectionChoice shownSection = new SectionChoice();
    private readonly StackPanel details = new StackPanel { Spacing = 8, Width = 450, Margin = new Thickness(0, 0, 14, 0) };  // room for the scroll bar
    private readonly TextBlock statusText = new TextBlock { Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox countryBox = new ComboBox { Name = "NewPartyCountry", MinWidth = 150, MinHeight = 28, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBox newName = new TextBox { Name = "NewPartyName", PlaceholderText = "New party: type a name, Enter" };
    private readonly PartyResultsView results;
    private List<(string Id, string Name, PoliticalState? State)> places = new List<(string, string, PoliticalState?)>();  // where a new party can go
    private string? shownId;  // the party whose details are shown
    private double? settingsYear;  // the year whose likings are shown; null for the start
    private string? placeOfParty;  // the country of that party when the box of countries was filled

    private PartiesWindow(EditingSession session, Action<string> status)
    {
        this.session = session;
        this.status = status;
        results = new PartyResultsView(session);
        Title = "Parties";
        Width = 1040;
        Height = 700;
        MinWidth = 760;
        MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        browser = PartyList.Make(session, Tell, () => Dispatcher.UIThread.Post(Refresh));
        browser.SelectionChanged += (sender, e) => ShowDetails();
        Content = MakeLayout();
        Opened += (sender, e) => browser.FocusSearch();
        Closing += (sender, e) => SaveTypedText();
        Closed += (sender, e) => results.Stop();
        UndoKeys.Listen(this, session, Tell);
    }

    /// <summary>The party whose details are shown, or null.</summary>
    public string? SelectedId
    {
        get { return browser.SelectedRow?.Id; }
    }

    /// <summary>The form that replaces, splits or merges; null while it is folded (for tests).</summary>
    internal PartyReplaceForm? ReplaceForm
    {
        get { return replaceForm; }
    }

    /// <summary>The elections the party ran in (for tests).</summary>
    internal PartyResultsView Results
    {
        get { return results; }
    }

    /// <summary>Opens the window beside the map, or brings the open one to the front.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="startId">The party shown first, or null.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>The window, already shown.</returns>
    public static PartiesWindow Open(Window main, EditingSession session, string? startId, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(main);
        ArgumentNullException.ThrowIfNull(session);
        PartiesWindow? open = ToolWindows.FindOpen<PartiesWindow>(main, window => window.session == session);
        if (open != null)
        {
            open.Select(startId);
            open.Activate();
            return open;
        }

        PartiesWindow opened = new PartiesWindow(session, status);
        opened.Select(startId);
        ToolWindows.FollowChanges(opened, session.Editor, opened.Refresh);
        _ = ToolWindows.ShowBeside(opened, main);  // nothing to read when it closes
        return opened;
    }

    /// <summary>The box being typed in is left, which saves it (FieldBoxes.cs).</summary>
    public void SaveTypedText()
    {
        if (FocusManager?.GetFocusedElement() is TextBox)
        {
            browser.FocusList();
        }
    }

    /// <summary>Selects a party in the list and shows it.</summary>
    /// <param name="partyId">The party, or null to keep the selected one.</param>
    internal void Select(string? partyId)
    {
        browser.Reload(partyId);
        ShowDetails();
        FillCountries();
    }

    private Control MakeLayout()
    {
        newName.KeyDown += (sender, e) =>
        {
            if (e.Key == Key.Enter && (newName.Text ?? "").Trim().Length > 0)
            {
                e.Handled = true;
                newName.Text = AddParty(newName.Text!.Trim()) ? "" : newName.Text;  // a refused name can be used again
            }
        };
        ToolTip.SetTip(countryBox, "The country the new party belongs to. A state without elections yet gets them with its first party.");
        DockPanel add = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        DockPanel.SetDock(countryBox, Dock.Right);
        TextBlock inWord = new TextBlock { Text = "in", Margin = new Thickness(8, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(inWord, Dock.Right);
        add.Children.Add(countryBox);
        add.Children.Add(inWord);
        add.Children.Add(newName);
        DockPanel left = new DockPanel();
        DockPanel.SetDock(add, Dock.Bottom);
        left.Children.Add(add);
        left.Children.Add(browser);

        Button close = new Button { Content = "Close", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (sender, e) => Close();
        DockPanel bottom = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(close, Dock.Right);
        bottom.Children.Add(close);
        bottom.Children.Add(statusText);
        ScrollViewer right = new ScrollViewer { Content = details, Margin = new Thickness(14, 0, 0, 0) };
        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(bottom, Dock.Bottom);
        DockPanel.SetDock(right, Dock.Right);
        content.Children.Add(bottom);
        content.Children.Add(right);
        content.Children.Add(left);
        return content;
    }

    // Where a new party can go: the countries, then the states of the map that have none. The box follows the party
    // selected when that one is in another country; else it keeps what the user chose.
    private void FillCountries()
    {
        string? chosen = countryBox.SelectedIndex >= 0 && countryBox.SelectedIndex < places.Count ? places[countryBox.SelectedIndex].Id : null;
        string? ofParty = MapParties.Find(session.Editor.Societies, shownId)?.Country.Id;
        places = new List<(string, string, PoliticalState?)>();
        HashSet<string> taken = new HashSet<string>(StringComparer.Ordinal);
        foreach (Society society in session.Editor.Societies.Societies)
        {
            places.Add((society.Id, society.Name, null));
            taken.Add(society.StateId ?? "");
        }

        foreach (AttributeDefinition attribute in session.Editor.Attributes.Attributes)
        {
            foreach (PoliticalState state in attribute.States)
            {
                if (!taken.Contains(state.Id))
                {
                    places.Add((state.Id, state.Name, state));
                }
            }
        }

        if (places.Count == 0)
        {
            places.Add(("", "a new country", null));
        }

        countryBox.ItemsSource = places.ConvertAll(place => place.Name);
        countryBox.SelectedIndex = Math.Max(0, places.FindIndex(place => place.Id == (ofParty == null || ofParty == placeOfParty ? chosen ?? ofParty : ofParty)));
        placeOfParty = ofParty;
    }

    // Adds a party; the country is made with it when it does not exist yet, in the same undo step.
    private bool AddParty(string name)
    {
        (string id, string _, PoliticalState? state) = places[Math.Max(0, countryBox.SelectedIndex)];
        Society country = session.Editor.Societies.Find(id)
            ?? (state != null ? UsualCountry.WithoutParties(session.Editor, state) : ReadySocieties.Make(ReadySocieties.Names.Count - 1, "New country", 1900, 2000, Random.Shared.Next(1, int.MaxValue)) with { Parties = new List<Party>(), Leanings = NumberTable.Empty });
        Party party = new Party(SocietyBook.NewId("pa"), name) { Colour = ElectionColours.FreeIn(country, null) };
        bool wasAdded = Put("Add party", SocietyEditing.WithParty(country, party));
        if (wasAdded)
        {
            Select(party.Id);
        }

        return wasAdded;
    }

    // Puts a changed country on the map, and says it.
    private bool Put(string name, Society country)
    {
        CommandResult result = session.Editor.Execute(new PutSocietyCommand(name, country));
        Tell(name + ": " + (result.WasDone ? "done (Ctrl+Z to undo)." : result.RefusalReason));
        if (!result.WasDone)
        {
            Dispatcher.UIThread.Post(Refresh);  // the boxes show again what the map says
        }

        return result.WasDone;
    }

    private void Tell(string message)
    {
        status(message);
        statusText.Text = message;
    }

    // After any change of the map: the list and the details again.
    private void Refresh()
    {
        browser.Reload();
        ShowDetails();
        FillCountries();
    }
}
