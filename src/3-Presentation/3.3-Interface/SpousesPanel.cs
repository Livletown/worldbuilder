// SpousesPanel.cs (subset 3.3 Interface)
//
// WHAT: the part "Spouses" of the window "Generate people", shared by its three
// starts (the project owner's wish: everyone, not only rulers, may marry somebody
// who belongs to a dynasty):
//   - how many husbands and wives come from a dynasty (%);
//   - which dynasties: any, only the map's, only new ones, or those picked;
//   - whether unmarried people of the map are married first;
//   - whether the children of a queen stay in her dynasty (otherwise they follow the rule of
//     the dynasties, like everybody's: the project owner's decision). Only for a throne: the heads
//     of the houses are men, and elsewhere nobody rules.
// The rules: SpouseChoices.cs (subset 1.10).
//
// THE BOX ABOUT THE PEOPLE OF THE MAP IS HIDDEN for descendants and for families married at random: their
// part "Marriages" already says, dynasty by dynasty, whom of the map to marry.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Chooses where husbands and wives come from (see the file header).</summary>
internal sealed class SpousesPanel : StackPanel
{
    private static readonly string[] SourceWords = { "Any, sometimes a new one", "Dynasties of the map only", "New dynasties only", "The dynasties I choose" };

    private readonly EditingSession session;
    private readonly Window window;
    private readonly TextBox percentBox = new TextBox { PlaceholderText = "Spouses from a dynasty (%)", Width = 70 };
    private readonly ComboBox sourceBox = new ComboBox { Width = 250, ItemsSource = SourceWords };
    private readonly CheckBox marryBox = new CheckBox { Content = "Marry unmarried people of the map first" };
    private readonly CheckBox stayBox = new CheckBox { Content = "Children of a queen stay in her dynasty" };
    private readonly Control stayLine;
    private readonly Control marryLine;
    private readonly StackPanel chosenPart = new StackPanel { Spacing = 6 };
    private readonly TextBlock chosenText = new TextBlock { TextWrapping = TextWrapping.Wrap };
    private List<string> chosen = new List<string>();

    /// <summary>Creates the panel.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="window">The window it is shown in.</param>
    /// <param name="choices">The choices shown at first.</param>
    public SpousesPanel(EditingSession session, Window window, SpouseChoices choices)
    {
        this.session = session;
        this.window = window;
        Spacing = 6;
        Button choose = new Button { Content = "Choose dynasties..." };
        choose.Click += async (sender, e) => await ChooseAsync();
        chosenPart.Children.Add(choose);
        chosenPart.Children.Add(chosenText);
        marryLine = InfoButton.Beside(marryBox,
            "Someone never married, of another dynasty, of a fitting age and not a close relative. They stay as they are: only the marriage is added. When nobody fits, a new person is made.");
        Children.Add(LineageNumbersPanel.Line("Spouses from a dynasty (%)", percentBox,
            "Of the husbands and wives made, how many belong to a dynasty. 0: none of them. 100: all."));
        Children.Add(LineageNumbersPanel.Line("Which dynasties", sourceBox,
            "Any: those that have somebody alive that year, on the map or made here, and now and then a new one; the same few houses come back. A dynasty of the map gets a new member whose parents are not known."));
        Children.Add(chosenPart);
        Children.Add(marryLine);
        stayLine = InfoButton.Beside(stayBox,
            "Not ticked: children follow the rule of their parents' dynasties, like everybody's. By the usual rule, the father's, the children of a ruling queen belong to her husband's dynasty, "
            + "and it takes the throne after her. Ticked: the children of whoever rules stay in the ruler's dynasty.");
        Children.Add(stayLine);

        percentBox.Text = choices.Percent.ToString(CultureInfo.InvariantCulture);
        sourceBox.SelectedIndex = (int)choices.Source;
        chosen = new List<string>(choices.DynastyIds);
        marryBox.IsChecked = choices.MarryPeopleOfTheMap;
        stayBox.IsChecked = choices.ChildrenStayWithHeads;
        sourceBox.SelectionChanged += (sender, e) => Follow();
        Follow();
    }

    /// <summary>Raised when dynasties were chosen in the other window (the boxes tell of themselves).</summary>
    public event EventHandler? Changed;

    /// <summary>Shows or hides the box about the people of the map (see the file header).</summary>
    /// <param name="shown">True to show it.</param>
    public void OfferPeopleOfTheMap(bool shown)
    {
        marryLine.IsVisible = shown;
    }

    /// <summary>Shows or hides the box about the children of a queen: it only matters for a throne.</summary>
    /// <param name="shown">True to show it.</param>
    public void OfferChildrenOfQueens(bool shown)
    {
        stayLine.IsVisible = shown;
    }

    /// <summary>The box about the children of a queen (for tests).</summary>
    internal CheckBox StayBox
    {
        get { return stayBox; }
    }

    /// <summary>Reads the choices.</summary>
    /// <param name="problem">Why they cannot be used, or null.</param>
    /// <returns>The choices, or null with a problem.</returns>
    public SpouseChoices? Read(out string? problem)
    {
        problem = null;
        if (!int.TryParse((percentBox.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int percent) || percent < 0 || percent > 100)
        {
            problem = "Spouses from a dynasty must be a whole number from 0 to 100.";
            return null;
        }

        return new SpouseChoices
        {
            Percent = percent,
            Source = (SpouseSource)Math.Max(0, sourceBox.SelectedIndex),
            DynastyIds = new List<string>(chosen),
            MarryPeopleOfTheMap = marryBox.IsChecked == true,
            ChildrenStayWithHeads = stayBox.IsChecked == true,
        };
    }

    /// <summary>Reads the names of the dynasties chosen again; those no longer on the map are taken out.</summary>
    public void Follow()
    {
        CharacterBook book = session.Editor.Characters;
        chosen.RemoveAll(id => book.FindLineage(id) == null);
        chosenPart.IsVisible = sourceBox.SelectedIndex == (int)SpouseSource.Chosen;
        chosenText.Text = chosen.Count == 0
            ? "None yet: nobody gets a dynasty."
            : string.Join(", ", chosen.Select(id => book.FindLineage(id)!.FullName));
    }

    /// <summary>Takes these dynasties, as the button does after the choice.</summary>
    /// <param name="ids">Their IDs; nothing changes when there are none.</param>
    internal void Choose(IReadOnlyList<string> ids)
    {
        if (ids.Count > 0)
        {
            chosen = new List<string>(ids);
            Follow();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task ChooseAsync()
    {
        Choose(await CharacterChooserWindow.ChooseSeveralAsync(window, "Which dynasties do they come from?", LineageList.MakeSeveralChooser(session)));
    }
}
