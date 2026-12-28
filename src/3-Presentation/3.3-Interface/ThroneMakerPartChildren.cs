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
    private string? childlessId;    // the first ruler for whom the user wants no children, or null
    private MadeThrone? question;    // the history to ask about, until the answer
    private bool asking;             // the question is on the screen

    /// <summary>The box "Make children for this ruler" (for tests).</summary>
    internal CheckBox ChildrenBox
    {
        get { return childrenBox; }
    }

    // Someone else rules first: the box comes back once the app knows who it is, and that they have no children.
    private void OnFirstRulerChanged()
    {
        if (!filling)
        {
            childrenLine.IsVisible = false;
            question = null;
            Tell();
        }
    }

    private void OnChildrenTicked()
    {
        if (filling || History?.FirstWithoutChildren is not string ruler)
        {
            return;
        }

        bool wanted = childrenBox.IsChecked == true;
        childlessId = wanted ? null : ruler;
        if (wanted)
        {
            memory.ChildrenAccepted.Remove(ruler);  // ask again
        }

        Tell();
    }

    // The successions of the map that the new children contradict; done with the work, because a large map takes time.
    private static List<string> Contradicted(ThroneRequest request, ThroneHistory history, TimedAttributes timed, CancellationToken stop)
    {
        return history.FirstWithoutChildren == null ? new List<string>()
            : ContradictedSuccessions.Of(request.Book, history.Preview, timed, history.FirstWithoutChildren, stop);
    }

    // Shows the box when it is about somebody, and asks when needed. Gives a sentence for the bottom line, or "".
    private string ShowChildren(MadeThrone throne)
    {
        string? ruler = throne.History.FirstWithoutChildren;
        bool wanted = ruler != childlessId;
        filling = true;
        childrenLine.IsVisible = ruler != null;
        childrenBox.IsChecked = wanted;
        filling = false;
        question = null;
        if (ruler == null || throne.Contradicted.Count == 0)
        {
            return "";
        }

        if (wanted && !memory.ChildrenAccepted.Contains(ruler))
        {
            question = throne;
            Dispatcher.UIThread.Post(AskAboutChildren);  // once the picture is there
        }

        return (wanted ? "The new children of the first ruler contradict " : "An event asks for a child of the first ruler, which contradicts ")
            + CountWords.Of(throne.Contradicted.Count, "succession") + " of the map. ";
    }

    // Also called when another question over this window is answered: one question at a time.
    private async void AskAboutChildren()
    {
        if (asking || question is not MadeThrone throne || !window.IsVisible || !window.IsEnabled || window.OwnedWindows.Count > 0)
        {
            return;
        }

        string ruler = throne.History.FirstWithoutChildren!;
        CharacterBook people = throne.History.Preview;
        asking = true;
        int answer = await ChoiceDialog.AskAsync(window, "New children contradict the map",
            QuestionText(people.WholeNameOf(people.Find(ruler)!), throne.Contradicted), "Keep the children", "No children");
        asking = false;
        if (question?.History.FirstWithoutChildren == ruler)
        {
            question = null;  // answered, also when the people were made again meanwhile
        }

        if (answer == 0)
        {
            memory.ChildrenAccepted.Add(ruler);
        }
        else
        {
            childrenBox.IsChecked = false;  // the people are made again, without them
        }

        AskAboutChildren();  // about another ruler, if one waits
    }

    // What happened, the offices concerned, then what each button does.
    private static string QuestionText(string ruler, IReadOnlyList<string> successions)
    {
        int more = successions.Count - MostListed;
        return ruler + " has no children on the map, so the app made some. But one of them should then have inherited "
            + (successions.Count == 1 ? "this office:" : "these offices:") + "\n\n"
            + string.Join("\n", successions.Take(MostListed).Select(one => "• " + one))
            + (more > 0 ? "\n• and " + more + " more" : "")
            + "\n\nWhatever you choose, the holders on the map stay the same."
            + "\n\nKeep the children: one of them can inherit the throne. World > Succession risks can then show that a child was passed over."
            + "\n\nNo children: a relative inherits the throne.";
    }
}
