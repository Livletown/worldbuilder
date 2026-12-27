// FunctionsWindowLaw.cs (subset 3.3 Interface)
//
// WHAT: the part of the Functions window ("partial class") that shows and
// changes the law of succession of an office (format 1.36), or of several
// selected ones at once (SuccessionLawWindow.cs).

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The law of succession in the Functions window (see the file header).</summary>
public sealed partial class FunctionsWindow
{
    // "[Succession law...] Eldest child, men first", under the fields of one office.
    private Control MakeLawLine(StateFunction office)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        Button change = new Button { Content = "Succession law..." };
        ToolTip.SetTip(change, "Who should come next in this office. Next holder starts from it, and Succession risks judges its holders by it.");
        change.Click += async (sender, e) => await SetLawAsync(new[] { office.Id });
        line.Children.Add(change);
        string none = office.HasNewerLaw ? "A law that only a newer version of the app knows. Another choice replaces it." : "None chosen yet";
        line.Children.Add(new TextBlock { Text = office.Law == null ? none : LawWords.Of(office.Law), VerticalAlignment = VerticalAlignment.Center });
        return line;
    }

    // Asks for the law and saves it; the window follows the change by itself.
    private async Task SetLawAsync(IReadOnlyList<string> ids)
    {
        (ICharacterCommand Command, CommandResult Result)? set = await SuccessionLawWindow.SetAsync(this, session, ids);
        if (set != null)
        {
            Report(set.Value.Command, set.Value.Result);
        }
    }
}
