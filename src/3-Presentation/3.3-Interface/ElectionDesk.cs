// ElectionDesk.cs (subset 3.3 Interface)
//
// WHAT: what the parts of the Elections window share: which country is open, the
// commands that change it, and its history, worked out again after each change.
//
// WHY EVERY CHANGE IS GIVEN AS A FUNCTION ("from the country as it is now, to the
// country as it must be"): a box is saved when it is left, often by the click on
// another button. A button that remembered the country as it was drawn would then
// undo what the box has just saved.
//
// WHY THE HISTORY IS WORKED OUT BESIDE THE APP (Task.Run): most take some
// hundredths of a second, but the largest (twenty traits, 400 cycles) about 20 seconds. A society never changes
// in place, so reading it there is safe. A run no longer wanted is stopped.
//
// Settings that change with time are in ElectionDeskSettings.cs.

using System;
using System.Threading;
using System.Threading.Tasks;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the parts of the Elections window share (see the file header).</summary>
internal sealed partial class ElectionDesk
{
    private readonly Action<string> status;
    private string? societyId;
    private Society? asked;  // the country of the run under way, or of the last one
    private CancellationTokenSource? running;

    /// <summary>Creates the desk.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    public ElectionDesk(EditingSession session, Action<string> status)
    {
        Session = session;
        this.status = status;
        societyId = Editor.Societies.Societies.Count > 0 ? Editor.Societies.Societies[0].Id : null;
    }

    /// <summary>Raised when another country is opened.</summary>
    public event EventHandler? Opened;

    /// <summary>Raised when a run begins.</summary>
    public event EventHandler? RunBegan;

    /// <summary>Raised when a new history, or the reason why there is none, is there to be shown.</summary>
    public event EventHandler? HistoryChanged;

    /// <summary>Raised when the election looked at is in another year: the parties shown are those of that year.</summary>
    public event EventHandler? YearChanged;

    /// <summary>Raised when the map refused a change (a read-only map): the boxes must show again what the map says.</summary>
    public event EventHandler? Refused;

    /// <summary>The open map's editing session.</summary>
    public EditingSession Session { get; }

    /// <summary>The map.</summary>
    public MapEditor Editor
    {
        get { return Session.Editor; }
    }

    /// <summary>The country open in the window; null when there is none.</summary>
    public Society? Society
    {
        get { return Editor.Societies.Find(societyId); }
    }

    /// <summary>The year of the election looked at in the results; null before the first history.</summary>
    public double? Year { get; private set; }

    /// <summary>The last history worked out; null before the first one, or when the country cannot run.</summary>
    public ElectionHistory? History { get; private set; }

    /// <summary>Why there is no history; "" when nothing is wrong.</summary>
    public string Problem { get; private set; } = "";

    /// <summary>The run under way, or the last one (tests wait for it).</summary>
    public Task Running { get; private set; } = Task.CompletedTask;

    /// <summary>Shows a message in the main window's status line.</summary>
    /// <param name="message">The message.</param>
    public void Say(string message)
    {
        status(message);
    }

    /// <summary>Notes the year of the election looked at.</summary>
    /// <param name="year">The year.</param>
    public void LookAt(double year)
    {
        if (Year != year)
        {
            Year = year;
            YearChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Opens a country of the map.</summary>
    /// <param name="id">Its ID, or null for none.</param>
    public void Open(string? id)
    {
        societyId = id;
        History = null;
        Year = null;
        settingsYear = null;
        asked = null;
        Refresh();
        Opened?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Changes the open country, in one undo step.</summary>
    /// <param name="name">What is done, for the undo list.</param>
    /// <param name="change">Gives the changed country, or the same one for no change.</param>
    public void Change(string name, Func<Society, Society> change)
    {
        Society? now = Society;
        if (now == null)
        {
            return;
        }

        Society changed = change(now);
        if (!ReferenceEquals(changed, now) && changed != now)
        {
            CommandResult result = Editor.Execute(new PutSocietyCommand(name, changed));
            status(result.WasDone ? name + " (elections of " + changed.Name + ")." : result.RefusalReason ?? "");
            if (!result.WasDone)
            {
                Refresh();  // a slider may have tried a country that will not be
                Refused?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>Runs a command that changes the country and the rest of the map together, in one undo step.</summary>
    /// <param name="command">The command.</param>
    public void Run(IWorldCommand command)
    {
        CommandResult result = Editor.Execute(command);
        status(result.WasDone ? command.Name + "." : result.RefusalReason ?? "");
        if (!result.WasDone)
        {
            Refused?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Changes one trait of the open country.</summary>
    /// <param name="traitId">The trait; nothing happens when it is gone.</param>
    /// <param name="name">What is done, for the undo list.</param>
    /// <param name="change">Gives the changed trait.</param>
    public void ChangeTrait(string traitId, string name, Func<Trait, Trait> change)
    {
        Change(name, society => society.FindTrait(traitId) is Trait trait && change(trait) is Trait changed && changed != trait
            ? SocietyEditing.WithTrait(society, changed) : society);
    }

    /// <summary>Changes one party of the open country.</summary>
    /// <param name="partyId">The party; nothing happens when it is gone.</param>
    /// <param name="name">What is done, for the undo list.</param>
    /// <param name="change">Gives the changed party.</param>
    public void ChangeParty(string partyId, string name, Func<Party, Party> change)
    {
        Change(name, society => society.FindParty(partyId) is Party party && change(party) is Party changed && changed != party
            ? SocietyEditing.WithParty(society, changed) : society);
    }

    /// <summary>Changes one election of the open country.</summary>
    /// <param name="electionId">The election; nothing happens when it is gone.</param>
    /// <param name="name">What is done, for the undo list.</param>
    /// <param name="change">Gives the changed election.</param>
    public void ChangeElection(string electionId, string name, Func<OfficeElection, OfficeElection> change)
    {
        Change(name, society => society.FindElection(electionId) is OfficeElection election && change(election) is OfficeElection changed && changed != election
            ? SocietyEditing.WithElection(society, changed) : society);
    }

    /// <summary>Changes one law of an election.</summary>
    /// <param name="electionId">The election.</param>
    /// <param name="index">Which of its laws, 0 for the first one.</param>
    /// <param name="name">What is done, for the undo list.</param>
    /// <param name="change">Gives the changed law.</param>
    public void ChangeLaw(string electionId, int index, string name, Func<ElectionLaw, ElectionLaw> change)
    {
        ChangeElection(electionId, name, election =>
        {
            if (index >= election.Laws.Count)
            {
                return election;
            }

            ElectionLaw law = election.Laws[index];
            ElectionLaw changed = change(law);
            return changed == law ? election : SocietyEditing.WithLaw(election, law, changed);
        });
    }

    /// <summary>Works the history out again if anything it depends on has changed.</summary>
    public void Refresh()
    {
        if (Society == null && Editor.Societies.Societies.Count > 0)
        {
            societyId = Editor.Societies.Societies[0].Id;  // the open one was removed, or its adding was undone
            Opened?.Invoke(this, EventArgs.Empty);
        }

        FollowYears();
        RunFor(Society);
    }

    /// <summary>Shows the history a country would have, without changing the map (while a slider moves).</summary>
    /// <param name="change">Gives the country to try.</param>
    public void Try(Func<Society, Society> change)
    {
        if (Society is Society now)
        {
            RunFor(change(now));
        }
    }

    /// <summary>Stops the run under way (the window closes).</summary>
    public void Stop()
    {
        running?.Cancel();
    }

    private void RunFor(Society? society)
    {
        // An election linked to an office of the map has the seats of that office.
        Society? toRun = society == null ? null : LinkedOffices.WithTheirSeats(society, Editor.Characters);
        if (asked != null && LinkedOffices.IsSame(toRun, asked))
        {
            return;
        }

        asked = toRun;
        running?.Cancel();
        running = new CancellationTokenSource();
        Running = RunAsync(toRun, running.Token);
        RunBegan?.Invoke(this, EventArgs.Empty);
    }

    private async Task RunAsync(Society? society, CancellationToken stop)
    {
        ElectionHistory? history = null;
        string problem = "";
        if (society != null)
        {
            problem = string.Join("\n", SocietyCheck.Problems(society));
            try
            {
                history = problem.Length > 0 ? null : await Task.Run(() => ElectionRun.Of(society, stop), stop);
            }
            catch (OperationCanceledException)
            {
                return;  // a newer run took its place, or the window was closed
            }
            catch (Exception failed) when (!stop.IsCancellationRequested)
            {
                problem = "The simulation failed: " + failed.Message;  // without this, the old results would stay as if they were right
            }
        }

        if (!stop.IsCancellationRequested)
        {
            History = history;
            Problem = problem;
            HistoryChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
