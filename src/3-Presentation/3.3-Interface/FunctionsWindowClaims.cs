// FunctionsWindowClaims.cs (subset 3.3 Interface)
//
// WHAT: the part of the Functions window ("partial class") with the claimants of the
// office shown (format 1.39): those who say it is theirs without holding it, such as the
// heirs of a king who was overthrown. Folded under the holders, with their number:
//   ▸ Claimants (3)
//     Edwin Alding  1040-1071   [1050] [to] [x] By the law  [Save] [×]
//     [Add claimants...]
// When several families claim it, each one stands under its name.
//
// WHY FOLDED: most offices have none, and the holders are what one comes for.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The claimants in the Functions window (see the file header).</summary>
public sealed partial class FunctionsWindow
{
    private bool claimantsOpen;  // kept while the window redraws itself

    // The folded part.
    private Expander MakeClaimants(StateFunction office)
    {
        CharacterBook book = session.Editor.Characters;
        List<Claim> claims = book.ClaimsOn(office.Id);
        StackPanel lines = new StackPanel { Spacing = 4 };
        List<IGrouping<string, Claim>> families = claims.GroupBy(claim => FamilyOf(book, claim)).ToList();
        foreach (IGrouping<string, Claim> family in families)
        {
            if (families.Count > 1)
            {
                lines.Children.Add(new TextBlock { Text = family.Key, FontWeight = Avalonia.Media.FontWeight.SemiBold, Margin = new Thickness(0, 4, 0, 0) });
            }

            foreach (Claim claim in family)
            {
                lines.Children.Add(MakeClaimLine(claim, book.Find(claim.CharacterId)!));
            }
        }

        Button add = new Button { Content = "Add claimants..." };
        add.Click += async (sender, e) => await AddClaimantsAsync(office);
        StackPanel content = new StackPanel { Spacing = 6 };
        content.Children.Add(new ScrollViewer { Content = lines, MaxHeight = 170, IsVisible = claims.Count > 0 });
        content.Children.Add(InfoButton.Beside(add, "A claimant says this office is theirs without holding it, for example the heir of a king who was overthrown. "
            + "By the law: the law of succession is on their side. They are marked in the tree of the succession."));
        Expander part = new Expander
        {
            Header = claims.Count == 0 ? "Claimants" : "Claimants (" + claims.Count + ")",
            IsExpanded = claimantsOpen,
            Content = content,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 6, 0, 0),
        };
        part.Expanded += (sender, e) => claimantsOpen = true;
        part.Collapsed += (sender, e) => claimantsOpen = false;
        return part;
    }

    private static string FamilyOf(CharacterBook book, Claim claim)
    {
        return book.FindLineage(book.Find(claim.CharacterId)!.LineageId)?.FullName ?? "No dynasty";
    }

    // One claimant: their name, from, to, by the law or not, Save, remove.
    private Control MakeClaimLine(Claim claim, Character claimant)
    {
        TextBlock name = new TextBlock
        {
            Text = session.Editor.Characters.WholeNameOf(claimant) + "  " + claimant.YearsText,
            Width = 240,
            TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };
        TextBox from = NumberBox(claim.Start, "from");
        TextBox to = NumberBox(claim.End, "to");
        from.Width = 76;
        to.Width = 76;
        ToolTip.SetTip(from, "The first year of the claim; empty when not known.");
        ToolTip.SetTip(to, "The year the claim ends; empty: until their death.");
        CheckBox lawful = new CheckBox { Content = "By the law", IsChecked = claim.IsLawful };
        Button save = new Button { Content = "Save", Padding = new Thickness(6, 0) };
        save.Click += (sender, e) =>
        {
            if (!CharacterDate.TryReadNumber(from.Text ?? "", out double? start) || !CharacterDate.TryReadNumber(to.Text ?? "", out double? end))
            {
                ShowProblem("Type numbers on the history's scale, for example 1032, or leave a box empty.");
                return;
            }

            Run(new ChangeClaimCommand(claim with { Start = start, End = end, IsLawful = lawful.IsChecked == true }));
        };
        Button remove = UiIcon.ButtonWith("Close", "Remove this claimant");
        remove.Click += (sender, e) => Run(new RemoveClaimCommand(claim.Id));
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.AddRange(new Control[] { name, from, to, lawful, save, remove });
        return line;
    }

    private async Task AddClaimantsAsync(StateFunction office)
    {
        IReadOnlyList<string> chosen = await CharacterChooserWindow.ChooseSeveralAsync(this, "Who claims " + office.ShownName + "?",
            CharacterList.MakeChooser(session, null, several: true));
        if (chosen.Count > 0)
        {
            AddClaimants(office, chosen);
        }
    }

    /// <summary>Adds claimants from the date shown on.</summary>
    /// <param name="office">The office.</param>
    /// <param name="characterIds">The people, at least one.</param>
    internal void AddClaimants(StateFunction office, IReadOnlyList<string> characterIds)
    {
        double? shown = CharactersWindow.ShownNumber(session.Editor);
        List<Claim> claims = new List<Claim>();
        foreach (string id in characterIds)
        {
            // Who is dead at the date shown gets no first year: a claim cannot begin after its claimant's death.
            Character person = session.Editor.Characters.Find(id)!;
            bool then = shown == null || ((person.Birth.Number ?? shown) <= shown && (person.Death.Number ?? double.PositiveInfinity) > shown);
            claims.Add(new Claim(StableIds.NewClaimId(), id, office.Id) { Start = then ? shown : null });
        }

        claimantsOpen = true;
        Run(new AddClaimsCommand(claims));
    }
}
