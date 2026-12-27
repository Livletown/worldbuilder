// TreeGrower.cs
//
// WHAT: does the steps of a FamilyTreeGrowth on a book of characters. It
// holds the people shown, generation by generation ("rows"), each row from
// left to right:
//   - TreeGrower.cs (this file): who is shown, and through whom;
//   - TreeGrowerPlaces.cs: where a newcomer goes in their row;
//   - TreeGrowerSpacing.cs: how far apart the people of a row stand.
//
// "THROUGH WHOM": each person shown, except the first, was brought by one
// other person: the one opened to show them or, in the tree of the start,
// the relative nearest to the start person. Folding someone hides those
// they brought, those THESE brought, and so on.
//
// WHY A ROW NEVER CHANGES ITS ORDER when the tree grows: newcomers slip in
// between, so the picture one has in mind stays true.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>Grows a family tree step by step (see the file header).</summary>
internal sealed partial class TreeGrower
{
    /// <summary>The most people shown in a grown tree: beyond, drawing it again at each click becomes slow.</summary>
    internal const int MaxShown = 1000;

    // One person shown.
    private sealed class Person
    {
        public Person(Character character, int row, TreeRole role, Person? broughtBy)
        {
            Character = character;
            Row = row;
            Role = role;
            BroughtBy = broughtBy;
        }

        public Character Character { get; }

        public string Id
        {
            get { return Character.Id; }
        }

        public int Row { get; }

        public TreeRole Role { get; }

        public Person? BroughtBy { get; set; }

        // The place across, in box widths.
        public double X { get; set; }
    }

    private readonly CharacterBook book;
    private readonly Dictionary<string, Person> shown = new Dictionary<string, Person>(StringComparer.Ordinal);
    private readonly SortedDictionary<int, List<Person>> rows = new SortedDictionary<int, List<Person>>();
    private readonly HashSet<(string, string)> partners = new HashSet<(string, string)>();
    private readonly Person? start;
    private bool cutShort;

    /// <summary>Begins with the tree around one person.</summary>
    /// <param name="book">All characters and marriages.</param>
    /// <param name="tree">The tree of the start (FamilyTreeLayout.Build); its first box is the start person.</param>
    public TreeGrower(CharacterBook book, FamilyTree tree)
    {
        this.book = book;
        cutShort = tree.CutShort;
        FindPartners();
        List<TreeBox> boxes = new List<TreeBox>(tree.Boxes);
        foreach (TreeBox box in boxes)
        {
            Person person = new Person(book.Find(box.CharacterId)!, box.Row, box.Role, null) { X = box.X };
            start ??= person;
            shown.Add(person.Id, person);
            List<Person> row = RowOf(box.Row);
            int place = row.Count;
            while (place > 0 && row[place - 1].X > box.X)
            {
                place--;
            }

            row.Insert(place, person);
        }

        FindWhoBroughtWhom();
        Space(RoughSweeps);
    }

    /// <summary>Shows all the direct relatives of a person shown.</summary>
    /// <param name="characterId">The person; nothing happens when they are not shown.</param>
    public void Open(string characterId)
    {
        if (!shown.TryGetValue(characterId, out Person? person))
        {
            return;
        }

        cutShort = false;  // Bring says so again when the tree is still full
        foreach ((string id, RelativeKind kind) in DirectRelatives.Of(book, characterId))
        {
            Bring(person, id, kind);
        }

        Space(RoughSweeps);
    }

    /// <summary>Hides everyone reached through a person.</summary>
    /// <param name="characterId">The person (who stays); nothing happens when they are not shown.</param>
    public void Fold(string characterId)
    {
        if (!shown.TryGetValue(characterId, out Person? folded))
        {
            return;
        }

        List<Person> leaving = new List<Person>();
        foreach (Person person in shown.Values)
        {
            for (Person? before = person.BroughtBy; before != null; before = before.BroughtBy)
            {
                if (before == folded)
                {
                    leaving.Add(person);
                    break;
                }
            }
        }

        cutShort = cutShort && leaving.Count == 0;  // there is room again
        foreach (Person person in leaving)
        {
            shown.Remove(person.Id);
            RowOf(person.Row).Remove(person);
        }

        Space(RoughSweeps);
    }

    /// <summary>
    /// Shows someone further away, with the relatives in between: the
    /// shortest way from anyone shown, found by looking one tie further at a
    /// time ("breadth-first search"). Nothing happens when no tie leads there,
    /// or when the relatives in between would not fit in the tree.
    /// </summary>
    /// <param name="characterId">The person to show.</param>
    public void Reach(string characterId)
    {
        if (shown.ContainsKey(characterId) || book.Find(characterId) == null)
        {
            return;
        }

        Dictionary<string, (string From, RelativeKind Kind)> cameFrom = new Dictionary<string, (string From, RelativeKind Kind)>(StringComparer.Ordinal);
        Queue<string> toLookAt = new Queue<string>(shown.Keys);
        while (toLookAt.Count > 0 && !cameFrom.ContainsKey(characterId))
        {
            string from = toLookAt.Dequeue();
            foreach ((string id, RelativeKind kind) in DirectRelatives.Of(book, from))
            {
                if (!shown.ContainsKey(id) && cameFrom.TryAdd(id, (from, kind)))
                {
                    toLookAt.Enqueue(id);
                }
            }
        }

        if (!cameFrom.ContainsKey(characterId))
        {
            return;
        }

        // The way, read backwards from the person to someone shown.
        List<string> way = new List<string>();
        for (string id = characterId; !shown.ContainsKey(id); id = cameFrom[id].From)
        {
            way.Insert(0, id);
        }

        if (shown.Count + way.Count > MaxShown)
        {
            cutShort = true;
            return;  // half a way would lead nowhere
        }

        foreach (string id in way)
        {
            Bring(shown[cameFrom[id].From], id, cameFrom[id].Kind);
            Space(RoughSweeps);  // so that the next one is placed from where this one really stands
        }
    }

    /// <summary>The tree as it is now.</summary>
    /// <returns>The boxes (the start person first, at X = 0), the lines, and who can be opened or folded.</returns>
    public GrownTree Result()
    {
        if (start == null)
        {
            return GrownTree.Empty;
        }

        Space(MaxSweeps);  // the only careful spacing: the one that is drawn
        List<TreeBox> boxes = new List<TreeBox>();
        Dictionary<string, int> hidden = new Dictionary<string, int>(StringComparer.Ordinal);
        Dictionary<string, int> through = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Person person in shown.Values)
        {
            // The start person was shown first and never leaves, but a
            // Dictionary does not promise its order: put them first here.
            boxes.Insert(person == start ? 0 : boxes.Count, new TreeBox(person.Id, person.X - start.X, person.Row, person.Role));
            hidden[person.Id] = DirectRelatives.Of(book, person.Id).FindAll(relative => !shown.ContainsKey(relative.Id)).Count;
            for (Person? before = person.BroughtBy; before != null; before = before.BroughtBy)
            {
                through[before.Id] = through.GetValueOrDefault(before.Id) + 1;
            }
        }

        FamilyTree tree = new FamilyTree(boxes, FamilyTreeLayout.FindLines(book, boxes), cutShort);
        return new GrownTree(tree, hidden, through);
    }

    // Adds one relative of a person shown, unless already shown or the tree is full.
    private void Bring(Person by, string id, RelativeKind kind)
    {
        if (shown.ContainsKey(id))
        {
            return;
        }

        if (shown.Count >= MaxShown)
        {
            cutShort = true;
            return;
        }

        (int rowsDown, TreeRole role) = kind switch
        {
            RelativeKind.Partner => (0, TreeRole.Spouse),
            RelativeKind.Child => (1, TreeRole.Descendant),
            RelativeKind.Parent => (-1, TreeRole.Ancestor),
            RelativeKind.AdoptiveParent => (-1, TreeRole.AdoptiveParent),
            _ => (0, TreeRole.Sibling),
        };
        Person person = new Person(book.Find(id)!, by.Row + rowsDown, role, by);
        Place(person, by, kind);  // TreeGrowerPlaces.cs
        shown.Add(id, person);
    }

    // The tree of the start: each person was brought by the relative nearest to the start person.
    private void FindWhoBroughtWhom()
    {
        if (start == null)
        {
            return;
        }

        Queue<Person> toLookAt = new Queue<Person>();
        toLookAt.Enqueue(start);
        while (toLookAt.Count > 0)
        {
            Person person = toLookAt.Dequeue();
            foreach ((string id, _) in DirectRelatives.Of(book, person.Id))
            {
                if (shown.TryGetValue(id, out Person? relative) && relative != start && relative.BroughtBy == null)
                {
                    relative.BroughtBy = person;
                    toLookAt.Enqueue(relative);
                }
            }
        }
    }

    // Every pair of husband and wife, or of parents of the same child.
    private void FindPartners()
    {
        foreach (Marriage marriage in book.Marriages)
        {
            partners.Add((marriage.FirstId, marriage.SecondId));
            partners.Add((marriage.SecondId, marriage.FirstId));
        }

        foreach (Character character in book.Characters)
        {
            if (character.FatherId != null && character.MotherId != null)
            {
                partners.Add((character.FatherId, character.MotherId));
                partners.Add((character.MotherId, character.FatherId));
            }
        }
    }

    private bool ArePartners(Person first, Person second)
    {
        return partners.Contains((first.Id, second.Id));
    }

    private static bool ShareAParent(Person first, Person second)
    {
        Character a = first.Character;
        Character b = second.Character;
        return (a.FatherId != null && a.FatherId == b.FatherId) || (a.MotherId != null && a.MotherId == b.MotherId);
    }

    // The row of a generation, made when it does not exist yet.
    private List<Person> RowOf(int row)
    {
        if (!rows.TryGetValue(row, out List<Person>? people))
        {
            people = new List<Person>();
            rows.Add(row, people);
        }

        return people;
    }
}
