// ElectionsOfficesLink.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsOffices class ("partial class"): how the
// elections of a country and the offices of its state go together. An election is
// added from an office of the state, or its office is made with it; one that has
// no office says so, with a button that makes it.
//
// WHY THE NAME AND THE SEATS CAN BE CHANGED HERE: they are those of the office.
// Sending the user to World > States... for them would hide where they come from;
// changed here, they change there too, and the "i" says so.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Elections and the offices they fill (see the file header).</summary>
internal sealed partial class ElectionsOffices
{
    private const int UsualAssembly = 100;  // the seats of a new office of several seats

    // The state of the country; null when it has none, or when it is gone.
    private PoliticalState? StateOf(Society society)
    {
        return FindState(Desk.Editor.Attributes, society.StateId);
    }

    /// <summary>A state of the map.</summary>
    /// <param name="book">The attributes of the map.</param>
    /// <param name="stateId">Its ID, or null.</param>
    /// <returns>The state; null when there is none.</returns>
    internal static PoliticalState? FindState(AttributeBook book, string? stateId)
    {
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (stateId != null && attribute.FindState(stateId) is PoliticalState state)
            {
                return state;
            }
        }

        return null;
    }

    // In a state: a menu of its offices that nobody elects yet. Without one: an election that is only in this window.
    private Button AddButton(Society society)
    {
        if (StateOf(society) is not PoliticalState state)
        {
            return Push("+ Add an election", () => Add(null, 0));
        }

        MenuFlyout menu = new MenuFlyout();
        foreach (StateFunction office in LinkedOffices.FreeOffices(society, Desk.Editor.Characters, state.Id))
        {
            menu.Items.Add(Entry(OfficeInWords(office), () => Add(office, 0)));
        }

        if (menu.Items.Count > 0)
        {
            menu.Items.Insert(0, new MenuItem { Header = "Offices of " + state.Name, IsEnabled = false });
            menu.Items.Add(new Separator());
        }

        menu.Items.Add(Entry("New assembly", () => Add(null, UsualAssembly)));
        menu.Items.Add(Entry("New president", () => Add(null, 1)));
        menu.Items.Add(Entry("From a historical model...", () => ModelsRequested?.Invoke(this, EventArgs.Empty)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Entry("Without an office", () => Add(null, 0)));
        return new Button { Name = "AddElection", Content = UiIcon.WordsWithArrow("+ Add an election"), Flyout = menu };
    }

    private static MenuItem Entry(string words, Action click)
    {
        MenuItem entry = new MenuItem { Header = words };
        entry.Click += (sender, e) => click();
        return entry;
    }

    /// <summary>Adds the election of an office.</summary>
    /// <param name="office">The office of the map, or null for none.</param>
    /// <param name="newSeats">Without an office: the seats of the one to make, or 0 to make none.</param>
    internal void Add(StateFunction? office, int newSeats)
    {
        if (Desk.Society is not Society society)
        {
            return;
        }

        List<string> taken = new List<OfficeElection>(society.Elections).ConvertAll(one => one.Name);
        string name = ElectionsPeople.FreeName(newSeats == 0 ? "New election" : newSeats == 1 ? "President" : "Assembly", taken);
        StateFunction planned = new StateFunction("fn-new", "st-new", name) { Seats = Math.Max(newSeats, 1) };
        OfficeElection election = LinkedOffices.ElectionFor(society, office ?? planned);
        if (office == null)
        {
            election = election with { OfficeId = null };
            election = newSeats > 0 ? election : election with { Laws = new[] { election.Laws[0].ForSeats(UsualAssembly) } };
        }

        openElection = election.Id;
        openLaw = 0;
        Society with = SocietyEditing.WithElection(society, election);
        Desk.Run(new CreateOfficesCommand("Add election", with, newSeats > 0 ? new[] { election.Id } : Array.Empty<string>()));
        ElectionOpened?.Invoke(this, election.Id);
    }

    // Over the settings, when several elections have no office: one button makes them all.
    private WrapPanel? MissingLine(Society society)
    {
        List<OfficeElection> missing = LinkedOffices.WithoutOffice(society, Desk.Editor.Characters);
        if (missing.Count < 2 || StateOf(society) is not PoliticalState state)
        {
            return null;
        }

        Button create = Push("Create the offices", () => CreateOffices(missing.ConvertAll(one => one.Id)));
        create.Name = "CreateOffices";
        ToolTip.SetTip(create, "Adds to " + state.Name + ": " + string.Join(", ", missing.ConvertAll(one => one.Name)));
        return Line(Word(missing.Count + " elections are not offices of " + state.Name + " yet"), create);
    }

    // "Office [Great Council, 40 seats] (i) [Open the office...]", or "[not linked yet] [Create the office]".
    private StackPanel OfficeLine(Society society, OfficeElection election, StateFunction? linked)
    {
        PoliticalState? state = StateOf(society);
        List<StateFunction> offices = LinkedOffices.FreeOffices(society, Desk.Editor.Characters, state?.Id);
        if (linked != null)
        {
            offices.Insert(0, linked);
        }

        List<string> names = new List<string> { state == null ? "none, only in this window" : "not linked yet" };
        names.AddRange(offices.ConvertAll(office => OfficeInWords(office) + (state == null ? " (" + StateNameOf(office.StateId) + ")" : "")));
        ComboBox box = new ComboBox { Name = "Office", ItemsSource = names, SelectedIndex = linked == null ? 0 : 1, MinHeight = 28, MaxWidth = 280, IsEnabled = offices.Count > 0 };
        box.SelectionChanged += (sender, e) => Link(election.Id, box.SelectedIndex <= 0 ? null : offices[box.SelectedIndex - 1]);
        WrapPanel line = Line(Word("Office on the map"), box, new InfoButton("What this election fills: an office of the state, the same as in World > States... "
            + "The election has its name and its seats: change them here, and the office changes too. The button Put on the map then gives it its elected holders.\n\n"
            + "An election without an office works too, but only in this window."));
        if (linked != null)
        {
            Button open = Push("Holders...", () => OpenOffice(linked));
            ToolTip.SetTip(open, "Opens " + linked.ShownName + " in the window Offices: who has held it");
            line.Children.Add(open);
        }
        else if (state != null)
        {
            Button create = Push("Create the office", () => CreateOffices(new List<string> { election.Id }));
            create.Name = "CreateOffice";
            ToolTip.SetTip(create, "Adds the office " + election.Name + " to " + state.Name + ", with as many seats as here");
            line.Children.Add(create);
        }

        StackPanel whole = new StackPanel();
        whole.Children.Add(line);
        if (linked == null && state != null)
        {
            whole.Children.Add(new TextBlock { Text = election.Name + " is not an office of " + state.Name + " yet: nobody can hold it on the map.", Classes = { "problem" }, TextWrapping = TextWrapping.Wrap });
        }

        return whole;
    }

    private void CreateOffices(List<string> electionIds)
    {
        if (Desk.Society is Society society)
        {
            Desk.Run(new CreateOfficesCommand(electionIds.Count == 1 ? "Create office" : "Create offices", society, electionIds));
        }
    }

    // A country without a state gets the one of the office: the two now go together.
    private void Link(string electionId, StateFunction? office)
    {
        Desk.Change("Link election to an office", now =>
        {
            Society moved = office == null || StateOf(now) != null ? now : LinkedOffices.InState(now, Desk.Editor.Characters, office.StateId);
            foreach (OfficeElection other in moved.Elections)
            {
                // Only one election can fill an office: the one chosen now.
                bool isTaken = office != null && other.Id != electionId && other.OfficeId == office.Id;
                moved = isTaken ? SocietyEditing.WithElection(moved, other with { OfficeId = null }) : moved;
            }

            OfficeElection election = moved.FindElection(electionId)!;
            return SocietyEditing.WithElection(moved, election with { OfficeId = office?.Id, Name = office?.ShownName ?? election.Name });
        });
    }

    // Changes the office itself: the election follows it.
    private void ChangeOffice(string officeId, Func<StateFunction, StateFunction> change)
    {
        if (Desk.Editor.Characters.FindFunction(officeId) is StateFunction now && change(now) is StateFunction changed && changed != now)
        {
            CommandResult result = Desk.Editor.Execute(new ChangeFunctionCommand(changed));
            Desk.Say(result.WasDone ? "Changed office " + changed.ShownName + "." : result.RefusalReason ?? "");
            if (!result.WasDone)
            {
                MakeAgain();  // the box shows again what the map says
            }
        }
    }

    private void OpenOffice(StateFunction office)
    {
        if (TopLevel.GetTopLevel(this) is not Window window)
        {
            return;
        }

        Window main = ToolWindows.MainOf(window);
        FunctionsWindow? open = ToolWindows.FindOpen<FunctionsWindow>(main, one => one.StateId == office.StateId);
        if (open != null)
        {
            open.ShowFunctionOf(office.Id);
            open.Activate();
            return;
        }

        FunctionsWindow.Open(main, Desk.Session, office.StateId, StateNameOf(office.StateId), office.Id, Desk.Say);
    }

    private static string OfficeInWords(StateFunction office)
    {
        return office.ShownName + ", " + office.Seats + (office.Seats == 1 ? " seat" : " seats");
    }

    private string StateNameOf(string stateId)
    {
        return FindState(Desk.Editor.Attributes, stateId)?.Name ?? "a state that is gone";
    }
}
