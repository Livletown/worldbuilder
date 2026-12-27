// SuccessionRisksWindowSelected.cs (subset 3.3 Interface)
//
// WHAT: the part of the Succession risks window ("partial class") about the
// succession selected in the list: the law and who was in line, and what the
// buttons do with its office.

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.SuccessionRisks;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The succession selected in the Succession risks window (see the file header).</summary>
public sealed partial class SuccessionRisksWindow
{
    // The line of succession of the one selected, and what its buttons can do.
    private void ShowSelected()
    {
        Succession? one = list.SelectedItem as Succession;
        treeButton.IsEnabled = one != null;
        officesButton.IsEnabled = one != null;
        lawButton.IsEnabled = one != null;
        if (one == null)
        {
            lineText.Text = list.ItemCount == 0 ? "" : "Select a succession to see who was in line.";
            return;
        }

        List<string> people = new List<string>();
        for (int i = 0; i < one.Line.Count && i < MostHeirs; i++)
        {
            people.Add((one.Law.NamesAnHeir ? (i + 1) + ". " : "") + KinWords.Describe(BookShown, one.Line[i], one.Seat.Before, one.Seat.At));
        }

        string more = one.Line.Count > MostHeirs ? "; and " + (one.Line.Count - MostHeirs) + " more" : "";
        string law = "Law: " + LawWords.Of(one.Law) + (one.Office.Law == null ? " (this office has none of its own)" : "") + ".\n";
        string who = one.Law.NamesAnHeir ? "In line: " : "Could be elected: ";
        lineText.Text = one.Law.Rule == SuccessionRule.Stranger ? law : law + (people.Count == 0 ? "Nobody was in line." : who + string.Join("; ", people) + more + ".");
    }

    // "See succession": every holder of the office in the family tree window.
    private void SeeSuccession()
    {
        if (list.SelectedItem is Succession one)
        {
            FamilyTreeWindow.OpenSuccession(this, session, one.Office.Id);
        }
    }

    // "Offices...": the Offices window of the state, on this office.
    private void OpenOffices()
    {
        if (list.SelectedItem is not Succession one)
        {
            return;
        }

        foreach (Window owned in OwnedWindows)
        {
            if (owned is FunctionsWindow open && open.StateId == one.State.Id)
            {
                open.ShowFunctionOf(one.Office.Id);
                open.Activate();
                return;
            }
        }

        FunctionsWindow.Open(this, session, one.State.Id, one.State.Name, one.Office.Id, status);
    }

    // "Succession law...": saved with the office; the search then runs again.
    private async Task SetLawAsync()
    {
        if (list.SelectedItem is not Succession one)
        {
            return;
        }

        (ICharacterCommand Command, CommandResult Result)? set = await SuccessionLawWindow.SetAsync(this, session, new[] { one.Office.Id });
        if (set != null)
        {
            status(set.Value.Command.Name + ": " + (set.Value.Result.WasDone ? "done (Ctrl+Z to undo)." : set.Value.Result.RefusalReason));
        }
    }
}
