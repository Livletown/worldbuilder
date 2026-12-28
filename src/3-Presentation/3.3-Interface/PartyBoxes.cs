// PartyBoxes.cs (subset 3.3 Interface)
//
// WHAT: the boxes for what a party is: its colour, its two names, its years. The
// Parties window and the page Parties of the Elections window both use them.
// Each box is one undo step, taken when Enter is pressed or the box is left.

using System;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the boxes of one party (see the file header).</summary>
internal sealed class PartyBoxes
{
    private readonly Party party;
    private readonly Society country;
    private readonly Action<string, Func<Party, Party>> change;

    /// <summary>Prepares the boxes.</summary>
    /// <param name="party">The party.</param>
    /// <param name="country">Its country.</param>
    /// <param name="change">Changes the party on the map: the name of the undo step, and what becomes of the party.</param>
    public PartyBoxes(Party party, Society country, Action<string, Func<Party, Party>> change)
    {
        this.party = party;
        this.country = country;
        this.change = change;
    }

    /// <summary>Its colour.</summary>
    /// <returns>The button.</returns>
    public Control Colour()
    {
        return new ColourButton(party.Colour, party.Name, colour => change("Change party colour", now => now with { Colour = colour }));
    }

    /// <summary>Its long name.</summary>
    /// <param name="width">The width of the box.</param>
    /// <returns>The box.</returns>
    public Control LongName(double width)
    {
        return new TextField("PartyName", party.Name, text => change("Rename party", now => now with { Name = text })) { Width = width };
    }

    /// <summary>Its short name, with an idea made of the initials of the long one.</summary>
    /// <returns>The box and its explanation.</returns>
    public Control ShortName()
    {
        string idea = Party.InitialsOf(party.Name);
        TextField box = new TextField("PartyShortName", party.ShortName, text => change("Change short name of party", now => now with { ShortName = text }))
        {
            MayBeEmpty = true, Width = 130, PlaceholderText = idea.Length > 0 ? "such as " + idea : "none",
        };
        return InfoButton.Beside(box, "An abbreviation or a shorter name, such as " + (idea.Length > 0 ? idea : "UVP") + ". It is written where there is little room: over the columns, beside the lines of the chart, in the sentence of the results and on the map. "
            + "Leave it empty to write the long name everywhere.");
    }

    /// <summary>"[x] Founded in [1950]": without the tick, it is there from the start.</summary>
    /// <returns>The line.</returns>
    public Control Founded()
    {
        return Year("Founded in", "PartyFrom", party.From, country.Start, (now, year) => now with { From = year });
    }

    /// <summary>"[x] Dissolved in [1990]": without the tick, it is there to the end.</summary>
    /// <returns>The line.</returns>
    public Control Dissolved()
    {
        return Year("Dissolved in", "PartyUntil", party.Until, country.End, (now, year) => now with { Until = year });
    }

    private StackPanel Year(string words, string name, double? year, double usual, Func<Party, double?, Party> with)
    {
        CheckBox tick = new CheckBox { Name = name + "Tick", Content = words, IsChecked = year != null };
        NumberField box = new NumberField(name, year ?? usual, -1e6, 1e6, value => change("Change party years", now => with(now, value))) { IsEnabled = year != null };
        tick.IsCheckedChanged += (sender, e) => change("Change party years", now => with(now, tick.IsChecked == true ? usual : null));
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Avalonia.Thickness(0, 0, 14, 0) };
        line.Children.Add(tick);
        line.Children.Add(box);
        return line;
    }
}
