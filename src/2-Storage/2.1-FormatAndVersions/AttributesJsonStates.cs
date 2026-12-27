// AttributesJsonStates.cs
//
// WHAT: the part of AttributesJson ("partial class") for attributes of
// kind States (format 1.12, StateFamily.cs in subset 1.3). Example:
//   { "id": "at-9", "name": "States", "kind": "states",
//     "linkKinds": [ { "id": "lk-1", "name": "Substate", "drawnInUpperColour": true },
//                    { "id": "lk-2", "name": "Vassal", "drawnInUpperColour": false } ],
//     "states": [ { "id": "st-1", "name": "France", "colour": "#1565c0" },
//                 { "id": "st-2", "name": "Burgundy", "colour": "#c62828",
//                   "upper": "st-1", "link": "lk-2",
//                   "linkChanges": [ { "date": "dt-1477", "upper": "st-1", "link": "lk-1" } ] } ] }
// "upper" and "link" are left out for a state under no state (at the
// start, or from a change's date on). A province's value is the ID of its
// own state: "values": { "at-9": "st-2" }.
// "title" ("Kingdom of") and "longName" (one written by hand) go with the
// short "name" since format 1.34 (StateNames.cs); each is written only when set.
// "favourite", "lastUsed", "tags" and "hidden" are written only when set,
// as for groups. The kinds of link have a file of their own,
// AttributesJsonLinkKinds.cs.
//
// WHY OLDER APPS STAY SAFE: an app of format 1.11 does not know the kind
// "states", so it keeps the whole attribute and its values raw and writes
// them back unchanged (AttributesJson.cs, "NEWER APPS"). It may still
// delete a date a link change names: such changes are dropped on reading
// (DropStateLinksAtUnknownDates), as for the dated moves of groups.

using System;
using System.Collections.Generic;
using System.Text.Json;

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Storage.FormatAndVersions;

internal static partial class AttributesJson
{
    private static void WriteStates(Utf8JsonWriter writer, AttributeDefinition attribute)
    {
        writer.WriteStartArray(FieldNames.LinkKinds);
        foreach (LinkKind kind in attribute.LinkKinds)
        {
            WriteLinkKind(writer, kind);
        }

        writer.WriteEndArray();
        writer.WriteStartArray(FieldNames.States);
        foreach (PoliticalState state in attribute.States)
        {
            writer.WriteStartObject();
            writer.WriteString(FieldNames.Id, state.Id);
            writer.WriteString(FieldNames.Name, state.Name);
            if (state.Title.Length > 0)
            {
                writer.WriteString(FieldNames.StateTitle, state.Title);
            }

            if (state.WrittenLongName.Length > 0)
            {
                writer.WriteString(FieldNames.LongName, state.WrittenLongName);
            }

            writer.WriteString(FieldNames.Colour, state.Colour.ToHex());
            WriteLink(writer, state.UpperId, state.KindId);
            if (state.Favourite)
            {
                writer.WriteBoolean(FieldNames.Favourite, true);
            }

            if (state.LastUsed > 0)
            {
                writer.WriteNumber(FieldNames.LastUsed, state.LastUsed);
            }

            WriteLabels(writer, state.Tags, state.Hidden);
            if (state.LinkChanges.Count > 0)
            {
                writer.WriteStartArray(FieldNames.LinkChanges);
                foreach (StateLinkChange change in state.LinkChanges)
                {
                    writer.WriteStartObject();
                    writer.WriteString(FieldNames.Date, change.DateId);
                    WriteLink(writer, change.UpperId, change.KindId);
                    MapJsonWriter.WriteExtras(writer, change.Extras);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
            }

            MapJsonWriter.WriteExtras(writer, state.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    // "upper" and "link", both left out for "under none".
    private static void WriteLink(Utf8JsonWriter writer, string? upperId, string? kindId)
    {
        if (upperId != null && kindId != null)
        {
            writer.WriteString(FieldNames.Upper, upperId);
            writer.WriteString(FieldNames.Link, kindId);
        }
    }

    // A States attribute; null (with problems) when it breaks a rule.
    private static AttributeDefinition? ReadStates(JsonFieldReader item, string id, string name, ExtraFields extras, List<string> problems)
    {
        int problemsBefore = problems.Count;
        List<LinkKind> kinds = new List<LinkKind>();
        foreach (JsonFieldReader kind in ObjectsIn(item, FieldNames.LinkKinds, problems))
        {
            kinds.Add(ReadLinkKind(kind));
        }

        List<PoliticalState> states = new List<PoliticalState>();
        foreach (JsonFieldReader state in ObjectsIn(item, FieldNames.States, problems))
        {
            string stateId = state.Text(FieldNames.Id);
            string stateName = state.Text(FieldNames.Name);
            string title = state.Has(FieldNames.StateTitle) ? state.Text(FieldNames.StateTitle) : "";
            string longName = state.Has(FieldNames.LongName) ? state.Text(FieldNames.LongName) : "";
            MapColour colour = ReadColour(state, FieldNames.Colour, problems);
            string? upper = state.Has(FieldNames.Upper) ? state.Text(FieldNames.Upper) : null;
            string? link = state.Has(FieldNames.Link) ? state.Text(FieldNames.Link) : null;
            bool favourite = state.Has(FieldNames.Favourite) && state.TrueOrFalse(FieldNames.Favourite);
            int lastUsed = state.Has(FieldNames.LastUsed) ? state.WholeNumber(FieldNames.LastUsed) : 0;
            List<string> tags = state.Has(FieldNames.Tags) ? ReadTextList(state, FieldNames.Tags, problems) : new List<string>();
            bool hidden = state.Has(FieldNames.Hidden) && state.TrueOrFalse(FieldNames.Hidden);
            if (lastUsed < 0)
            {
                problems.Add(JsonFieldReader.Join(state.Path, FieldNames.LastUsed) + ": must be 0 or more.");
            }

            states.Add(new PoliticalState(stateId, stateName, colour, upper, link, state.Extras(FieldNames.KnownInState), favourite, lastUsed,
                tags, hidden, ReadLinkChanges(state, problems), title, longName));
        }

        if (problems.Count > problemsBefore)
        {
            return null;
        }

        try
        {
            return AttributeDefinition.MakeStates(id, name, kinds, states, extras);
        }
        catch (ArgumentException broken)
        {
            // The rules of StateFamily.cs: a link to a missing state or kind,
            // a circle, a repeated ID...
            problems.Add(item.Path + ": " + broken.Message);
            return null;
        }
    }

    // Reads a state's "linkChanges" (empty when it has none).
    private static List<StateLinkChange> ReadLinkChanges(JsonFieldReader state, List<string> problems)
    {
        List<StateLinkChange> changes = new List<StateLinkChange>();
        if (!state.Has(FieldNames.LinkChanges))
        {
            return changes;
        }

        foreach (JsonFieldReader change in ObjectsIn(state, FieldNames.LinkChanges, problems))
        {
            string dateId = change.Text(FieldNames.Date);
            string? upper = change.Has(FieldNames.Upper) ? change.Text(FieldNames.Upper) : null;
            string? link = change.Has(FieldNames.Link) ? change.Text(FieldNames.Link) : null;
            changes.Add(new StateLinkChange(dateId, upper, link, change.Extras(FieldNames.KnownInLinkChange)));
        }

        return changes;
    }

    // The attribute without the link changes at dates the timeline does
    // not hold (see the file header).
    private static AttributeDefinition DropStateLinksAtUnknownDates(AttributeDefinition attribute, Timeline timeline)
    {
        List<PoliticalState> states = new List<PoliticalState>();
        foreach (PoliticalState state in attribute.States)
        {
            List<StateLinkChange> kept = new List<StateLinkChange>(state.LinkChanges);
            kept.RemoveAll(change => timeline.Find(change.DateId) == null);
            states.Add(kept.Count == state.LinkChanges.Count ? state : state.WithLinkChanges(kept));
        }

        return attribute.WithStates(attribute.LinkKinds, states);
    }
}
