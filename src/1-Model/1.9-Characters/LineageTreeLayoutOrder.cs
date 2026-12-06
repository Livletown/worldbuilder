// LineageTreeLayoutOrder.cs
//
// WHAT: another part of the LineageTreeLayout class ("partial class"):
// steps 2 and 3 of the house view's layout (see LineageTreeLayout.cs):
// the boxes of each row are put in an order where lines cross little
// (the "barycentre" rule of Sugiyama, Tagawa and Toda, 1981), then each
// row is centred on X = 0.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The ordering part of the house view's layout (see the file header).</summary>
public static partial class LineageTreeLayout
{
    // How many times the rows are re-ordered (down then up). A few sweeps
    // remove most crossings in small drawings (Sugiyama et al. 1981).
    private const int Sweeps = 4;

    // Steps 2 and 3: the barycentre sweeps, then each row centred.
    private static Dictionary<string, double> Arrange(CharacterBook book, List<List<string>> byRow, Dictionary<string, LineageRole> roles)
    {
        Dictionary<string, double> x = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (List<string> row in byRow)
        {
            Centre(row, x);
        }

        for (int sweep = 0; sweep < Sweeps; sweep++)
        {
            for (int r = 1; r < byRow.Count; r++)
            {
                SortRow(byRow[r], x, id => ParentsInView(book, id, roles));
            }

            for (int r = byRow.Count - 2; r >= 0; r--)
            {
                SortRow(byRow[r], x, id => ChildrenInView(book, id, roles));
            }
        }

        return x;
    }

    // Sorts one row by the average place of each box's neighbours (a box
    // without neighbours keeps its place), ties by the place before; then centres it.
    private static void SortRow(List<string> row, Dictionary<string, double> x, Func<string, List<string>> neighbours)
    {
        List<(string Id, double Key, double Before)> keyed = new List<(string, double, double)>();
        foreach (string id in row)
        {
            List<string> near = neighbours(id);
            double sum = 0;
            foreach (string other in near)
            {
                sum += x[other];
            }

            keyed.Add((id, near.Count > 0 ? sum / near.Count : x[id], x[id]));
        }

        keyed.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Before.CompareTo(b.Before));
        row.Clear();
        foreach ((string Id, double Key, double Before) item in keyed)
        {
            row.Add(item.Id);
        }

        Centre(row, x);
    }

    // Places a row's boxes one slot apart, centred on 0.
    private static void Centre(List<string> row, Dictionary<string, double> x)
    {
        for (int i = 0; i < row.Count; i++)
        {
            x[row[i]] = i - (row.Count - 1) / 2.0;
        }
    }
}
