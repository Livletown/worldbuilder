// SeveralLinesWindowTests.cs
//
// WHAT: several families that claim a throne at once, in "Generate people > A throne": the event
// that ends proposes who returns, another event can bring a chosen line back, and each
// line has its own lane in the picture and its own place in the Offices window.

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class SeveralLinesWindowTests
{
    private static void SetYear(ThroneEventRow row, string year)
    {
        row.GetLogicalDescendants().OfType<TextBox>().First().Text = year;
    }

    private static void SetFate(ThroneEventRow row, LawfulFate fate)
    {
        string words = EventWords.Of(fate);
        ComboBox box = row.GetLogicalDescendants().OfType<ComboBox>().Last(one => one.ItemsSource is List<string> all && all.Contains("Claims it, gives up"));
        box.SelectedIndex = ((List<string>)box.ItemsSource!).IndexOf(words);
    }

    // The events of a real history that failed for every seed until 0.104.0. The names of the parts stay in sight when the events scroll.
    [AvaloniaFact]
    public void Someone_claims_the_throne_after_a_daughter_and_the_names_of_the_parts_stay_in_sight()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindowTests.Prepare(window);
            GeneratePeopleWindow generator = GeneratePeopleWindowTests.OpenThrone(window);
            ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
            foreach (ThroneEventKind kind in new[] { ThroneEventKind.SuddenDeath, ThroneEventKind.Coup, ThroneEventKind.Interregnum, ThroneEventKind.DaughterInherits })
            {
                throne.AddEvent(kind);
            }

            ThroneEventRow daughter = throne.EventRows.Single(row => row.Event.Kind == ThroneEventKind.DaughterInherits);
            SetFate(daughter, LawfulFate.GoesOn);
            GeneratorSteps.Generate(generator);
            EventOutcome outcome = throne.History!.Outcomes.Single(one => one.Event.Kind == ThroneEventKind.DaughterInherits);
            Assert.True(outcome.Worked, outcome.Words);

            SectionTabs tabs = generator.GetVisualDescendants().OfType<SectionTabs>().Single();
            tabs.Select("Events");
            generator.Height = 560;
            Dispatcher.UIThread.RunJobs();
            generator.UpdateLayout();
            TabStrip names = tabs.GetVisualDescendants().OfType<TabStrip>().Single();
            Point? before = names.TranslatePoint(default, generator);
            ScrollViewer scroller = daughter.GetVisualAncestors().OfType<ScrollViewer>().First();
            Assert.True(scroller.Extent.Height > scroller.Viewport.Height);
            scroller.ScrollToEnd();
            generator.UpdateLayout();
            Assert.True(scroller.Offset.Y > 0);
            Assert.Equal(before, names.TranslatePoint(default, generator));

            tabs.Select("Names");
            generator.UpdateLayout();
            Assert.Equal(0, scroller.Offset.Y);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Two_families_claim_it_and_the_user_says_which_one_returns()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindowTests.Prepare(window);
            GeneratePeopleWindow generator = GeneratePeopleWindowTests.OpenThrone(window);
            generator.GetLogicalDescendants().OfType<SectionTabs>().First().Select("Events");
            ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
            GeneratorSteps.Wait(generator);
            throne.AddEvent(ThroneEventKind.Coup);
            ThroneEventRow coup = Assert.Single(throne.EventRows);
            SetYear(coup, "50");
            SetFate(coup, LawfulFate.GoesOn);
            GeneratorSteps.Wait(generator);

            // The occupation proposes the family of the coup; the usurpers claim it too, and go on.
            throne.AddEvent(ThroneEventKind.NoThrone);
            GeneratorSteps.Wait(generator);
            ThroneEventRow occupation = throne.EventRows.Single(row => row.Event.Kind == ThroneEventKind.NoThrone);
            Assert.Equal((ThroneTaker.ClaimantLine, coup.Event.Id), (occupation.Event.Taker, occupation.Event.TakerLineId));
            Assert.Equal(LawfulFate.GoesOn, occupation.Event.Fate);
            Assert.EndsWith(", coup of 50", occupation.Taker.LineWords);
            Assert.All(throne.History!.Outcomes, outcome => Assert.True(outcome.Worked, outcome.Words));
            double back = occupation.Event.EmptyUntil!.Value;
            string returned = throne.History.Spans.First(span => span.Rules && span.From == back).PersonId;
            Assert.Equal(returned, throne.History.Spans.Last(span => span.LineId == coup.Event.Id).PersonId);
            Assert.Equal(200, throne.History.Spans.Last(span => span.LineId == occupation.Event.Id).Until);

            // The other answer: the family that ruled last. The first one then goes on claiming it.
            occupation.Taker.Choose(ThroneTaker.LawfulHeir, null);
            GeneratorSteps.Wait(generator);
            Assert.Null(occupation.Event.TakerLineId);
            Assert.Equal(200, throne.History!.Spans.Last(span => span.LineId == coup.Event.Id).Until);

            // Chosen again: the only line there is, without asking which one.
            occupation.Taker.Choose(ThroneTaker.ClaimantLine, null);
            GeneratorSteps.Wait(generator);
            Assert.Equal(coup.Event.Id, occupation.Event.TakerLineId);

            // A line that accepts the coup cannot come back: said, and the choice stays.
            SetFate(coup, LawfulFate.Accepts);
            GeneratorSteps.Wait(generator);
            Assert.StartsWith("Nobody claims the throne after the event of 50", occupation.OutcomeWords);
            Assert.Equal(coup.Event.Id, occupation.Event.TakerLineId);

            // The event of the line is removed: the line is no longer there. Another coup, and the button takes its line.
            coup.GetLogicalDescendants().OfType<Button>().First(button => ToolTip.GetTip(button) as string == "Remove this event")
                .RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            GeneratorSteps.Wait(generator);
            Assert.Equal("Which line?", occupation.Taker.LineWords);
            throne.AddEvent(ThroneEventKind.Coup);
            ThroneEventRow another = throne.EventRows.Single(row => row.Event.Kind == ThroneEventKind.Coup);
            SetYear(another, "40");
            GeneratorSteps.Wait(generator);
            occupation.Taker.Choose(ThroneTaker.LawfulHeir, null);
            occupation.Taker.Choose(ThroneTaker.ClaimantLine, null);
            GeneratorSteps.Wait(generator);
            Assert.Equal(another.Event.Id, occupation.Event.TakerLineId);
            generator.Close();
        }
        finally
        {
            window.Close();
        }
    }
}
