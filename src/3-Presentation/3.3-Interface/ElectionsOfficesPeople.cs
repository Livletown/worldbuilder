// ElectionsOfficesPeople.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsOffices class ("partial class"): the people of a
// law. Who can vote, whether they must, who can be elected, and whether voters look for
// people like them. Both rules are built with the same blocks (VoterRuleBoard.cs).
//
// WHY THE SECOND BOARD IS BEHIND A TICK: in most countries whoever can vote can be
// elected. Two boards at once would hide the page under blocks that say nothing.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Who votes and who is elected (see the file header).</summary>
internal sealed partial class ElectionsOffices
{
    private VoterRule? justAddedBlock;     // the question just put in "who can vote": the new page opens its values
    private VoterRule? justAddedSitBlock;  // the same for "who can be elected"
    private (string ElectionId, int Law)? sittingBoardOf;  // the law whose second board is open although it has no block yet

    /// <summary>The blocks of who can be elected (for tests); null when they are not shown.</summary>
    internal VoterRuleBoard? SittingBoard { get; private set; }

    private void AddVoters(StackPanel settings, Society society, string electionId, ElectionLaw law)
    {
        settings.Children.Add(Heading("Who can vote", "Drag blocks into the rule, or click on them. A blue block asks one question about a trait: choose the trait and the values in its round fields, and click on is to turn it into is not.\n\n"
            + "The green blocks join questions: and (all must be true), or (at least one), not (none). Drop them on a question to take it in, and drop questions in their empty places. Click on the word itself to change it.\n\nDrag a block out of the rule to remove it."));
        VoterRule? justAdded = justAddedBlock;
        justAddedBlock = null;
        RuleBoardWords voting = new RuleBoardWords("People can vote if", "of the people can vote at the start", "Everybody", rule => ElectionRun.ShareWhoCanVote(society, rule));
        Board = new VoterRuleBoard(Desk, society, law.WhoVotes, voting, justAdded, (rule, added) =>
        {
            justAddedBlock = added;
            ChangeLaw(electionId, "Change who can vote", now => now with { WhoVotes = rule });
        });
        settings.Children.Add(Board);
        CheckBox compulsory = new CheckBox { Name = "Compulsory", Content = "They must vote", IsChecked = law.Compulsory };
        compulsory.IsCheckedChanged += (sender, e) => ChangeLaw(electionId, "Change compulsory voting", now => now with { Compulsory = compulsory.IsChecked == true });
        settings.Children.Add(InfoButton.Beside(compulsory, "Voting is compulsory: almost everybody who can vote does, even those who like no party."));
        SittingBoard = null;
        if (law.System != VotingSystem.ByLot)  // drawn by lot: among those who can vote
        {
            AddSitters(settings, society, electionId, law);
        }
    }

    private void AddSitters(StackPanel settings, Society society, string electionId, ElectionLaw law)
    {
        settings.Children.Add(Heading("Who can be elected", "For each seat, the simulator draws a person among those who can be elected and who like the party that won it. The results say who they are, and on the map they carry these traits.\n\n"
            + "Without a rule, whoever can vote can be elected. Children are never elected, unless the rule speaks of ages."));
        bool hasRule = law.WhoCanSit.Blocks.Count > 0;
        CheckBox tick = new CheckBox { Name = "OnlySome", Content = "Only some people", IsChecked = hasRule || sittingBoardOf == (electionId, openLaw) };
        tick.IsCheckedChanged += (sender, e) =>
        {
            sittingBoardOf = tick.IsChecked == true ? (electionId, openLaw) : null;
            if (hasRule)
            {
                ChangeLaw(electionId, "Let whoever votes be elected", now => now with { WhoCanSit = RuleGroup.Everybody });
            }
            else
            {
                MakeAgain();
            }
        };
        settings.Children.Add(tick);
        if (tick.IsChecked == true)
        {
            VoterRule? justAdded = justAddedSitBlock;
            justAddedSitBlock = null;
            RuleBoardWords sitting = new RuleBoardWords("People can be elected if", "of the people can be elected at the start", "Whoever can vote", rule => ElectionRun.ShareWhoCanSit(society, law with { WhoCanSit = rule }));
            SittingBoard = new VoterRuleBoard(Desk, society, law.WhoCanSit, sitting, justAdded, (rule, added) =>
            {
                justAddedSitBlock = added;
                sittingBoardOf = (electionId, openLaw);  // the last block dragged out does not close the board
                ChangeLaw(electionId, "Change who can be elected", now => now with { WhoCanSit = rule });
            });
            settings.Children.Add(SittingBoard);
        }

        settings.Children.Add(LawSlider("People like them", "Change taste for people like them", electionId, 0, 100, 5, law.LikeThemselves, (now, value) => now with { LikeThemselves = value },
            "How much voters prefer the parties whose candidates are like them: their class, their religion, their region...\n\n"
            + "The rule then changes the votes too: when only nobles can be elected, the workers have one reason less to vote for the party of the workers. At 0 %, voters only look at the party."));
    }
}
