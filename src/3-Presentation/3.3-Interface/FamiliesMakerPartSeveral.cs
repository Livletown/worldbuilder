// FamiliesMakerPartSeveral.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamiliesMakerPart class ("partial class"):
// the preview of several families. Each family has a title in its colour, then its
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
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The preview of several families, in "Generate people" (see the file header).</summary>
internal sealed partial class FamiliesMakerPart
{
    // Rebuilds the preview from the families.
    private void ShowSeveral(FamilySet set)
    {
        lockHint.IsVisible = false;
        locked.Clear();
        previewLines.Children.Clear();
        Dictionary<string, int?> kinships = new Dictionary<string, int?>();
        foreach (MarriageBetweenFamilies marriage in set.Between)
        {
            kinships[marriage.Marriage.Id] = marriage.SharedAncestor;
        }

        HashSet<string> joined = new HashSet<string>();
        foreach (Character spouse in set.Joined)
        {
            joined.Add(spouse.Id);
        }

        int[] members = new int[set.Families.Count];
        foreach (Character person in set.People)
        {
            if (set.FamilyIndexes.TryGetValue(person.Id, out int place))
            {
                members[place]++;
            }
        }

        for (int i = 0; i < set.Families.Count; i++)
        {
            if (previewLines.Children.Count >= MostLinesShown)
            {
                break;
            }

            previewLines.Children.Add(MakeFamilyTitle(set, set.Families[i], members[i]));
            AddMembers(set, i, kinships, joined);
        }

        ShowFamilyTree(set.Preview, set.Families[0].FounderId, set.People);  // the other families are reached by "+"
        int? closest = set.ClosestKinship();
        picture.Summary = set.People.Count + " new people in " + CountWords.Of(set.Families.Count, "family") + ", " + CountWords.Of(set.Marriages.Count, "marriage") + ": "
            + set.Between.Count + " between these families, " + set.CountBetweenRelatives() + " of them between relatives"
            + (closest == null ? "" : " (the closest " + Kinship.InWords(closest.Value) + ")")
            + (set.Joined.Count == 0 ? "" : ", " + set.Joined.Count + " with families of the map") + ". " + AncestryWords(set) + "Seed " + set.Seed + "."
            + (previewLines.Children.Count >= MostLinesShown ? " The first " + MostLinesShown + " lines are shown; Keep adds everyone." : "");
    }

    // What the user looks for in an oligarchy: how many founding couples the last generation shares.
    private string AncestryWords(FamilySet set)
    {
        SharedAncestry shared = set.Ancestry;
        if (set.Families.Count < 2)
        {
            return "";
        }

        if (shared.People == 0)
        {
            return "Nobody was born in the last generation. ";
        }

        string words = "Last generation: " + CountWords.Of(shared.People, "birth") + ", " + shared.FromAll + " of them from all " + set.Families.Count
            + " families (" + shared.Average.ToString("0.#", CultureInfo.InvariantCulture) + " on average). ";
        bool few = mixBox.IsChecked == true && shared.FromAll * 2 < shared.People;
        return words + (few ? "More children or more generations (Lives) make them share more. " : "");
    }

    // "House Alding, 24 members", with a square of the lineage's colour; for
    // an ancestor of the map: "House Alding, 24 descendants of Aldric".
    private Control MakeFamilyTitle(FamilySet set, FamilyOfSet family, int members)
    {
        string founder = session.Editor.Characters.ShortNameOf(set.Preview.Find(family.FounderId)!);
        if (family.IsNew && family.Lineage != null)
        {
            members = set.Preview.MembersOf(family.Lineage.Id).Count;  // not the children who belong to their father's dynasty
        }

        string words = family.IsNew ? CountWords.Of(members, "member") : CountWords.Of(members, "descendant") + " of " + founder;
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };
        if (family.Lineage == null)
        {
            line.Children.Add(new TextBlock { Text = words, FontWeight = FontWeight.SemiBold });
            return line;
        }

        Lineage lineage = family.Lineage;
        line.Children.Add(new Border
        {
            Width = 14,
            Height = 14,
            Background = new SolidColorBrush(Color.FromRgb(lineage.Colour.Red, lineage.Colour.Green, lineage.Colour.Blue)),
            VerticalAlignment = VerticalAlignment.Center,
        });
        line.Children.Add(new TextBlock { Text = lineage.FullName + ", " + words, FontWeight = FontWeight.SemiBold });
        return line;
    }

    // The members of one family, parents before children. A list of people
    // still to write (a "stack": the last added is taken first) replaces
    // recursion; the children are added youngest first, so the eldest comes out first.
    private void AddMembers(FamilySet set, int place, Dictionary<string, int?> kinships, HashSet<string> joined)
    {
        Stack<(Character Person, int Depth)> toWrite = new Stack<(Character Person, int Depth)>();
        toWrite.Push((set.Preview.Find(set.Families[place].FounderId)!, 0));
        while (toWrite.Count > 0 && previewLines.Children.Count < MostLinesShown)
        {
            (Character person, int depth) = toWrite.Pop();
            previewLines.Children.Add(new TextBlock { Text = Describe(set, person, OtherDynasty(set, person, place), kinships, joined), Margin = new Thickness(depth * 22, 0, 0, 0) });
            List<Character> children = set.Preview.ChildrenOf(person.Id, adoptive: false);
            children.AddRange(set.Preview.ChildrenOf(person.Id, adoptive: true));
            children.Sort((first, second) => CharacterBook.CompareByBirth(second, first));
            foreach (Character child in children)
            {
                if (set.FamilyIndexes.TryGetValue(child.Id, out int family) && family == place)
                {
                    toWrite.Push((child, depth + 1));
                }
            }
        }
    }

    // " of House Carrow" for a daughter's child who belongs to the dynasty of the father.
    private static string OtherDynasty(FamilySet set, Character person, int place)
    {
        Lineage? dynasty = set.Preview.FindLineage(person.LineageId);
        return dynasty == null || dynasty.Id == set.Families[place].Lineage?.Id ? "" : " of " + dynasty.FullName;
    }

    // "Edwin (1034 – 1090), married 1055 Wenna (1036 – 1080) of House Beorning (they share a grandparent)".
    private string Describe(FamilySet set, Character person, string otherDynasty, Dictionary<string, int?> kinships, HashSet<string> joined)
    {
        string text = WithYears(person) + otherDynasty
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

            if (joined.Contains(spouse.Id))
            {
                text += ", already in the map";
            }

            if (kinships.TryGetValue(marriage.Id, out int? shared) && shared != null)
            {
                text += " (they " + Kinship.InWords(shared.Value) + ")";
            }
        }

        return text;
    }
}
