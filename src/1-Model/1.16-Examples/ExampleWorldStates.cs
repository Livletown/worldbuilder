// ExampleWorldStates.cs
//
// WHAT: the states of the example world, how they stand to each other, their
// offices, and the texts of its history.
// WHY APART: to keep each file short (ExampleWorld.cs explains the whole).

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Model.Examples;

/// <summary>The states.</summary>
public static partial class ExampleWorld
{
    // Two kingdoms, a duchy inside one and a county that obeys the other.
    private static void AddStates(MapEditor editor)
    {
        LinkKind[] kinds = { new LinkKind("lk-sub", "Substate", true), new LinkKind("lk-vassal", "Vassal", false) };
        PoliticalState[] states =
        {
            new PoliticalState("st-valmere", "Valmere", new MapColour(170, 70, 60), null, null, title: "Kingdom of"),
            new PoliticalState("st-oldwood", "Oldwood", new MapColour(110, 150, 90), "st-valmere", "lk-sub", title: "Duchy of"),
            new PoliticalState("st-estval", "Estval", new MapColour(80, 120, 160), null, null, title: "Principality of"),
            new PoliticalState("st-saltholm", "Saltholm", new MapColour(215, 175, 85), "st-estval", "lk-vassal", title: "County of"),
        };
        Do(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-states", "States", kinds, states))));
        Set(editor, "at-states", p => p.X < 900, AttributeValue.FromState("st-valmere"));
        Set(editor, "at-states", p => p.X < 480, AttributeValue.FromState("st-oldwood"));
        Set(editor, "at-states", p => p.X >= 900, AttributeValue.FromState("st-estval"));
        Set(editor, "at-states", p => p.X >= 1100, AttributeValue.FromState("st-saltholm"));
        AddConquests(editor);
    }

    // In 1066, in the long war, Estval takes the Goldcoast; by 1204 it holds a little more. (The next date after the war is 1204.)
    private static void AddConquests(MapEditor editor)
    {
        editor.ShowDate("dt-1066");
        Set(editor, "at-states", p => p.X >= 700 && p.X < 900, AttributeValue.FromState("st-estval"));
        editor.ShowDate("dt-1204");
        Set(editor, "at-states", p => p.X >= 560 && p.X < 700 && p.Y > 500, AttributeValue.FromState("st-estval"));
        editor.ShowDate(null);
    }

    // What Valmere and Estval are, one of them until 1204 only, and a flag.
    private static void AddStateValues(MapEditor editor)
    {
        AttributeDefinition system = AttributeDefinition.MakeCategory("at-system", "Political system", new[]
        {
            new CategoryChoice("cs-feudal", "Feudal monarchy", new MapColour(140, 80, 120)),
            new CategoryChoice("cs-republic", "Republic", new MapColour(90, 140, 150)),
        });
        Do(editor.Execute(new AddStateAttributeCommand(system)));
        Do(editor.Execute(new SetStateValueCommand("st-valmere", "at-system", null, AttributeValue.FromChoice("cs-feudal"))));
        Do(editor.Execute(new SetStateValueCommand("st-estval", "at-system", null, AttributeValue.FromChoice("cs-feudal"))));
        Do(editor.Execute(new SetStateValueCommand("st-estval", "at-system", 1204, AttributeValue.FromChoice("cs-republic"))));
        Do(editor.Execute(new SetStateFlagCommand("st-valmere", null, FlagName)));
    }

    // Two crowns, and who wore them.
    private static void AddOffices(MapEditor editor)
    {
        Do(editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-valmere", "King of Valmere") { IsHeadOfState = true, Law = new SuccessionLaw() })));
        Do(editor.Execute(new AddFunctionCommand(new StateFunction("fn-prince", "st-estval", "Prince of Estval") { IsHeadOfState = true })));
        Do(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-1", "fn-king") { Start = 990, End = 1031 })));
        Do(editor.Execute(new AddHoldingCommand(new Holding("hd-2", "ch-3", "fn-king") { Start = 1031, End = 1060 })));
        Do(editor.Execute(new AddHoldingCommand(new Holding("hd-3", "ch-6", "fn-king") { Start = 1060, End = 1090 })));
        Do(editor.Execute(new AddHoldingCommand(new Holding("hd-4", "ch-9", "fn-prince") { Start = 1045 })));
    }

    // A council of forty seats, thirty-six of them taken, coloured by faith.
    private static void AddCouncil(MapEditor editor)
    {
        ParliamentLook byFaith = new ParliamentLook { ColourBy = ParliamentLook.ByValueOf("at-faith") };
        Do(editor.Execute(new AddFunctionCommand(new StateFunction("fn-council", "st-valmere", "Great Council") { Seats = 40, Parliament = byFaith })));
        string[] faiths = { "cf-sun", "cf-sun", "cf-old", "cf-moon", "cf-sun", "cf-old" };
        for (int i = 0; i < 36; i++)
        {
            string id = "ch-m" + i;
            Do(editor.Execute(new AddCharacterCommand(new Character(id, CouncillorName(i)) { Birth = new CharacterDate(1025, ""), Death = new CharacterDate(1085 + (i % 7), ""), Tags = new[] { "council" } })));
            Do(editor.Execute(new SetCharacterValueCommand(id, "at-faith", null, AttributeValue.FromChoice(faiths[i % faiths.Length]))));
            Do(editor.Execute(new AddHoldingCommand(new Holding("hd-m" + i, id, "fn-council") { Start = 1050, End = 1085 })));
        }
    }

    // Six first names and six places give thirty-six different councillors.
    private static string CouncillorName(int number)
    {
        string[] names = { "Godric", "Hilda", "Cedric", "Mildred", "Wulfstan", "Godiva" };
        string[] places = { "Aldmoor", "Carrow", "Fenwick", "Greyfell", "Ironvale", "Longdale" };
        return names[number % names.Length] + " of " + places[number / names.Length];
    }

    private static void AddRelations(MapEditor editor)
    {
        Do(editor.Execute(new AddRelationKindCommand(new RelationKind("rk-alliance", "Alliance", new MapColour(90, 140, 90)))));
        Do(editor.Execute(new AddRelationKindCommand(new RelationKind("rk-war", "War", new MapColour(190, 70, 50)))));
        Do(editor.Execute(new AddStateRelationCommand(new StateRelation("sr-1", "rk-war", "st-valmere", "st-estval") { Span = new DatedSpan(1060, 1070) })));
        Do(editor.Execute(new AddStateRelationCommand(new StateRelation("sr-2", "rk-alliance", "st-valmere", "st-saltholm") { Span = new DatedSpan(1050, null) })));
        LeagueMember[] members = { new LeagueMember("st-estval"), new LeagueMember("st-saltholm") };
        Do(editor.Execute(new AddLeagueCommand(new League("lg-1", "Sea League", "rk-alliance", members))));
    }

    private static void AddTexts(MapEditor editor)
    {
        const string Crossing = "The Crossing: the fleet of Estval lands on the Goldcoast.\n\u2022 Harold burns the bridges of the Silverrun\n\u2022 Saltholm stays out of the war";
        Do(editor.Execute(new SetHistoryNoteCommand("dt-1066", new RichText(Crossing, new[] { new StyledSpan(4, 8, TextStyle.Bold) }))));
        Do(editor.Execute(new PutPeriodCommand(new TimelinePeriod("tp-1", "The old kingdom", new TimelineDate(940), new TimelineDate(1066)) { Text = "One crown on the island" })));
        Do(editor.Execute(new PutPeriodCommand(new TimelinePeriod("tp-2", "The two crowns", new TimelineDate(1066), new TimelineDate(1204)) { Colour = new MapColour(225, 175, 95) })));
        Do(editor.Execute(new PutEventCommand(new TimelineEvent("te-1", "The Crossing", new TimelineDate(1066, 9, 28)))));
        Do(editor.Execute(new PutEventCommand(new TimelineEvent("te-2", "The long war", new TimelineDate(1060), new TimelineDate(1070)) { Colour = new MapColour(120, 90, 150) })));
        Do(editor.Execute(new SetRulersRowCommand("st-valmere")));
    }
}
