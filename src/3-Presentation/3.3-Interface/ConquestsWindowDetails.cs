// ConquestsWindowDetails.cs (subset 3.3 Interface)
//
// WHAT: another part of the ConquestsWindow class ("partial class"): the
// changes in words, one paragraph per kind of change, pair of states and date,
// for example "Conquered in a war: France from England, Year 1204", then the
// names of the provinces.
//
// WHY: colours say where, words say what: they can be read, checked and
// copied into the history text of the map.

using System;
using System.Collections.Generic;
using System.Text;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The changes in words (see the file header).</summary>
public sealed partial class ConquestsWindow
{
    // More would make a text nobody reads, and slow the window on a map of thousands of provinces.
    private const int MostParagraphs = 60;
    private const int MostNames = 12;

    private readonly SelectableTextBlock detailsText = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap };

    /// <summary>The changes in words (for tests).</summary>
    internal string DetailsShown
    {
        get { return detailsText.Text ?? ""; }
    }

    // Writes the changes shown on the map: the same kinds, the same state.
    private void ShowDetails()
    {
        // The provinces of each sentence, in the order in which the sentences are first met.
        List<string> sentences = new List<string>();
        Dictionary<string, List<string>> provincesOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (LandChange change in View?.Changes ?? Array.Empty<LandChange>())
        {
            if (!View!.Shows(change))
            {
                continue;
            }

            string sentence = View.Describe(change);
            if (!provincesOf.TryGetValue(sentence, out List<string>? provinces))
            {
                provinces = new List<string>();
                provincesOf.Add(sentence, provinces);
                sentences.Add(sentence);
            }

            provinces.Add(change.ProvinceId);
        }

        StringBuilder text = new StringBuilder();
        for (int i = 0; i < sentences.Count && i < MostParagraphs; i++)
        {
            text.Append(i > 0 ? "\n\n" : "").Append(sentences[i]).Append('\n').Append(NamesOf(provincesOf[sentences[i]]));
        }

        if (sentences.Count > MostParagraphs)
        {
            text.Append("\n\nand ").Append(sentences.Count - MostParagraphs).Append(" more: a click on a state shows its own.");
        }

        detailsText.Text = text.Length > 0 ? text.ToString() : "Nothing to tell.";
    }

    // Example: "3 provinces: Caen, Rouen and 1 without a name".
    private string NamesOf(List<string> provinceIds)
    {
        List<string> names = new List<string>();
        int without = 0;
        foreach (string id in provinceIds)
        {
            string name = session.Editor.Map.HasProvince(id) ? session.Editor.Map.GetProvince(id).Name : "";
            if (name.Length == 0)
            {
                without++;
            }
            else
            {
                names.Add(name);
            }
        }

        string count = CountWords.Of(provinceIds.Count, "province");
        if (names.Count == 0)
        {
            return count;
        }

        int more = Math.Max(0, names.Count - MostNames);
        string text = count + ": " + string.Join(", ", names.GetRange(0, names.Count - more));
        text += more > 0 ? " and " + more + " more" : "";
        return without > 0 ? text + ", and " + without + " without a name" : text;
    }
}
