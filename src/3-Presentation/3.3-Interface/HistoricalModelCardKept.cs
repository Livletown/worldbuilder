// HistoricalModelCardKept.cs (subset 3.3 Interface)
//
// WHAT: the part of HistoricalModelCard that remembers what the user chose, while the
// card is filled again.
// WHY: the window stays open beside the map. A change there (another date, a person
// renamed) can change what a model finds in the country, so the card is made again;
// the ticks and the choices of the user must not be lost by it.

using System.Collections.Generic;
using Worldbuilder.Model.HistoricalElections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the user chose (see the file header).</summary>
internal sealed partial class HistoricalModelCard
{
    // For each office: whether it is taken, and what it becomes; then the answers picked, whether the parties come too, and the year.
    private sealed record KeptChoices(Dictionary<ModelOffice, (bool IsTaken, OfficeTarget Target)> Offices, Dictionary<TraitRole, TraitFit> Picked, bool WithParties, double From);

    private KeptChoices Choices()
    {
        Dictionary<ModelOffice, (bool IsTaken, OfficeTarget Target)> offices = new Dictionary<ModelOffice, (bool IsTaken, OfficeTarget Target)>();
        rows.ForEach(row => offices[row.Office] = (row.IsTaken, row.Target));
        return new KeptChoices(offices, new Dictionary<TraitRole, TraitFit>(picked), WithParties, from);
    }

    // What no longer exists stays as the card proposes it.
    private void TakeBack(KeptChoices kept)
    {
        HistoricalModel? shown = Model;
        Model = null;  // nothing is worked out until everything is back
        foreach (OfficeRow row in rows)
        {
            (bool isTaken, OfficeTarget target) = kept.Offices[row.Office];
            int same = row.Targets.FindIndex(one => one.OfficeId == target.OfficeId && one.ElectionId == target.ElectionId);
            row.Tick.IsChecked = isTaken;
            row.Becomes.SelectedIndex = same >= 0 ? same : row.Becomes.SelectedIndex;
        }

        foreach (KeyValuePair<TraitRole, TraitFit> one in kept.Picked)
        {
            picked[one.Key] = one.Value;
        }

        from = kept.From;
        Model = shown;
    }
}
