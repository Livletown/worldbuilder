// ThroneMakerPartChildren.cs (subset 3.3 Interface)
//
// WHAT: another part of the ThroneMakerPart class ("partial class"): the children of a first
// ruler who is on the map without any. They are made, unless the user unticks the box.
//
// THE QUESTION (the project owner's decision, 28 December 2026): when one of these children
// contradicts a succession that is on the map (ContradictedSuccessions, subset 1.17), a small
// window lists these successions, and the user keeps the children or wants none. It is
// asked once for each ruler; ticking the box again asks again.

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.SuccessionRisks;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The children of the first ruler (see the file header).</summary>
internal sealed partial class ThroneMakerPart
{
    private const int MostListed = 6;

    private readonly CheckBox childrenBox = new CheckBox { Content = "Make children for this ruler", IsChecked = true };
    private bool asking;  // the question is on the screen

    /// <summary>The box "Make children for this ruler" (for tests).</summary>
    internal CheckBox ChildrenBox
    {
        get { return childrenBox; }
    }

    // Someone else rules first: they get children, until the user says otherwise.
    private void OnFirstRulerChanged()
    {
        if (filling)
        {
            return;
        }

        filling = true;
        childrenBox.IsChecked = true;
        childrenLine.IsVisible = false;  // until the app knows who it is, and that they have none
        filling = false;
        Tell();
    }

    private void OnChildrenTicked()
    {
        if (!filling && childrenBox.IsChecked == true && History?.FirstWithoutChildren is string ruler)
        {
            memory.ChildrenAccepted.Remove(ruler);  // ask again
        }

        Tell();
    }

    // The successions of the map that the new children contradict; done with the work, because a large map takes time.
    private static List<string> Contradicted(ThroneRequest request, ThroneHistory history, TimedAttributes timed, CancellationToken stop)
    {
        return history.FirstWithoutChildren == null || request.Plan.FirstStaysChildless ? new List<string>()
            : ContradictedSuccessions.Of(request.Book, history.Preview, timed, history.FirstWithoutChildren, stop);
    }

    // Shows the box when it is about somebody, and asks when needed. Gives a sentence for the bottom line, or "".
    private string ShowChildren(MadeThrone throne)
    {
        string? ruler = throne.History.FirstWithoutChildren;
        childrenLine.IsVisible = ruler != null;
        if (ruler == null || throne.Contradicted.Count == 0)
        {
            return "";
        }

        if (!memory.ChildrenAccepted.Contains(ruler) && !asking)
        {
            asking = true;
            Dispatcher.UIThread.Post(() => AskAboutChildren(ruler, throne));  // once the picture is there
        }

        return "The new children of the first ruler contradict " + CountWords.Of(throne.Contradicted.Count, "succession") + " of the map. ";
    }

    private async void AskAboutChildren(string ruler, MadeThrone throne)
    {
        try
        {
            if (!window.IsVisible)
            {
                return;  // closed meanwhile
            }

            string name = throne.History.Preview.Find(ruler) is Character person ? throne.History.Preview.WholeNameOf(person) : "The first ruler";
            string successions = string.Join("\n", throne.Contradicted.Take(MostListed).Select(one => "• " + one));
            int more = throne.Contradicted.Count - MostListed;
            int answer = await ChoiceDialog.AskAsync(window, "New children contradict the map",
                name + " has no children on the map. The children made here contradict what is on the map:\n\n" + successions
                + (more > 0 ? "\n• and " + more + " more" : "")
                + "\n\nKeep the children all the same? Those who hold these offices do not change. Without children, a relative inherits.",
                "Keep the children", "No children");
            if (answer == 0)
            {
                memory.ChildrenAccepted.Add(ruler);
            }
            else
            {
                childrenBox.IsChecked = false;  // the people are made again, without them
            }
        }
        finally
        {
            asking = false;
        }
    }
}
