// FamilyCircle.cs
//
// WHAT: the relatives of one of the two people by blood or adoption, near ones first, and the words that
// place them: "Ada (sister of Robert)". Links are made through these relatives.
//
// HOW FAR: four steps of the family tree, at most three of them up: great-grandparents,
// nephews, first cousins. Further away, a wedding no longer says much about the two people.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.FamilyLinks;

/// <summary>A relative, and how to reach them.</summary>
/// <param name="Person">The relative (or the person themselves, 0 steps away).</param>
/// <param name="Up">Steps up to the shared ancestor.</param>
/// <param name="Down">Steps down from there.</param>
internal sealed record Relative(Character Person, int Up, int Down)
{
    /// <summary>How far they are.</summary>
    public int Steps
    {
        get { return Up + Down; }
    }
}

/// <summary>One person and their relatives (see the file header).</summary>
internal sealed class FamilyCircle
{
    private const int MostSteps = 4;
    private const int MostUp = 3;

    private readonly CharacterBook book;
    private readonly Dictionary<string, Relative> byId = new Dictionary<string, Relative>();

    /// <summary>Lists the relatives.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="centreId">The person.</param>
    public FamilyCircle(CharacterBook book, string centreId)
    {
        this.book = book;
        CentreId = centreId;

        // Each ancestor in turn, the nearest first, then everyone below them.
        foreach ((string ancestorId, int up) in Kinship.AncestorsOf(book, centreId, MostUp).OrderBy(pair => pair.Value))
        {
            List<string> level = new List<string> { ancestorId };
            for (int down = 0; level.Count > 0 && up + down <= MostSteps; down++)
            {
                List<string> next = new List<string>();
                foreach (string id in level)
                {
                    Keep(new Relative(book.Find(id)!, up, down));
                    next.AddRange(book.ChildrenOf(id, adoptive: false).Select(child => child.Id));
                }

                level = next;
            }
        }
    }

    /// <summary>The person.</summary>
    public string CentreId { get; }

    /// <summary>Everyone, the person first, then the nearest.</summary>
    public IEnumerable<Relative> All
    {
        get { return byId.Values.OrderBy(relative => relative.Steps).ThenBy(relative => relative.Up); }
    }

    /// <summary>The person and their ancestors, the nearest first.</summary>
    public IEnumerable<Relative> Ancestors
    {
        get { return All.Where(relative => relative.Down == 0); }
    }

    /// <summary>A relative.</summary>
    /// <param name="id">Their ID.</param>
    /// <returns>The relative, or null for someone who is not in the circle.</returns>
    public Relative? Find(string id)
    {
        return byId.TryGetValue(id, out Relative? found) ? found : null;
    }

    /// <summary>The name, with the relation to the person at the centre.</summary>
    /// <param name="relative">Someone of the circle.</param>
    /// <returns>Example: "Ada (sister of Robert)", or "Robert" for the person themselves.</returns>
    public string NameOf(Relative relative)
    {
        string name = book.ShortNameOf(relative.Person);
        return relative.Steps == 0
            ? name
            : name + " (" + KnownLink.RelativeWord(book, CentreId, relative.Person.Id) + " of " + book.ShortNameOf(book.Find(CentreId)!) + ")";
    }

    private void Keep(Relative relative)
    {
        if (!byId.TryGetValue(relative.Person.Id, out Relative? known) || relative.Steps < known.Steps)
        {
            byId[relative.Person.Id] = relative;
        }
    }
}
