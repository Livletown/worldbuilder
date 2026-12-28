// ElectionsOffices.cs (subset 3.3 Interface)
//
// WHAT: the page "Elections" of the Elections window: the elections of the
// country, each one for one office (a parliament, a president, a doge...): one
// button for each, and under them the settings and the laws of the one that is
// open (the office it fills: ElectionsOfficesLink.cs; its laws: ElectionsOfficesLaw.cs and
// ElectionsOfficesRegions.cs).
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
using Worldbuilder.Model.MapElections;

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

    /// <summary>Raised when the user asks for the historical models.</summary>
    public event EventHandler? ModelsRequested;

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

        society = LinkedOffices.WithTheirSeats(society, Desk.Editor.Characters);  // the names are those of the offices
        return society.FindElection(openElection) is OfficeElection open ? ElectionSettings(society, open) : new StackPanel();
    }

    /// <summary>One button for each election, always in view: the page shows the settings of the one pressed.</summary>
    /// <param name="society">The country.</param>
    /// <returns>The buttons.</returns>
    protected override Control MakeTop(Society society)
    {
        society = LinkedOffices.WithTheirSeats(society, Desk.Editor.Characters);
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

        Button add = AddButton(society);
        add.Margin = new Thickness(0, 2, 6, 2);
        buttons.Children.Add(add);
        buttons.Children.Add(new InfoButton("One election for each office of the state: a parliament, a president, a mayor, a doge... Each has its own laws and its own calendar. All of them share the same people and the same parties."));
        StackPanel top = new StackPanel();
        top.Children.Add(buttons);
        if (MissingLine(society) is Control missing)
        {
            top.Children.Add(missing);
        }

        return top;
    }

    private Control ElectionSettings(Society society, OfficeElection election)
    {
        StackPanel settings = new StackPanel { Spacing = 4 };
        StateFunction? office = Desk.Editor.Characters.FindFunction(election.OfficeId);
        Action<string> rename = text => Desk.ChangeElection(election.Id, "Rename election", now => now with { Name = text });
        if (office != null)
        {
            rename = text => ChangeOffice(office.Id, now => now with { Name = text });
        }

        WrapPanel first = Line(Word("Name"), new TextField("ElectionName", election.Name, rename) { Width = 170 },
            Cross("Remove this election", () => Desk.Change("Remove election", now => SocietyEditing.WithoutElection(now, election.Id))));
        settings.Children.Add(Line(first, OfficeLine(society, election, office)));  // side by side when there is room
        CheckBox governs = new CheckBox { Name = "Governs", Content = "Its winners govern the country", IsChecked = election.Governs };
        governs.IsCheckedChanged += (sender, e) => Desk.ChangeElection(election.Id, "Change who governs", now => now with { Governs = governs.IsChecked == true });
        settings.Children.Add(InfoButton.Beside(governs, "The parties that govern lose support as time passes (Wear of power, page Opinion), and the results show who governs. One election at most has this tick."));
        AddLaws(settings, society, election);
        return settings;
    }

    // A law with the seats of the office, when the election is linked to one.
    private ElectionLaw Fitted(OfficeElection election, ElectionLaw law)
    {
        StateFunction? office = Desk.Editor.Characters.FindFunction(election.OfficeId);
        return office == null ? law : law.ForSeats(office.Seats);
    }

    /// <summary>A law in a few words: "300 seats, proportional, every 4 years".</summary>
    /// <param name="law">The law.</param>
    /// <returns>The words.</returns>
    internal static string LawInWords(ElectionLaw law)
    {
        return (law.Seats == 1 ? "1 seat, " : law.Seats + " seats, ") + SystemNames[(int)law.System].ToLowerInvariant() + ", every " + (law.TermYears == 1 ? "year" : NumberField.Write(law.TermYears) + " years")
            + (law.Parts > 1 && law.Seats > 1 ? ", " + (law.Parts <= PartNames.Length ? PartNames[law.Parts - 1] : "1 of " + law.Parts) + " of them each time" : "");
    }
}
