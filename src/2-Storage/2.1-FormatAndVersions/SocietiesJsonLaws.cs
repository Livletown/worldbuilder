// SocietiesJsonLaws.cs
//
// WHAT: another part of the SocietiesJson class ("partial class"): writes and
// reads one election, its laws, and the blocks of who can vote. Example:
//   { "id": "el-1", "name": "Parliament", "office": "fn-2", "governs": true,
//     "laws": [ { "termYears": 4, "system": "proportional", "seats": 300,
//                 "threshold": 5, "bonus": 25, "sharing": "byPeople",
//                 "whoVotes": { "all": [ { "trait": "tr-1", "isNot": [ "tv-1" ] } ] } } ] }
// A block is a group ("all", "any" or "none" of the blocks in its list) or a
// question about one trait ("is" or "isNot" one of these values).
//
// WHY A BLOCK HAS NO EXTRA FIELDS: a block with a field this app does not know
// may mean something else than what this app understands. The whole country is
// then kept unchanged and not shown (SocietiesJson.cs says why).

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>The elections and laws of a country (see the file header).</summary>
internal static partial class SocietiesJson
{
    private const string Office = "office";
    private const string Governs = "governs";
    private const string Laws = "laws";
    private const string TermYears = "termYears";
    private const string SystemField = "system";
    private const string Seats = "seats";
    private const string Threshold = "threshold";
    private const string Bonus = "bonus";
    private const string SeatsByTrait = "seatsByTrait";
    private const string Sharing = "sharing";
    private const string Compulsory = "compulsory";
    private const string WhoVotes = "whoVotes";
    private const string TraitField = "trait";
    private const string Is = "is";
    private const string IsNot = "isNot";

    // The words, in the order of VotingSystem, SeatSharing and RuleGroupKind.
    private static readonly string[] SystemWords =
    {
        "proportional", "proportionalWithBonus", "districtsOneRound", "districtsTwoRounds", "oneWinnerOneRound", "oneWinnerTwoRounds",
    };

    private static readonly string[] SharingWords = { "byPeople", "byVoters", "same" };
    private static readonly string[] GroupWords = { "all", "any", "none" };

    private static readonly string[] KnownInElection = { FieldNames.Id, FieldNames.Name, Office, Governs, Laws };
    private static readonly string[] KnownInLaw =
    {
        From, TermYears, SystemField, Seats, Threshold, Bonus, SeatsByTrait, Sharing, Compulsory, WhoVotes,
    };

    private static void WriteElection(Utf8JsonWriter writer, OfficeElection election)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, election.Id);
        writer.WriteString(FieldNames.Name, election.Name);
        WriteOptional(writer, Office, election.OfficeId);
        writer.WriteBoolean(Governs, election.Governs);
        WriteList(writer, Laws, election.Laws, WriteLaw);
        MapJsonWriter.WriteExtras(writer, election.Extras);
        writer.WriteEndObject();
    }

    private static void WriteLaw(Utf8JsonWriter writer, ElectionLaw law)
    {
        writer.WriteStartObject();
        WriteOptional(writer, From, law.From);
        writer.WriteNumber(TermYears, law.TermYears);
        writer.WriteString(SystemField, SystemWords[(int)law.System]);
        writer.WriteNumber(Seats, law.Seats);
        writer.WriteNumber(Threshold, law.Threshold);
        writer.WriteNumber(Bonus, law.Bonus);
        WriteOptional(writer, SeatsByTrait, law.SeatsByTrait);
        writer.WriteString(Sharing, SharingWords[(int)law.Sharing]);
        writer.WriteBoolean(Compulsory, law.Compulsory);
        writer.WritePropertyName(WhoVotes);
        WriteBlock(writer, law.WhoVotes);
        MapJsonWriter.WriteExtras(writer, law.Extras);
        writer.WriteEndObject();
    }

    private static void WriteBlock(Utf8JsonWriter writer, VoterRule block)
    {
        writer.WriteStartObject();
        if (block is RuleGroup group)
        {
            writer.WriteStartArray(GroupWords[(int)group.Kind]);
            foreach (VoterRule inside in group.Blocks)
            {
                WriteBlock(writer, inside);
            }

            writer.WriteEndArray();
        }
        else if (block is RuleIs question)
        {
            writer.WriteString(TraitField, question.TraitId);
            writer.WriteStartArray(question.IsNot ? IsNot : Is);
            foreach (string valueId in question.ValueIds)
            {
                writer.WriteStringValue(valueId);
            }

            writer.WriteEndArray();
        }

        writer.WriteEndObject();
    }

    private static OfficeElection ReadElection(Source source)
    {
        JsonFieldReader item = source.Item;
        List<ElectionLaw> laws = source.Many(Laws, ReadLaw);
        if (laws.Count == 0)
        {
            laws.Add(new ElectionLaw());  // an election always has one law (subset 1.18)
        }

        return new OfficeElection(source.Id(), item.Text(FieldNames.Name))
        {
            OfficeId = source.OptionalId(Office), Governs = source.TrueOrFalse(Governs), Laws = laws, Extras = item.Extras(KnownInElection),
        };
    }

    private static ElectionLaw ReadLaw(Source source)
    {
        ElectionLaw usual = new ElectionLaw();
        JsonObject? whoVotes = source.Item.OptionalObject(WhoVotes);
        VoterRule? rule = whoVotes == null ? RuleGroup.Everybody : ReadBlock(source.Inside(whoVotes, WhoVotes));
        if (rule is not RuleGroup)
        {
            source.Notes.UsesNewerThings = true;  // the outermost block is always a group in this app
        }

        return new ElectionLaw
        {
            From = source.OptionalNumber(From),
            TermYears = source.Number(TermYears, usual.TermYears),
            System = (VotingSystem)source.Word(SystemField, SystemWords, (int)usual.System),
            Seats = source.WholeNumber(Seats, usual.Seats),
            Threshold = source.Number(Threshold, usual.Threshold),
            Bonus = source.Number(Bonus, usual.Bonus),
            SeatsByTrait = source.OptionalId(SeatsByTrait),
            Sharing = (SeatSharing)source.Word(Sharing, SharingWords, (int)usual.Sharing),
            Compulsory = source.TrueOrFalse(Compulsory),
            WhoVotes = rule as RuleGroup ?? RuleGroup.Everybody,
            Extras = source.Item.Extras(KnownInLaw),
        };
    }

    // One block; null when it is of a kind this app does not know (noted).
    private static VoterRule? ReadBlock(Source source)
    {
        JsonFieldReader item = source.Item;
        int fields = item.Extras(Array.Empty<string>()).Count;
        for (int kind = 0; kind < GroupWords.Length; kind++)
        {
            if (item.Has(GroupWords[kind]) && fields == 1)
            {
                List<VoterRule> blocks = new List<VoterRule>();
                foreach (VoterRule? inside in source.Many(GroupWords[kind], ReadBlock))
                {
                    if (inside != null)
                    {
                        blocks.Add(inside);
                    }
                }

                return new RuleGroup((RuleGroupKind)kind, blocks);
            }
        }

        bool isNot = item.Has(IsNot);
        if (fields == 2 && item.Has(TraitField) && (isNot || item.Has(Is)))
        {
            string? traitId = source.OptionalId(TraitField);
            List<string> values = AttributesJson.ReadTextList(item, isNot ? IsNot : Is, source.Problems);
            return traitId == null ? null : new RuleIs(traitId, values, isNot);
        }

        source.Notes.UsesNewerThings = true;
        return null;
    }
}
