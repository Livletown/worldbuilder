// HistoricalModelCard.cs (subset 3.3 Interface)
//
// WHAT: one historical model, and how it is used: how it worked, which of its offices
// to take and what each becomes, how it fits the country (HistoricalModelCardFit.cs),
// its parties, and the button that does it.
//
// WHY THE LAWS SHOWN ARE THOSE THE COUNTRY WILL HAVE, not those of the book: the card
// makes the country at each choice, without putting it on the map, and reads it. "8
// seats, 2 for each of your substates" is what the user has to agree with.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.HistoricalElections;
using Worldbuilder.Model.MapElections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A historical model and its use (see the file header).</summary>
internal sealed partial class HistoricalModelCard : UserControl
{
    private const int MostRegionsNamed = 6;

    private readonly ElectionDesk desk;
    private readonly Action<Society, List<string>> made;
    private readonly StackPanel content = new StackPanel { Spacing = 6, Margin = new Thickness(0, 0, 14, 8) };
    private readonly ScrollViewer scroll = new ScrollViewer();
    private readonly List<OfficeRow> rows = new List<OfficeRow>();
    private readonly CheckBox partiesTick = new CheckBox { Name = "ModelParties" };
    private readonly StackPanel yearLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
    private readonly Button use = new Button { Name = "UseModel", Classes = { "accent" } };
    private ModelPlace place = new ModelPlace("", "", null, null);
    private Society? country;  // before the model
    private double from;

    /// <summary>Creates the card, empty until <see cref="Show"/>.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    /// <param name="made">Called with the country changed or made, and the IDs of the elections it got.</param>
    public HistoricalModelCard(ElectionDesk desk, Action<Society, List<string>> made)
    {
        this.desk = desk;
        this.made = made;
        scroll.Content = content;
        Content = scroll;
        partiesTick.IsCheckedChanged += (sender, e) => ChangeParties();
        use.Click += (sender, e) => Use();
    }

    /// <summary>The model shown, or null.</summary>
    internal HistoricalModel? Model { get; private set; }

    private bool WithParties
    {
        get { return partiesTick.IsChecked == true; }
    }

    private bool IsNewCountry
    {
        get { return place.SocietyId == null; }
    }

    /// <summary>Shows a model.</summary>
    /// <param name="entry">The model, and its offices to tick at first.</param>
    /// <param name="forPlace">For whom it is.</param>
    /// <param name="keep">True when only the map has changed: what the user chose for the same model stays, where it still exists.</param>
    public void Show(ModelEntry entry, ModelPlace forPlace, bool keep = false)
    {
        KeptChoices? kept = keep && Model == entry.Model && country != null ? Choices() : null;
        Model = null;  // nothing is worked out while the card is filled
        place = forPlace;
        partiesTick.IsChecked = kept == null ? IsNewCountry : kept.WithParties;
        Model = entry.Model;
        from = UsualCountry.Start(desk.Editor);
        MakeCountry();
        MakeRows(entry);
        if (kept != null)
        {
            TakeBack(kept);  // before Fill, which writes the year
        }

        Fill(entry.Model);
        scroll.Offset = kept == null ? default : scroll.Offset;
        RefreshChoices();
    }

    /// <summary>The country as it will be; null when no office is taken.</summary>
    /// <returns>The country, not on the map.</returns>
    internal Society? Result()
    {
        List<(ModelOffice Office, OfficeTarget Target)> taken = Taken();
        return Model == null || country == null || taken.Count == 0 ? null
            : ModelUse.Apply(country, new ModelChoice(Model, taken, Fits(), WithParties, from), desk.Editor.Attributes, UsualCountry.PeopleId(desk.Editor.Attributes));
    }

    /// <summary>The words under an office (for tests).</summary>
    /// <param name="office">Its name in the model.</param>
    /// <returns>The words.</returns>
    internal string LawWordsOf(string office)
    {
        return rows.Find(row => row.Office.Name == office)?.Law.Text ?? "";
    }

    private void Use()
    {
        if (Result() is Society result)
        {
            HashSet<string> before = new HashSet<string>(new List<OfficeElection>(country!.Elections).ConvertAll(one => one.Id), StringComparer.Ordinal);
            List<string> added = new List<OfficeElection>(result.Elections).ConvertAll(one => one.Id).FindAll(id => !before.Contains(id));
            foreach ((ModelOffice _, OfficeTarget target) in Taken())
            {
                added.AddRange(target.ElectionId == null ? Array.Empty<string>() : new[] { target.ElectionId });
            }

            made(result, added);
        }
    }

    // The country the model is added to. A new one has the people of the state, or none yet: the model brings them.
    private void MakeCountry()
    {
        if (place.SocietyId != null)
        {
            country = desk.Editor.Societies.Find(place.SocietyId);
            return;
        }

        int seed = Random.Shared.Next(1, int.MaxValue);
        if (place.State == null)
        {
            country = ModelUse.NewCountry(Model!, Model!.Name, seed);
            return;
        }

        (List<TraitSource> sources, int ticked) = UsualCountry.Sources(desk.Editor.Attributes, place.State.Id);
        double start = UsualCountry.Start(desk.Editor);
        CountryChoice choice = new CountryChoice(place.State.Id, place.State.Name, sources.GetRange(0, ticked), UsualCountry.PeopleId(desk.Editor.Attributes), start, start + UsualCountry.Years, seed);
        country = ModelUse.NewCountryInState(Model!, desk.Editor.Attributes, desk.Editor.Characters, choice, WithParties);
    }

    private void Fill(HistoricalModel model)
    {
        content.Children.Clear();  // some parts are used again
        content.Children.Add(new TextBlock { Text = model.Name, Classes = { "title" } });
        content.Children.Add(Small(ModelTree.NameOf(model.Era) + "  ·  " + ModelTree.NameOf(model.Place) + "  ·  " + model.Years));
        content.Children.Add(new TextBlock { Text = model.Summary, TextWrapping = TextWrapping.Wrap });
        WrapPanel truth = new WrapPanel { ItemSpacing = 12 };
        truth.Children.Add(InfoButton.Line("What is simplified", model.Simplified));
        Button more = new Button { Classes = { "link" }, Content = "Read more in Wikipedia", VerticalAlignment = VerticalAlignment.Center };
        more.Click += (sender, e) => _ = TopLevel.GetTopLevel(this)?.Launcher.LaunchUriAsync(new Uri(model.ReadMore));
        ToolTip.SetTip(more, model.ReadMore);
        truth.Children.Add(more);
        content.Children.Add(truth);

        content.Children.Add(InfoButton.Beside(new TextBlock { Text = "What is elected", Classes = { "heading" } },
            "Each tick makes the elections of that office. It can become an office that your state already has, a new one, or an election you already have: its law then changes from a year on, and what was before stays.\n\n"
            + "The line under each office is the law as your country will have it."));
        rows.ForEach(row => content.Children.Add(row.Panel));
        content.Children.Add(fitTitle);
        content.Children.Add(fitRows);
        content.Children.Add(InfoButton.Beside(new TextBlock { Text = "Parties", Classes = { "heading" } },
            "The parties of the time, with the people who liked them. In a country you already have, they join your own parties, which keep everything. Without them, your own parties run in these elections."));
        partiesTick.Content = new TextBlock { Text = PartyWords(model), TextWrapping = TextWrapping.Wrap };
        partiesTick.IsEnabled = place.SocietyId != null || place.State != null;  // a country that is not on the map has no other parties
        content.Children.Add(partiesTick);
        MakeYearLine();
        content.Children.Add(yearLine);
        use.Content = IsNewCountry ? "Make the country" : "Add to " + place.Name;
        use.Margin = new Thickness(0, 10, 0, 0);
        content.Children.Add(use);
    }

    private string PartyWords(HistoricalModel model)
    {
        string names = string.Join(", ", new List<ModelParty>(model.Parties).ConvertAll(party => party.Name));
        return place.State != null ? names + " (instead of one party for each people of the map)" : place.SocietyId != null ? "Add " + names : names;
    }

    private void MakeYearLine()
    {
        yearLine.Children.Clear();
        if (country == null || IsNewCountry)
        {
            return;
        }

        from = Math.Clamp(from, country.Start, country.End);
        yearLine.Children.Add(new TextBlock { Text = "From the year", VerticalAlignment = VerticalAlignment.Center });
        yearLine.Children.Add(new NumberField("ModelFrom", from, country.Start, country.End, value =>
        {
            from = value;
            RefreshWords();
        }, true, 64));
        yearLine.Children.Add(new InfoButton("When the laws of your own elections change, and when the parties of the model are founded. The history before that year stays as it is. The first year of the country replaces the old laws."));
    }

    private void ChangeParties()
    {
        if (Model == null)
        {
            return;
        }

        if (place.State != null)
        {
            MakeCountry();  // its parties come from the map, or from the model
        }

        RefreshChoices();
    }

    // What the offices and the parties taken need, then the laws they give.
    private void RefreshChoices()
    {
        RefreshFits();
        RefreshWords();
    }

    private void RefreshWords()
    {
        Society? result = Result();
        use.IsEnabled = result != null;
        bool changesOld = false;
        // ModelUse.Apply puts the new elections after those of the country, in the order of the offices taken.
        int next = result == null ? 0 : result.Elections.Count - Taken().FindAll(one => one.Target.ElectionId == null).Count;
        foreach (OfficeRow row in rows)
        {
            OfficeTarget target = row.Target;
            OfficeElection? election = result == null || !row.IsTaken ? null : target.ElectionId != null ? result.FindElection(target.ElectionId) : result.Elections[next++];
            changesOld = changesOld || (row.IsTaken && target.ElectionId != null);
            row.Law.IsVisible = election != null;
            row.Law.Text = election == null ? "" : LawWords(result!, target.ElectionId == null ? election.Laws[0] : election.LawAt(from));
        }

        yearLine.IsVisible = !IsNewCountry && (changesOld || WithParties);
    }

    private static string LawWords(Society society, ElectionLaw law)
    {
        string words = UpperFirst(ElectionsOffices.LawInWords(law)) + ".";
        if (society.FindTrait(law.SeatsByTrait) is Trait regions)
        {
            words += "\n" + regions.Name + ": " + RegionWords(society, law, regions) + ".";
        }

        words += (law.System == VotingSystem.ByLot ? "\nWho can be drawn: " : "\nWho votes: ") + VoterRuleWords.Of(law.WhoVotes, society.Traits) + (law.Compulsory ? "; it is a duty." : ".");
        string sitters = SittingRule.InWords(society, law);
        return words + (sitters.Length == 0 ? "" : "\nWho can be elected: " + sitters + ".");
    }

    // "Ohio 2, Texas 2", or "2 seats for each of the 50".
    private static string RegionWords(Society society, ElectionLaw law, Trait regions)
    {
        string what = law.System == VotingSystem.Electors ? "electors" : "seats";
        int[] seats = law.Sharing != SeatSharing.Chosen ? UsualNumbers.For(society, regions, law)
            : new List<TraitValue>(regions.Values).ConvertAll(value => (int)law.SeatsOf.Of(value.Id)).ToArray();
        if (Array.TrueForAll(seats, one => one == seats[0]))
        {
            return seats[0] + " " + (seats[0] == 1 ? what.TrimEnd('s') : what) + " for each of the " + seats.Length;
        }

        List<string> parts = new List<string>();
        for (int i = 0; i < seats.Length && i < MostRegionsNamed; i++)
        {
            parts.Add(regions.Values[i].Name + " " + seats[i]);
        }

        int others = seats.Length - parts.Count;
        return string.Join(", ", parts) + (others > 0 ? " and " + others + " others" : "") + " (" + what + ")";
    }

    private static string UpperFirst(string words)
    {
        return words.Length == 0 ? "" : char.ToUpperInvariant(words[0]) + words.Substring(1);
    }

    private static TextBlock Small(string words)
    {
        return new TextBlock { Text = words, FontSize = 12, Opacity = 0.8, TextWrapping = TextWrapping.Wrap };
    }
}
