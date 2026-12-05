// RenameProvinceCommand.cs
//
// WHAT: the command "rename province" (step 7: names are typed in the side
// panel). Only the name changes; shapes and values stay.
//
// WHY A MAP COMMAND (IMapCommand), NOT AN ATTRIBUTE COMMAND: the name is
// part of the province itself (subset 1.1, and the "name" field of the
// file since format 1.0), not a user-created attribute.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Renames a province. Example: <c>new RenameProvinceCommand("pv-1", "Westmarch")</c>.</summary>
public sealed class RenameProvinceCommand : IMapCommand
{
    private readonly string provinceId;
    private readonly string newName;

    /// <summary>Prepares the command.</summary>
    /// <param name="provinceId">The province's ID.</param>
    /// <param name="newName">The new name (spaces at both ends are removed; may be empty).</param>
    public RenameProvinceCommand(string provinceId, string newName)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        ArgumentNullException.ThrowIfNull(newName);
        this.provinceId = provinceId;
        this.newName = newName.Trim();
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Rename province"; }
    }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.RenameProvince(provinceId, newName);
    }
}
