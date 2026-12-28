// MainWindowWorld.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the World
// menu: states, characters, dynasties, family tree, dynasty tree, succession
// risks. The windows open on the character (or dynasty) used last, so going
// back and forth between the map and a family feels continuous.
//
// WHY EVERY ENTRY LEADS SOMEWHERE: on a map without states or without
// characters, the entry offers to make the first one instead of doing nothing.

using System;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The World menu (see the file header).</summary>
public sealed partial class MainWindow
{
    // The character shown last in either window (null at first).
    private string? lastCharacterId;

    // The dynasty (called "lineage" in the code) shown last in the Dynasties window (null at first).
    private string? lastLineageId;

    private async void OnStatesClick(object? sender, RoutedEventArgs e)
    {
        if (session == null)
        {
            return;
        }

        EditingSession asking = session;
        AttributeDefinition? states = StatesForPanel(session.Editor.Attributes);  // the one shown, else the first
        if (states == null)
        {
            if (InViewMode)
            {
                MessageText.Text = "This map has no states.";
                return;
            }

            int answer = await ChoiceDialog.AskAsync(this, "States",
                "This map has no states yet. Create them? They become a map mode: you then paint provinces with them.", "Create", "Cancel");
            if (answer != 0 || session != asking)
            {
                return;
            }

            AttributeSidePanel.CreateAttribute(new AttributeDraft { Name = "States", Kind = AttributeKind.States });
            states = StatesForPanel(session.Editor.Attributes);
        }

        if (states != null)
        {
            await StatesWindow.ShowAsync(this, session, states.Id, StateOfSelection(states), message => StatusText.Text = message);
        }
    }

    private async void OnDynastyTreeClick(object? sender, RoutedEventArgs e)
    {
        if (session == null)
        {
            return;
        }

        CharacterBook book = session.Editor.Characters;
        string? start = book.FindLineage(lastLineageId)?.Id;
        if (start == null && book.Lineages.Count > 0)
        {
            start = book.Lineages[0].Id;
        }

        if (start == null)
        {
            StatusText.Text = "No dynasty yet: add the first one.";
            await ShowDynastiesAsync();
            return;
        }

        lastLineageId = await FamilyTreeWindow.ShowHousesAsync(this, session, start) ?? lastLineageId;
    }

    private async void OnLineagesClick(object? sender, RoutedEventArgs e)
    {
        await ShowDynastiesAsync();
    }

    private async Task ShowDynastiesAsync()
    {
        if (session == null)
        {
            return;
        }

        string? last = await LineagesWindow.ShowAsync(this, session, lastLineageId, message => StatusText.Text = message);
        lastLineageId = last ?? lastLineageId;
    }

    private async void OnCharactersClick(object? sender, RoutedEventArgs e)
    {
        await ShowCharactersAsync();
    }

    private async Task ShowCharactersAsync()
    {
        if (session == null)
        {
            return;
        }

        string? last = await CharactersWindow.ShowAsync(this, session, lastCharacterId, message => StatusText.Text = message);
        lastCharacterId = last ?? lastCharacterId;
    }

    /// <summary>Shows a character's sheet: the Characters window, on them (asked for by the family tree).</summary>
    /// <param name="characterId">The character.</param>
    /// <returns>A task that ends when the window is closed, or at once when it was already open.</returns>
    internal async Task ShowCharacterAsync(string characterId)
    {
        lastCharacterId = characterId;
        await ShowCharactersAsync();
    }

    private async void OnFamilyTreeClick(object? sender, RoutedEventArgs e)
    {
        if (session == null)
        {
            return;
        }

        CharacterBook book = session.Editor.Characters;
        string? start = book.Find(lastCharacterId)?.Id;
        if (start == null && book.Characters.Count > 0)
        {
            start = book.Characters[0].Id;
        }

        if (start == null)
        {
            StatusText.Text = "No character yet: add the first one.";
            await ShowCharactersAsync();
            return;
        }

        lastCharacterId = await FamilyTreeWindow.ShowAsync(this, session, start) ?? lastCharacterId;
    }

    // On the start used last.
    private void OnGeneratePeopleClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            _ = GeneratePeopleWindow.ShowAsync(this, session, session.Generator.Start, Array.Empty<string>(), message => StatusText.Text = message);
        }
    }

    private void OnLinkPeopleClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            _ = GeneratePeopleWindow.ShowAsync(this, session, GeneratorStart.TwoPeople, Array.Empty<string>(), message => StatusText.Text = message);
        }
    }

    private void OnSuccessionRisksClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            SuccessionRisksWindow.Open(this, session, message => StatusText.Text = message);
        }
    }

    private void OnElectionsClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            ElectionsWindow.Open(this, session, message => StatusText.Text = message);
        }
    }

    private void OnPartiesClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            PartiesWindow.Open(this, session, null, message => StatusText.Text = message);
        }
    }
}
