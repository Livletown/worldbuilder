// NextHolderWindowAppoint.cs (subset 3.3 Interface)
//
// WHAT: the part of the Next holder window ("partial class") that gives
// the office to somebody: "Appoint". (The map is also changed by "Save this law",
// NextHolderWindowLaw.cs.)

using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>"Appoint" of the Next holder window (see the file header).</summary>
public sealed partial class NextHolderWindow
{
    /// <summary>Gives the office to the person selected, and goes on when "How many" is above 1 (what "Appoint" does).</summary>
    public void Appoint()
    {
        if (line.SelectedItem is not Heir chosen)
        {
            return;
        }

        int count = (int)(countBox.Value ?? 1);

        // Another seed than the one of the new person shown, else the next one made would be their double.
        Appointments made = NextHolder.Appoint(session.Editor.Characters, officeId, chosen.Person, count, lawBoxes.Law, NewPeopleChosen(), new SeededRandom(NewSeed()));
        AppointHoldersCommand command = new AppointHoldersCommand(made.People, made.Holdings);
        CommandResult result = session.Editor.Execute(command);
        string words;
        if (!result.WasDone)
        {
            words = result.RefusalReason ?? "";
        }
        else if (count == 1)
        {
            words = session.Editor.Characters.WholeNameOf(chosen.Person) + " takes the office (Ctrl+Z to undo).";
        }
        else
        {
            words = CountWords.Of(made.Holdings.Count, "holder") + " appointed (Ctrl+Z to undo). " + made.Problem;
        }

        status(command.Name + ": " + words);
        if (result.WasDone)
        {
            seed = NewSeed();
            line.SelectedItem = null;
            Refresh();
        }

        resultText.Text = words;  // after Refresh, which may empty it
        changesAtResult = session.Editor.ChangeCount;
    }
}
