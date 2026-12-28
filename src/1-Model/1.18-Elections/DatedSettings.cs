// DatedSettings.cs
//
// WHAT: the settings of a country written for one year: "in 1980, workers like the
// Greens at 2, and the wear of power is 6". Only what the user has set for that
// year is there; everything else follows the years before and after.
//
// WHY ONE TABLE FOR ALL KINDS OF SETTINGS: who likes which party, the chances of
// changing, the levels and the polls are all numbers. Under keys made by
// SettingKeys.cs they fit in one table, so that all of them change with time in the
// same way, and a new setting needs no new table.

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Elections;

/// <summary>The settings written for one year (see the file header).</summary>
/// <param name="Year">The year from which they are fully reached.</param>
public sealed record DatedSettings(double Year)
{
    /// <summary>The numbers, under the keys of <see cref="SettingKeys"/>; zeros are kept.</summary>
    public NumberTable Numbers { get; init; } = NumberTable.EmptyWithZeros;

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;
}
