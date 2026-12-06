// AddToNumberCommand.cs
//
// WHAT: the command "add X" (or, with a negative X, "subtract X") for a
// number attribute: each province or city gets its own value plus X. A
// province with no value counts as 0. Example: painting +500 over three
// provinces of population 1000, 2000 and none gives 1500, 2500 and 500.
//
// WHY: the project owner asked to paint numbers with "add" or "subtract"
// (after 0.18.0), for example to raise the population of a whole valley,
// without setting every province to the same number.
//
// Plain arithmetic (one addition), so the result is the same on every
// computer (rule 7 of CLAUDE.md).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Adds a number to one number attribute's value of some provinces and cities.
/// Example: <c>new AddToNumberCommand(population.Id, new[] { "pv-1", "pv-2" }, -200)</c> subtracts 200.
/// </summary>
public sealed class AddToNumberCommand : IAttributeCommand
{
    private readonly string attributeId;
    private readonly List<string> provinceIds;
    private readonly double amount;
    private readonly MapFeatures? features;

    /// <summary>Prepares the command.</summary>
    /// <param name="attributeId">The number attribute's ID.</param>
    /// <param name="provinceIds">The provinces (and, when <paramref name="features"/> is given, cities), at least one.</param>
    /// <param name="amount">What is added; negative to subtract. Must be a real number.</param>
    /// <param name="features">The map's rivers and cities as they are now, so city IDs are accepted; null: provinces only.</param>
    /// <exception cref="ArgumentException">When no province is given, or the amount is not a real number.</exception>
    public AddToNumberCommand(string attributeId, IEnumerable<string> provinceIds, double amount, MapFeatures? features = null)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(provinceIds);
        if (!double.IsFinite(amount))
        {
            throw new ArgumentException("The amount must be a real number.", nameof(amount));
        }

        this.attributeId = attributeId;
        this.provinceIds = new List<string>(provinceIds);
        this.amount = amount;
        this.features = features;
        if (this.provinceIds.Count == 0)
        {
            throw new ArgumentException("Give at least one province or city.", nameof(provinceIds));
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return amount < 0 ? "Subtract from value" : "Add to value"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(map);
        AttributeDefinition? attribute = book.Find(attributeId);
        if (attribute == null)
        {
            return AttributeEdit.Refused("This attribute no longer exists.");
        }

        if (attribute.Kind != AttributeKind.Number)
        {
            return AttributeEdit.Refused("Only a number attribute can be added to.");
        }

        AttributeBook result = book;
        foreach (string provinceId in provinceIds)
        {
            if (!map.HasProvince(provinceId) && features?.FindCity(provinceId) == null)
            {
                return AttributeEdit.Refused("A province or city no longer exists.");
            }

            AttributeValue? old = book.ValueOf(attributeId, provinceId);
            double sum = (old == null ? 0 : old.Number) + amount;
            if (!double.IsFinite(sum))
            {
                return AttributeEdit.Refused("A value would become too large.");
            }

            result = result.WithValue(attributeId, provinceId, AttributeValue.FromNumber(sum));
        }

        return AttributeEdit.Done(result);
    }
}
