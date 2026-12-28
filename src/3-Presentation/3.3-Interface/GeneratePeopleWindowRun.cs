// GeneratePeopleWindowRun.cs (subset 3.3 Interface)
//
// WHAT: another part of the GeneratePeopleWindow class ("partial class"):
// making the people.
//   - a change in the boxes makes them again, with the same seed, a third
//     of a second later: without this wait, typing "1066" would
//     make four histories;
//   - the work runs beside the app (Task.Run); one piece of work at a time. When a
//     choice changes meanwhile, the work is stopped and begun again;
//   - "Generate" uses the seed in the box, "Try again" draws a new one;
//   - "Keep" adds what the picture shows as one undo step and closes.
//
// "KEEP" IS OFF WHILE THE PICTURE IS NOT THE ONE OF THE CHOICES (work under
// way, a wrong number): else other people than those asked for would be added.

using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Making the people, in the Generate people window (see the file header).</summary>
public sealed partial class GeneratePeopleWindow
{
    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(350);

    private readonly DispatcherTimer typing = new DispatcherTimer { Interval = TypingPause };
    private PeopleMade? made;         // what the picture shows; null when it is not the one of the choices
    private CharacterBook? bookUsed;  // the characters it was made from
    private SocietyBook? countriesUsed;  // the countries of the election simulator then: a throne may be given by a vote
    private CancellationTokenSource? running;
    private bool again;               // the choices changed during the work: begin again after it
    private string? firstPersonKept;
    private bool wasKept;

    /// <summary>The work under way, or the last one (tests wait for it).</summary>
    internal Task Work { get; private set; } = Task.CompletedTask;

    /// <summary>What the picture shows, or null while it is being made or when it cannot be (for tests).</summary>
    internal PeopleMade? Made
    {
        get { return made; }
    }

    /// <summary>"Try again": a new seed.</summary>
    /// <returns>A problem, or "".</returns>
    internal string TryAgain()
    {
        // Only the seed is drawn with .NET's Random: it may be any number.
        // The people themselves come from SeededRandom, so the seed shown
        // remakes them on any computer.
        seedBox.Text = Random.Shared.NextInt64(1, 1_000_000_000).ToString(CultureInfo.InvariantCulture);
        return GenerateFromSeedBox();
    }

    /// <summary>"Generate": the people of the seed in the box (a new seed when the box is empty).</summary>
    /// <returns>A problem, or "".</returns>
    internal string GenerateFromSeedBox()
    {
        typing.Stop();
        made = null;
        keepButton.IsEnabled = false;
        string typed = (seedBox.Text ?? "").Trim();
        if (typed.Length == 0)
        {
            return TryAgain();
        }

        LineageSettings? lives = numbers.ReadSettings(out string? problem);
        if (lives == null)
        {
            return Say(problem ?? "");
        }

        SpouseChoices? spouseChoices = spouses.Read(out problem);
        if (spouseChoices == null)
        {
            return Say(problem ?? "");
        }

        if (!long.TryParse(typed, NumberStyles.Integer, CultureInfo.InvariantCulture, out long seed))
        {
            return Say("The seed must be a whole number, for example 1234.");
        }

        bookUsed = session.Editor.Characters;
        countriesUsed = session.Editor.Societies;
        PeopleWork? work = maker.Read(new SharedChoices(lives, (labelBox.Text ?? "").Trim(), spouseChoices), seed, out problem);
        if (work == null)
        {
            StopWork();
            return Say(problem ?? "");
        }

        if (running != null)
        {
            again = true;  // begun again by WorkAsync, with the choices as they are then
            running.Cancel();
            return "";
        }

        Say("Working...");
        running = new CancellationTokenSource();
        Work = WorkAsync(maker, work, running.Token);
        return "";
    }

    /// <summary>A click on "Keep": asks first when the maker has a question, for example about a succession of the map.</summary>
    /// <returns>A task that ends once the people are kept, or the question refused.</returns>
    internal async Task AskAndKeepAsync()
    {
        PeopleMade? shown = made;
        if (shown?.Question != null)
        {
            int answer = await ChoiceDialog.AskAsync(this, shown.Question.Title, shown.Question.Text, shown.Question.Yes, "Cancel");
            if (answer != 0 || made != shown)
            {
                return;  // refused, or the picture changed meanwhile
            }
        }

        Keep();
    }

    /// <summary>"Keep": adds what the picture shows as one undo step and closes the window.</summary>
    /// <returns>The message shown (in the window when refused, in the main window when done).</returns>
    internal string Keep()
    {
        if (made == null || made.Additions.IsEmpty)
        {
            return Say("There is nobody to add: change the choices or try again.");
        }

        AddGeneratedPeopleCommand command = new AddGeneratedPeopleCommand(made.Additions, maker.StepName);
        CommandResult result = session.Editor.Execute(command);
        int people = made.Additions.People.Count;
        string message = maker.StepName + ": " + (result.WasDone
            ? (people == 0 ? "done" : PeoplePicture.PeopleWords(people) + " added") + " (Ctrl+Z to undo)."
            : result.RefusalReason);
        status(message);
        Say(message);
        if (result.WasDone)
        {
            wasKept = true;
            firstPersonKept = made.FirstPersonId ?? (people > 0 ? made.Additions.People[0].Id : null);
            Close();
        }

        return message;
    }

    // One piece of work, then its picture.
    private async Task WorkAsync(IPeopleMaker asked, PeopleWork work, CancellationToken stop)
    {
        PeopleMade? result = null;
        string words = "";
        try
        {
            result = await Task.Run(() => work(stop), stop);
        }
        catch (OperationCanceledException)
        {
            // Other choices took their place, or the window was closed.
        }
        catch (ArgumentException problem)
        {
            words = problem.Message;  // the map's characters refuse these people: say why
        }
        catch (Exception failed)
        {
            words = "This could not be made: " + failed.Message;  // without this, the window would say "Working..." for ever
        }

        running?.Dispose();
        running = null;
        if (again)
        {
            again = false;
            GenerateFromSeedBox();
            await Work;  // so that waiting for the first work waits for the last one too
            return;
        }

        if (stop.IsCancellationRequested || asked != maker || typing.IsEnabled)
        {
            return;  // other choices were made at the end of the work: their people come after the pause
        }

        if (result != null)
        {
            words = asked.Show(result);
            made = result;
            keepButton.IsEnabled = !result.Additions.IsEmpty;
        }

        Say(words);
    }

    // The choices changed: makes the people again once the user pauses.
    private void Restart()
    {
        if (!filling)
        {
            made = null;
            keepButton.IsEnabled = false;
            typing.Stop();
            typing.Start();
        }
    }

    /// <summary>Does at once what waits for the user to pause (for tests).</summary>
    internal void RefreshNow()
    {
        if (typing.IsEnabled)
        {
            GenerateFromSeedBox();
        }
    }

    private void StopWork()
    {
        typing.Stop();
        again = false;
        running?.Cancel();
    }

    // Shows a message in the window and returns it (tests read it).
    private string Say(string message)
    {
        statusText.Text = message;
        return message;
    }
}
