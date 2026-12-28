// ElectionsOpinion.cs (subset 3.3 Interface)
//
// WHAT: the page "Opinion" of the Elections window: what moves the opinion apart
// from the people themselves (luck, the wear of power, places, what the user
// writes), and how well polls see it.
//
// WHY NOT CALLED "CHANCE" ANY MORE: the name was taken for the chances that people
// change (a Protestant who becomes a Catholic). Those are in the page Changes.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Luck, events and polls (see the file header).</summary>
internal sealed class ElectionsOpinion : ElectionsPage
{
    /// <summary>Creates the page.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    public ElectionsOpinion(ElectionDesk desk)
        : base(desk)
    {
        ChangesWithTime = true;
    }

    /// <inheritdoc/>
    protected override Control Make(Society society)
    {
        StackPanel page = new StackPanel { Spacing = 4 };
        page.Children.Add(Heading("What moves the opinion", "At 0 everywhere, only the people and their traits decide, and elections change slowly. Move a slider and look at the lines on the right."));
        page.Children.Add(Setting("Swings", SettingKeys.Swings, "Change swings", 0, 10, 0.5, society.Swings, (now, value) => now with { Swings = value }, "Parties become fashionable and go out of fashion, little by little, everywhere at once. A last small swing comes in the days before a vote, after the last poll."));
        page.Children.Add(Setting("Surprises", SettingKeys.Surprises, "Change surprises", 0, 10, 0.5, society.Surprises, (now, value) => now with { Surprises = value }, "Scandals, crises and successes strike one party suddenly, then are forgotten. The latest ones are told under the results."));
        page.Children.Add(Setting("Wear of power", SettingKeys.WearOfPower, "Change wear of power", 0, 10, 0.5, society.WearOfPower, (now, value) => now with { WearOfPower = value }, "The parties that govern lose support as long as they govern, and find it again in opposition. It makes power change hands."));
        page.Children.Add(Setting("Local touch", SettingKeys.LocalTouch, "Change local differences", 0, 10, 0.5, society.LocalDifferences, (now, value) => now with { LocalDifferences = value }, "How much one district differs from the next, for reasons nobody measured. It matters for voting systems with districts, and for the provinces coloured by their votes."));
        page.Children.Add(Setting("Turnout", SettingKeys.Turnout, "Change turnout", 5, 100, 1, society.Turnout, (now, value) => now with { Turnout = value }, "How many of 100 people who can vote do it, on average. Who votes more than others is set in the column Go and vote of the page Parties."));

        page.Children.Add(Heading("Published polls", "Each institute asks some people at each cycle and publishes the answer: the dots of the chart. They are wrong like real ones, for two reasons: they ask only a few people, "
            + "and each institute leans a little to one side. The lines of the chart are the true opinion, which nobody in the country knows."));
        page.Children.Add(Setting("Institutes", SettingKeys.Institutes, "Change number of institutes", 0, 20, 1, society.Institutes, (now, value) => now with { Institutes = (int)value }, "How many institutes publish polls. 0: there are no polls (before the 20th century, for example)."));
        page.Children.Add(Setting("Lean", SettingKeys.PollSlant, "Change lean of polls", 0, 10, 0.5, society.PollSlant, (now, value) => now with { PollSlant = value }, "How much an institute is usually wrong about a party, in points of percentage, always on the same side."));
        page.Children.Add(InTime(Line(Word("Each asks"), new NumberField("PollSample", society.PollSample, 10, 1_000_000, value => Desk.ChangeSettings("Change size of polls", now => now with { PollSample = (int)value }), true, 80), Word("people")), "", SettingKeys.PollSample));

        page.Children.Add(Heading("Your own events", "Write what happened in your world: a war won, a scandal, a famine. It moves the opinion about one party from that year on, then is slowly forgotten."));
        foreach (OpinionEvent item in society.Events)
        {
            page.Children.Add(EventCard(society, item));
        }

        Button add = Push("+ Add an event", AddEvent);
        add.IsEnabled = society.Parties.Count > 0;
        page.Children.Add(add);
        return page;
    }

    private Control Setting(string word, string key, string name, double low, double high, double step, double value, Func<Society, double, Society> with, string info)
    {
        SliderRow slider = new SliderRow(word, low, high, step, number => NumberField.Write(number)) { Value = value, Name = word };
        FollowInTime(slider, name, with);
        return InTime(new Border { Width = 360, Child = slider }, info, key);
    }

    private Control EventCard(Society society, OpinionEvent item)
    {
        // Only the parties of that year, or the list would hold hundreds of names; and the one chosen, whatever happens.
        List<Party> parties = new List<Party>(society.Parties).FindAll(one => one.ExistsAt(item.Year) || one.Id == item.PartyId);
        ComboBox party = new ComboBox { Name = "EventParty:" + item.Id, ItemsSource = parties.ConvertAll(one => one.NameInShort), SelectedIndex = parties.FindIndex(one => one.Id == item.PartyId), MinHeight = 28 };
        party.SelectionChanged += (sender, e) => ChangeEvent(item.Id, "Change event", now => party.SelectedIndex < 0 ? now : now with { PartyId = parties[party.SelectedIndex].Id });

        // "among everybody", then every value of every trait.
        List<(string? Trait, string? Value, string Name)> groups = new List<(string?, string?, string)> { (null, null, "everybody") };
        foreach (Trait trait in society.Traits)
        {
            foreach (TraitValue value in trait.Values)
            {
                groups.Add((trait.Id, value.Id, trait.Name + ": " + value.Name));
            }
        }

        ComboBox among = new ComboBox { Name = "EventAmong:" + item.Id, ItemsSource = groups.ConvertAll(one => one.Name), SelectedIndex = Math.Max(0, groups.FindIndex(one => one.Value == item.OnlyValue)), MinHeight = 28, MaxWidth = 190 };
        among.SelectionChanged += (sender, e) => ChangeEvent(item.Id, "Change event", now => now with { OnlyTrait = groups[Math.Max(0, among.SelectedIndex)].Trait, OnlyValue = groups[Math.Max(0, among.SelectedIndex)].Value });

        StackPanel content = new StackPanel { Spacing = 2 };
        content.Children.Add(Line(
            Word("In"), new NumberField("EventYear:" + item.Id, item.Year, -1e6, 1e6, year => ChangeEvent(item.Id, "Change event", now => now with { Year = year })),
            new TextField("EventName:" + item.Id, item.Name, text => ChangeEvent(item.Id, "Rename event", now => now with { Name = text })) { Width = 230 },
            Cross("Remove this event", () => Desk.Change("Remove event", now => now with { Events = new List<OpinionEvent>(now.Events).FindAll(one => one.Id != item.Id) }))));
        LeaningCell strength = new LeaningCell("EventStrength:" + item.Id, item.Strength, "People", society.FindParty(item.PartyId)?.Name ?? "the party",
            value => Desk.Try(now => WithEvent(now, item.Id, one => one with { Strength = value })), value => ChangeEvent(item.Id, "Change event", now => now with { Strength = value })) { Width = LeaningCell.UsualWidth };
        content.Children.Add(Line(Word("people like"), party, strength, Word("among"), among));
        return new Border { Classes = { "card" }, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 4), Margin = new Thickness(0, 2), Child = content };
    }

    private static Society WithEvent(Society society, string eventId, Func<OpinionEvent, OpinionEvent> change)
    {
        return society with { Events = new List<OpinionEvent>(society.Events).ConvertAll(one => one.Id == eventId ? change(one) : one) };
    }

    private void ChangeEvent(string eventId, string name, Func<OpinionEvent, OpinionEvent> change)
    {
        Desk.Change(name, now => WithEvent(now, eventId, change));
    }

    private void AddEvent()
    {
        Desk.Change("Add event", now =>
        {
            double year = Math.Round((now.Start + now.End) / 2);
            Party party = new List<Party>(now.Parties).Find(one => one.ExistsAt(year)) ?? now.Parties[0];
            return now with { Events = new List<OpinionEvent>(now.Events) { new OpinionEvent(SocietyBook.NewId("ev"), year, "Scandal", party.Id) } };
        });
    }
}
