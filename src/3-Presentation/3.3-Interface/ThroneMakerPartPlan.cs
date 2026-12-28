// ThroneMakerPartPlan.cs (subset 3.3 Interface)
//
// WHAT: another part of the ThroneMakerPart class ("partial class"): which office is
// shown, its plan put in the boxes (the one remembered, or the usual one), and
// the plan written down again when the user leaves it (GeneratorMemory.cs).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Controls;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.ThroneHistories;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The plan of the office shown (see the file header).</summary>
internal sealed partial class ThroneMakerPart
{
    /// <inheritdoc />
    public void Follow()
    {
        List<ThroneOffice> offices = ThroneOffices.Of(session.Editor.Attributes, session.Editor.Characters);
        string? before = office?.Office.Id ?? memory.OfficeId;
        filling = true;
        officeBox.ItemsSource = offices;
        int place = offices.FindIndex(one => one.Office.Id == before);
        officeBox.SelectedIndex = place >= 0 ? place : offices.Count > 0 ? 0 : -1;
        filling = false;
        ThroneOffice? now = officeBox.SelectedItem as ThroneOffice;
        if (now?.Office.Id != office?.Office.Id)
        {
            ShowOffice(now);
        }
        else
        {
            office = now;  // its name or its law may have changed
        }

        personButton.Follow(NameOfPerson);
        FollowEvents();  // ThroneMakerPartEvents.cs
        ShowWhatApplies();
    }

    private string? NameOfPerson(string id)
    {
        CharacterBook book = session.Editor.Characters;
        return book.Find(id) is Character person ? book.WholeNameOf(person) : null;
    }

    private void OnOfficeChosen()
    {
        if (!filling)
        {
            Remember(kept: false);
            ShowOffice(officeBox.SelectedItem as ThroneOffice);
        }
    }

    // Puts the plan of an office in the boxes: the one remembered, or a new one.
    private void ShowOffice(ThroneOffice? shown)
    {
        office = shown;
        if (shown == null)
        {
            return;
        }

        ThronePlan plan = memory.Thrones.GetValueOrDefault(shown.Office.Id) ?? UsualPlan(shown);
        filling = true;
        titleBox.Text = plan.NewOffice?.Name ?? shown.Office.Name;
        fromBox.Text = plan.From.ToString(CultureInfo.InvariantCulture);
        untilBox.Text = plan.Until.ToString(CultureInfo.InvariantCulture);
        firstBox.SelectedIndex = (int)plan.First;
        dynastyBox.Text = plan.FirstDynastyName;
        personButton.PickedId = plan.FirstPersonId;
        personButton.Follow(NameOfPerson);
        childlessId = plan.ChildlessFirstId;
        question = null;
        aroundBox.SelectedIndex = (int)memory.Around;
        stillRulesBox.IsChecked = plan.LastStillRules;
        lawBoxes.Show(memory.Laws.GetValueOrDefault(shown.Office.Id) ?? shown.Office.Law);
        saveLawBox.IsChecked = plan.SaveLaw;
        ShowEvents(plan.Events);
        filling = false;
        ShowWhatApplies();
    }

    private ThronePlan UsualPlan(ThroneOffice shown)
    {
        CharacterBook book = session.Editor.Characters;
        double? date = CharactersWindow.ShownNumber(session.Editor);
        (double from, double until) = ThroneYears.Propose(book, shown.Office.Id, date);
        bool heir = book.HoldingsOf(shown.Office.Id).Any(holding => holding.Start < from);
        return new ThronePlan(shown.Office.Id, from, until)
        {
            First = heir ? FirstRuler.HeirOfTheLast : FirstRuler.NewDynasty,
            LastStillRules = until == date,  // the history reaches the present of the map
            SaveLaw = true,
        };
    }

    private void ShowWhatApplies()
    {
        titleLine.IsVisible = office?.IsNew == true;
        nextHolderButton.IsVisible = office?.IsNew == false;
        dynastyLine.IsVisible = firstBox.SelectedIndex == (int)FirstRuler.NewDynasty;
        personLine.IsVisible = firstBox.SelectedIndex == (int)FirstRuler.PersonOfMap;
    }

    /// <inheritdoc />
    public void Remember(bool kept)
    {
        if (office == null)
        {
            return;
        }

        memory.OfficeId = office.Office.Id;
        memory.Around = (PeopleAround)Math.Max(0, aroundBox.SelectedIndex);
        ThronePlan? plan = ReadPlan(out _);
        if (kept || plan == null)
        {
            memory.Thrones.Remove(office.Office.Id);
            memory.Laws.Remove(office.Office.Id);
        }
        else
        {
            memory.Thrones[office.Office.Id] = plan;
            memory.Laws[office.Office.Id] = lawBoxes.Law;
        }
    }
}
