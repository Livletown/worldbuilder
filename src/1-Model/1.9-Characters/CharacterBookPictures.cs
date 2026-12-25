// CharacterBookPictures.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the
// names of every picture file the book uses, that is the flags of states
// (format 1.20) and the portraits of characters (format 1.29).
//
// WHY ONE LIST: both kinds are files beside the map file, written, read
// and cleaned up in the same way (PictureFiles.cs in subset 2.2). A later
// kind of picture only has to be added here to be saved with the map.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The pictures part of the book (see the file header).</summary>
public sealed partial class CharacterBook
{
    /// <summary>The names of the portrait files the characters use, each once.</summary>
    /// <returns>A new list (empty when nobody has a portrait).</returns>
    public List<string> PortraitFileNames()
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        List<string> names = new List<string>();
        foreach (Character character in characters)
        {
            // Several people may share one picture: "Add" says whether the name is new.
            if (character.PortraitFileName != null && seen.Add(character.PortraitFileName))
            {
                names.Add(character.PortraitFileName);
            }
        }

        return names;
    }

    /// <summary>The names of the flag files the states use, each once.</summary>
    /// <returns>A new list (empty when no state has a flag).</returns>
    public List<string> FlagFileNames()
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        List<string> names = new List<string>();
        foreach (StateFlag flag in flags)
        {
            if (seen.Add(flag.FileName))
            {
                names.Add(flag.FileName);
            }
        }

        return names;
    }

    /// <summary>The names of every picture file of the book: flags, then portraits, each once.</summary>
    /// <returns>A new list.</returns>
    public List<string> PictureFileNames()
    {
        List<string> names = FlagFileNames();
        HashSet<string> seen = new HashSet<string>(names, StringComparer.Ordinal);
        foreach (string portrait in PortraitFileNames())
        {
            if (seen.Add(portrait))
            {
                names.Add(portrait);
            }
        }

        return names;
    }
}
