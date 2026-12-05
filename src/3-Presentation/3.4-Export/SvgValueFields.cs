// SvgValueFields.cs (subset 3.4 Export)
//
// WHAT: the attribute values stored in an SVG file (the project owner's
// wish, 5 December 2026: "attributes should be stocked in the file").
// Each attribute becomes a data field of every province and city drawn,
// for example data-culture="Breton" data-population="12000". A group
// family gets one field per level: data-geography-region="North".
// Inkscape shows these fields in its XML editor (Ctrl+Shift+X).
//
// WHY DATA FIELDS: "data-..." is the standard SVG 2 way to attach your own
// information to a shape; programs that do not know a field simply keep
// it. A value is written as the window describes it (AttributeColours.
// Describe), so the file reads like the side panel. A province without a
// value for an attribute simply has no field for it.
//
// A province's ID and name never change with the date: they are written on
// its outline in the file's definitions (WriteIdentity), always. When values
// are stored, each date's copy repeats them beside the values (WriteValues),
// so a click on a province in Inkscape shows whose values they are (review
// of step 11).

using System;
using System.Collections.Generic;
using System.Text;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Export;

/// <summary>One data field: its name in the file, and the attribute (and level) it shows.</summary>
/// <param name="Name">The field's name, for example "data-culture".</param>
/// <param name="AttributeId">The attribute's ID.</param>
/// <param name="LevelId">For a group family: the level; otherwise null.</param>
public sealed record SvgValueField(string Name, string AttributeId, string? LevelId);

/// <summary>The attribute values stored in an SVG file (see the file header).</summary>
public static class SvgValueFields
{
    /// <summary>The field holding a province's or city's own ID.</summary>
    public const string IdField = "data-wb-id";

    /// <summary>The field holding a province's or city's name.</summary>
    public const string NameField = "data-wb-name";

    /// <summary>Gives each attribute (each level, for a group family) a field name.</summary>
    /// <param name="book">The attribute book (its attributes are the same at every date).</param>
    /// <returns>The fields, in the attributes' order.</returns>
    public static IReadOnlyList<SvgValueField> For(AttributeBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        HashSet<string> taken = new HashSet<string>(StringComparer.Ordinal) { IdField, NameField };
        List<SvgValueField> fields = new List<SvgValueField>();
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (attribute.Kind == AttributeKind.FromNewerApp)
            {
                continue;
            }

            if (attribute.Kind != AttributeKind.Groups)
            {
                fields.Add(new SvgValueField(SvgText.NameFor(attribute.Name, taken), attribute.Id, null));
                continue;
            }

            foreach (GroupLevel level in attribute.Levels)
            {
                string words = MapLegend.TitleOf(attribute, level.Id);
                fields.Add(new SvgValueField(SvgText.NameFor(words, taken), attribute.Id, level.Id));
            }
        }

        return fields;
    }

    /// <summary>Writes the two fields that never change with the date: the ID and the name ("" writes no name).</summary>
    /// <param name="svg">Where to write (attributes are added with a space before each).</param>
    /// <param name="id">The province's or city's ID.</param>
    /// <param name="name">Its name ("" for none).</param>
    public static void WriteIdentity(StringBuilder svg, string id, string name)
    {
        ArgumentNullException.ThrowIfNull(svg);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        svg.Append(' ').Append(IdField).Append("=\"").Append(SvgText.EscapeAttribute(id)).Append('"');
        if (name.Length > 0)
        {
            svg.Append(' ').Append(NameField).Append("=\"").Append(SvgText.EscapeAttribute(name)).Append('"');
        }
    }

    /// <summary>Writes one field for each value a province or city has at a date.</summary>
    /// <param name="svg">Where to write (attributes are added with a space before each).</param>
    /// <param name="fields">The fields (from For).</param>
    /// <param name="book">The values at the layer's date.</param>
    /// <param name="id">The province's or city's ID.</param>
    public static void WriteValues(StringBuilder svg, IReadOnlyList<SvgValueField> fields, AttributeBook book, string id)
    {
        ArgumentNullException.ThrowIfNull(svg);
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(book);
        foreach (SvgValueField field in fields)
        {
            AttributeDefinition? attribute = book.Find(field.AttributeId);
            AttributeValue? value = book.ValueOf(field.AttributeId, id);
            if (attribute == null || value == null || !value.Fits(attribute))
            {
                continue;
            }

            // A province of a family may belong to no group on this level.
            if (field.LevelId != null && attribute.GroupAtLevel(value.ChoiceId!, field.LevelId) == null)
            {
                continue;
            }

            string words = AttributeColours.Describe(attribute, value, field.LevelId);
            svg.Append(' ').Append(field.Name).Append("=\"").Append(SvgText.EscapeAttribute(words)).Append('"');
        }
    }
}
