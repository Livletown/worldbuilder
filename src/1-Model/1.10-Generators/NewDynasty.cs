// NewDynasty.cs
//
// WHAT: makes one new dynasty: its name from the user's lists (LineageNamer.cs)
// and a colour that no other dynasty has.
//
// WHY ITS OWN FILE: the founder of a throne, a house of a tree and the family a
// queen comes from all need one, and they must look alike.

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Generators;

/// <summary>How new dynasties are named, and which parent's dynasty their children join.</summary>
/// <param name="Names">The name lists of this computer.</param>
/// <param name="PickedList">The name list picked by hand, or null to choose it by the founder's culture.</param>
/// <param name="Label">The word in front of the name, for example "House", or "".</param>
/// <param name="Rule">Whose dynasty the children join.</param>
internal sealed record DynastyNaming(NameLibrary Names, NameList? PickedList, string Label, LineageRule Rule);

/// <summary>Makes a new dynasty (see the file header).</summary>
internal static class NewDynasty
{
    /// <summary>Makes it; the caller adds it to the book.</summary>
    /// <param name="book">The characters so far.</param>
    /// <param name="naming">How it is named.</param>
    /// <param name="like">Someone whose culture decides which name list is used.</param>
    /// <param name="typedName">The name typed by the user, or "" to take one from the lists.</param>
    /// <param name="year">When it was founded.</param>
    /// <param name="random">The random numbers.</param>
    /// <returns>The dynasty, and a remark about its name ("" for none).</returns>
    public static (Lineage Dynasty, string Note) Make(CharacterBook book, DynastyNaming naming, Character like, string typedName, double year, SeededRandom random)
    {
        string name = typedName.Trim();
        string note = "";
        if (name.Length == 0)
        {
            FamilySetRequest request = new FamilySetRequest(book, LineageSettings.Medieval, 0, naming.Names) { Label = naming.Label, PickedList = naming.PickedList };
            LineageNamer namer = new LineageNamer(request, random);
            name = namer.NameFor(book, like, like.Birth.Number ?? year);
            note = namer.Note;
        }

        Lineage dynasty = new Lineage(StableIds.NewLineageId(), name, ColourFor(book, name))
        {
            Label = naming.Label,
            Founded = new CharacterDate(year, ""),
            Rule = naming.Rule,
        };
        return (dynasty, note);
    }

    // A colour that no dynasty has yet, when one of the first hundred is free.
    private static MapColour ColourFor(CharacterBook book, string name)
    {
        for (int number = 0; number < 100; number++)
        {
            MapColour colour = CharacterColours.Of(name + " " + number.ToString(CultureInfo.InvariantCulture));
            if (!book.Lineages.Any(lineage => lineage.Colour == colour))
            {
                return colour;
            }
        }

        return CharacterColours.Of(name);
    }
}
