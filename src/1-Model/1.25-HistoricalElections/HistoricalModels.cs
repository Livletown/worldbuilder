// HistoricalModels.cs
//
// WHAT: the list of all the models, era by era.
// WHY A LIST IN THE CODE and not a file: the models are part of the app, tests check
// that each of them runs, and nobody has to install anything.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>All the models (see the file header).</summary>
public static class HistoricalModels
{
    /// <summary>The models, era by era, the oldest first in each.</summary>
    public static readonly IReadOnlyList<HistoricalModel> All = MakeAll();

    /// <summary>A model by ID.</summary>
    /// <param name="id">The ID.</param>
    /// <returns>The model, or null.</returns>
    public static HistoricalModel? Find(string id)
    {
        return new List<HistoricalModel>(All).Find(model => string.Equals(model.Id, id, StringComparison.Ordinal));
    }

    private static List<HistoricalModel> MakeAll()
    {
        List<HistoricalModel> all = new List<HistoricalModel>();
        all.AddRange(ModelsAncient.All());
        all.AddRange(ModelsMedieval.All());
        all.AddRange(ModelsEarlyModern.All());
        all.AddRange(ModelsNineteenth.All());
        all.AddRange(ModelsTwentieth.All());
        all.AddRange(ModelsToday.All());
        return all;
    }
}
