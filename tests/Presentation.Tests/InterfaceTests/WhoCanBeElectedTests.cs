// WhoCanBeElectedTests.cs (tests of subset 3.3 Interface)
//
// WHAT: the rule of who can be elected, used as a person would: the tick, the second
// board of blocks, what the results then say, and the traits on the map. What the rule
// does to an election is tested in Model.Tests (WhoIsElectedTests).

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.WikiTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

/// <summary>Tests of who can be elected (see the file header).</summary>
public sealed class WhoCanBeElectedTests
{
    /// <summary>The tick opens the second board, a rule there leaves the first one alone, the results show who was elected, and the tick away forgets the rule.</summary>
    [AvaloniaFact]
    public void A_second_board_says_who_can_be_elected()
    {
        (MainWindow window, ElectionsWindow elections) = Open(ReadySocieties.Make(0, "Valmere", 1900, 1950, 1));
        elections.Pages.SelectedIndex = 3;
        Dispatcher.UIThread.RunJobs();
        Assert.Null(elections.Offices.SittingBoard);
        RuleGroup voters = Law(elections).WhoVotes;
        Tick(elections).IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.NotNull(elections.Offices.SittingBoard);
        Assert.Empty(Law(elections).WhoCanSit.Blocks);  // nothing changes until there is a block

        Trait religion = elections.Desk.Society!.Traits.First(one => one.Name == "Religion");
        string electionId = elections.Desk.Society.Elections[0].Id;
        elections.Desk.ChangeLaw(electionId, 0, "Change", law => law with { WhoCanSit = new RuleGroup(RuleGroupKind.All, new[] { new RuleIs(religion.Id, new[] { religion.Values[1].Id }) }) });
        ElectionsWikiPictures.Wait(elections);
        Assert.Same(voters, Law(elections).WhoVotes);
        Assert.Contains("can be elected at the start", Words(elections.Offices.SittingBoard!));
        int place = elections.Desk.Society.Traits.ToList().FindIndex(one => one.Id == religion.Id);
        ElectionTrack track = elections.Desk.History!.Elections[0];
        Assert.All(track.Outcomes, outcome => Assert.All(outcome.Elected, group => Assert.Equal(1, group.Values[place])));
        Assert.Contains(religion.Values[1].Name + " 100", Words(elections.GetVisualDescendants().OfType<WhoWasElected>().Single()));

        Tick(elections).IsChecked = false;
        ElectionsWikiPictures.Wait(elections);
        Assert.Empty(Law(elections).WhoCanSit.Blocks);
        Assert.Null(elections.Offices.SittingBoard);
        window.Session!.Editor.Undo();
        ElectionsWikiPictures.Wait(elections);
        Assert.Single(Law(elections).WhoCanSit.Blocks);
        Assert.NotNull(elections.Offices.SittingBoard);
        window.Close();
    }

    /// <summary>A click on a piece of the second board puts it in the second rule; by lot, there is no second rule.</summary>
    [AvaloniaFact]
    public void Its_blocks_go_in_its_rule()
    {
        (MainWindow window, ElectionsWindow elections) = Open(ReadySocieties.Make(3, "Valmere", 1900, 1950, 1));
        elections.Height = 1100;
        elections.Pages.SelectedIndex = 3;
        Dispatcher.UIThread.RunJobs();
        Tick(elections).IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Control piece = elections.Offices.SittingBoard!.Pieces.Children[0];
        piece.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        ElectionsWindowTests.Click(elections, piece.TranslatePoint(new Point(8, piece.Bounds.Height / 2), elections)!.Value);
        ElectionsWikiPictures.Wait(elections);
        Assert.NotEmpty(Law(elections).WhoCanSit.Blocks);
        Assert.Empty(Law(elections).WhoVotes.Blocks);

        elections.Desk.ChangeLaw(elections.Desk.Society!.Elections[0].Id, 0, "Change", law => law with { System = VotingSystem.ByLot });
        ElectionsWikiPictures.Wait(elections);
        Assert.Null(elections.Offices.SittingBoard);
        Assert.DoesNotContain(elections.GetVisualDescendants().OfType<CheckBox>(), one => one.Name == "OnlySome");
        window.Close();
    }

    /// <summary>With many traits, the first five are shown, then all; for one seat, a sentence.</summary>
    [AvaloniaFact]
    public void The_results_say_who_was_elected()
    {
        (MainWindow window, ElectionsWindow elections) = Open(ManyTraitsPictures.Country());
        ElectionsWikiPictures.Wait(elections);
        WhoWasElected shown = elections.GetVisualDescendants().OfType<WhoWasElected>().Single();
        Assert.Equal(5, shown.GetVisualDescendants().OfType<ShareBar>().Count());
        shown.GetVisualDescendants().OfType<Button>().Single(one => one.Name == "OtherTraits").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(elections.Desk.Society!.Traits.Count, shown.GetVisualDescendants().OfType<ShareBar>().Count());

        elections.Desk.ChangeLaw(elections.Desk.Society.Elections[0].Id, 0, "Change", law => law with { System = VotingSystem.OneWinnerOneRound, Seats = 1 });
        ElectionsWikiPictures.Wait(elections);
        shown = elections.GetVisualDescendants().OfType<WhoWasElected>().Single();
        Assert.Contains(shown.GetVisualDescendants().OfType<TextBlock>(), one => one.Name == "ElectedPerson" && one.Text!.Contains("Sex: "));
        window.Close();
    }

    private static ElectionLaw Law(ElectionsWindow elections)
    {
        return elections.Desk.Society!.Elections[0].Laws[0];
    }

    private static CheckBox Tick(ElectionsWindow elections)
    {
        return elections.GetVisualDescendants().OfType<CheckBox>().Single(one => one.Name == "OnlySome");
    }

    private static string Words(Control control)
    {
        return string.Join(" ", control.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text));
    }

    private static (MainWindow Window, ElectionsWindow Elections) Open(Society society)
    {
        MainWindow window = WikiPictures.OpenWorld();
        window.Session!.Editor.Execute(new PutSocietyCommand("Add country", society));
        window.FindControl<MenuItem>("ElectionsMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        ElectionsWindow elections = window.OwnedWindows.OfType<ElectionsWindow>().Single();
        ElectionsWikiPictures.Wait(elections);
        return (window, elections);
    }
}
