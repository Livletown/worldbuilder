// FederationWorld.cs (for docs/wiki and the tests of the Elections window)
//
// WHAT: cuts the kingdom of Valmere of the example world into eight substates, and
// gives it a president and a senate: what elections substate by substate need.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;
using Xunit;

namespace Worldbuilder.Presentation.Tests.WikiTests;

/// <summary>Makes the federation (see the file header).</summary>
internal static class FederationWorld
{
    /// <summary>The substates.</summary>
    public static readonly string[] Names = { "Ashford", "Brackwater", "Calder", "Dunmere", "Eastmarch", "Fenwick", "Greyhill", "Hollin" };

    /// <summary>Makes it on the example world.</summary>
    /// <param name="editor">The map.</param>
    public static void Make(MapEditor editor)
    {
        List<string> provinces = StateOnMap.ProvincesOf(editor.Attributes, "st-valmere");
        for (int i = 0; i < Names.Length; i++)
        {
            int index = i;  // each question needs its own number
            List<string> own = provinces.Where((_, place) => place * Names.Length / provinces.Count == index).ToList();
            PoliticalState state = new PoliticalState("st-" + Names[i], Names[i], ElectionColours.At(i), null, null, title: "State of");
            Do(editor.Execute(new AddStateCommand("at-states", state, own)));
            Do(editor.Execute(new SetStateLinkCommand("at-states", state.Id, "st-valmere", "lk-sub", null)));
        }

        Do(editor.Execute(new AddFunctionCommand(new StateFunction("fn-president", "st-valmere", "President"))));
        Do(editor.Execute(new AddFunctionCommand(new StateFunction("fn-senate", "st-valmere", "Senate") { Seats = 16 })));
    }

    private static void Do(CommandResult result)
    {
        Assert.True(result.WasDone, result.RefusalReason);
    }
}
