// ElectionsWindowModels.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsWindow class ("partial class"): shows the
// historical models (HistoricalModelsForm.cs) in place of the country, and puts on
// the map what the user took from one.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.HistoricalElections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The historical models in the Elections window (see the file header).</summary>
public sealed partial class ElectionsWindow
{
    private static readonly string ModelsExplanation = "Athens, Venice, Prussia, the United States... " + HistoricalModels.All.Count + " examples from history, for a state of the map or for a new country.";

    private HistoricalModelsForm? models;  // null when they are not shown

    /// <summary>Shows the historical models in place of the rest, for the country open or for a new one.</summary>
    internal void ShowModels()
    {
        models = new HistoricalModelsForm(desk, states, UseModel, () =>
        {
            asking = false;
            models = null;
            ShowCountry();
        });
        asking = true;
        start.Content = models;
        start.IsVisible = true;
        work.IsVisible = false;
    }

    // Puts the country with the offices of a model, and those that its state did not have, in one undo step; then shows them.
    private void UseModel(Society made, List<string> electionIds)
    {
        Society? before = desk.Editor.Societies.Find(made.Id);
        bool isNew = before == null;
        string name = isNew ? "Add country" : "Add historical elections";
        if (isNew)
        {
            made = made with { Name = ElectionsPeople.FreeName(made.Name, new List<Society>(desk.Editor.Societies.Societies).ConvertAll(one => one.Name)) };
        }

        // An election the user already had without an office stays without one: its years before the new law must not change.
        List<string> newIds = electionIds.FindAll(id => before?.FindElection(id) == null);
        CommandResult result = desk.Editor.Execute(new CreateOfficesCommand(name, made, newIds));
        desk.Say(result.WasDone ? name + ": " + made.Name + ". Ctrl+Z takes it back." : result.RefusalReason ?? "");
        if (!result.WasDone)
        {
            return;  // the choices stay on the screen
        }

        asking = false;
        models = null;
        desk.Open(made.Id);
        ShowCountry();
        ShowPage(offices);
        if (electionIds.Count > 0)
        {
            offices.Open(electionIds[0]);
            results.Look(electionIds[0]);
        }
    }
}
