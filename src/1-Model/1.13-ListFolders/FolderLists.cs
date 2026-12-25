// FolderLists.cs
//
// WHAT: the key of each list that can have folders (format 1.30). The key
// is written in the map file, so these words must never change.
//
// WHY THE STATES AND GROUPS USE THE ATTRIBUTE'S ID: a map may have several
// States attributes and several families of groups, each with its own list.

using System;

namespace Worldbuilder.Model.ListFolders;

/// <summary>The keys of the lists (see the file header).</summary>
public static class FolderLists
{
    /// <summary>The list of characters.</summary>
    public const string Characters = "characters";

    /// <summary>The list of lineages.</summary>
    public const string Lineages = "lineages";

    /// <summary>The list of the attributes of provinces and cities.</summary>
    public const string ProvinceAttributes = "attributes";

    /// <summary>The list of the states of one States attribute.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>The key, for example "states/at-1".</returns>
    public static string States(string attributeId)
    {
        ArgumentException.ThrowIfNullOrEmpty(attributeId);
        return "states/" + attributeId;
    }

    /// <summary>The list of the groups of one level of a family.</summary>
    /// <param name="attributeId">The family's ID.</param>
    /// <param name="levelId">The level's ID.</param>
    /// <returns>The key, for example "groups/at-1/lv-2".</returns>
    public static string Groups(string attributeId, string levelId)
    {
        ArgumentException.ThrowIfNullOrEmpty(attributeId);
        ArgumentException.ThrowIfNullOrEmpty(levelId);
        return "groups/" + attributeId + "/" + levelId;
    }
}
