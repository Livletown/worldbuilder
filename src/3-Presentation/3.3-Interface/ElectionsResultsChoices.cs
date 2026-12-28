// ElectionsResultsChoices.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsResults class ("partial class"): the choices over
// the chart: which election is looked at, and what the lines are.
// WHY: they depend on the country (its elections, its traits), so they are filled
// again with each new history, while keeping what the user had chosen.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The choices over the chart (see the file header).</summary>
internal sealed partial class ElectionsResults
{
    // One button for each election (none when there is only one), and what the chart can show.
    private void FillChoices(ElectionHistory history)
    {
        filling = true;
        elections.Children.Clear();
        elections.IsVisible = history.Society.Elections.Count > 1;
        foreach (OfficeElection election in history.Society.Elections)
        {
            RadioButton button = new RadioButton { Content = election.Name, GroupName = "Elections", Classes = { "tool" }, IsChecked = election.Id == electionId, Margin = new Thickness(0, 0, 4, 0) };
            button.Click += (sender, e) =>
            {
                Look(election.Id);
                ElectionChosen?.Invoke(this, election.Id);
            };
            elections.Children.Add(button);
        }

        string? chosen = viewBox.SelectedIndex < 0 ? null : views[viewBox.SelectedIndex];
        List<string> names = new List<string>(ElectionChartContent.UsualViews);
        List<string> keys = new List<string>(ElectionChartContent.UsualViews);
        foreach (Trait trait in history.Society.Traits)
        {
            names.Add("People: " + trait.Name);
            keys.Add(trait.Id);
        }

        views = keys;
        viewBox.ItemsSource = names;
        viewBox.SelectedIndex = Math.Max(0, chosen == null ? 0 : keys.IndexOf(chosen));
        filling = false;
    }
}
