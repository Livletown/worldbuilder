// MainWindowCharacters.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the menu
// entries Map > Characters... and Map > Family tree... (format 1.13), and
// Map > Lineages... (format 1.14). The windows open on the character (or
// lineage) used last, so going back and forth
// between the map and a family feels continuous.
//
// "Family tree..." on a map without characters says so in the status line
// instead of opening an empty window.

using System;
using Avalonia.Interactivity;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The characters' menu entries (see the file header).</summary>
public sealed partial class MainWindow
{
    // The character shown last in either window (null at first).
    private string? lastCharacterId;

    // The lineage shown last in the Lineages window (null at first).
    private string? lastLineageId;

    private async void OnLineagesClick(object? sender, RoutedEventArgs e)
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
        if (session == null)
        {
            return;
        }

        string? last = await CharactersWindow.ShowAsync(this, session, lastCharacterId, message => StatusText.Text = message);
        lastCharacterId = last ?? lastCharacterId;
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
            StatusText.Text = "This map has no characters yet: add some with Map > Characters...";
            return;
        }

        lastCharacterId = await FamilyTreeWindow.ShowAsync(this, session, start) ?? lastCharacterId;
    }
}
