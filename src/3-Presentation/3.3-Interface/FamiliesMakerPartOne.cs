// FamiliesMakerPartOne.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamiliesMakerPart class ("partial class"):
// the preview when ONE ancestor begins (spec 5.2). The family is shown as an
// indented tree: the ancestor and their spouse at the top, each child under
// its parents, followed by its own spouse and children. Each new person has
// a "Lock" box: locked people are kept by "Generate" and "Try again"; their
// parents and the parents' spouses are kept too (GeneratedFamily.Expand):
// their box is shown ticked and greyed, since they cannot be unlocked while
// a descendant is locked.
//
// WHY THE LIST COMES FIRST and the family tree second (PeoplePicture.cs):
// a generated family may hold thousands of people over many generations; an
// indented list shows all of them with a lock box on each.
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

/// <summary>The preview of one ancestor's family, in "Generate people" (see the file header).</summary>
internal sealed partial class FamiliesMakerPart
{
    private const int MostLinesShown = 2000;

    private readonly StackPanel previewLines = new StackPanel { Spacing = 3 };
    private readonly PeoplePicture picture;
    private readonly Control lockHint = InfoButton.Line("Lock: keep someone",
        "Tick 'Lock' beside the people you like: 'Try again' keeps them (with their parents) and draws the others again. Only with one ancestor and no new family.", 0.75);

    private readonly HashSet<string> locked = new HashSet<string>();

    /// <summary>The slots kept by the next try: the ones the user locked, with their forebears (see GeneratedFamily.Expand).</summary>
    internal IReadOnlyCollection<string> Locked
    {
        get { return GeneratedFamily.Expand(locked); }
    }

    // The preview's side, used for one family and for several.
    private Control MakePreviewArea()
    {
        lockHint.Margin = new Thickness(0, 0, 0, 6);
        DockPanel area = new DockPanel();
        DockPanel.SetDock(lockHint, Dock.Top);
        area.Children.Add(lockHint);
        area.Children.Add(new ScrollViewer { Content = previewLines, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        return area;
    }

    // The same choices, for the generator of one couple's descendants, with the locked people.
    private static LineageRequest OneFamilyRequest(FamilySetRequest request, string founderId, double shown, GeneratedFamily? previous, List<string> kept)
    {
        return new LineageRequest(request.Book, founderId, request.Settings, request.Seed, request.Names)
        {
            FounderBirthIfUnknown = request.AncestorBirthIfUnknown,
            ShownNumber = shown,
            Spouses = request.Spouses,
            Label = request.Label,
            FamilyIds = request.MapFamilyIds,
            FamiliesPercent = request.MapFamiliesPercent,
            AvoidedKinship = request.AvoidedKinship,
            PickedList = request.PickedList,
            Previous = previous,
            Locked = kept,
        };
    }

    // Rebuilds the preview from the family.
    private void ShowOne(GeneratedFamily family)
    {
        previewLines.Children.Clear();
        lockHint.IsVisible = true;
        locked.RemoveWhere(slot => family.InSlot(slot) == null);  // a lock on someone who is not in the new family is dropped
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
        picture.Summary = family.People.Count + " new people (" + (family.People.Count - spouses) + " descendants, "
            + CountWords.Of(spouses, "spouse") + "), " + CountWords.Of(family.Marriages.Count, "marriage")
            + (family.Joined.Count == 0 ? "" : ", " + family.Joined.Count + " of them with existing families") + ". Seed " + family.Seed + "."
            + (slots.Count > MostLinesShown ? " The first " + MostLinesShown + " are shown; Keep adds them all." : "")
            + (locked.Count > 0 ? " Locked people come from earlier tries: the seed alone will not remake this family." : "");

        ShowFamilyTree(family.Preview, family.FounderId, family.People);
        previewLines.Children.Add(new TextBlock { Text = "Ancestor: " + Describe(family.Preview.Find(family.FounderId)!), FontWeight = FontWeight.SemiBold });
        for (int i = 0; i < slots.Count && i < MostLinesShown; i++)
        {
            previewLines.Children.Add(MakeLine(slots[i], family.InSlot(slots[i])!, kept));
        }
    }

    // The family tree of one ancestor, with everyone below; the people added stand out.
    private void ShowFamilyTree(CharacterBook preview, string founderId, IReadOnlyList<Character> added)
    {
        Dictionary<string, string> marks = new Dictionary<string, string>();
        foreach (Character person in added)
        {
            marks[person.Id] = "new";
        }

        int down = System.Math.Min(FamilyTreeLayout.MaxGenerations, numbers.ReadSettings(out _)?.Generations ?? 3);
        picture.ShowTree(new TreeToShow(preview, new FamilyTreeGrowth(founderId), 0, down, marks, founderId));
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
        string text = WithYears(person);
        Lineage? lineage = family!.Preview.FindLineage(person.LineageId);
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
        Character? descendant = spouseSlot == GeneratedFamily.FounderSpouseSlot ? family!.Preview.Find(family.FounderId) : family!.InSlot(descendantSlot);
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
