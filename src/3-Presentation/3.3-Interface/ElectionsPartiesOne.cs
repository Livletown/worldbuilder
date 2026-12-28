// ElectionsPartiesOne.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsParties class ("partial class"): the settings
// of the party clicked (PartyBoxes.cs), its place, and adding a party. What is not
// needed to run elections (tags, notes, splitting) is in the Parties window.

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
        PartyBoxes boxes = new PartyBoxes(party, society, (name, change) => Desk.ChangeParty(party.Id, name, change));
        (string? previous, string? next) = Neighbours(party.Id);
        Button more = Push("More...", () => PartyRequested?.Invoke(this, party.Id));
        more.Name = "PartyMore";
        ToolTip.SetTip(more, "The Parties window: what it comes from, split it, merge it, its results, its tags");
        StackPanel settings = new StackPanel { Spacing = 4 };
        settings.Children.Add(Line(boxes.Colour(), Word("Long name"), boxes.LongName(220),
            MoveButton(party.Id, "Previous", "Move to the left", previous), MoveButton(party.Id, "Next", "Move to the right", next),
            more, Push("Remove", () => Desk.Change("Remove party", now => SocietyEditing.WithoutParty(now, party.Id)))));
        settings.Children.Add(Line(Word("Short name"), boxes.ShortName(), boxes.Founded(), boxes.Dissolved()));
        return new Border { Classes = { "card" }, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(8), Child = settings };
    }

    // The parties shown at the left and at the right of one: it changes places with them.
    private (string? Previous, string? Next) Neighbours(string partyId)
    {
        int place = shown.FindIndex(one => one.Id == partyId);
        return (place > 0 ? shown[place - 1].Id : null, place >= 0 && place < shown.Count - 1 ? shown[place + 1].Id : null);
    }

    private Button MoveButton(string partyId, string icon, string tip, string? otherId)
    {
        Button button = UiIcon.ButtonWith(icon, tip);
        button.IsEnabled = otherId != null;
        button.Click += (sender, e) => Exchange(partyId, otherId!);
        return button;
    }

    private void Exchange(string partyId, string otherId)
    {
        Desk.Change("Move party", now =>
        {
            List<Party> parties = new List<Party>(now.Parties);
            int one = parties.FindIndex(party => party.Id == partyId);
            int other = parties.FindIndex(party => party.Id == otherId);
            if (one < 0 || other < 0)
            {
                return now;
            }

            (parties[one], parties[other]) = (parties[other], parties[one]);
            return now with { Parties = parties };
        });
    }

    // A new party can be voted for in the year looked at: from the start in a country whose parties are always there.
    private void AddParty()
    {
        Desk.Change("Add party", now =>
        {
            string name = ElectionsPeople.FreeName("New party", new List<Party>(now.Parties).ConvertAll(one => one.Name));
            Party party = new Party(SocietyBook.NewId("pa"), name) { Colour = ElectionColours.FreeIn(now, null) };
            openParty = party.Id;
            return SocietyEditing.WithParty(now, party);
        });
    }
}
