// NoThroneWindowTests.cs
//
// WHAT: the event "Occupation, republic" in "Generate people > A throne": the boxes it asks,
// with and without an end, and the band that says why in the picture.

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class NoThroneWindowTests
{
    private static bool Shows(Visual part, string words)
    {
        return part.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == words && text.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void An_occupation_ends_with_the_lawful_line_or_never()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindowTests.Prepare(window);
            GeneratePeopleWindow generator = GeneratePeopleWindowTests.OpenThrone(window);
            generator.GetLogicalDescendants().OfType<SectionTabs>().First().Select("Events");
            ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
            throne.AddEvent(ThroneEventKind.NoThrone);
            GeneratorSteps.Wait(generator);

            ThroneEventRow row = Assert.Single(throne.EventRows);
            Assert.Equal((100d, 120d), (row.Event.Year, row.Event.EmptyUntil));
            Assert.True(Shows(row, "The throne is back in"));
            Assert.True(Shows(row, "The ruler"));
            Assert.False(Shows(row, "The line that loses it"));  // it comes back: nothing to ask
            Assert.False(Shows(row, "Who takes the throne"));
            Assert.StartsWith("The state is occupied: ", row.OutcomeWords);
            Assert.EndsWith("back in 120.", row.OutcomeWords);
            Dispatcher.UIThread.RunJobs();
            Assert.True(Shows(generator, "Occupation"));
            Assert.False(Shows(generator, "Republic"));

            // A republic is never called an occupation.
            ComboBox reasons = row.GetLogicalDescendants().OfType<ComboBox>().Single(box => box.ItemsSource is string[] words && words.Contains("A republic"));
            reasons.SelectedIndex = (int)NoThroneReason.Republic;
            GeneratorSteps.Wait(generator);
            Dispatcher.UIThread.RunJobs();
            Assert.StartsWith("The state becomes a republic: ", row.OutcomeWords);
            Assert.True(Shows(generator, "Republic"));
            Assert.False(Shows(generator, "Occupation"));

            // Without an end: what the lawful line does is asked, and nobody rules any more.
            row.GetLogicalDescendants().OfType<TextBox>().Single(box => box.PlaceholderText == "never").Text = "";
            GeneratorSteps.Wait(generator);
            Assert.True(Shows(row, "The line that loses it"));
            Assert.Equal(LawfulFate.GoesOn, row.Event.Fate);
            Assert.Equal(100, throne.History!.Spans.Last(span => span.Rules).Until);
            Assert.Equal(200, throne.History.Spans.Last(span => !span.Rules).Until);
            Assert.EndsWith("the claim goes on.", row.OutcomeWords);

            // Another event still finds a free year, before it.
            throne.AddEvent(ThroneEventKind.SuddenDeath);
            Assert.Equal(50, throne.EventRows[0].Event.Year);

            // A year that cannot be read is said, not taken for "never".
            row.GetLogicalDescendants().OfType<TextBox>().Single(box => box.PlaceholderText == "never").Text = "soon";
            GeneratorSteps.Wait(generator);
            Assert.StartsWith("The throne must come back after 100", row.OutcomeWords);

            // Back to a coup: its own answers.
            ComboBox kinds = row.GetLogicalDescendants().OfType<ComboBox>().First();
            kinds.SelectedIndex = (int)ThroneEventKind.Coup;
            Assert.Equal(LawfulFate.DiesOut, row.Event.Fate);
            Assert.Null(row.Event.EmptyUntil);

            // In a short time, the heir returns before the next event.
            for (int i = 0; i < 3; i++)
            {
                throne.AddEvent(ThroneEventKind.SuddenDeath);
            }

            throne.AddEvent(ThroneEventKind.NoThrone);
            List<ThroneEvent> events = throne.EventRows.ConvertAll(one => one.Event);
            int place = events.FindIndex(one => one.Kind == ThroneEventKind.NoThrone);
            Assert.True(events[place].EmptyUntil > events[place].Year);
            Assert.True(place == events.Count - 1 || events[place].EmptyUntil < events[place + 1].Year);
            generator.Close();
        }
        finally
        {
            window.Close();
        }
    }
}
