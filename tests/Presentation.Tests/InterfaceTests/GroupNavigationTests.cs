// GroupNavigationTests.cs
//
// WHAT: finding groups among thousands (0.18.0): the search and sort rules
// (GroupListing.cs), the short lists of the side panel and the Paint row,
// the "Groups..." window of the attribute window (GroupListWindow.cs), the
// stars and "Show on map" of the session, and the speed with 5,000 groups.
//
// WHY: the project owner plans as many groups as the counties of a grand
// strategy game; every list of groups must stay usable and quick.

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.LookTests;
using Xunit;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class GroupNavigationTests
{
    private static readonly MapColour Grey = new MapColour(100, 100, 100);

    // Brittany (a region) holds Léon and Cornouaille; Anjou is in no region.
    private static AttributeDefinition SmallFamily()
    {
        return AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region") },
            new[]
            {
                new ProvinceGroup("gr-leon", "Léon", Grey, "lv-area", "gr-brittany", null, false, 2),
                new ProvinceGroup("gr-cornouaille", "Cornouaille", Grey, "lv-area", "gr-brittany", null, true, 0),
                new ProvinceGroup("gr-anjou", "anjou", Grey, "lv-area", null, null, false, 5),
                new ProvinceGroup("gr-brittany", "Brittany", Grey, "lv-region", null),
            });
    }

    // A family with "count" areas named "County 0", "County 1"...
    private static AttributeDefinition BigFamily(int count)
    {
        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        for (int i = 0; i < count; i++)
        {
            groups.Add(new ProvinceGroup("gr-" + i, "County " + i, Grey, "lv-area", null, null, i % 1000 == 7, i < 20 ? i + 1 : 0));
        }

        return AttributeDefinition.MakeGroups("at-big", "Counties", new[] { new GroupLevel("lv-area", "County") }, groups);
    }

    private static List<string> Names(IEnumerable<ObjectRow> rows)
    {
        return rows.Select(row => row.Name).ToList();
    }

    private static List<string> Names(IEnumerable<GroupRow> rows)
    {
        return rows.Select(row => row.Name).ToList();
    }

    [Fact]
    public void Favourites_come_first_then_the_order_chosen()
    {
        List<GroupRow> rows = GroupListing.RowsOf(SmallFamily(), "lv-area");
        Assert.Equal(new[] { "Cornouaille", "anjou", "Léon" }, Names(GroupListing.Arrange(rows, "", GroupOrder.NameAToZ)));
        Assert.Equal(new[] { "Cornouaille", "Léon", "anjou" }, Names(GroupListing.Arrange(rows, "", GroupOrder.NameZToA)));
        Assert.Equal(new[] { "Cornouaille", "anjou", "Léon" }, Names(GroupListing.Arrange(rows, "", GroupOrder.LastUsed)));
        Assert.Equal(new[] { "Cornouaille", "Léon", "anjou" }, Names(GroupListing.Arrange(rows, "", GroupOrder.Made)));
        Assert.Equal(new[] { "Cornouaille", "anjou", "Léon" }, Names(GroupListing.Arrange(rows, "", GroupOrder.LargerGroup)));
        Assert.Equal(GroupListing.OrderNames.Count, System.Enum.GetValues<GroupOrder>().Length);
    }

    [Fact]
    public void Numbers_in_names_are_sorted_by_value()
    {
        List<GroupRow> rows = GroupListing.RowsOf(BigFamily(12), "lv-area");
        List<string> names = Names(GroupListing.Arrange(rows.FindAll(row => !row.Favourite), "", GroupOrder.NameAToZ));
        Assert.Equal(new[] { "County 0", "County 1", "County 2" }, names.Take(3));
        Assert.Equal("County 11", names[^1]);
    }

    [Fact]
    public void A_search_ignores_capitals_and_accents_and_finds_larger_groups()
    {
        List<GroupRow> rows = GroupListing.RowsOf(SmallFamily(), "lv-area");
        Assert.Equal(new[] { "Léon" }, Names(GroupListing.Arrange(rows, "LEON", GroupOrder.NameAToZ)));
        Assert.Equal(new[] { "anjou" }, Names(GroupListing.Arrange(rows, " Anj ", GroupOrder.NameAToZ)));
        Assert.Equal(new[] { "Cornouaille", "Léon" }, Names(GroupListing.Arrange(rows, "britt", GroupOrder.NameAToZ)));
        Assert.Empty(GroupListing.Arrange(rows, "Normandy", GroupOrder.NameAToZ));
        Assert.Equal("Brittany", rows.Find(row => row.Name == "Léon")!.LargerName);
    }

    [Fact]
    public void A_small_level_shows_every_group_in_the_short_list()
    {
        List<GroupRow> list = GroupListing.ShortList(SmallFamily(), "lv-area", null);
        Assert.Equal(new[] { "Cornouaille", "anjou", "Léon" }, Names(list));
        Assert.Equal("★ Cornouaille", GroupListing.ShortLabel(list[0]));
        Assert.Equal("anjou", GroupListing.ShortLabel(list[1]));
    }

    [Fact]
    public void A_big_level_shows_favourites_recent_groups_and_the_current_one()
    {
        AttributeDefinition family = BigFamily(5000);
        List<GroupRow> list = GroupListing.ShortList(family, "lv-area", "gr-4321");

        // 5 favourites (7, 1007, ... 4007), the 8 last used (20 down to 13), the current one.
        Assert.Equal(5 + GroupListing.RecentCount + 1, list.Count);
        Assert.All(list.Take(5), row => Assert.True(row.Favourite));
        Assert.Equal("County 19", list[5].Name);  // LastUsed 20, the most recent
        Assert.Equal("County 4321", list[^1].Name);
        Assert.Equal(list.Count, list.Select(row => row.Id).Distinct().Count());
    }

    [Fact]
    public void Sorting_and_searching_5000_groups_is_quick()
    {
        AttributeDefinition family = BigFamily(5000);
        Stopwatch watch = Stopwatch.StartNew();
        for (int i = 0; i < 10; i++)
        {
            List<GroupRow> rows = GroupListing.RowsOf(family, "lv-area");
            GroupListing.Arrange(rows, "county 12", GroupOrder.NameAToZ);
            GroupListing.Arrange(rows, "", GroupOrder.LastUsed);
        }

        // About 2 ms each on a laptop; 10 rounds well under a second even on a slow test machine.
        Assert.True(watch.ElapsedMilliseconds < 3000, "took " + watch.ElapsedMilliseconds + " ms");
    }

    [Fact]
    public void Members_are_counted_per_group_of_a_level()
    {
        AttributeDefinition family = SmallFamily();
        Dictionary<string, AttributeValue> values = new Dictionary<string, AttributeValue>
        {
            { "pv-1", AttributeValue.FromGroup("gr-leon") },
            { "pv-2", AttributeValue.FromGroup("gr-cornouaille") },
            { "pv-3", AttributeValue.FromGroup("gr-brittany") },
            { "ct-1", AttributeValue.FromGroup("gr-leon") },
        };
        Dictionary<string, int> regions = GroupListing.CountMembers(family, values, "lv-region", id => id.StartsWith("pv-"));
        Assert.Equal(3, regions["gr-brittany"]);
        Dictionary<string, int> areas = GroupListing.CountMembers(family, values, "lv-area", id => id.StartsWith("pv-"));
        Assert.Equal(1, areas["gr-leon"]);  // the city is not counted
        Assert.False(areas.ContainsKey("gr-anjou"));
    }

    [AvaloniaFact]
    public void The_groups_window_searches_stars_adds_and_removes_in_the_draft()
    {
        AttributeDefinition family = BigFamily(3000);
        AttributeDraft draft = AttributeDraft.From(family);
        Stopwatch watch = Stopwatch.StartNew();
        GroupListWindow window = new GroupListWindow(draft, draft.Levels[0], family);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.True(watch.ElapsedMilliseconds < 5000, "opening took " + watch.ElapsedMilliseconds + " ms");
            ObjectBrowser browser = window.Browser;
            Assert.Equal(3000, browser.ShownRows.Count);

            // Only the rows on screen are built (the list virtualises).
            int built = browser.GetVisualDescendants().OfType<ListBoxItem>().Count();
            Assert.InRange(built, 1, 200);

            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "groups-window-0.18.0.png");
            browser.SearchText = "County 2999";
            Assert.Equal(new[] { "County 2999" }, Names(browser.ShownRows));

            // The star of the row shown: a favourite, in the draft only. The
            // editor below keeps its boxes (the same group stays selected).
            browser.Reload("gr-2999");
            Dispatcher.UIThread.RunJobs();
            TextBox nameBox = window.GetVisualDescendants().OfType<TextBox>().First(box => box.Text == "County 2999");
            Button star = browser.GetVisualDescendants().OfType<Button>().First(button => ButtonWords.Of(button) == "Star");
            star.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(draft.Groups.Find(group => group.Name == "County 2999")!.Favourite);
            Assert.False(family.FindGroup("gr-2999")!.Favourite);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(nameBox, window.GetVisualDescendants().OfType<TextBox>());
            Assert.Equal("County 2999", browser.SelectedRow!.Name);

            // Add a group: it is shown and selected; Remove takes it away.
            Button add = window.GetVisualDescendants().OfType<Button>().First(button => ButtonWords.Of(button) == "Add a group");
            add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(3001, draft.Groups.Count);
            Assert.Equal("New group", browser.SelectedRow!.Name);
            Dispatcher.UIThread.RunJobs();
            Button remove = window.GetVisualDescendants().OfType<Button>().First(button => ButtonWords.Of(button) == "Remove");
            remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(3000, draft.Groups.Count);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(browser.SelectedRow);

            // The star survives OK: the family built from the draft keeps it, and "last used".
            AttributeDefinition built2 = draft.Build(family);
            Assert.True(built2.FindGroup("gr-2999")!.Favourite);
            Assert.Equal(5, built2.FindGroup("gr-4")!.LastUsed);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_app_icon_is_inside_the_app()
    {
        Assert.True(Avalonia.Platform.AssetLoader.Exists(new System.Uri("avares://Worldbuilder.Presentation/Assets/worldbuilder.ico")));
    }

    [AvaloniaFact]
    public void Stars_and_Show_on_map_work_from_the_session_and_the_panel_lists_stay_short()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            AttributeDefinition family = BigFamily(400);
            Assert.True(session.Editor.Execute(new CreateAttributeCommand(family)).WasDone);
            string west = session.Editor.Map.FindProvinceAt(new Position(300, 500))!;
            Assert.True(session.Editor.Execute(new PlaceInGroupCommand(family.Id, new[] { west }, "lv-area", "gr-300")).WasDone);
            Assert.Equal(21, session.Editor.Attributes.Find(family.Id)!.FindGroup("gr-300")!.LastUsed);

            Assert.True(session.SetGroupFavourite(family.Id, "gr-300", true).WasDone);
            Assert.True(session.Editor.Attributes.Find(family.Id)!.FindGroup("gr-300")!.Favourite);
            session.Undo();
            Assert.False(session.Editor.Attributes.Find(family.Id)!.FindGroup("gr-300")!.Favourite);

            session.Selection.ClearSelection();
            Assert.Equal(1, session.ShowGroupOnMap(family.Id, "gr-300"));
            Assert.Equal(new[] { west }, session.Selection.Selected);
            Assert.Equal(0, session.ShowGroupOnMap(family.Id, "gr-301"));

            // The side panel's list for the selected province: (none), the
            // favourites (7) and the recently used, not all 400 groups.
            Dispatcher.UIThread.RunJobs();
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            ComboBox? groupList = panel.GetVisualDescendants().OfType<ComboBox>()
                .FirstOrDefault(box => box.ItemsSource is IList<string> items && items.Count > 0 && items[0] == "(none)" && items.Contains("County 300"));
            Assert.NotNull(groupList);
            Assert.InRange(((IList<string>)groupList!.ItemsSource!).Count, 2, 1 + 1 + GroupListing.RecentCount + 1);
            Assert.Contains(panel.GetVisualDescendants().OfType<Button>(), button => ButtonWords.Of(button) == "Find...");
        }
        finally
        {
            window.Close();
        }
    }
}
