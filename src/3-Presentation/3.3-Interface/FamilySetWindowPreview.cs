// FamilySetWindowPreview.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamilySetWindow class ("partial class"): the
// preview on the right. Each family has a title in its colour, then its
// members as an indented tree: a member, their spouse on the same line, and
// below them their children WHO BELONG TO THE SAME FAMILY.
//
// WHERE THE OTHER CHILDREN ARE: a daughter who marries into another family
// has her children there (or a son, by the mother's rule). Writing them
// twice would make the people look twice as many, so her line names the
// spouse's family, and her children are listed under it.
//
// A marriage between relatives says so: "share a grandparent" (Kinship.cs).
//
// AT MOST 2,000 LINES are shown (building more would slow the window down);
// "Keep" still adds everyone, and the summary says so.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The preview side of the Generate families window (see the file header).</summary>
public sealed partial class FamilySetWindow
{
    private const int MostLinesShown = 2000;

    private readonly StackPanel previewLines = new StackPanel { Spacing = 3 };
    private readonly TextBlock summaryText = new TextBlock { FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };

    private Control MakePreviewArea()
    {
        DockPanel area = new DockPanel();
        DockPanel.SetDock(summaryText, Dock.Top);
        area.Children.Add(summaryText);
        area.Children.Add(new ScrollViewer { Content = previewLines, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
        return area;
    }

    // Rebuilds the preview from the families.
    private void ShowPreview(FamilySet set)
    {
        previewLines.Children.Clear();
        Dictionary<string, int?> kinships = new Dictionary<string, int?>();
        foreach (MarriageBetweenFamilies marriage in set.Between)
        {
            kinships[marriage.Marriage.Id] = marriage.SharedAncestor;
        }

        foreach (FamilyOfSet family in set.Families)
        {
            if (previewLines.Children.Count >= MostLinesShown)
            {
                break;
            }

            previewLines.Children.Add(MakeFamilyTitle(set, family.Lineage));
            AddMembers(set, family, kinships);
        }

        int? closest = set.ClosestKinship();
        summaryText.Text = set.People.Count + " new people in " + CountWords.Of(set.Families.Count, "family") + ", " + CountWords.Of(set.Marriages.Count, "marriage") + ": "
            + set.Between.Count + " between these families, " + set.CountBetweenRelatives() + " of them between relatives"
            + (closest == null ? "" : " (the closest " + Kinship.InWords(closest.Value) + ")") + ". Seed " + set.Seed + "."
            + (previewLines.Children.Count >= MostLinesShown ? " The first " + MostLinesShown + " lines are shown; Keep adds everyone." : "");
    }

    // "House Alding, 24 members", with a square of the lineage's colour.
    private static Control MakeFamilyTitle(FamilySet set, Lineage lineage)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };
        line.Children.Add(new Border
        {
            Width = 14,
            Height = 14,
            Background = new SolidColorBrush(Color.FromRgb(lineage.Colour.Red, lineage.Colour.Green, lineage.Colour.Blue)),
            VerticalAlignment = VerticalAlignment.Center,
        });
        line.Children.Add(new TextBlock { Text = lineage.FullName + ", " + CountWords.Of(set.Preview.MembersOf(lineage.Id).Count, "member"), FontWeight = FontWeight.SemiBold });
        return line;
    }

    // The members of one family, parents before children. A list of people
    // still to write (a "stack": the last added is taken first) replaces
    // recursion; the children are added youngest first, so the eldest comes out first.
    private void AddMembers(FamilySet set, FamilyOfSet family, Dictionary<string, int?> kinships)
    {
        Stack<(Character Person, int Depth)> toWrite = new Stack<(Character Person, int Depth)>();
        toWrite.Push((set.Preview.Find(family.FounderId)!, 0));
        while (toWrite.Count > 0 && previewLines.Children.Count < MostLinesShown)
        {
            (Character person, int depth) = toWrite.Pop();
            previewLines.Children.Add(new TextBlock { Text = Describe(set, person, kinships), Margin = new Thickness(depth * 22, 0, 0, 0) });
            List<Character> children = set.Preview.ChildrenOf(person.Id, adoptive: false);
            children.AddRange(set.Preview.ChildrenOf(person.Id, adoptive: true));
            children.Sort((first, second) => CharacterBook.CompareByBirth(second, first));
            foreach (Character child in children)
            {
                if (child.LineageId == family.Lineage.Id)
                {
                    toWrite.Push((child, depth + 1));
                }
            }
        }
    }

    // "Edwin (1034 – 1090), married 1055 Wenna (1036 – 1080) of House Beorning (they share a grandparent)".
    private static string Describe(FamilySet set, Character person, Dictionary<string, int?> kinships)
    {
        string text = WithYears(person)
            + (person.OutOfWedlock ? ", born out of wedlock" : "")
            + (person.AdoptiveParentIds.Count > 0 ? ", adopted" : "");
        foreach (Marriage marriage in set.Preview.MarriagesOf(person.Id))
        {
            Character? spouse = set.Preview.Find(marriage.OtherThan(person.Id));
            if (spouse == null)
            {
                continue;
            }

            text += ", married " + marriage.Married.Shown + " " + WithYears(spouse);
            Lineage? lineage = set.Preview.FindLineage(spouse.LineageId);
            if (lineage != null)
            {
                text += " of " + lineage.FullName;
            }

            if (kinships.TryGetValue(marriage.Id, out int? shared) && shared != null)
            {
                text += " (they " + Kinship.InWords(shared.Value) + ")";
            }
        }

        return text;
    }

    private static string WithYears(Character person)
    {
        return person.YearsText.Length > 0 ? person.ShownName + " (" + person.YearsText + ")" : person.ShownName;
    }
}
