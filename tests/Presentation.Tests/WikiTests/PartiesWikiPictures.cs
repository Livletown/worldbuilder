// PartiesWikiPictures.cs (for docs/wiki)
//
// WHAT: takes the pictures of the Parties window, and of the Elections window with a
// long history of parties. WHY: hundreds of parties must stay readable (the project
// owner's request).

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.WikiTests;

/// <summary>Takes the pictures of the Parties window (see the file header).</summary>
public sealed class PartiesWikiPictures
{
    /// <summary>The four parts of the window, the form, then the chart and the table of the Elections window.</summary>
    [AvaloniaFact]
    public void Pictures_of_the_parties_window()
    {
        MainWindow window = WikiPictures.OpenWorld();
        Society country = LongHistory();
        window.Session!.Editor.Execute(new PutSocietyCommand("Add country", country));
        ElectionsWindow elections = ElectionsWikiPictures.Open(window);
        ElectionsWikiPictures.Wait(elections);
        elections.Pages.SelectedIndex = 2;
        WikiPictures.Save(elections, "elections-long-history");
        elections.Close();

        Party shown = country.Parties.First(party => party.ShortName == "SDU");
        PartiesWindow parties = PartiesWindow.Open(window, window.Session!, shown.Id, _ => { });
        Dispatcher.UIThread.RunJobs();
        WikiPictures.Save(parties, "parties-window");
        Tab(parties, "Before and after");
        WikiPictures.Save(parties, "parties-before");
        Button open = parties.GetLogicalDescendants().OfType<Button>().First(button => button.Name == "OpenReplace");
        open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        TextBox name = parties.GetVisualDescendants().OfType<TextBox>().First(box => box.Name == "ReplaceNew:0");
        name.Text = "New Social Democracy";
        Dispatcher.UIThread.RunJobs();
        WikiPictures.Save(parties, "parties-replace");
        Tab(parties, "Supporters");
        WikiPictures.Save(parties, "parties-supporters");
        Tab(parties, "Results");
        while (!parties.Results.Run.IsCompleted)
        {
            Dispatcher.UIThread.RunJobs();
            System.Threading.Thread.Sleep(20);
        }

        Dispatcher.UIThread.RunJobs();
        WikiPictures.Save(parties, "parties-results");
        window.Close();
    }

    /// <summary>Three hundred parties over five centuries, to look at (not for the wiki).</summary>
    [AvaloniaFact]
    public void Picture_with_hundreds_of_parties()
    {
        MainWindow window = WikiPictures.OpenWorld();
        Society country = Hundreds();
        Assert.InRange(country.Parties.Count, 300, 400);
        window.Session!.Editor.Execute(new PutSocietyCommand("Add country", country));
        ElectionsWindow elections = ElectionsWikiPictures.Open(window);
        elections.Pages.SelectedIndex = 2;
        ElectionsWikiPictures.Wait(elections);
        WikiPictures.Save(elections, "many-parties");
        elections.Results.Chart.ShowCycles(200, 280);
        WikiPictures.Save(elections, "elections-zoom");
        window.Close();
    }

    // Every two years or so, a party splits, or takes a new name.
    private static Society Hundreds()
    {
        string[] first = { "Free", "New", "National", "People's", "United", "Royal", "Radical", "Christian", "Social", "Old" };
        string[] last = { "Union", "League", "Front", "Party", "Alliance", "Bloc", "Movement" };
        Society society = ReadySocieties.Make(0, "Longland", 1500, 2000, 3);
        for (int i = 0; society.Parties.Count < 300; i++)
        {
            double year = 1502 + (i * 2);
            List<Party> present = society.Parties.Where(party => party.Until == null && (party.From ?? 0) < year).ToList();
            List<string> names = new List<string> { first[i % 10] + " " + last[i % 7] + " " + i };
            if (present.Count < 7)
            {
                names.Add(first[(i + 3) % 10] + " " + last[(i + 2) % 7] + " " + i);
            }

            List<string> old = new List<string> { present[i * 5 % present.Count].Id };
            if (present.Count >= 7)
            {
                old.Add(present[((i * 5) + 1) % present.Count].Id);
            }

            society = new PartyReplacement(old, names, year).In(society);
        }

        return society with { Parties = society.Parties.Select(party => party with { ShortName = Party.InitialsOf(party.Name) }).ToList() };
    }

    /// <summary>Shows a part of the window.</summary>
    /// <param name="parties">The window.</param>
    /// <param name="name">The part.</param>
    internal static void Tab(PartiesWindow parties, string name)
    {
        parties.GetLogicalDescendants().OfType<SectionTabs>().First().Select(name);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>A century with more than twenty parties, never more than nine at a time.</summary>
    /// <returns>The country.</returns>
    internal static Society LongHistory()
    {
        Society society = ReadySocieties.Make(0, "Valmere", 1900, 2000, 7);
        List<Party> first = society.Parties.ToList();
        society = Rename(society, first[0].Id, "Workers' League", "WL");
        society = Rename(society, first[1].Id, "Farmers' Union", "FU", from: null);
        society = Rename(society, first[2].Id, "Liberal Alliance", "LA");
        society = Rename(society, first[3].Id, "Party of the Crown", "PC");
        society = Replace(society, 1919, new[] { "WL" }, ("Social Democratic Union", "SDU"), ("Communist Party of Valmere", "CPV"));
        society = Replace(society, 1924, new[] { "LA" }, ("Free Traders", "FT"), ("Radical Party", "RP"));
        society = Replace(society, 1931, new[] { "FT", "PC" }, ("National Bloc", "NB"));
        society = Replace(society, 1946, new[] { "NB" }, ("Christian People's Party", "CPP"), ("Independents", "IND"));
        society = Replace(society, 1953, new[] { "RP", "IND" }, ("Centre Party", "CP"));
        society = Replace(society, 1968, new[] { "CPV" }, ("Left Unity", "LU"), ("Workers' Front", "WF"));
        society = Replace(society, 1977, new[] { "FU" }, ("Green Land", "GL"));
        society = Replace(society, 1984, new[] { "WF", "LU" }, ("United Left", "UL"));
        society = Replace(society, 1990, new[] { "CPP" }, ("Conservatives", "CON"), ("Valmere First", "VF"));
        Party social = society.Parties.First(party => party.ShortName == "SDU");
        return SocietyEditing.WithParty(society, social with { Tags = new[] { "workers", "founded the welfare state" }, Notes = "Born from the split of the Workers' League at the congress of Orrin." });
    }

    private static Society Rename(Society society, string id, string name, string shortName, double? from = null)
    {
        return SocietyEditing.WithParty(society, society.FindParty(id)! with { Name = name, ShortName = shortName, From = from });
    }

    private static Society Replace(Society society, double year, string[] old, params (string Name, string ShortName)[] follow)
    {
        List<string> ids = old.Select(one => society.Parties.First(party => party.ShortName == one).Id).ToList();
        Society after = new PartyReplacement(ids, follow.Select(one => one.Name).ToList(), year).In(society);
        foreach ((string name, string shortName) in follow)
        {
            after = SocietyEditing.WithParty(after, after.Parties.First(party => party.Name == name) with { ShortName = shortName });
        }

        return after;
    }
}
