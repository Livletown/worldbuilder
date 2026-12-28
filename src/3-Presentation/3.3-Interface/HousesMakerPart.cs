// HousesMakerPart.cs (subset 3.3 Interface)
//
// WHAT: "Generate people > Houses > The houses I define" (IPeopleMaker.cs). The user
// lists the houses and the weddings between them (the project owner's wish: "a
// dynasty tree that I define"); the app makes the people in them. Its two parts:
//   Houses    one row for each house (HouseRow.cs), dynasties of the map included;
//   Weddings  one row for each wedding between two houses (WeddingRow.cs).
// Its picture: the houses along the years (HouseTimeline.cs), drawn at once from the
// rows; then the family tree of one house. The work is done by HouseTreeMaker
// (subset 1.23).
//
// WHAT IT BEGINS WITH: two houses and the one that their wedding founds, so that the
// picture shows at once what can be done.
// Reading the rows and showing the result: HousesMakerPartRun.cs. The picture is drawn
// with the mouse too: HousesMakerPartDrawing.cs.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.HouseTrees;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the people of houses the user defines (see the file header).</summary>
internal sealed partial class HousesMakerPart : IPeopleMaker
{
    private readonly EditingSession session;
    private readonly Window window;
    private readonly GeneratorMemory memory;
    private readonly TextBox untilBox = new TextBox { PlaceholderText = "Last year", Width = 80 };
    private readonly StackPanel houseRows = new StackPanel { Spacing = 8 };
    private readonly StackPanel weddingRows = new StackPanel { Spacing = 8 };
    private readonly TextBlock noWedding = new TextBlock { Text = "No wedding between the houses, besides those that found one.", Opacity = 0.8, TextWrapping = TextWrapping.Wrap };
    private readonly HouseTimeline timeline;
    private readonly ComboBox treeBox = new ComboBox { Width = 190 };
    private readonly ListBox list = PersonLine.MakeList();
    private readonly PeoplePicture picture;
    private int nextKey = 1;

    /// <summary>Creates the maker, on the plan not kept last time or on an example.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="window">The window it is shown in.</param>
    public HousesMakerPart(EditingSession session, Window window)
    {
        this.session = session;
        this.window = window;
        memory = session.Generator;
        timeline = new HouseTimeline(new HouseTimelineActions(ShowHouse, ShowWeddingRow, OnDrawn, NewKey));  // HousesMakerPartDrawing.cs
        StackPanel which = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        which.Children.Add(new TextBlock { Text = "of", VerticalAlignment = VerticalAlignment.Center });
        which.Children.Add(treeBox);
        picture = new PeoplePicture(session, timeline, list, beside: which);
        treeBox.SelectionChanged += (sender, e) => ShowTreeOfChosen();
        Parts = new (string Name, Control[] Content)[] { ("Houses", MakeHousesPart()), ("Weddings", MakeWeddingsPart()) };
        HouseTreePlan plan = memory.Houses ?? Example();
        TypedYear.Write(untilBox, plan.Until);
        ShowRows(plan);
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<(string Name, Control[] Content)> Parts { get; }

    /// <inheritdoc />
    public Control Preview
    {
        get { return picture; }
    }

    /// <inheritdoc />
    public string StepName
    {
        get { return "Generate houses"; }
    }

    private Control[] MakeHousesPart()
    {
        Button add = new Button { Content = "Add house" };
        add.Click += (sender, e) => AddHouse(null, null);
        Button fromMap = new Button { Content = "Add dynasties of the map..." };
        ToolTip.SetTip(fromMap, "New houses can then come from them, or marry into them.");
        fromMap.Click += async (sender, e) =>
        {
            string?[] there = HouseRows.Select(row => row.House.DynastyId).ToArray();
            AddMapDynasties(await CharacterChooserWindow.ChooseSeveralAsync(window, "Choose dynasties", LineageList.MakeSeveralChooser(session, there)));
        };
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        buttons.Children.Add(add);
        buttons.Children.Add(fromMap);
        buttons.Children.Add(new InfoButton("A house begins with a founder and goes on from head to head, by the law of the eldest son. "
            + "It comes from nobody, from one house (a younger son leaves it), or from two houses (their wedding founds it). "
            + "People: how full each house is. Great houses can have everyone, small ones their heads only.\n\n"
            + "With the mouse, in the picture on the right: drag on an empty place to draw a house; drag a house or one of its ends to change its years; "
            + "drag it onto another house for a wedding, or down to the empty line for a branch; drag a wedding down to the empty line for the house it founds. "
            + "The right button removes. Ctrl+Z takes back what was drawn."));
        return new Control[]
        {
            LineageNumbersPanel.Line("Last year of the tree", untilBox, "Nobody is born or married after it. Who is alive then goes on living."),
            buttons,
            houseRows,
        };
    }

    private Control[] MakeWeddingsPart()
    {
        Button add = new Button { Content = "Add wedding" };
        add.Click += (sender, e) => AddWedding();
        Button founding = new Button { Content = "Add a wedding that founds a house" };
        founding.Click += (sender, e) => AddFoundingWedding();
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        buttons.Children.Add(add);
        buttons.Children.Add(founding);
        buttons.Children.Add(new InfoButton("The app picks who marries, or makes a younger child of the right age. A wedding that founds a house is a row in Houses: a house that comes from two others."));
        return new Control[] { buttons, noWedding, weddingRows };
    }

    /// <summary>The rows of the houses.</summary>
    internal List<HouseRow> HouseRows
    {
        get { return houseRows.Children.Cast<HouseRow>().ToList(); }
    }

    /// <summary>The rows of the weddings.</summary>
    internal List<WeddingRow> WeddingRows
    {
        get { return weddingRows.Children.Cast<WeddingRow>().ToList(); }
    }

    // Two houses and the one their wedding founds, over the two centuries before the date shown.
    private HouseTreePlan Example()
    {
        double until = CharactersWindow.ShownNumber(session.Editor) ?? 200;
        List<HousePlan> houses = new List<HousePlan>
        {
            new HousePlan("1") { From = until - 200 },
            new HousePlan("2") { From = until - 170 },
            new HousePlan("3") { From = until - 90, FirstParent = "1", SecondParent = "2" },
        };
        return new HouseTreePlan(houses, new List<WeddingPlan>(), until);
    }

    /// <summary>The plan not kept last time with a dynasty of the map in it; without one, the dynasty and a branch of it.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="dynastyId">The dynasty.</param>
    /// <returns>The plan.</returns>
    public static HouseTreePlan PlanWith(EditingSession session, string dynastyId)
    {
        HouseTreePlan? before = session.Generator.Houses;
        if (before != null)
        {
            bool there = before.Houses.Any(house => house.DynastyId == dynastyId);
            return there ? before : before with { Houses = before.Houses.Append(new HousePlan("d" + dynastyId) { DynastyId = dynastyId }).ToList() };
        }

        double until = CharactersWindow.ShownNumber(session.Editor) ?? 200;
        List<HousePlan> houses = new List<HousePlan>
        {
            new HousePlan("1") { DynastyId = dynastyId },
            new HousePlan("2") { From = until - 80, FirstParent = "1" },
        };
        return new HouseTreePlan(houses, new List<WeddingPlan>(), until);
    }

    // One row for each house and each wedding; the last year stays as it is typed. A row that says
    // this already stays too: it may hold a number that cannot be read yet, such as "10a".
    private void ShowRows(HouseTreePlan plan)
    {
        List<HouseRow> houses = HouseRows;
        List<WeddingRow> weddings = WeddingRows;
        houseRows.Children.Clear();
        weddingRows.Children.Clear();
        foreach (HousePlan house in plan.Houses)
        {
            HouseRow? same = houses.Find(row => row.House == house);
            if (same != null)
            {
                houseRows.Children.Add(same);
                continue;
            }

            AddRow(house);
            nextKey = int.TryParse(house.Key, out int number) ? Math.Max(nextKey, number + 1) : nextKey;
        }

        foreach (WeddingPlan wedding in plan.Weddings)
        {
            WeddingRow? same = weddings.Find(row => row.Wedding == wedding);
            if (same != null)
            {
                weddingRows.Children.Add(same);
                weddings.Remove(same);  // two rows may say the same: each is used once
                continue;
            }

            AddRow(wedding);
        }

        OfferHouses();
    }

    /// <summary>"Add house": a new row, forty years after the last one founded.</summary>
    /// <param name="firstParent">The key of a house it comes from, or null.</param>
    /// <param name="secondParent">The key of a second one, or null.</param>
    internal void AddHouse(string? firstParent, string? secondParent)
    {
        HouseTreePlan plan = PlanNow();
        double latest = plan.Houses.Where(house => house.DynastyId == null).Select(house => house.From).DefaultIfEmpty(plan.Until - 200).Max();
        double from = Math.Max(latest, Math.Min(latest + 40, plan.Until - 40));
        AddRow(new HousePlan(NewKey()) { From = from, FirstParent = firstParent, SecondParent = secondParent });
        RowsChanged();
    }

    /// <summary>Adds rows for dynasties of the map.</summary>
    /// <param name="ids">Their IDs.</param>
    internal void AddMapDynasties(IReadOnlyList<string> ids)
    {
        foreach (string id in ids)
        {
            AddRow(new HousePlan(NewKey()) { DynastyId = id });
        }

        if (ids.Count > 0)
        {
            RowsChanged();
        }
    }

    /// <summary>"Add wedding": between the first two houses that are both there, in the middle of that time.</summary>
    internal void AddWedding()
    {
        HouseTreePlan plan = PlanNow();
        List<HousePlan> houses = plan.Houses.OrderBy(house => house.DynastyId == null ? house.From : double.NegativeInfinity).ToList();
        string first = houses.Count > 0 ? houses[0].Key : "";
        string second = houses.Count > 1 ? houses[1].Key : first;
        double from = houses.Take(2).Where(house => house.DynastyId == null).Select(house => house.From).DefaultIfEmpty(plan.Until - 100).Max();
        double until = houses.Take(2).Select(house => house.Until ?? plan.Until).DefaultIfEmpty(plan.Until).Min();
        AddRow(new WeddingPlan(first, second, Math.Floor((from + until) / 2)));
        RowsChanged();
    }

    // A house that comes from the last two rows; the user picks others there.
    private void AddFoundingWedding()
    {
        List<HousePlan> houses = PlanNow().Houses.ToList();
        AddHouse(houses.Count > 1 ? houses[^2].Key : null, houses.Count > 1 ? houses[^1].Key : null);
        if (houseRows.Parent?.Parent is SectionTabs parts)
        {
            parts.Select("Houses");
        }
    }

    private void AddRow(HousePlan house)
    {
        HouseRow row = new HouseRow(house, session.Editor.Characters.FindLineage(house.DynastyId)?.FullName);
        row.RemoveAsked += (sender, e) => Apply(new HouseEdit(tree => HouseTreeEdits.RemoveHouse(tree, house.Key), null, false));  // with its weddings
        houseRows.Children.Add(row);
    }

    private void AddRow(WeddingPlan wedding)
    {
        WeddingRow row = new WeddingRow(wedding);
        row.RemoveAsked += (sender, e) =>
        {
            weddingRows.Children.Remove(row);
            RowsChanged();
        };
        weddingRows.Children.Add(row);
    }

    private void RowsChanged()
    {
        OfferHouses();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private string NewKey()
    {
        return (nextKey++).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
