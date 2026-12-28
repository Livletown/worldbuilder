// LinkChanges.cs (subset 3.3 Interface)
//
// WHAT: what a link adds to the map, one line for each change: the side "List" of the picture
// in "Generate people > Two people".
//   "Ada Ash marries Hugh Birch in 1055"
//   "Hugh Birch: the father is Edwin Ash (new)"
//   "New: Edwin Ash (1001 – 1060), House Ash, married Maud in 1025"

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Words about what is added (see the file header).</summary>
internal static class LinkChanges
{
    /// <summary>The lines: first what changes for the people of the map, then the new people by birth.</summary>
    /// <param name="map">The characters of the map.</param>
    /// <param name="after">The same with the additions.</param>
    /// <param name="additions">What is added.</param>
    /// <returns>A new list.</returns>
    public static List<string> InWords(CharacterBook map, CharacterBook after, BookAdditions additions)
    {
        List<string> lines = new List<string>();
        foreach (Marriage marriage in additions.Marriages)
        {
            if (map.Find(marriage.FirstId) != null || map.Find(marriage.SecondId) != null)
            {
                lines.Add(Name(marriage.FirstId) + " marries " + Name(marriage.SecondId) + " in " + marriage.Married.Shown);
            }
        }

        foreach (ParentLink link in additions.Parents)
        {
            AddParent(link.ChildId, "father", link.FatherId);
            AddParent(link.ChildId, "mother", link.MotherId);
        }

        foreach (AdoptionLink link in additions.Adoptions)
        {
            lines.Add(Name(link.ParentId) + " adopts " + Name(link.ChildId));
        }

        List<Character> people = new List<Character>(additions.People);
        people.Sort(CharacterBook.CompareByBirth);
        lines.AddRange(people.Select(person => "New: " + PersonLine.Of(after, person)));
        return lines;

        void AddParent(string childId, string word, string? parentId)
        {
            if (parentId != null)
            {
                lines.Add(Name(childId) + ": the " + word + " is " + Name(parentId));
            }
        }

        string Name(string id)
        {
            return after.WholeNameOf(after.Find(id)!) + (map.Find(id) == null ? " (new)" : "");
        }
    }
}
