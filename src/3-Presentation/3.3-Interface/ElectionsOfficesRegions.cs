// ElectionsOfficesRegions.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsOffices class ("partial class"): what a law
// says about regions (or substates, or estates) and about time: which trait the
// seats or the electors are counted by, how many each region gets, and whether all
// the seats are renewed together or a third at a time.
//
// WHY THE SUBSTATES ARE OFFERED EVEN WHEN THE PEOPLE HAVE NO SUCH TRAIT: whoever
// wants two senators per substate thinks of the map, not of traits. Choosing them
// here adds the trait and uses it, in one undo step.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Regions and renewal in a law (see the file header).</summary>
internal sealed partial class ElectionsOffices
{
    private const int MostElectorsPerRegion = 1000;
    private const int UsualElectorsForEach = 2;

    // "a third" is the name of 3 parts: its place is the number of parts less 1.
    private static readonly string[] PartNames = { "all the seats", "a half", "a third", "a quarter", "a fifth", "a sixth" };

    // In the order of SeatSharing.
    private static readonly string[] SharingNames = { "by its people", "by its voters", "the same number each", "numbers I choose" };

    // "At each election, [a third] of the seats is renewed: each member sits 6 years".
    private WrapPanel PartsLine(string electionId, ElectionLaw law)
    {
        List<string> names = new List<string>(PartNames);
        int parts = Math.Max(1, law.Parts);
        if (parts > names.Count)
        {
            names.Add("1 in " + parts);  // a number written by hand in the file
        }

        ComboBox box = new ComboBox { Name = "Parts", ItemsSource = names, SelectedIndex = Math.Min(parts, names.Count) - 1, MinHeight = 28 };
        box.SelectionChanged += (sender, e) =>
        {
            if (box.SelectedIndex >= 0 && box.SelectedIndex < PartNames.Length)
            {
                ChangeLaw(electionId, "Change renewal of seats", now => now with { Parts = box.SelectedIndex + 1 });
            }
        };
        string sits = parts == 1 ? "" : ": each member sits " + NumberField.Write(law.TermYears * parts) + " years";
        return Line(Word("Each time, renew"), box, Word(sits), new InfoButton("All the seats at once is the most common. With a third, only one seat out of three is up at each election, and those elected keep their seat for three elections: "
            + "the Senate of the United States elects a third of its members every 2 years, for 6 years.\n\nThe first election fills every seat."));
    }

    // "Seats are counted [for each Substates] [the same number each]".
    private WrapPanel RegionsLine(Society society, string electionId, ElectionLaw law)
    {
        AttributeBook book = Desk.Editor.Attributes;
        List<Trait> traits = new List<Trait>(society.Traits);
        List<string> names = new List<string> { "for the whole country" };
        names.AddRange(traits.ConvertAll(trait => "for each of: " + trait.Name));
        List<TraitSource> substates = MapTraits.Free(book, society).FindAll(source => source.UnderStateId != null);
        names.AddRange(substates.ConvertAll(source => "for each of: " + source.Name + " (from the map)"));
        ComboBox box = new ComboBox { Name = "SeatsBy", ItemsSource = names, SelectedIndex = 1 + traits.FindIndex(trait => trait.Id == law.SeatsByTrait), MinHeight = 28, MaxWidth = 300 };
        box.SelectionChanged += (sender, e) =>
        {
            int trait = box.SelectedIndex - 1;
            if (trait >= traits.Count)
            {
                TakeSubstates(electionId, substates[trait - traits.Count]);
            }
            else
            {
                ChangeLaw(electionId, "Change how seats are counted", now => WithNumbers(society, now with { SeatsByTrait = trait < 0 ? null : traits[trait].Id }));
            }
        };
        bool electors = law.System == VotingSystem.Electors;
        List<Control> controls = new List<Control> { Word(electors ? "Electors are counted" : "Seats are counted"), box };
        if (society.FindTrait(law.SeatsByTrait) != null)
        {
            ComboBox sharing = new ComboBox { Name = "Sharing", ItemsSource = SharingNames, SelectedIndex = (int)law.Sharing, MinHeight = 28 };
            sharing.SelectionChanged += (sender, e) => ChangeLaw(electionId, "Change sharing of seats", now => WithNumbers(society, now with { Sharing = (SeatSharing)Math.Max(0, sharing.SelectedIndex) }));
            controls.Add(sharing);
        }

        controls.Add(new InfoButton("Choose Substates to vote state by state, Region to give each region its own seats, or Estate to give nobles, clergy and commoners theirs. "
            + "Each gets seats by its number of people, by its number of voters, the same number (a senate), or the numbers you write."));
        return Line(controls.ToArray());
    }

    // The numbers of the regions: how many electors, how many for each at first, or one box for each region.
    private void AddRegionNumbers(StackPanel settings, Society society, string electionId, ElectionLaw law)
    {
        Trait? trait = society.FindTrait(law.SeatsByTrait);
        bool electors = law.System == VotingSystem.Electors;
        if (trait == null)
        {
            if (electors || law.System == VotingSystem.RegionsFirst)
            {
                settings.Children.Add(Remark("Choose what the regions are. For the whole country together, the first party takes everything."));
            }

            return;
        }

        if (law.Sharing == SeatSharing.Chosen)
        {
            AddChosenNumbers(settings, trait, electionId, law);
            return;
        }

        List<Control> line = new List<Control>();
        if (electors)
        {
            line.Add(new NumberField("Electors", law.ElectorCount, 1, ElectionLaw.MostSeats, value => ChangeLaw(electionId, "Change number of electors", now => now with { ElectorCount = (int)value }), true, 60));
            line.Add(Word(law.Sharing == SeatSharing.Same ? "electors in all" : "electors in all,"));
        }

        if (law.Sharing != SeatSharing.Same)
        {
            line.Add(Word(electors ? "with" : "With"));
            line.Add(new NumberField("ForEach", law.SeatsForEach, 0, MostElectorsPerRegion, value => ChangeLaw(electionId, "Change seats for each", now => now with { SeatsForEach = (int)value }), true, 50));
            line.Add(Word("for each before the others are shared"));
            line.Add(new InfoButton("These protect the small ones. In the United States, each state has 2 electors like its 2 senators, then more by its people: 538 in all."));
        }

        if (line.Count > 0)
        {
            settings.Children.Add(Line(line.ToArray()));
        }
    }

    // One small box for each region, and their sum.
    private void AddChosenNumbers(StackPanel settings, Trait trait, string electionId, ElectionLaw law)
    {
        WrapPanel boxes = new WrapPanel();
        double sum = 0;
        foreach (TraitValue value in trait.Values)
        {
            double number = law.SeatsOf.Of(value.Id);
            sum += Math.Max(0, number);
            NumberField box = new NumberField("SeatsOf:" + value.Id, number, 0, ElectionLaw.MostSeats, seats => ChangeLaw(electionId, "Change seats of " + value.Name, now => now with { SeatsOf = now.SeatsOf.With(value.Id, seats) }), true, 46);
            TextBlock name = Word(value.Name);
            name.Width = 96;
            name.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
            ToolTip.SetTip(name, value.Name);
            boxes.Children.Add(Line(name, box));
        }

        settings.Children.Add(boxes);
        if (law.System == VotingSystem.Electors)
        {
            settings.Children.Add(Remark(NumberField.Write(sum) + " electors in all."));
        }
        else if (sum != law.Seats)
        {
            settings.Children.Add(Remark("Together " + NumberField.Write(sum) + ", for " + law.Seats + " seats: the seats are shared in the same proportions."));
        }
    }

    // Numbers to write by hand begin with likely ones (the starting shares of the people), also for another trait.
    private static ElectionLaw WithNumbers(Society society, ElectionLaw law)
    {
        Trait? trait = society.FindTrait(law.SeatsByTrait);
        if (law.Sharing != SeatSharing.Chosen || trait == null || new List<TraitValue>(trait.Values).Exists(value => law.SeatsOf.Of(value.Id) > 0))
        {
            return law;
        }

        NumberTable seats = law.SeatsOf;
        int[] numbers = UsualNumbers.For(society, trait, law with { Sharing = SeatSharing.ByPeople });
        for (int i = 0; i < numbers.Length; i++)
        {
            seats = seats.With(trait.Values[i].Id, numbers[i]);
        }

        return law with { SeatsOf = seats };
    }

    // Systems with regions need some: the substates when there are any, else the trait used before.
    private void ChangeSystem(string electionId, VotingSystem system, int seats)
    {
        Society? society = Desk.Society;
        if (society == null)
        {
            return;
        }

        bool needsRegions = system is VotingSystem.RegionsFirst or VotingSystem.Electors;
        OfficeElection? election = society.FindElection(electionId);
        bool hasRegions = election != null && openLaw < election.Laws.Count && society.FindTrait(election.Laws[openLaw].SeatsByTrait) != null;
        if (needsRegions && !hasRegions)
        {
            AttributeBook book = Desk.Editor.Attributes;
            Trait? there = Substates.TraitIn(book, society);
            TraitSource? onMap = MapTraits.Free(book, society).Find(source => source.UnderStateId != null);
            if (there == null && onMap != null)
            {
                TakeSubstates(electionId, onMap, now => WithRegions(now, system, seats));
                return;
            }

            there ??= new List<Trait>(society.Traits).Find(trait => trait.Change == TraitChange.Never && trait.Values.Count > 1);
            ChangeLaw(electionId, "Change voting system", now => WithNumbers(society, WithRegions(now, system, seats) with { SeatsByTrait = there?.Id }));
            return;
        }

        ChangeLaw(electionId, "Change voting system", now => now with { System = system, Seats = seats });
    }

    // The usual numbers of these two systems: the same seats for each region, or some electors for each and more by people.
    private static ElectionLaw WithRegions(ElectionLaw law, VotingSystem system, int seats)
    {
        ElectionLaw changed = law with { System = system, Seats = seats };
        return system == VotingSystem.RegionsFirst ? changed with { Sharing = SeatSharing.Same } : changed with { SeatsForEach = UsualElectorsForEach };
    }

    // Adds the substates to the people and counts the seats by them, in one undo step.
    private void TakeSubstates(string electionId, TraitSource source, Func<ElectionLaw, ElectionLaw>? also = null)
    {
        AttributeBook book = Desk.Editor.Attributes;
        int index = openLaw;
        Desk.Change("Count seats by substate", now =>
        {
            Society with = MapTraits.Added(book, now, source, UsualCountry.PeopleId(book));
            OfficeElection election = with.FindElection(electionId)!;
            ElectionLaw law = election.Laws[Math.Min(index, election.Laws.Count - 1)];
            ElectionLaw changed = (also == null ? law : also(law)) with { SeatsByTrait = with.Traits[^1].Id };
            return SocietyEditing.WithElection(with, SocietyEditing.WithLaw(election, law, WithNumbers(with, changed)));
        });
    }
}
