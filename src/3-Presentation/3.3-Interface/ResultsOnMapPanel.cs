// ResultsOnMapPanel.cs (subset 3.3 Interface)
//
// WHAT: the small panel under "Put on the map..." of the Elections window: what
// the results become on the map, with a tick for each part. A part that cannot be
// done says what is missing, instead of doing nothing without a word.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Puts results on the map (see the file header).</summary>
internal sealed class ResultsOnMapPanel
{
    private readonly ElectionDesk desk;
    private readonly ElectionHistory history;
    private readonly ElectionTrack track;
    private readonly double year;
    private readonly Flyout bubble = new Flyout { Placement = PlacementMode.TopEdgeAlignedRight };
    private readonly CheckBox people = new CheckBox { Name = "MapPeople", Content = "Elected people, in their offices" };
    private readonly CheckBox traits = new CheckBox { Name = "MapTraits", Content = "With their traits", IsChecked = true, Margin = new Thickness(26, 0, 0, 0) };
    private readonly CheckBox events = new CheckBox { Name = "MapEvents", Content = "Events on the timeline", IsChecked = true };
    private readonly CheckBox ruling = new CheckBox { Name = "MapRuling", Content = "Ruling party of the state" };
    private readonly CheckBox provinces = new CheckBox { Name = "MapProvinces", Content = "Provinces, coloured by their votes" };
    private readonly RadioButton all = new RadioButton { GroupName = "WhichElections", IsChecked = true, Margin = new Thickness(0, 0, 12, 0) };
    private readonly RadioButton one = new RadioButton { GroupName = "WhichElections" };
    private readonly SliderRow women = new SliderRow("Women", 0, 100, 5, value => value.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " %") { Value = 50 };
    private readonly TextBlock count = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap };
    private readonly Button put = new Button { Name = "PutButton", Content = "Put on the map" };

    /// <summary>Prepares the panel.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    /// <param name="history">The results shown.</param>
    /// <param name="track">The election shown: its votes colour the provinces.</param>
    /// <param name="year">The year of the election shown.</param>
    public ResultsOnMapPanel(ElectionDesk desk, ElectionHistory history, ElectionTrack track, double year)
    {
        this.desk = desk;
        this.history = history;
        this.track = track;
        this.year = year;
        bubble.Content = MakeContent();
        foreach (CheckBox tick in new[] { people, events, ruling, provinces })
        {
            tick.IsCheckedChanged += (sender, e) => Count();
        }

        one.IsCheckedChanged += (sender, e) => Count();
        put.Click += (sender, e) => Put();
        Count();
    }

    /// <summary>The tick of the provinces (for tests).</summary>
    internal CheckBox Provinces
    {
        get { return provinces; }
    }

    /// <summary>Opens the panel.</summary>
    /// <param name="button">The button it belongs to.</param>
    public void ShowAt(Control button)
    {
        bubble.ShowAt(button);
    }

    private StackPanel MakeContent()
    {
        Society society = history.Society;
        bool hasOffice = new List<OfficeElection>(society.Elections).Exists(election => desk.Editor.Characters.FindFunction(election.OfficeId) != null);
        bool hasState = society.StateId != null;
        bool governs = new List<OfficeElection>(society.Elections).Exists(election => election.Governs);
        StackPanel content = new StackPanel { Spacing = 6, Width = 380 };
        content.Children.Add(InfoButton.Beside(new TextBlock { Text = "Put on the map", Classes = { "heading" } },
            "What an earlier use put on the map for this country is replaced, never doubled. They all leave the office first; those you changed or gave something to (a name, a family, notes, a portrait...) stay among the characters.\n\nOne Ctrl+Z takes everything back."));
        Part(content, people, hasOffice ? "" : "Choose an office on the page Elections first (Office on the map).");
        content.Children.Add(InfoButton.Beside(traits, "Religion, estate, region...: each trait of the country becomes an attribute of characters, and the elected people have the values that the simulation drew for them."));
        bool hasTraits = new MemberTraits(society).ForAttributes().Count > 0;
        traits.IsEnabled = hasTraits && people.IsEnabled && people.IsChecked == true;
        people.IsCheckedChanged += (sender, e) => traits.IsEnabled = hasTraits && people.IsChecked == true;
        content.Children.Add(women);
        women.IsVisible = hasOffice && !new MemberTraits(society).SayTheSex;  // else the country says it
        if (hasOffice && NamesToUse() == null)
        {
            content.Children.Add(Small("There is no name list yet: these people will have no name. Make one in World > Name lists..."));
        }

        Part(content, events, "");
        Part(content, ruling, !hasState ? "Choose the state on the map first, at the top of the window." : governs ? "" : "No election of this country has the tick Its winners govern the country.");
        Part(content, provinces, hasState ? "" : "Choose the state on the map first, at the top of the window.");
        if (hasState && !new List<Trait>(society.Traits).Exists(trait => trait.AttributeId != null))
        {
            provinces.IsChecked = false;
            content.Children.Add(Small("No trait of these people comes from the map: the provinces would differ only by chance. A country made with From a state of the map... has such traits."));
        }

        provinces.IsChecked = provinces.IsChecked == true && track.Outcomes.Count <= 40;
        all.Content = "All elections";
        one.Content = "Only " + NumberField.Write(year);
        StackPanel which = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        which.Children.Add(all);
        which.Children.Add(one);
        content.Children.Add(which);
        content.Children.Add(count);
        content.Children.Add(put);
        return content;
    }

    // One tick; or, when it cannot be done, the reason under it.
    private static void Part(StackPanel content, CheckBox tick, string missing)
    {
        tick.IsEnabled = missing.Length == 0;
        tick.IsChecked = tick.IsEnabled;
        content.Children.Add(tick);
        if (missing.Length > 0)
        {
            content.Children.Add(Small(missing));
        }
    }

    private static TextBlock Small(string text)
    {
        return new TextBlock { Text = text, FontSize = 12, Opacity = 0.8, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(26, 0, 0, 0) };
    }

    private NameList? NamesToUse()
    {
        return desk.Session.Names.PickedList ?? desk.Session.Names.Library.DefaultList();
    }

    private ResultsChoice Chosen()
    {
        return new ResultsChoice
        {
            People = people.IsChecked == true, Traits = traits.IsChecked == true, Events = events.IsChecked == true, RulingParty = ruling.IsChecked == true, Provinces = provinces.IsChecked == true,
            OnlyYear = one.IsChecked == true ? year : null, WomenPercent = (int)Math.Round(women.Value), ProvincesOf = track.ElectionId,
        };
    }

    // Says how many people it makes, and stops before there are too many for the app's lists.
    private void Count()
    {
        ResultsChoice choice = Chosen();
        int making = PutResultsCommand.AboutHowManyPeople(history, choice);
        bool tooMany = making > PutResultsCommand.MostPeople;
        count.Text = tooMany
            ? "That would make about " + NumberField.Write(making) + " people: at most " + NumberField.Write(PutResultsCommand.MostPeople) + ". Choose only one election, or an office with fewer seats."
            : making > 0 ? "About " + NumberField.Write(making) + " people will be made." : "";
        count.IsVisible = count.Text.Length > 0;
        put.IsEnabled = !tooMany && (choice.People || choice.Events || choice.RulingParty || choice.Provinces);
    }

    /// <summary>Does what is ticked, in one undo step, and closes the panel.</summary>
    internal void Put()
    {
        PutResultsCommand command = new PutResultsCommand(history, Chosen(), NamesToUse());
        bubble.Hide();
        try
        {
            CommandResult result = desk.Editor.Execute(command);
            desk.Say(result.WasDone ? "On the map: " + string.Join("; ", command.Done) + "." : result.RefusalReason ?? "");
        }
        catch (ArgumentException refused)
        {
            // The map refuses a part it cannot hold. Nothing was changed; without this, the app would close.
            desk.Say("The results cannot go on this map: " + refused.Message);
        }
    }
}
