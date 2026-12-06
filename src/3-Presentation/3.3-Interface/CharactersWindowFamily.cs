// CharactersWindowFamily.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharactersWindow class ("partial class"): the
// family of the selected character (spec 1.3):
//   - Father and Mother: the name (click: go to them), "Choose..." and "None";
//   - Adoptive parents: each with "Remove", and "Add adoptive parent...";
//   - Spouses: each marriage with its marriage and divorce dates ("Save
//     dates", "Remove"), and "Add spouse...";
//   - Children (birth and adopted), each a click away, and "Add child".
// Every button is one command, so one undo step.
//
// "ADD CHILD" (inferred, easy to change): the new child's father or mother
// is the selected character, by their sex (unknown counts as the father);
// the other parent is the spouse of their latest marriage, when there is one
// of another sex (or either sex unknown).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The family part of the Characters window (see the file header).</summary>
public sealed partial class CharactersWindow
{
    // The family of the selected person.
    private Control MakeFamilyArea(Character person)
    {
        StackPanel area = new StackPanel { Spacing = 4, Margin = new Thickness(0, 8, 0, 0) };
        area.Children.Add(Heading("Parents"));
        area.Children.Add(MakeParentLine(person, "Father", person.FatherId, (chosen) => person with { FatherId = chosen }));
        area.Children.Add(MakeParentLine(person, "Mother", person.MotherId, (chosen) => person with { MotherId = chosen }));
        foreach (string adoptiveId in person.AdoptiveParentIds)
        {
            List<string> without = new List<string>(person.AdoptiveParentIds);
            without.Remove(adoptiveId);
            area.Children.Add(PersonLine("Adoptive", adoptiveId, "Remove",
                () => Run(new ChangeCharacterCommand(person with { AdoptiveParentIds = without }, "Remove adoptive parent"))));
        }

        Button adopt = new Button { Content = "Add adoptive parent..." };
        adopt.Click += async (sender, e) =>
        {
            string? chosen = await CharacterChooserWindow.ChooseAsync(this, "Choose an adoptive parent of " + person.ShownName, OthersThan(person.Id));
            if (chosen != null)
            {
                List<string> with = new List<string>(person.AdoptiveParentIds) { chosen };
                Run(new ChangeCharacterCommand(person with { AdoptiveParentIds = with }, "Add adoptive parent"));
            }
        };
        area.Children.Add(adopt);

        area.Children.Add(Heading("Spouses"));
        foreach (Marriage marriage in session.Editor.Characters.MarriagesOf(person.Id))
        {
            area.Children.Add(MakeMarriageArea(person, marriage));
        }

        Button marry = new Button { Content = "Add spouse..." };
        marry.Click += async (sender, e) =>
        {
            string? chosen = await CharacterChooserWindow.ChooseAsync(this, "Choose a spouse of " + person.ShownName, OthersThan(person.Id));
            if (chosen != null)
            {
                Run(new AddMarriageCommand(new Marriage(StableIds.NewMarriageId(), person.Id, chosen)));
            }
        };
        area.Children.Add(marry);
        area.Children.Add(MakeChildrenArea(person));
        return area;
    }

    // "Father: Robert [Choose...] [None]".
    private Control MakeParentLine(Character person, string role, string? parentId, Func<string?, Character> withParent)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = role, Width = 70, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(parentId == null ? new TextBlock { Text = "none", Opacity = 0.6, VerticalAlignment = VerticalAlignment.Center } : NameLink(parentId));
        Button choose = new Button { Content = "Choose..." };
        choose.Click += async (sender, e) =>
        {
            string? chosen = await CharacterChooserWindow.ChooseAsync(this, "Choose the " + role.ToLowerInvariant() + " of " + person.ShownName, OthersThan(person.Id));
            if (chosen != null)
            {
                Run(new ChangeCharacterCommand(withParent(chosen), "Set " + role.ToLowerInvariant()));
            }
        };
        line.Children.Add(choose);
        if (parentId != null)
        {
            Button none = new Button { Content = "None" };
            none.Click += (sender, e) => Run(new ChangeCharacterCommand(withParent(null), "Remove " + role.ToLowerInvariant()));
            line.Children.Add(none);
        }

        return line;
    }

    // One marriage: the spouse (a link), the two dates, "Save dates" and "Remove".
    private Control MakeMarriageArea(Character person, Marriage marriage)
    {
        StackPanel area = new StackPanel { Spacing = 3, Margin = new Thickness(0, 2, 0, 6) };
        area.Children.Add(PersonLine("Spouse", marriage.OtherThan(person.Id), "Remove",
            () => Run(new RemoveMarriageCommand(marriage.Id))));
        DateBoxes married = new DateBoxes(marriage.Married);
        DateBoxes divorced = new DateBoxes(marriage.Divorced);
        area.Children.Add(Labelled("Married", married.Row));
        area.Children.Add(Labelled("Divorced", divorced.Row));
        Button save = new Button { Content = "Save dates" };
        save.Click += (sender, e) =>
        {
            if (!married.TryRead(out CharacterDate from) || !divorced.TryRead(out CharacterDate until))
            {
                problemText.Text = "A marriage or divorce number must be a number such as 1055 (or left empty).";
                return;
            }

            Run(new ChangeMarriageCommand(marriage with { Married = from, Divorced = until }));
        };
        area.Children.Add(save);
        return area;
    }

    // The children, each a link, and "Add child".
    private Control MakeChildrenArea(Character person)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(Heading("Children"));
        foreach (Character child in session.Editor.Characters.ChildrenOf(person.Id, false))
        {
            area.Children.Add(NameLink(child.Id));
        }

        foreach (Character child in session.Editor.Characters.ChildrenOf(person.Id, true))
        {
            StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            line.Children.Add(NameLink(child.Id));
            line.Children.Add(new TextBlock { Text = "(adopted)", Opacity = 0.6, VerticalAlignment = VerticalAlignment.Center });
            area.Children.Add(line);
        }

        Button add = new Button { Content = "Add child" };
        ToolTip.SetTip(add, "A new character whose parents are this character and their latest spouse.");
        add.Click += (sender, e) => AddCharacter(NewChildOf(person), "Add child");
        area.Children.Add(add);
        return area;
    }

    /// <summary>The child "Add child" makes (see the file header); public for the tests.</summary>
    /// <param name="parent">The selected character.</param>
    /// <returns>A new character without a name, with its parents set.</returns>
    public Character NewChildOf(Character parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        string? otherId = null;
        List<Marriage> marriages = session.Editor.Characters.MarriagesOf(parent.Id);
        if (marriages.Count > 0)
        {
            Character? other = session.Editor.Characters.Find(marriages[marriages.Count - 1].OtherThan(parent.Id));
            if (other != null && (other.Sex != parent.Sex || other.Sex == Sex.Unknown))
            {
                otherId = other.Id;
            }
        }

        bool parentIsMother = parent.Sex == Sex.Female;
        Character? otherPerson = session.Editor.Characters.Find(otherId);
        if (otherPerson != null && otherPerson.Sex == Sex.Male)
        {
            parentIsMother = true;  // a spouse known to be male is the father
        }
        else if (otherPerson != null && otherPerson.Sex == Sex.Female)
        {
            parentIsMother = false;
        }

        return new Character(StableIds.NewCharacterId(), "")
        {
            FatherId = parentIsMother ? otherId : parent.Id,
            MotherId = parentIsMother ? parent.Id : otherId,
        };
    }

    // "Spouse: Adela [Remove]" with the name as a link.
    private Control PersonLine(string role, string characterId, string buttonText, Action onButton)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = role, Width = 70, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(NameLink(characterId));
        Button button = new Button { Content = buttonText };
        button.Click += (sender, e) => onButton();
        line.Children.Add(button);
        return line;
    }

    // A person's name and years as a flat button: a click selects them.
    private Control NameLink(string characterId)
    {
        Character? person = session.Editor.Characters.Find(characterId);
        string text = person == null ? characterId : person.ShownName + (person.YearsText.Length > 0 ? " (" + person.YearsText + ")" : "");
        Button link = new Button
        {
            Content = text,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = Brushes.SteelBlue,
            Padding = new Thickness(2, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        link.Click += (sender, e) => Avalonia.Threading.Dispatcher.UIThread.Post(() => Select(characterId));
        return link;
    }

    // Everyone but the given person, for the "choose a person" window.
    private List<CharacterRow> OthersThan(string characterId)
    {
        List<CharacterRow> rows = CharacterListing.RowsOf(session.Editor.Characters, ShownNumber(session.Editor));
        rows.RemoveAll(row => row.Id == characterId);
        return rows;
    }

    private static TextBlock Heading(string text)
    {
        return new TextBlock { Text = text, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 6, 0, 0) };
    }
}
