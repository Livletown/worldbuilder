// ElectionsOfficesLaw.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsOffices class ("partial class"): the laws of
// the open election. The first law holds from the start; each reform replaces it
// from its year on. A law says how often, how many seats, how votes become seats,
// and who can vote (VoterRuleBoard.cs).
//
// WHY ONLY THE SETTINGS THAT MATTER ARE SHOWN: a threshold means nothing in
// districts, and a bonus nothing without a proportional vote.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The laws of an election (see the file header).</summary>
internal sealed partial class ElectionsOffices
{
    // In the order of VotingSystem.
    private static readonly string[] SystemNames =
    {
        "Proportional", "Proportional with a bonus", "Districts, one round", "Districts, two rounds", "One round", "Two rounds",
    };

    private static readonly string[] SystemExplanations =
    {
        "Each party gets its share of the seats.",
        "The first party gets extra seats, the others share the rest.",
        "One seat for each district: the first there wins it.",
        "The same, with a second round between the first two.",
        "The first one wins, even without a majority.",
        "Without a majority, a second round between the first two.",
    };

    private VoterRule? justAddedBlock;  // the question just put in "who can vote": the new page opens its values

    private void AddLaws(StackPanel settings, Society society, OfficeElection election)
    {
        openLaw = Math.Clamp(openLaw, 0, election.Laws.Count - 1);
        WrapPanel tabs = LawTabs(election);
        tabs.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        Control laws = Heading("Laws", "A law holds until the next reform. Add a reform to change the voting system, the term or the right to vote in the middle of the history.");
        laws.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        laws.Margin = new Thickness(0, 0, 10, 0);
        DockPanel title = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        title.Children.Add(laws);
        title.Children.Add(tabs);
        settings.Children.Add(title);
        ElectionLaw law = Fitted(election, election.Laws[openLaw]);
        if (openLaw > 0)
        {
            settings.Children.Add(Line(Word("This reform holds from"),
                new NumberField("LawFrom", law.From ?? society.Start, -1e6, 1e6, year => ChangeReformYear(election.Id, year)),
                Cross("Remove this reform", () => Desk.ChangeElection(election.Id, "Remove reform", now => openLaw < now.Laws.Count ? SocietyEditing.WithLaw(now, now.Laws[openLaw], null) : now))));
        }

        StateFunction? office = Desk.Editor.Characters.FindFunction(election.OfficeId);
        Action<double> changeSeats = seats => ChangeLaw(election.Id, "Change seats", now => now.ForSeats((int)seats));
        if (office != null)
        {
            changeSeats = seats => ChangeOffice(office.Id, now => now with { Seats = (int)seats });
        }

        settings.Children.Add(Line(Word("An election every"), new NumberField("Term", law.TermYears, 0.01, 1000, years => ChangeLaw(election.Id, "Change term", now => now with { TermYears = years }), false, 50),
            Word(law.TermYears == 1 ? "year for" : "years for"),
            new NumberField("Seats", law.Seats, 1, ElectionLaw.MostSeats, changeSeats, true, 60),
            Word(law.Seats == 1 ? "seat" : "seats"), new InfoButton((office != null ? "The seats are those of the office on the map, the same in every reform: changed here, they change there too.\n\n" : "")
                + "With one seat (a president), one party wins everything. With several, the seats are shared as chosen below. A term is rounded to whole cycles (page People).")));

        WrapPanel system = Line(SystemChoice(election.Id, law));
        settings.Children.Add(system);
        AddSystemSettings(settings, system, society, election.Id, law);

        settings.Children.Add(Heading("Who can vote", "Drag blocks into the rule, or click on them. A blue block asks one question about a trait: choose the trait and the values in its round fields, and click on is to turn it into is not.\n\n"
            + "The green blocks join questions: and (all must be true), or (at least one), not (none). Drop them on a question to take it in, and drop questions in their empty places. Click on the word itself to change it.\n\nDrag a block out of the rule to remove it."));
        VoterRule? justAdded = justAddedBlock;
        justAddedBlock = null;
        Board = new VoterRuleBoard(Desk, society, law.WhoVotes, justAdded, (rule, added) =>
        {
            justAddedBlock = added;
            ChangeLaw(election.Id, "Change who can vote", now => now with { WhoVotes = rule });
        });
        settings.Children.Add(Board);
        CheckBox compulsory = new CheckBox { Name = "Compulsory", Content = "They must vote", IsChecked = law.Compulsory };
        compulsory.IsCheckedChanged += (sender, e) => ChangeLaw(election.Id, "Change compulsory voting", now => now with { Compulsory = compulsory.IsChecked == true });
        settings.Children.Add(InfoButton.Beside(compulsory, "Voting is compulsory: almost everybody who can vote does, even those who like no party."));
    }

    // "From the start | From 1950 | + Reform".
    private WrapPanel LawTabs(OfficeElection election)
    {
        WrapPanel tabs = Line();
        for (int i = 0; i < election.Laws.Count; i++)
        {
            int index = i;  // each button needs its own number
            string words = i == 0 ? "From the start" : "From " + NumberField.Write(election.Laws[i].From ?? 0);
            RadioButton tab = new RadioButton { Name = "Law:" + i, Content = words, GroupName = "Laws", IsChecked = i == openLaw, Classes = { "tool" }, Margin = new Thickness(0, 0, 4, 0) };
            tab.Click += (sender, e) =>
            {
                openLaw = index;
                MakeAgain();
            };
            tabs.Children.Add(tab);
        }

        tabs.Children.Add(Push("+ Reform", () => AddReform(election.Id)));
        return tabs;
    }

    // How votes become seats: a list, each system with its explanation under it.
    private WrapPanel SystemChoice(string electionId, ElectionLaw law)
    {
        List<VotingSystem> systems = new List<VotingSystem>(Enum.GetValues<VotingSystem>()).FindAll(system => ElectionLaw.IsForOneWinner(system) == (law.Seats == 1));
        ComboBox box = new ComboBox
        {
            Name = "System", ItemsSource = systems, SelectedIndex = systems.IndexOf(law.System), MinHeight = 28,
            ItemTemplate = new FuncDataTemplate<VotingSystem>((system, _) => SystemWords(system)),
            SelectionBoxItemTemplate = new FuncDataTemplate<VotingSystem>((system, _) => new TextBlock { Text = SystemNames[(int)system] }),
        };
        ToolTip.SetTip(box, SystemExplanations[(int)law.System]);
        box.SelectionChanged += (sender, e) =>
        {
            if (box.SelectedIndex >= 0)
            {
                ChangeLaw(electionId, "Change voting system", now => now with { System = systems[box.SelectedIndex], Seats = law.Seats });
            }
        };
        return Line(Word("Voting system"), box);
    }

    private static StackPanel SystemWords(VotingSystem system)
    {
        StackPanel words = new StackPanel();
        words.Children.Add(new TextBlock { Text = SystemNames[(int)system], FontWeight = FontWeight.SemiBold });
        words.Children.Add(new TextBlock { Text = SystemExplanations[(int)system], FontSize = 12 });
        return words;
    }

    // The settings of the chosen system only: its sliders beside it, the rest under it.
    private void AddSystemSettings(StackPanel settings, WrapPanel beside, Society society, string electionId, ElectionLaw law)
    {
        if (law.HasOneWinner)
        {
            return;
        }

        bool proportional = law.System is VotingSystem.Proportional or VotingSystem.ProportionalWithBonus;
        if (law.System == VotingSystem.ProportionalWithBonus)
        {
            beside.Children.Add(LawSlider("Bonus", "Change bonus", electionId, 5, 60, 5, law.Bonus, (now, value) => now with { Bonus = value }, "This part of the seats goes to the first party; the others are shared by everybody, the first party included."));
        }

        if (proportional)
        {
            beside.Children.Add(LawSlider("Threshold", "Change threshold", electionId, 0, 20, 0.5, law.Threshold, (now, value) => now with { Threshold = value }, "A party with a smaller share of the votes gets no seat."));
        }

        if (society.Traits.Count == 0)
        {
            return;
        }

        List<Trait> traits = new List<Trait>(society.Traits);
        List<string> names = new List<string> { "for the whole country" };
        names.AddRange(traits.ConvertAll(trait => "for each " + trait.Name));
        ComboBox box = new ComboBox { Name = "SeatsBy", ItemsSource = names, SelectedIndex = 1 + traits.FindIndex(trait => trait.Id == law.SeatsByTrait), MinHeight = 28 };
        box.SelectionChanged += (sender, e) => ChangeLaw(electionId, "Change how seats are counted", now => now with { SeatsByTrait = box.SelectedIndex <= 0 ? null : traits[box.SelectedIndex - 1].Id });
        WrapPanel line = Line(Word("Seats are counted"), box);
        if (society.FindTrait(law.SeatsByTrait) != null)
        {
            ComboBox sharing = new ComboBox { Name = "Sharing", ItemsSource = new[] { "by its people", "by its voters", "the same number each" }, SelectedIndex = (int)law.Sharing, MinHeight = 28 };
            sharing.SelectionChanged += (sender, e) => ChangeLaw(electionId, "Change sharing of seats", now => now with { Sharing = (SeatSharing)Math.Max(0, sharing.SelectedIndex) });
            line.Children.Add(sharing);
        }

        line.Children.Add(new InfoButton("Choose a trait such as Region to give each region its own seats, or Estate to give nobles, clergy and commoners theirs. "
            + "Seats go to each by its number of people, by its number of voters, or the same number each (a senate)."));
        settings.Children.Add(line);
    }

    private Control LawSlider(string word, string name, string electionId, double low, double high, double step, double value, Func<ElectionLaw, double, ElectionLaw> with, string info)
    {
        SliderRow slider = new SliderRow(word, low, high, step, number => NumberField.Write(number) + " %") { Value = value, Name = word };
        int index = openLaw;
        Follow(slider, name, (society, number) =>
        {
            if (society.FindElection(electionId) is not OfficeElection election || index >= election.Laws.Count)
            {
                return society;
            }

            return SocietyEditing.WithElection(society, SocietyEditing.WithLaw(election, election.Laws[index], with(election.Laws[index], number)));
        });
        return InfoButton.Beside(new Border { Width = 240, Child = slider }, info);
    }

    private void ChangeLaw(string electionId, string name, Func<ElectionLaw, ElectionLaw> change)
    {
        Desk.ChangeLaw(electionId, openLaw, name, change);
    }

    // A reform begins as a copy of the law before it, in the middle of the time it would hold.
    private void AddReform(string electionId)
    {
        Desk.ChangeElection(electionId, "Add reform", now =>
        {
            ElectionLaw last = now.Laws[^1];
            Society society = Desk.Society!;
            ElectionLaw reform = last with { From = FreeYear(now, null, Math.Round(((last.From ?? society.Start) + society.End) / 2)) };
            OfficeElection election = SocietyEditing.WithLaw(now, null, reform);
            openLaw = new List<ElectionLaw>(election.Laws).FindIndex(law => ReferenceEquals(law, reform));
            return election;
        });
    }

    // The year wished, or the next one without a reform: two laws of the same year would contradict each other.
    private static double FreeYear(OfficeElection election, ElectionLaw? except, double year)
    {
        while (new List<ElectionLaw>(election.Laws).Exists(law => law.From == year && !ReferenceEquals(law, except)))
        {
            year++;
        }

        return year;
    }

    // The reforms stay in the order of their years, so the open one may get another place.
    private void ChangeReformYear(string electionId, double year)
    {
        Desk.ChangeElection(electionId, "Change year of reform", now =>
        {
            ElectionLaw changed = now.Laws[openLaw] with { From = FreeYear(now, now.Laws[openLaw], year) };
            OfficeElection election = SocietyEditing.WithLaw(now, now.Laws[openLaw], changed);
            openLaw = new List<ElectionLaw>(election.Laws).FindIndex(law => ReferenceEquals(law, changed));
            return election;
        });
    }
}
