// MapValidatorAttributes.cs
//
// WHAT: the part of MapValidator ("partial class": one class written in
// several files) that checks the attributes of a map (step 7):
//   - attribute, choice, level, group, kind-of-link and state IDs are
//     non-empty and unique in the whole map
//     (docs/file-format.md: "every ID must be unique in the whole file");
//   - their extra fields (from newer versions) are valid and do not reuse
//     the name of a known field;
//   - (step 9) history date IDs are non-empty and unique in the whole map;
//     extra fields of dates and dated changes are valid.
// The values themselves are checked while reading (ProvinceValuesJson.cs),
// and the model never accepts a value that does not fit its attribute.

using System.Collections.Generic;
using System.Collections.Immutable;

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Attribute checks of <see cref="MapValidator"/> (see the file header).</summary>
public static partial class MapValidator
{
    private static void CheckAttributes(AttributeBook book, Dictionary<string, string> placeOfId, List<string> problems)
    {
        for (int i = 0; i < book.Attributes.Count; i++)
        {
            AttributeDefinition attribute = book.Attributes[i];
            string where = Place(FieldNames.Attributes, i, attribute.Id);
            CheckId(attribute.Id, where, placeOfId, problems);
            CheckExtras(attribute.Extras, FieldNames.KnownInAttribute, where, problems);
            for (int c = 0; c < attribute.Choices.Count; c++)
            {
                CategoryChoice choice = attribute.Choices[c];
                string choiceWhere = where + ", " + Place(FieldNames.Choices, c, choice.Id);
                CheckId(choice.Id, choiceWhere, placeOfId, problems);
                CheckExtras(choice.Extras, FieldNames.KnownInChoice, choiceWhere, problems);
            }

            for (int l = 0; l < attribute.Levels.Count; l++)
            {
                GroupLevel level = attribute.Levels[l];
                string levelWhere = where + ", " + Place(FieldNames.Levels, l, level.Id);
                CheckId(level.Id, levelWhere, placeOfId, problems);
                CheckExtras(level.Extras, FieldNames.KnownInLevel, levelWhere, problems);
            }

            for (int g = 0; g < attribute.Groups.Count; g++)
            {
                ProvinceGroup group = attribute.Groups[g];
                string groupWhere = where + ", " + Place(FieldNames.Groups, g, group.Id);
                CheckId(group.Id, groupWhere, placeOfId, problems);
                CheckExtras(group.Extras, FieldNames.KnownInGroup, groupWhere, problems);
            }

            CheckStates(attribute, where, placeOfId, problems);
        }
    }

    // Format 1.12: the kinds of link and the states of a States attribute
    // (IDs unique in the whole map, extra fields valid).
    private static void CheckStates(AttributeDefinition attribute, string where, Dictionary<string, string> placeOfId, List<string> problems)
    {
        for (int k = 0; k < attribute.LinkKinds.Count; k++)
        {
            LinkKind kind = attribute.LinkKinds[k];
            string kindWhere = where + ", " + Place(FieldNames.LinkKinds, k, kind.Id);
            CheckId(kind.Id, kindWhere, placeOfId, problems);
            CheckExtras(kind.Extras, FieldNames.KnownInLinkKind, kindWhere, problems);
        }

        for (int s = 0; s < attribute.States.Count; s++)
        {
            PoliticalState state = attribute.States[s];
            string stateWhere = where + ", " + Place(FieldNames.States, s, state.Id);
            CheckId(state.Id, stateWhere, placeOfId, problems);
            CheckExtras(state.Extras, FieldNames.KnownInState, stateWhere, problems);
            foreach (StateLinkChange change in state.LinkChanges)
            {
                CheckExtras(change.Extras, FieldNames.KnownInLinkChange, stateWhere + "." + FieldNames.LinkChanges + " ('" + change.DateId + "')", problems);
            }
        }
    }

    // Step 9: every date's ID is unique in the whole file, and the extra
    // fields of dates and dated changes are valid. (Unique numbers are
    // ensured by the Timeline itself.)
    private static void CheckDates(TimedAttributes history, Dictionary<string, string> placeOfId, List<string> problems)
    {
        Timeline timeline = history.Timeline;
        foreach (string attributeId in history.Log.AttributeIds)
        {
            foreach (KeyValuePair<string, ImmutableList<ValueChange>> entry in history.Log.ChangesOf(attributeId))
            {
                foreach (ValueChange change in entry.Value)
                {
                    string where = "provinces or cities ('" + entry.Key + "').history." + attributeId + " ('" + change.DateId + "')";
                    CheckExtras(change.Extras, FieldNames.KnownInChange, where, problems);
                }
            }
        }

        for (int i = 0; i < timeline.Dates.Count; i++)
        {
            HistoryDate date = timeline.Dates[i];
            string where = Place(FieldNames.Dates, i, date.Id);
            CheckId(date.Id, where, placeOfId, problems);
            CheckExtras(date.Extras, FieldNames.KnownInDate, where, problems);
        }
    }
}
