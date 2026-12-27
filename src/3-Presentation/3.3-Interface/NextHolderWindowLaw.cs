// NextHolderWindowLaw.cs (subset 3.3 Interface)
//
// WHAT: the part of the Next holder window ("partial class") with the choices:
// the law of succession (SuccessionLawBoxes.cs), and how long new people live
// and what they are called. Each change shows the new line of succession at once.
//
// THE LAW OF THE OFFICE (format 1.36): the boxes start on the law saved with the
// office. Another choice is only tried out, until "Save this law": a king may be
// chosen once against the law without changing the law.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The choices of the Next holder window (see the file header).</summary>
public sealed partial class NextHolderWindow
{
    private readonly ComboBox presetBox = new ComboBox { Width = 230 };
    private readonly TextBlock lawText = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Opacity = 0.8 };
    private readonly Button saveLawButton = new Button { Content = "Save this law" };
    private SuccessionLawBoxes lawBoxes = null!;  // made with the window's content, before anything reads it
    private string? lawOfficeId;     // the office whose law was last put in the boxes
    private SuccessionLaw? lawRead;  // that law

    /// <summary>The boxes of the law (for tests).</summary>
    internal SuccessionLawBoxes LawBoxes
    {
        get { return lawBoxes; }
    }

    // Puts the law of the office in the boxes when the office or its saved law is another one.
    // A law taken away leaves the boxes as they are.
    private void ReadLaw(StateFunction? office)
    {
        if (office != null && (office.Id != lawOfficeId || (office.Law != null && office.Law != lawRead)))
        {
            lawBoxes.Show(office.Law);
        }

        lawOfficeId = office?.Id;
        lawRead = office?.Law;
        saveLawButton.IsEnabled = office != null && office.Law != lawBoxes.Law;
        if (office == null)
        {
            lawText.Text = "";
        }
        else if (office.Law == null)
        {
            lawText.Text = "This office has no law of its own yet.";
        }
        else
        {
            lawText.Text = office.Law == lawBoxes.Law ? "This is the law of the office." : "Tried out. The law of the office: " + LawWords.Of(office.Law) + ".";
        }
    }

    // "Save this law": the refresh that follows the change says so.
    private void SaveLaw()
    {
        SetSuccessionLawCommand command = new SetSuccessionLawCommand(new[] { officeId }, lawBoxes.Law);
        CommandResult result = session.Editor.Execute(command);
        status(command.Name + ": " + (result.WasDone ? "done (Ctrl+Z to undo)." : result.RefusalReason));
    }

    private NewPeople NewPeopleChosen()
    {
        return new NewPeople(PresetChosen(), session.Names.Library, session.Names.PickedList);
    }

    private LineageSettings PresetChosen()
    {
        return session.Presets.Presets.Find(presetBox.SelectedItem as string)?.Settings ?? LineageSettings.Medieval;
    }

    private Control MakeLawArea()
    {
        ReadPresetNames();
        lawBoxes = new SuccessionLawBoxes(() => PresetChosen().Checked().MarriageAgeMin);
        lawBoxes.Changed += (sender, e) => OnLawChanged();
        presetBox.SelectionChanged += (sender, e) =>
        {
            lawBoxes.FollowRule();
            OnLawChanged();
        };
        saveLawButton.Click += (sender, e) => SaveLaw();
        ToolTip.SetTip(saveLawButton, "Keeps this law with the office. Succession risks judges its holders by it.");

        StackPanel area = new StackPanel { Spacing = 6 };
        area.Children.Add(lawBoxes);
        DockPanel saved = new DockPanel();
        DockPanel.SetDock(saveLawButton, Dock.Right);
        saved.Children.Add(saveLawButton);
        saved.Children.Add(lawText);
        area.Children.Add(saved);
        area.Children.Add(LineageNumbersPanel.Line("New people live like", presetBox,
            "The numbers of a preset of Generate families: how long people live, at what age they have children."));

        // Another list of names gives the new person shown another name at once.
        System.EventHandler namesChanged = (sender, e) => Refresh();
        session.Names.Changed += namesChanged;
        Closed += (sender, e) => session.Names.Changed -= namesChanged;
        area.Children.Add(new NameListChooser(session.Names) { Width = 430, HorizontalAlignment = HorizontalAlignment.Left });
        return area;
    }

    // The presets can be renamed or removed in Generate families while this window is open.
    private void ReadPresetNames()
    {
        IReadOnlyList<string> names = session.Presets.Presets.Names();
        if (presetBox.ItemsSource is IEnumerable<string> before && names.SequenceEqual(before))
        {
            return;
        }

        string? chosen = presetBox.SelectedItem as string;
        presetBox.ItemsSource = names;
        presetBox.SelectedItem = chosen != null && names.Contains(chosen) ? chosen : names.FirstOrDefault();
    }

    private void OnLawChanged()
    {
        line.SelectedItem = null;  // the first in line of the new law
        Refresh();
    }
}
