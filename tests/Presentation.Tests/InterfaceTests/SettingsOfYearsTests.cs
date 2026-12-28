// SettingsOfYearsTests.cs (tests of subset 3.3 Interface)
//
// WHAT: settings that change through time, used as a person would: the button "+ Year",
// the line of the years, a setting changed in one year only, and the way back. What the
// years do to a history is tested in Model.Tests (SettingsInTimeTests).

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.WikiTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

/// <summary>Tests of the years of settings (see the file header).</summary>
public sealed class SettingsOfYearsTests
{
    /// <summary>Without a year, there is no line, only one button, and only on the pages whose settings can change.</summary>
    [AvaloniaFact]
    public void Without_a_year_there_is_only_a_button()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        for (int page = 0; page < 5; page++)
        {
            elections.Pages.SelectedIndex = page;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(page is 1 or 2 or 4 ? 1 : 0, elections.GetVisualDescendants().OfType<Button>().Count(one => one.Name == "AddSettingsYear" && one.IsEffectivelyVisible));
            Assert.Empty(YearButtons(elections));
        }

        window.Close();
    }

    /// <summary>A year is added, moved and removed; it changes nothing by itself, and each is one undo step.</summary>
    [AvaloniaFact]
    public void A_year_is_added_moved_and_removed()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        elections.Pages.SelectedIndex = 4;
        ElectionsWikiPictures.Wait(elections);
        AddYear(elections);
        Assert.Equal(1950, elections.Desk.SettingsYear);
        Assert.Empty(Dated(elections, 1950).Numbers.All);
        Assert.Single(YearButtons(elections));  // the start; the year shown is a box

        elections.Desk.MoveSettingsYear(1980);
        ElectionsWikiPictures.Wait(elections);
        Assert.Equal(1980, elections.Desk.SettingsYear);
        AddYear(elections);
        Assert.Equal(2, elections.Desk.Society!.Dated.Count);
        elections.Desk.MoveSettingsYear(1980);  // taken: nothing moves
        Assert.Equal(1940, elections.Desk.SettingsYear);
        Assert.Equal("1940", YearBox(elections).Text);
        elections.Desk.MoveSettingsYear(1900);  // the start has its own settings
        Assert.Equal("1940", YearBox(elections).Text);

        elections.GetVisualDescendants().OfType<Button>().First(one => one.Name == "RemoveSettingsYear" && one.IsEffectivelyVisible).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ElectionsWikiPictures.Wait(elections);
        Assert.Null(elections.Desk.SettingsYear);
        Assert.Equal(1980, Assert.Single(elections.Desk.Society.Dated).Year);
        window.Session!.Editor.Undo();
        ElectionsWikiPictures.Wait(elections);
        Assert.Equal(2, elections.Desk.Society.Dated.Count);
        window.Close();
    }

    /// <summary>Undoing a move shows the year where the settings are again, and a history made shorter does not move them.</summary>
    [AvaloniaFact]
    public void The_year_shown_follows_its_settings()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        elections.Pages.SelectedIndex = 4;
        Dispatcher.UIThread.RunJobs();
        AddYear(elections);
        elections.Desk.MoveSettingsYear(1980);
        ElectionsWikiPictures.Wait(elections);
        window.Session!.Editor.Undo();
        ElectionsWikiPictures.Wait(elections);
        Assert.Equal(1950, elections.Desk.SettingsYear);

        elections.Desk.Change("End earlier", now => now with { End = 1940 });
        ElectionsWikiPictures.Wait(elections);
        YearBox(elections).Focus();
        elections.Focus();
        elections.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
        ElectionsWikiPictures.Wait(elections);
        Assert.Equal(1950, Assert.Single(elections.Desk.Society!.Dated).Year);
        window.Close();
    }

    /// <summary>Undoing the year that is shown goes back to the start, without an error.</summary>
    [AvaloniaFact]
    public void Undoing_the_year_shown_goes_back_to_the_start()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        foreach (int page in new[] { 1, 2, 4 })
        {
            elections.Pages.SelectedIndex = page;
            Dispatcher.UIThread.RunJobs();
            AddYear(elections);
            window.Session!.Editor.Undo();
            ElectionsWikiPictures.Wait(elections);
            Assert.Null(elections.Desk.SettingsYear);
            Assert.Empty(YearButtons(elections));
        }

        window.Close();
    }

    /// <summary>A slider moved in a year changes that year only; the start and the other settings stay.</summary>
    [AvaloniaFact]
    public void Wear_of_power_changes_in_one_year()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        elections.Pages.SelectedIndex = 4;
        Dispatcher.UIThread.RunJobs();
        double before = elections.Desk.Society!.WearOfPower;
        AddYear(elections);
        Assert.False(elections.Desk.IsWritten(SettingKeys.WearOfPower));
        elections.Desk.ChangeSettings("Change wear of power", now => now with { WearOfPower = before + 3 });
        ElectionsWikiPictures.Wait(elections);
        Assert.Equal(before, elections.Desk.Society.WearOfPower);
        Assert.Equal(SettingKeys.WearOfPower, Assert.Single(Dated(elections, 1950).Numbers.All).Key);
        Assert.Equal(before + 3, elections.Desk.SocietyThen!.WearOfPower);
        Assert.True(elections.Desk.IsWritten(SettingKeys.WearOfPower));

        Press(TickBoxes(elections)[2]);  // wear of power is the third setting: taken back
        ElectionsWikiPictures.Wait(elections);
        Assert.Empty(Dated(elections, 1950).Numbers.All);
        Assert.Equal(before, elections.Desk.SocietyThen!.WearOfPower);
        Press(TickBoxes(elections)[2]);  // kept as it is
        ElectionsWikiPictures.Wait(elections);
        Assert.Equal(before, Dated(elections, 1950).Numbers.Of(SettingKeys.WearOfPower));
        Assert.True(TickBoxes(elections)[2].IsChecked);
        window.Close();
    }

    /// <summary>With many traits and parties: a click on a box sets the liking of the year shown, a right click takes it back.</summary>
    [AvaloniaFact]
    public void A_liking_is_set_in_a_year_and_taken_back()
    {
        (MainWindow window, ElectionsWindow elections) = Open(ManyTraitsPictures.Country());
        elections.Pages.SelectedIndex = 2;
        ElectionsWikiPictures.Wait(elections);
        AddYear(elections);
        LeaningCell cell = FirstCell(elections);
        string key = cell.Name!["Leaning:".Length..];
        Assert.True(cell.IsPale);
        double before = elections.Desk.Society!.Leanings.Of(key);
        ElectionsWindowTests.Click(elections, cell.TranslatePoint(new Point(cell.Bounds.Width - 4, cell.Bounds.Height / 2), elections)!.Value);
        ElectionsWikiPictures.Wait(elections);
        cell = FirstCell(elections);
        Assert.False(cell.IsPale);
        Assert.Equal(before, elections.Desk.Society.Leanings.Of(key));
        Assert.True(Dated(elections, 1950).Numbers.Has(SettingKeys.OfLeaning(key)));

        Point middle = cell.TranslatePoint(new Point(cell.Bounds.Width / 2, cell.Bounds.Height / 2), elections)!.Value;
        elections.MouseDown(middle, MouseButton.Right);
        elections.MouseUp(middle, MouseButton.Right);
        ElectionsWikiPictures.Wait(elections);
        Assert.True(FirstCell(elections).IsPale);
        Assert.Empty(Dated(elections, 1950).Numbers.All);

        CheckBox ofTrait = TickBoxes(elections)[1];  // the first is for everybody
        Press(ofTrait);
        ElectionsWikiPictures.Wait(elections);
        int count = (elections.Desk.Society.Parties.Count + 1) * elections.Desk.Society.Traits[0].Values.Count;
        Assert.InRange(Dated(elections, 1950).Numbers.All.Count, 1, count);
        Assert.True(TickBoxes(elections)[1].IsChecked);
        Press(TickBoxes(elections)[1]);
        ElectionsWikiPictures.Wait(elections);
        Assert.Empty(Dated(elections, 1950).Numbers.All);
        window.Close();
    }

    /// <summary>A chance of changing set in a year leaves the table of the start alone, and one button takes the table back.</summary>
    [AvaloniaFact]
    public void Chances_change_in_one_year()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        Trait religion = elections.Desk.Society!.Traits.First(one => one.Name == "Religion");
        elections.Pages.SelectedIndex = 1;
        elections.Changes.Open(religion.Id);
        Dispatcher.UIThread.RunJobs();
        AddYear(elections);
        NumberField box = elections.Changes.GetVisualDescendants().OfType<NumberField>().First(one => one.Name!.StartsWith("Move:", System.StringComparison.Ordinal));
        box.Focus();
        box.Text = "7";
        elections.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        ElectionsWikiPictures.Wait(elections);
        Assert.Single(Dated(elections, 1950).Numbers.All);
        Assert.Equal(religion.Moves, elections.Desk.Society.FindTrait(religion.Id)!.Moves);

        Assert.Null(TickBoxes(elections)[0].IsChecked);  // some of them
        Press(TickBoxes(elections)[0]);
        ElectionsWikiPictures.Wait(elections);
        int values = religion.Values.Count;
        Assert.Equal(values * (values - 1), Dated(elections, 1950).Numbers.All.Count);
        Press(TickBoxes(elections)[0]);
        ElectionsWikiPictures.Wait(elections);
        Assert.Empty(Dated(elections, 1950).Numbers.All);
        window.Close();
    }

    /// <summary>The Parties window shows and changes who likes a party in one of the years.</summary>
    [AvaloniaFact]
    public void The_parties_window_follows_the_years()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        elections.Pages.SelectedIndex = 2;
        Dispatcher.UIThread.RunJobs();
        AddYear(elections);
        string party = elections.Desk.Society!.Parties[0].Id;
        NumberTable start = elections.Desk.Society.Leanings;
        PartiesWindow parties = PartiesWindow.Open(window, window.Session!, party, _ => { });
        Dispatcher.UIThread.RunJobs();
        PartiesWikiPictures.Tab(parties, "Supporters");
        parties.GetVisualDescendants().OfType<RadioButton>().Single(one => one.Name == "SettingsOf:1950").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        LeaningCell cell = parties.GetVisualDescendants().OfType<LeaningCell>().First();
        Assert.True(cell.IsPale);
        ElectionsWindowTests.Click(parties, cell.TranslatePoint(new Point(cell.Bounds.Width - 4, cell.Bounds.Height / 2), parties)!.Value);
        ElectionsWikiPictures.Wait(elections);
        Assert.False(parties.GetVisualDescendants().OfType<LeaningCell>().First().IsPale);
        Assert.Equal(SettingKeys.OfLeaning(NumberTable.Key(party, "")), Assert.Single(Dated(elections, 1950).Numbers.All).Key);
        Assert.Equal(start, elections.Desk.Society.Leanings);
        parties.Close();
        window.Close();
    }

    private static DatedSettings Dated(ElectionsWindow elections, double year)
    {
        return DatedEditing.Find(elections.Desk.Society!, year)!;
    }

    private static NumberField YearBox(ElectionsWindow elections)
    {
        return elections.GetVisualDescendants().OfType<NumberField>().First(one => one.Name == "SettingsYear" && one.IsEffectivelyVisible);
    }

    private static CheckBox[] TickBoxes(ElectionsWindow elections)
    {
        return elections.GetVisualDescendants().OfType<CheckBox>().Where(one => one.Name == "SetHere" && one.IsEffectivelyVisible).ToArray();
    }

    private static void Press(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static LeaningCell FirstCell(ElectionsWindow elections)
    {
        return elections.GetVisualDescendants().OfType<LeaningCell>().First(one => one.IsEffectivelyVisible);
    }

    private static RadioButton[] YearButtons(ElectionsWindow elections)
    {
        return elections.GetVisualDescendants().OfType<RadioButton>().Where(one => one.IsEffectivelyVisible && one.Name?.StartsWith("SettingsOf:", System.StringComparison.Ordinal) == true).ToArray();
    }

    private static void AddYear(ElectionsWindow elections)
    {
        elections.GetVisualDescendants().OfType<Button>().First(one => one.Name == "AddSettingsYear" && one.IsEffectivelyVisible).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ElectionsWikiPictures.Wait(elections);
    }

    private static (MainWindow Window, ElectionsWindow Elections) Open(Society? society = null)
    {
        MainWindow window = WikiPictures.OpenWorld();
        window.Session!.Editor.Execute(new PutSocietyCommand("Add country", society ?? ReadySocieties.Make(0, "Valmere", 1900, 2000, 1)));
        window.FindControl<MenuItem>("ElectionsMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        ElectionsWindow elections = window.OwnedWindows.OfType<ElectionsWindow>().Single();
        ElectionsWikiPictures.Wait(elections);
        return (window, elections);
    }
}
