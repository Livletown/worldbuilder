// DescendantsBox.cs (subset 3.3 Interface)
//
// WHAT: the small drop-down list beside every button that puts a person in
// a dynasty (Characters window, Dynasties window, "Found a new dynasty"): do
// their descendants follow? They do unless the user picks something else.
// Also the words that tell, after the change, how many followed.
//
// WHY ONE CLASS: the same question is asked in three windows, and must have
// the same words and the same usual answer in all of them. Who follows
// exactly is worked out by DynastyFollowers (subset 1.9).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Asks whether the descendants follow into a dynasty (see the file header).</summary>
public sealed class DescendantsBox : StackPanel
{
    // In the order of the drop-down list.
    private static readonly DescendantsChoice[] Choices =
    {
        DescendantsChoice.Follow, DescendantsChoice.FollowFromAnyDynasty, DescendantsChoice.Stay,
    };

    private readonly ComboBox box = new ComboBox
    {
        ItemsSource = new[] { "Descendants follow", "Descendants of any dynasty follow", "Descendants stay" },
        VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>Creates the list with the choice to show first.</summary>
    /// <param name="start">The choice shown.</param>
    /// <param name="chosen">Told each time the user picks another one, or null.</param>
    public DescendantsBox(DescendantsChoice start = DescendantsChoice.Follow, Action<DescendantsChoice>? chosen = null)
    {
        Orientation = Orientation.Horizontal;
        Spacing = 4;
        box.SelectedIndex = Array.IndexOf(Choices, start);
        box.SelectionChanged += (sender, e) => chosen?.Invoke(Choice);
        Children.Add(box);
        Children.Add(new InfoButton("When a person joins a dynasty, their children, grandchildren and so on join it too, adopted ones included.\n\n"
            + "Descendants follow: except those who already belong to another dynasty than the one the person leaves, and the families of those.\n\n"
            + "Descendants of any dynasty follow: those too.\n\n"
            + "Descendants stay: only the person joins."));
    }

    /// <summary>The choice shown.</summary>
    public DescendantsChoice Choice
    {
        get { return Choices[Math.Max(0, box.SelectedIndex)]; }
    }

    /// <summary>
    /// What to tell once a person has joined a dynasty.
    /// Example: "Join dynasty: done, with 12 descendants; 3 descendants stay in another dynasty or in none (Ctrl+Z to undo)."
    /// </summary>
    /// <param name="stepName">The undo step's name.</param>
    /// <param name="before">The characters before the change.</param>
    /// <param name="after">The characters after it.</param>
    /// <param name="characterId">The person.</param>
    /// <returns>One sentence.</returns>
    public static string ResultWords(string stepName, CharacterBook before, CharacterBook after, string characterId)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        return ResultWords(stepName, before, after, new[] { characterId });
    }

    /// <summary>The same for several people who joined one dynasty together.</summary>
    /// <param name="stepName">The undo step's name.</param>
    /// <param name="before">The characters before the change.</param>
    /// <param name="after">The characters after it.</param>
    /// <param name="characterIds">The people, at least one.</param>
    /// <returns>One sentence.</returns>
    public static string ResultWords(string stepName, CharacterBook before, CharacterBook after, IReadOnlyList<string> characterIds)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(characterIds);
        string? lineageId = after.Find(characterIds[0])?.LineageId;
        HashSet<string> joined = new HashSet<string>(characterIds);
        HashSet<string> family = new HashSet<string>();
        foreach (string id in characterIds)
        {
            family.UnionWith(DynastyFollowers.Of(after, id, lineageId, DescendantsChoice.FollowFromAnyDynasty));
        }

        int followed = 0;
        int stayed = 0;
        foreach (string id in family)
        {
            if (after.Find(id)?.LineageId != lineageId)
            {
                stayed++;
            }
            else if (!joined.Contains(id) && before.Find(id)?.LineageId != lineageId)
            {
                followed++;
            }
        }

        string words = stepName + ": done";
        if (followed > 0)
        {
            words += ", with " + CountWords.Of(followed, "descendant");
        }

        if (stayed > 0)
        {
            words += "; " + CountWords.Of(stayed, "descendant") + (stayed == 1 ? " stays" : " stay") + " in another dynasty or in none";
        }

        return words + " (Ctrl+Z to undo).";
    }
}
