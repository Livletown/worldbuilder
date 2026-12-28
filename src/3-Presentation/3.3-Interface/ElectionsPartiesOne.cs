// ElectionsPartiesOne.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsParties class ("partial class"): the settings
// of the party clicked (name, colour, place, years), and adding a party.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The settings of one party (see the file header).</summary>
internal sealed partial class ElectionsParties
{
    private Control PartySettings(Society society, int index)
    {
        Party party = society.Parties[index];
        StackPanel settings = new StackPanel { Spacing = 4 };
        settings.Children.Add(Line(
            new ColourButton(party.Colour, party.Name, colour => Desk.ChangeParty(party.Id, "Change party colour", now => now with { Colour = colour })),
            new TextField("PartyName", party.Name, text => Desk.ChangeParty(party.Id, "Rename party", now => now with { Name = text })) { Width = 220 },
            MoveButton(party.Id, "Previous", "Move to the left", -1, index > 0), MoveButton(party.Id, "Next", "Move to the right", 1, index < society.Parties.Count - 1),
            Push("Remove", () => Desk.Change("Remove party", now => SocietyEditing.WithoutParty(now, party.Id)))));
        settings.Children.Add(Line(YearLine(party, "Founded in", "PartyFrom", party.From, society.Start, (now, year) => now with { From = year }),
            YearLine(party, "Dissolved in", "PartyUntil", party.Until, society.End, (now, year) => now with { Until = year })));
        return new Border { Classes = { "card" }, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(8), Child = settings };
    }

    private Button MoveButton(string partyId, string icon, string tip, int by, bool canMove)
    {
        Button button = UiIcon.ButtonWith(icon, tip);
        button.IsEnabled = canMove;
        button.Click += (sender, e) => Move(partyId, by);
        return button;
    }

    // "[x] Founded in [1950]": without the tick, the party is there from the start (or to the end).
    private WrapPanel YearLine(Party party, string words, string name, double? year, double usual, Func<Party, double?, Party> with)
    {
        CheckBox tick = new CheckBox { Content = words, IsChecked = year != null };
        NumberField box = new NumberField(name, year ?? usual, -1e6, 1e6, value => Desk.ChangeParty(party.Id, "Change party years", now => with(now, value))) { IsEnabled = year != null };
        tick.IsCheckedChanged += (sender, e) => Desk.ChangeParty(party.Id, "Change party years", now => with(now, tick.IsChecked == true ? usual : null));
        return Line(tick, box);
    }

    private void Move(string partyId, int by)
    {
        Desk.Change("Move party", now =>
        {
            List<Party> parties = new List<Party>(now.Parties);
            int from = parties.FindIndex(one => one.Id == partyId);
            if (from < 0 || from + by < 0 || from + by >= parties.Count)
            {
                return now;
            }

            (parties[from], parties[from + by]) = (parties[from + by], parties[from]);
            return now with { Parties = parties };
        });
    }

    private void AddParty()
    {
        Desk.Change("Add party", now =>
        {
            string name = ElectionsPeople.FreeName("New party", new List<Party>(now.Parties).ConvertAll(one => one.Name));
            Party party = new Party(SocietyBook.NewId("pa"), name) { Colour = FreeColour(now) };
            openParty = party.Id;
            return SocietyEditing.WithParty(now, party);
        });
    }

    // The first usual colour no party has yet.
    private static Model.Attributes.MapColour FreeColour(Society society)
    {
        List<Party> parties = new List<Party>(society.Parties);
        for (int i = 0; i < ElectionColours.Count; i++)
        {
            if (!parties.Exists(one => one.Colour == ElectionColours.At(i)))
            {
                return ElectionColours.At(i);
            }
        }

        return ElectionColours.At(society.Parties.Count);
    }
}
