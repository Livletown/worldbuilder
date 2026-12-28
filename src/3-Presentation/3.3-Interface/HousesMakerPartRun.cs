// HousesMakerPartRun.cs (subset 3.3 Interface)
//
// WHAT: another part of the HousesMakerPart class ("partial class"): reads the rows
// into a plan, asks for its people, and shows them: names and problems beside the rows,
// the picture along the years, the family tree of one house.
//
// NAMES: a house without a name typed is called "House 1" until the app has drawn one for it.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Reading and showing the houses (see the file header).</summary>
internal sealed partial class HousesMakerPart
{
    private HouseTree? tree;  // what is shown, or null
    private HouseTreeRequest? asked;  // the last one read
    private bool fillingTrees;

    /// <summary>The houses shown with their people, or null (for tests).</summary>
    internal HouseTree? Tree
    {
        get { return tree; }
    }

    /// <summary>The houses along the years (for tests).</summary>
    internal HouseTimeline Timeline
    {
        get { return timeline; }
    }

    /// <summary>The picture (for tests).</summary>
    internal PeoplePicture Picture
    {
        get { return picture; }
    }

    /// <summary>The plan as the rows say.</summary>
    /// <returns>The plan.</returns>
    internal HouseTreePlan PlanNow()
    {
        double until = TypedYear.TryRead(untilBox, out double year) ? year : 0;
        return new HouseTreePlan(HouseRows.ConvertAll(row => row.House), WeddingRows.ConvertAll(row => row.Wedding), until);
    }

    /// <inheritdoc />
    public PeopleWork? Read(SharedChoices shared, long seed, out string? problem)
    {
        if (!TypedYear.TryRead(untilBox, out _))
        {
            problem = "The last year must be a number, for example 1200.";
            return null;
        }

        LineSettings settings = new LineSettings(shared.Numbers, session.Names.Library, session.Names.PickedList,
            new SuccessionLaw { Sexes = SuccessionSexes.MenFirst }, PeopleAround.Spouses) { HouseLabel = shared.HouseLabel, Spouses = shared.Spouses with { ChildrenStayWithHeads = false } };  // that box belongs to a throne
        HouseTreeRequest request = new HouseTreeRequest(session.Editor.Characters, PlanNow(), settings, seed);
        asked = request;  // the names drawn before ("tree") stay in the lists until the new ones come
        OfferHouses();
        ShowProblems(request);
        problem = HouseCheck.Problem(request);
        return problem != null ? null : stop => new MadeHouses(HouseTreeMaker.Make(request, stop), request);
    }

    private sealed record MadeHouses(HouseTree Tree, HouseTreeRequest Request) : PeopleMade(Tree.Additions, Tree.Preview);

    /// <inheritdoc />
    public string Show(PeopleMade made)
    {
        MadeHouses houses = (MadeHouses)made;
        tree = houses.Tree;
        OfferHouses();
        ShowProblems(houses.Request);
        ShowWeddings();
        PersonLine.Fill(list, tree.Preview, tree.Additions.People);
        ShowTreeOfChosen();
        int count = tree.Houses.Count(house => house.Problem.Length == 0 && house.HeadIds.Count > 0);
        picture.Summary = CountWords.Of(count, "new house") + ", " + PeoplePicture.PeopleWords(tree.Additions.People.Count) + " and " + CountWords.Of(tree.Additions.Marriages.Count, "marriage") + " to add";
        return string.Join(" ", tree.Notes);
    }

    // The name of a house: typed, or drawn by the app, or "House 2" before.
    private string NameOf(HousePlan house)
    {
        Lineage? dynasty = (tree?.Preview ?? session.Editor.Characters).FindLineage(house.DynastyId ?? MadeOf(house.Key)?.DynastyId);
        if (dynasty != null && (house.DynastyId != null || house.Name.Length == 0 || house.Name == dynasty.Name))
        {
            return dynasty.ShownName;
        }

        return house.Name.Length > 0 ? house.Name : "House " + house.Key;
    }

    private MadeHouse? MadeOf(string key)
    {
        return tree?.Houses.FirstOrDefault(house => house.Key == key);
    }

    // Puts the names of the houses in every list that offers them.
    private void OfferHouses()
    {
        List<HouseChoice> choices = PlanNow().Houses.Select(house => new HouseChoice(house.Key, NameOf(house))).ToList();
        foreach (HouseRow row in HouseRows)
        {
            row.Offer(choices);
            row.ShowDrawnName(NameOf(row.House with { Name = "" }));
        }

        foreach (WeddingRow row in WeddingRows)
        {
            row.Offer(choices.Count > 0 ? choices : new List<HouseChoice> { new HouseChoice(null, "") });
        }

        noWedding.IsVisible = WeddingRows.Count == 0;
        fillingTrees = true;
        string? shown = HouseRow.Chosen(treeBox, null);
        if (choices.Count > 0)
        {
            HouseRow.Fill(treeBox, choices, shown);
        }

        fillingTrees = false;
    }

    // Beside each row why it cannot be made, and the picture along the years.
    private void ShowProblems(HouseTreeRequest request)
    {
        Dictionary<string, HouseLook> looks = new Dictionary<string, HouseLook>();
        foreach (HouseRow row in HouseRows)
        {
            HousePlan house = row.House;
            string problem = HouseCheck.Problem(request, house) ?? MadeOf(house.Key)?.Problem ?? "";
            row.ShowProblem(problem);
            Lineage? dynasty = (tree?.Preview ?? request.Book).FindLineage(house.DynastyId ?? MadeOf(house.Key)?.DynastyId);
            looks[house.Key] = new HouseLook(NameOf(house), dynasty?.Colour, problem);
        }

        foreach (WeddingRow row in WeddingRows)
        {
            row.ShowWords(HouseCheck.Problem(request, row.Wedding) ?? "", false);
        }

        timeline.Show(request.Plan, looks);
    }

    // "Edwin Alding married Wenna Carrow", or why nobody did.
    private void ShowWeddings()
    {
        List<WeddingRow> rows = WeddingRows;
        for (int i = 0; i < rows.Count && i < tree!.Weddings.Count; i++)
        {
            MadeWedding wedding = tree.Weddings[i];
            if (wedding.Marriage == null)
            {
                rows[i].ShowWords(wedding.Problem, false);
                continue;
            }

            Character first = tree.Preview.Find(wedding.Marriage.FirstId)!;
            Character second = tree.Preview.Find(wedding.Marriage.SecondId)!;
            rows[i].ShowWords(NameWithHouse(first) + " marries " + NameWithHouse(second), true);
        }
    }

    private string NameWithHouse(Character person)
    {
        Lineage? house = tree!.Preview.FindLineage(person.LineageId);
        return tree.Preview.WholeNameOf(person) + (person.YearsText.Length > 0 ? " (" + person.YearsText + ")" : "") + (house == null ? "" : " of " + house.FullName);
    }

    // A click on a house in the picture: its people under it.
    private void ShowHouse(string key)
    {
        if (treeBox.ItemsSource is List<HouseChoice> choices)
        {
            treeBox.SelectedIndex = choices.FindIndex(choice => choice.Key == key);
        }
    }

    // The family tree of one house, its heads standing out.
    private void ShowTreeOfChosen()
    {
        if (fillingTrees || tree == null)
        {
            return;
        }

        string? key = HouseRow.Chosen(treeBox, null);
        MadeHouse? house = key == null ? null : MadeOf(key);
        List<string> heads = new List<string>(house?.HeadIds ?? new List<string>());
        if (heads.Count == 0 && house?.DynastyId != null)
        {
            heads.AddRange(tree.Preview.MembersOf(house.DynastyId).Take(1).Select(person => person.Id));  // a dynasty of the map: its eldest member
        }

        if (heads.Count == 0)
        {
            picture.ShowTree(null);
            return;
        }

        Dictionary<string, string> marks = new Dictionary<string, string>();
        for (int i = 0; i < heads.Count; i++)
        {
            marks[heads[i]] = "head " + (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        // With the husbands and wives of its members, who are new people too.
        IEnumerable<Character> spouses = tree.Additions.People.Where(person => person.LineageId != house!.DynastyId
            && tree.Preview.MarriagesOf(person.Id).Any(marriage => tree.Preview.Find(marriage.OtherThan(person.Id))?.LineageId == house!.DynastyId));
        FamilyTreeGrowth growth = PeoplePicture.With(new FamilyTreeGrowth(heads[0]), spouses);
        picture.ShowTree(new TreeToShow(tree.Preview, growth, 0, FamilyTreeLayout.MaxGenerations, marks, heads[0]));
    }

    /// <inheritdoc />
    public void Follow()
    {
        // A dynasty of the map that is gone stays as a row, with its problem beside it.
        OfferHouses();
    }

    /// <inheritdoc />
    public void Remember(bool kept)
    {
        memory.Houses = kept ? null : PlanNow();
    }
}
