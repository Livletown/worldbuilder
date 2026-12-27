// LineageNamer.cs
//
// WHAT: names and colours for the new lineages of a run: a lineage name from
// the name list its founder would use (the list of the family's culture,
// else the default one), that no lineage of the map bears yet. When the list
// has none left, the family is named after its founder ("House of Aldric"),
// and a note says so.
//
// WHY ITS OWN CLASS: new families (FamilySetFounders.cs) and ancestors
// without a dynasty (AncestorCouples.cs) are named the same way.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>Names the new lineages of one run (see the file header).</summary>
internal sealed class LineageNamer
{
    private readonly FamilySetRequest request;
    private readonly SeededRandom random;
    private readonly HashSet<string> namesTaken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Prepares a namer; the names of the map's lineages are taken.</summary>
    /// <param name="request">The name lists and the title of the new lineages.</param>
    /// <param name="random">The random numbers.</param>
    public LineageNamer(FamilySetRequest request, SeededRandom random)
    {
        this.request = request;
        this.random = random;
        foreach (Lineage lineage in request.Book.Lineages)
        {
            namesTaken.Add(lineage.Name);
        }
    }

    /// <summary>A remark for the user, or "".</summary>
    public string Note { get; private set; } = "";

    /// <summary>Notes that a name is taken, by a lineage made elsewhere.</summary>
    /// <param name="name">The name.</param>
    public void Take(string name)
    {
        namesTaken.Add(name);
    }

    /// <summary>A lineage name nobody bears yet; it is then taken.</summary>
    /// <param name="book">The characters so far.</param>
    /// <param name="founder">The founder, whose culture decides which name list is used.</param>
    /// <param name="birth">The founder's birth number (known or assumed).</param>
    /// <returns>The name.</returns>
    public string NameFor(CharacterBook book, Character founder, double birth)
    {
        NameListPick pick = request.PickedList != null
            ? NameListChoice.PickedByHand(request.PickedList)
            : NameListChoice.ForCharacter(request.Names, book, founder, birth);
        List<string> free = new List<string>();
        if (pick.List != null)
        {
            foreach (string listed in pick.List.Names(NameKind.LineageName))
            {
                if (!namesTaken.Contains(listed))
                {
                    free.Add(listed);
                }
            }
        }

        string name;
        if (free.Count > 0)
        {
            name = free[random.NextBelow(free.Count)];
        }
        else
        {
            Note = pick.List == null
                ? "The families have no name of their own: " + pick.Reason
                : "Some families are named after their founder: their name list has no unused dynasty name.";
            string first = founder.Name.Length > 0 ? founder.Name : "the founder";
            if (request.Label.Length > 0)
            {
                first = "of " + first;  // "House of Aldric", but "Aldric" alone when no word stands before it
            }

            name = first;
            for (int number = 2; namesTaken.Contains(name); number++)
            {
                name = first + " (" + number.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")";
            }
        }

        namesTaken.Add(name);
        return name;
    }

    /// <summary>The colour of the lineage founded at this place in the order.</summary>
    /// <param name="colours">The colours to take in turn; when empty, one is worked out from the place.</param>
    /// <param name="index">The place, from 0.</param>
    /// <returns>The colour.</returns>
    public static MapColour ColourOf(IReadOnlyList<MapColour> colours, int index)
    {
        return colours.Count > 0
            ? colours[index % colours.Count]
            : CharacterColours.Of("family " + index.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
