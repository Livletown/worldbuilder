// LineageGeneratorWindowPreview.cs (subset 3.3 Interface)
//
// WHAT: another part of the LineageGeneratorWindow class ("partial
// class"): the preview on the right (spec 5.2). The generated family is
// shown as an indented tree: the founder and their spouse at the top,
// each child under its parents, followed by its own spouse and children.
// Each new person has a "Lock" box: locked people are kept by "Generate"
// and "Try again"; their parents and the parents' spouses are kept too
// (GeneratedFamily.Expand): their box is shown ticked and greyed, since
// they cannot be unlocked while a descendant is locked.
//
// WHY A LIST, NOT THE FAMILY TREE DRAWING: a generated family may hold
// thousands of people over many generations; an indented list shows all
// of them at once with a lock box on each, which the tree window (built
// around one person, three generations) cannot. Inferred; easy to change.
//
// AT MOST 2,000 LINES are shown (building more boxes would slow the
// window down); "Keep" still adds everyone, and the summary says so.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The preview side of the Generate family window (see the file header).</summary>
public sealed partial class LineageGeneratorWindow
{
    private const int MostLinesShown = 2000;

    private readonly StackPanel previewLines = new StackPanel { Spacing = 2 };
    private readonly TextBlock summaryText = new TextBlock { FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };

    private Control MakePreviewArea()
    {
        DockPanel area = new DockPanel();
        StackPanel top = new StackPanel();
        top.Children.Add(summaryText);
        Control locks = InfoButton.Line("Lock: keep someone", "Tick 'Lock' beside the people you like: 'Try again' keeps them (with their parents) and draws the others again.", 0.75);
        locks.Margin = new Thickness(0, 2, 0, 6);
        top.Children.Add(locks);
        DockPanel.SetDock(top, Dock.Top);
        area.Children.Add(top);
        area.Children.Add(new ScrollViewer { Content = previewLines });
        return area;
    }

    // Rebuilds the preview from the family.
    private void ShowPreview()
    {
        previewLines.Children.Clear();
        if (family == null)
        {
            return;
        }

        int spouses = 0;
        List<string> slots = new List<string>();
        foreach (Character person in family.People)
        {
            string slot = family.SlotOf(person.Id)!;
            slots.Add(slot);
            if (slot.EndsWith('s') || slot == GeneratedFamily.FounderSpouseSlot)
            {
                spouses++;
            }
        }

        foreach (Character person in family.Joined)
        {
            slots.Add(family.SlotOf(person.Id)!);
        }

        slots.Sort(CompareSlots);
        HashSet<string> kept = GeneratedFamily.Expand(locked);
        summaryText.Text = family.People.Count + " new people (" + (family.People.Count - spouses) + " descendants, "
            + CountWords.Of(spouses, "spouse") + "), " + CountWords.Of(family.Marriages.Count, "marriage")
            + (family.Joined.Count == 0 ? "" : ", " + family.Joined.Count + " of them with existing families") + ". Seed " + family.Seed + "."
            + (slots.Count > MostLinesShown ? " The first " + MostLinesShown + " are shown; Keep adds them all." : "")
            + (locked.Count > 0 ? " Locked people come from earlier tries: the seed alone will not remake this family." : "");

        previewLines.Children.Add(new TextBlock { Text = "Founder: " + Describe(founder), FontWeight = FontWeight.SemiBold });
        for (int i = 0; i < slots.Count && i < MostLinesShown; i++)
        {
            previewLines.Children.Add(MakeLine(slots[i], family.InSlot(slots[i])!, kept));
        }
    }

    // One person's line: indented by generation, a Lock box, words.
    private Control MakeLine(string slot, Character person, HashSet<string> kept)
    {
        bool isSpouse = slot.EndsWith('s') || slot == GeneratedFamily.FounderSpouseSlot;
        int depth = slot == GeneratedFamily.FounderSpouseSlot ? 0 : slot.Split('.').Length;  // a spouse stands beside the child
        bool keptForOther = !locked.Contains(slot) && kept.Contains(slot);
        CheckBox lockBox = new CheckBox { Content = "Lock", IsChecked = locked.Contains(slot) || keptForOther, IsEnabled = !keptForOther, Tag = slot };
        if (keptForOther)
        {
            ToolTip.SetTip(lockBox, "Kept because someone below is locked.");
        }

        lockBox.IsCheckedChanged += (sender, e) =>
        {
            if (lockBox.IsChecked == true)
            {
                locked.Add(slot);
            }
            else
            {
                locked.Remove(slot);
            }
        };
        bool isFromMap = isSpouse && session.Editor.Characters.Find(person.Id) != null;
        string role = isSpouse
            ? (person.Sex == Sex.Male ? "husband" : "wife")
            : (person.Sex == Sex.Male ? "son" : "daughter");
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(depth * 22, 0, 0, 0) };
        line.Children.Add(lockBox);
        line.Children.Add(new TextBlock
        {
            Text = Capital(role) + ": " + Describe(person) + (isFromMap ? ", already in the map" + KinshipWords(slot, person) : ""),
            VerticalAlignment = VerticalAlignment.Center,
            Opacity = isSpouse ? 0.8 : 1,
        });
        return line;
    }

    // "Edwin (1034 – 1090), Aldings, out of wedlock".
    private string Describe(Character person)
    {
        string text = person.ShownName;
        if (person.YearsText.Length > 0)
        {
            text += " (" + person.YearsText + ")";
        }

        Lineage? lineage = family?.Preview.FindLineage(person.LineageId) ?? session.Editor.Characters.FindLineage(person.LineageId);
        if (lineage != null)
        {
            text += ", " + lineage.ShownName;
        }

        if (person.OutOfWedlock)
        {
            text += ", born out of wedlock";
        }

        if (person.AdoptiveParentIds.Count > 0)
        {
            text += ", adopted";
        }

        return text;
    }

    // " (they share a grandparent)" when a spouse from the map is a relative, else "".
    private string KinshipWords(string spouseSlot, Character spouse)
    {
        string descendantSlot = spouseSlot.TrimEnd('s');
        Character? descendant = spouseSlot == GeneratedFamily.FounderSpouseSlot ? founder : family!.InSlot(descendantSlot);
        if (descendant == null)
        {
            return "";
        }

        CharacterBook book = family!.Preview;
        int? shared = Kinship.SharedAncestor(Kinship.AncestorsOf(book, descendant, int.MaxValue), Kinship.AncestorsOf(book, spouse, int.MaxValue));
        return shared == null ? "" : " (they " + Kinship.InWords(shared.Value) + ")";
    }

    private static string Capital(string word)
    {
        return char.ToUpperInvariant(word[0]) + word.Substring(1);
    }

    /// <summary>
    /// The order of the preview: the founder's spouse first, then each
    /// child followed by their spouse and their own children ("2" before
    /// "2s" before "2.1" before "3"); numbers compared as numbers ("10" after "9").
    /// </summary>
    /// <param name="first">A slot.</param>
    /// <param name="second">Another slot.</param>
    /// <returns>Below 0 when the first comes first, 0 when equal, above 0 otherwise.</returns>
    internal static int CompareSlots(string first, string second)
    {
        List<int> a = SlotNumbers(first);
        List<int> b = SlotNumbers(second);
        for (int i = 0; i < a.Count && i < b.Count; i++)
        {
            if (a[i] != b[i])
            {
                return a[i].CompareTo(b[i]);
            }
        }

        return a.Count.CompareTo(b.Count);
    }

    // "S" -> [0]; "2" -> [2]; "2s" -> [2, 0] (right after "2"); "2.1" -> [2, 1].
    private static List<int> SlotNumbers(string slot)
    {
        List<int> numbers = new List<int>();
        if (slot == GeneratedFamily.FounderSpouseSlot)
        {
            numbers.Add(0);
            return numbers;
        }

        bool spouse = slot.EndsWith('s');
        string plain = spouse ? slot.Substring(0, slot.Length - 1) : slot;
        foreach (string part in plain.Split('.'))
        {
            numbers.Add(int.TryParse(part, out int number) ? number : 0);
        }

        if (spouse)
        {
            numbers.Add(0);
        }

        return numbers;
    }
}
