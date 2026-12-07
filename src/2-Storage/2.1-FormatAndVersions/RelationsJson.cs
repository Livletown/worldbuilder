// RelationsJson.cs
//
// WHAT: reads and writes the relations between states (format 1.19,
// subset 1.9): three optional top-level lists. Example:
//   "relationKinds": [
//     { "id": "rk-1", "name": "Alliance", "colour": "#1e88e5" },
//     { "id": "rk-2", "name": "War", "colour": "#e53935" } ],
//   "relations": [
//     { "id": "rl-1", "kind": "rk-1", "first": "st-runios", "second": "st-westmarch", "start": 1200, "end": 1250 } ],
//   "leagues": [
//     { "id": "lg-1", "name": "Northern League", "kind": "rk-1",
//       "members": [ { "state": "st-runios", "joined": 1210 },
//                    { "state": "st-estval", "joined": 1215, "left": 1230 } ] } ]
// "start", "end", "joined" and "left" are left out when not known; a
// league's "name" when empty and its "members" when it has none.
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields inside a kind, a relation, a league or a member are
//     KEPT (Extras), so a newer app can add fields in a minor version;
//   - a relation or a member naming a state that does not exist is KEPT
//     and ignored, not refused: an older app (1.18) keeps these lists
//     unchanged while its user removes states;
//   - a missing ID, a relation or league of a kind not in "relationKinds",
//     a relation joining a state to itself, numbers that end before or
//     when they start, a state in one league twice at once: the file is refused
//     with the reason (RelationRules.cs).
//
// OLDER APPS: an app of format 1.18 keeps the three lists as unknown
// top-level fields and writes them back unchanged.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the kinds of relation, the relations and the leagues of a map file (see the file header).</summary>
internal static class RelationsJson
{
    private const string Kind = "kind";
    private const string First = "first";
    private const string Second = "second";
    private const string Start = "start";
    private const string End = "end";
    private const string Members = "members";
    private const string StateField = "state";
    private const string Joined = "joined";
    private const string Left = "left";

    private static readonly string[] KnownInKind = { FieldNames.Id, FieldNames.Name, FieldNames.Colour };
    private static readonly string[] KnownInRelation = { FieldNames.Id, Kind, First, Second, Start, End };
    private static readonly string[] KnownInLeague = { FieldNames.Id, FieldNames.Name, Kind, Members };
    private static readonly string[] KnownInMember = { StateField, Joined, Left };

    /// <summary>Writes the three lists (each left out when empty).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The book holding the relations.</param>
    public static void Write(Utf8JsonWriter writer, CharacterBook book)
    {
        if (book.RelationKinds.Count > 0)
        {
            writer.WriteStartArray(FieldNames.RelationKinds);
            foreach (RelationKind kind in book.RelationKinds)
            {
                writer.WriteStartObject();
                writer.WriteString(FieldNames.Id, kind.Id);
                writer.WriteString(FieldNames.Name, kind.Name);
                writer.WriteString(FieldNames.Colour, kind.Colour.ToHex());
                MapJsonWriter.WriteExtras(writer, kind.Extras);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        if (book.Relations.Count > 0)
        {
            writer.WriteStartArray(FieldNames.Relations);
            foreach (StateRelation relation in book.Relations)
            {
                writer.WriteStartObject();
                writer.WriteString(FieldNames.Id, relation.Id);
                writer.WriteString(Kind, relation.KindId);
                writer.WriteString(First, relation.FirstStateId);
                writer.WriteString(Second, relation.SecondStateId);
                WriteSpan(writer, Start, End, relation.Span);
                MapJsonWriter.WriteExtras(writer, relation.Extras);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        if (book.Leagues.Count > 0)
        {
            writer.WriteStartArray(FieldNames.Leagues);
            foreach (League league in book.Leagues)
            {
                WriteLeague(writer, league);
            }

            writer.WriteEndArray();
        }
    }

    /// <summary>Reads the "relationKinds" list (empty when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The kinds read (wrong ones are left out; problems say why, so the file is refused).</returns>
    public static List<RelationKind> ReadKinds(JsonFieldReader top, List<string> problems)
    {
        List<RelationKind> kinds = new List<RelationKind>();
        foreach (JsonFieldReader item in CharactersJson.Items(top, FieldNames.RelationKinds, problems))
        {
            int before = problems.Count;
            string id = RequiredText(item, FieldNames.Id, problems);
            string name = CharactersJson.OptionalText(item, FieldNames.Name);
            MapColour colour = AttributesJson.ReadColour(item, FieldNames.Colour, problems);
            if (problems.Count == before)
            {
                kinds.Add(new RelationKind(id, name, colour) { Extras = item.Extras(KnownInKind) });
            }
        }

        return kinds;
    }

    /// <summary>Reads the "relations" list (empty when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The relations read (wrong ones are left out; problems say why, so the file is refused).</returns>
    public static List<StateRelation> ReadRelations(JsonFieldReader top, List<string> problems)
    {
        List<StateRelation> relations = new List<StateRelation>();
        foreach (JsonFieldReader item in CharactersJson.Items(top, FieldNames.Relations, problems))
        {
            int before = problems.Count;
            string id = RequiredText(item, FieldNames.Id, problems);
            string kindId = RequiredText(item, Kind, problems);
            string first = RequiredText(item, First, problems);
            string second = RequiredText(item, Second, problems);
            DatedSpan span = ReadSpan(item, Start, End);
            if (problems.Count == before)
            {
                relations.Add(new StateRelation(id, kindId, first, second) { Span = span, Extras = item.Extras(KnownInRelation) });
            }
        }

        return relations;
    }

    /// <summary>Reads the "leagues" list (empty when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The leagues read (wrong ones are left out; problems say why, so the file is refused).</returns>
    public static List<League> ReadLeagues(JsonFieldReader top, List<string> problems)
    {
        List<League> leagues = new List<League>();
        foreach (JsonFieldReader item in CharactersJson.Items(top, FieldNames.Leagues, problems))
        {
            int before = problems.Count;
            string id = RequiredText(item, FieldNames.Id, problems);
            string name = CharactersJson.OptionalText(item, FieldNames.Name);
            string kindId = RequiredText(item, Kind, problems);
            List<LeagueMember> members = ReadMembers(item, problems);
            if (problems.Count == before)
            {
                leagues.Add(new League(id, name, kindId, members) { Extras = item.Extras(KnownInLeague) });
            }
        }

        return leagues;
    }

    /// <summary>Adds the problems of the relations' rules (RelationRules.cs), each named after its own list.</summary>
    /// <param name="kinds">The kinds read.</param>
    /// <param name="relations">The relations read.</param>
    /// <param name="leagues">The leagues read.</param>
    /// <param name="problems">Where problems are added.</param>
    public static void AddRuleProblems(List<RelationKind> kinds, List<StateRelation> relations, List<League> leagues, List<string> problems)
    {
        List<string> kindProblems = new List<string>();
        RelationRules.AddProblems(kinds, new List<StateRelation>(), new List<League>(), kindProblems);
        foreach (string problem in kindProblems)
        {
            problems.Add(FieldNames.RelationKinds + ": " + problem);
        }

        HashSet<string> kindIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (RelationKind kind in kinds)
        {
            kindIds.Add(kind.Id);
        }

        List<string> relationProblems = new List<string>();
        RelationRules.AddRelationProblems(kindIds, relations, relationProblems);
        foreach (string problem in relationProblems)
        {
            problems.Add(FieldNames.Relations + ": " + problem);
        }

        List<string> leagueProblems = new List<string>();
        RelationRules.AddLeagueProblems(kindIds, leagues, leagueProblems);
        foreach (string problem in leagueProblems)
        {
            problems.Add(FieldNames.Leagues + ": " + problem);
        }
    }

    private static void WriteLeague(Utf8JsonWriter writer, League league)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, league.Id);
        CharactersJson.WriteOptionalText(writer, FieldNames.Name, league.Name.Length > 0 ? league.Name : null);
        writer.WriteString(Kind, league.KindId);
        if (league.Members.Count > 0)
        {
            writer.WriteStartArray(Members);
            foreach (LeagueMember member in league.Members)
            {
                writer.WriteStartObject();
                writer.WriteString(StateField, member.StateId);
                WriteSpan(writer, Joined, Left, member.Span);
                MapJsonWriter.WriteExtras(writer, member.Extras);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        MapJsonWriter.WriteExtras(writer, league.Extras);
        writer.WriteEndObject();
    }

    // The "members" of one league: each an object with a "state" and maybe "joined" and "left".
    private static List<LeagueMember> ReadMembers(JsonFieldReader league, List<string> problems)
    {
        List<LeagueMember> members = new List<LeagueMember>();
        if (!league.Has(Members))
        {
            return members;
        }

        JsonArray list = league.List(Members);
        for (int i = 0; i < list.Count; i++)
        {
            string path = JsonFieldReader.Join(league.Path, Members) + "[" + i + "]";
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            JsonFieldReader item = new JsonFieldReader(node.AsObject(), path, problems);
            int before = problems.Count;
            string stateId = RequiredText(item, StateField, problems);
            DatedSpan span = ReadSpan(item, Joined, Left);
            if (problems.Count == before)
            {
                members.Add(new LeagueMember(stateId) { Span = span, Extras = item.Extras(KnownInMember) });
            }
        }

        return members;
    }

    // Two optional numbers (start and end, or joined and left); a missing one is "not known".
    private static DatedSpan ReadSpan(JsonFieldReader item, string startName, string endName)
    {
        double? start = item.Has(startName) ? item.Number(startName) : null;
        double? end = item.Has(endName) ? item.Number(endName) : null;
        return new DatedSpan(start, end);
    }

    private static void WriteSpan(Utf8JsonWriter writer, string startName, string endName, DatedSpan span)
    {
        if (span.Start != null)
        {
            writer.WriteNumber(startName, span.Start.Value);
        }

        if (span.End != null)
        {
            writer.WriteNumber(endName, span.End.Value);
        }
    }

    // A required text field (an ID): "" and a problem when missing, empty or not text.
    private static string RequiredText(JsonFieldReader item, string name, List<string> problems)
    {
        if (!item.Has(name))
        {
            problems.Add(JsonFieldReader.Join(item.Path, name) + ": is missing");
            return "";
        }

        return CharactersJson.ReadOptionalId(item, name, problems) ?? "";
    }
}
