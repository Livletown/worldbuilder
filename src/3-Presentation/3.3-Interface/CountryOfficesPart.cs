// CountryOfficesPart.cs (subset 3.3 Interface)
//
// WHAT: the part "What they elect" of the form "From a state of the map": the
// offices of the state, each with a tick, and a line to make a new one. Used by
// CountryFromMapForm.cs.
//
// WHY ASKED HERE: an election is about an office. Chosen from the start, the names,
// the seats and the holders on the map all go together.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Which offices of a state are elected (see the file header).</summary>
internal sealed class CountryOfficesPart : UserControl
{
    private readonly StackPanel ticks = new StackPanel { Spacing = 2 };
    private readonly CheckBox makeNew = new CheckBox { Name = "NewOffice", Content = "New office" };
    private readonly TextField newName;
    private readonly NumberField newSeats;
    private List<StateFunction> offices = new List<StateFunction>();
    private string name = "Parliament";
    private int seats = 100;

    /// <summary>Creates the part, empty until <see cref="Show"/>.</summary>
    public CountryOfficesPart()
    {
        newName = new TextField("NewOfficeName", name, text => name = text) { Width = 170 };
        newSeats = new NumberField("NewOfficeSeats", seats, 1, ElectionLaw.MostSeats, value => seats = (int)value, true, 60);
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        line.Children.Add(makeNew);
        line.Children.Add(newName);
        line.Children.Add(newSeats);
        line.Children.Add(new TextBlock { Text = "seats", VerticalAlignment = VerticalAlignment.Center });
        StackPanel content = new StackPanel { Spacing = 2 };
        content.Children.Add(ticks);
        content.Children.Add(line);
        Content = content;
    }

    /// <summary>False when nothing is ticked: the country then votes in its own window only, and the state gets no office.</summary>
    public bool ElectsSomething
    {
        get
        {
            foreach (Control tick in ticks.Children)
            {
                if (tick is CheckBox { IsChecked: true })
                {
                    return true;
                }
            }

            return makeNew.IsChecked == true;
        }
    }

    /// <summary>Shows the offices of a state, with a tick on those that are usually elected.</summary>
    /// <param name="book">The offices of the map.</param>
    /// <param name="stateId">The state.</param>
    /// <param name="alsoElected">An office to tick whatever it is, or null.</param>
    public void Show(CharacterBook book, string stateId, string? alsoElected)
    {
        ticks.Children.Clear();
        offices = book.FunctionsOf(stateId).FindAll(office => office.Seats <= ElectionLaw.MostSeats);
        bool any = false;
        foreach (StateFunction office in offices)
        {
            bool ticked = office.Id == alsoElected || LinkedOffices.IsUsuallyElected(office);
            any = any || ticked;
            string words = office.ShownName + ", " + office.Seats + (office.Seats == 1 ? " seat" : " seats");
            ticks.Children.Add(new CheckBox { Name = "Elect:" + office.Id, Content = words, IsChecked = ticked });
        }

        makeNew.IsChecked = !any;  // a state without an assembly gets one
    }

    /// <summary>The choice of a country with the offices ticked.</summary>
    /// <param name="choice">The rest of the choice.</param>
    /// <returns>The whole choice.</returns>
    public CountryChoice In(CountryChoice choice)
    {
        List<string> ticked = new List<string>();
        for (int i = 0; i < offices.Count; i++)
        {
            if (ticks.Children[i] is CheckBox { IsChecked: true })
            {
                ticked.Add(offices[i].Id);
            }
        }

        return choice with { OfficeIds = ticked, NewOffice = makeNew.IsChecked == true ? name : "", NewOfficeSeats = seats };
    }
}
