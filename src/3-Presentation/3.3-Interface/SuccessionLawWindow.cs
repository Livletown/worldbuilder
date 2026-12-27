// SuccessionLawWindow.cs (subset 3.3 Interface)
//
// WHAT: the small window that asks for a law of succession (format 1.36):
//   - for one or several offices ("Succession law..." in the Offices window and
//     in Succession risks): the law is saved with them, in one undo step, or
//     taken away by "No law of its own";
//   - for the offices without one (Succession risks, "Change..."): the law is
//     only used by that window.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Asks for a law of succession (see the file header).</summary>
internal sealed class SuccessionLawWindow : Window
{
    // The answer. Law is null for "No law of its own".
    private sealed record Answer(SuccessionLaw? Law);

    private SuccessionLawWindow(string about, SuccessionLaw? law, bool mayHaveNone)
    {
        Title = "Succession law";
        Width = 520;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Boxes = new SuccessionLawBoxes(() => LineageSettings.Medieval.Checked().MarriageAgeMin);
        Boxes.Show(law);

        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 10 };
        content.Children.Add(new TextBlock { Text = about, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        content.Children.Add(Boxes);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        if (mayHaveNone)
        {
            Button none = new Button { Content = "No law of its own" };
            ToolTip.SetTip(none, "Succession risks then judges it by the law for the offices without one.");
            none.Click += (sender, e) => Close(new Answer(null));
            buttons.Children.Add(none);
        }

        Button save = new Button { Content = "OK", IsDefault = true };
        save.Click += (sender, e) => Close(new Answer(Boxes.Law));
        buttons.Children.Add(save);
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close();
        buttons.Children.Add(cancel);
        content.Children.Add(buttons);
        Content = content;
    }

    /// <summary>The boxes (for tests).</summary>
    internal SuccessionLawBoxes Boxes { get; }

    /// <summary>Asks for the law of some offices, and saves it with them.</summary>
    /// <param name="owner">The window it is asked from.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="officeIds">The offices; the boxes start on the law of the first one.</param>
    /// <returns>The command and how it went, or null when cancelled or when the first office is gone.</returns>
    public static async Task<(ICharacterCommand Command, CommandResult Result)?> SetAsync(Window owner, EditingSession session, IReadOnlyList<string> officeIds)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(officeIds);
        StateFunction? office = officeIds.Count == 0 ? null : session.Editor.Characters.FindFunction(officeIds[0]);
        if (office == null)
        {
            return null;
        }

        string about = officeIds.Count == 1 ? office.ShownName : officeIds.Count + " offices";
        SuccessionLawWindow window = new SuccessionLawWindow(about, office.Law, mayHaveNone: true);
        Answer? answer = await ToolWindows.AskAsync<Answer?>(window, owner);
        if (answer == null)
        {
            return null;
        }

        SetSuccessionLawCommand command = new SetSuccessionLawCommand(officeIds, answer.Law);
        return (command, session.Editor.Execute(command));
    }

    /// <summary>Asks for a law and saves nothing.</summary>
    /// <param name="owner">The window it is asked from.</param>
    /// <param name="about">What the law is for.</param>
    /// <param name="law">The law at first.</param>
    /// <returns>The law, or null when cancelled.</returns>
    public static async Task<SuccessionLaw?> AskAsync(Window owner, string about, SuccessionLaw law)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Answer? answer = await ToolWindows.AskAsync<Answer?>(new SuccessionLawWindow(about, law, mayHaveNone: false), owner);
        return answer?.Law;
    }
}
