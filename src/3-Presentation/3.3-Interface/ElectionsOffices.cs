// ElectionsOffices.cs (subset 3.3 Interface)
//
// WHAT: the page "Elections" of the Elections window: the elections of the
// country, each one for one office (a parliament, a president, a doge...): one
// button for each, and under them the settings and the laws of the one that is
// open (ElectionsOfficesLaw.cs).
//
// WHY AN ELECTION IS ABOUT AN OFFICE (the project owner's correction): a country
// votes for several things, and each has its own term, voters and voting system.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using StableIds = Worldbuilder.Model.Geometry.StableIds;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The elections of a country and their laws (see the file header).</summary>
internal sealed partial class ElectionsOffices : ElectionsPage
{
    private string? openElection;
    private int openLaw;

    /// <summary>Creates the page.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    public ElectionsOffices(ElectionDesk desk)
        : base(desk)
    {
    }

    /// <summary>Raised when the user opens an election: the results then show it.</summary>
    public event EventHandler<string>? ElectionOpened;

    /// <summary>The blocks of the law shown (for tests); null when no election is open.</summary>
    internal VoterRuleBoard? Board { get; private set; }

    /// <summary>Opens an election (the results show it, so the page does too).</summary>
    /// <param name="electionId">The election.</param>
    internal void Open(string electionId)
    {
        if (openElection != electionId)
        {
            openElection = electionId;
            openLaw = 0;
            MakeAgain();
        }
    }

    /// <summary>The offices of the map are shown too, so the page follows them.</summary>
    /// <returns>The country, with the people and offices of the map.</returns>
    protected override object? MadeFrom()
    {
        return (Desk.Society, Desk.Editor.Characters);
    }

    /// <inheritdoc/>
    protected override Control Make(Society society)
    {
        Board = null;
        if (society.FindElection(openElection) == null)
        {
            openElection = society.Elections.Count > 0 ? society.Elections[0].Id : null;
            openLaw = 0;
        }

        return society.FindElection(openElection) is OfficeElection open ? ElectionSettings(society, open) : new StackPanel();
    }

    /// <summary>One button for each election, always in view: the page shows the settings of the one pressed.</summary>
    /// <param name="society">The country.</param>
    /// <returns>The buttons.</returns>
    protected override Control MakeTop(Society society)
    {
        WrapPanel buttons = Line();
        foreach (OfficeElection election in society.Elections)
        {
            RadioButton button = new RadioButton { Name = "Election:" + election.Id, Content = election.Name, GroupName = "OpenElection", IsChecked = election.Id == openElection, Classes = { "tool" }, Margin = new Thickness(0, 2, 4, 2) };
            ToolTip.SetTip(button, LawInWords(Fitted(election, election.Laws[^1])));
            button.Click += (sender, e) =>
            {
                Open(election.Id);
                ElectionOpened?.Invoke(this, election.Id);
            };
            buttons.Children.Add(button);
        }

        Button add = Push("+ Add an election", AddElection);
        add.Margin = new Thickness(0, 2, 6, 2);
        buttons.Children.Add(add);
        buttons.Children.Add(new InfoButton("One election for each office: a parliament, a president, a mayor, a doge... Each has its own laws and its own calendar. All of them share the same people and the same parties."));
        return buttons;
    }

    private Control ElectionSettings(Society society, OfficeElection election)
    {
        StackPanel settings = new StackPanel { Spacing = 4 };
        WrapPanel first = Line(Word("Name"), new TextField("ElectionName", election.Name, text => Desk.ChangeElection(election.Id, "Rename election", now => now with { Name = text })) { Width = 150 },
            Cross("Remove this election", () => Desk.Change("Remove election", now => SocietyEditing.WithoutElection(now, election.Id))));
        settings.Children.Add(Line(first, OfficeLine(society, election)));  // side by side when there is room
        CheckBox governs = new CheckBox { Name = "Governs", Content = "Its winners govern the country", IsChecked = election.Governs };
        governs.IsCheckedChanged += (sender, e) => Desk.ChangeElection(election.Id, "Change who governs", now => now with { Governs = governs.IsChecked == true });
        settings.Children.Add(InfoButton.Beside(governs, "The parties that govern lose support as time passes (Wear of power, page Chance), and the results show who governs. One election at most has this tick."));
        AddLaws(settings, society, election);
        return settings;
    }

    // Which office of the map the election fills.
    private WrapPanel OfficeLine(Society society, OfficeElection election)
    {
        List<StateFunction> offices = new List<StateFunction>();
        List<string> names = new List<string> { "none" };
        foreach (StateFunction office in Desk.Editor.Characters.Functions)
        {
            // The offices of the country's state, or of every state when it has none. Two elections cannot fill the same seats.
            bool isTaken = new List<OfficeElection>(society.Elections).Exists(one => one.Id != election.Id && one.OfficeId == office.Id);
            if (!isTaken && (society.StateId == null || office.StateId == society.StateId))
            {
                offices.Add(office);
                names.Add(office.ShownName + (society.StateId == null ? " (" + StateNameOf(office.StateId) + ")" : "") + ", " + office.Seats + (office.Seats == 1 ? " seat" : " seats"));
            }
        }

        ComboBox box = new ComboBox { Name = "Office", ItemsSource = names, SelectedIndex = 1 + offices.FindIndex(one => one.Id == election.OfficeId), MinHeight = 28, MaxWidth = 260, IsEnabled = offices.Count > 0 };
        box.SelectionChanged += (sender, e) => Desk.ChangeElection(election.Id, "Link election to an office", now => now with { OfficeId = box.SelectedIndex <= 0 ? null : offices[box.SelectedIndex - 1].Id });
        WrapPanel line = Line(Word("Office on the map"), box, new InfoButton("The office whose holders are elected, made in World > States... The election then has as many seats as that office, "
            + "and the button Put on the map fills them with elected people. Without an office, everything works, but only in this window."
            + (offices.Count == 0 ? "\n\nThere is no office yet." : "")));
        if (society.StateId != null && Desk.Editor.Characters.FindFunction(election.OfficeId) == null)
        {
            // The usual case: the office does not exist yet. One click makes it, with the seats of the law.
            Button create = Push("Create it", () => CreateOffice(society.StateId, election));
            create.Name = "CreateOffice";
            ToolTip.SetTip(create, "Adds the office " + election.Name + " to " + StateNameOf(society.StateId) + ", with as many seats as here");
            line.Children.Add(create);
        }

        return line;
    }

    private void CreateOffice(string stateId, OfficeElection election)
    {
        StateFunction office = new StateFunction(StableIds.NewFunctionId(), stateId, election.Name) { Seats = election.Laws[^1].Seats };
        CommandResult result = Desk.Editor.Execute(new AddFunctionCommand(office));
        if (result.WasDone)
        {
            Desk.ChangeElection(election.Id, "Link election to an office", now => now with { OfficeId = office.Id });
        }
        else
        {
            Desk.Say(result.RefusalReason ?? "");
        }
    }

    private string StateNameOf(string stateId)
    {
        foreach (Model.Attributes.AttributeDefinition attribute in Desk.Editor.Attributes.Attributes)
        {
            if (attribute.FindState(stateId) is Model.Attributes.PoliticalState state)
            {
                return state.Name;
            }
        }

        return "a state that is gone";
    }

    private void AddElection()
    {
        Desk.Change("Add election", now =>
        {
            string name = ElectionsPeople.FreeName("New election", new List<OfficeElection>(now.Elections).ConvertAll(one => one.Name));
            OfficeElection election = new OfficeElection(SocietyBook.NewId("el"), name) { Governs = now.Elections.Count == 0 };
            openElection = election.Id;
            openLaw = 0;
            return SocietyEditing.WithElection(now, election);
        });
        if (openElection != null)
        {
            ElectionOpened?.Invoke(this, openElection);
        }
    }

    // A law with the seats of the office, when the election is linked to one.
    private ElectionLaw Fitted(OfficeElection election, ElectionLaw law)
    {
        StateFunction? office = Desk.Editor.Characters.FindFunction(election.OfficeId);
        return office == null ? law : law.ForSeats(office.Seats);
    }

    // "300 seats, proportional, every 4 years".
    private static string LawInWords(ElectionLaw law)
    {
        return (law.Seats == 1 ? "1 seat, " : law.Seats + " seats, ") + SystemNames[(int)law.System].ToLowerInvariant() + ", every " + (law.TermYears == 1 ? "year" : NumberField.Write(law.TermYears) + " years");
    }
}
