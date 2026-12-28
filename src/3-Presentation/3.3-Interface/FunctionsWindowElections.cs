// FunctionsWindowElections.cs (subset 3.3 Interface)
//
// WHAT: another part of the FunctionsWindow class ("partial class"): the line that
// says whether an office is elected, with a button to its election in World >
// Elections...
//
// WHY HERE TOO: offices and elections are one subject for the user. From an office,
// its election is one click away, as the office is from its election.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The elections of an office in the Offices window (see the file header).</summary>
public sealed partial class FunctionsWindow
{
    // "[Elections...] Elected every 4 years", or "[Make it elected...] Not elected".
    private Control MakeElectionLine(StateFunction office)
    {
        string words = "Not elected";
        foreach (Society country in session.Editor.Societies.Societies)
        {
            if (new List<OfficeElection>(country.Elections).Find(one => one.OfficeId == office.Id) is OfficeElection election)
            {
                double years = election.Laws[^1].TermYears;
                words = "Elected every " + (years == 1 ? "year" : NumberField.Write(years) + " years");
                break;
            }
        }

        bool isElected = words != "Not elected";
        Button open = isElected ? new Button { Content = "Elections..." } : new Button { Content = "Make it elected..." };
        open.Name = "OfficeElections";
        ToolTip.SetTip(open, isElected ? "Opens its election in World > Elections" : "Adds an election for this office in World > Elections");
        open.Click += (sender, e) => ElectionsWindow.Open(ToolWindows.MainOf(this), session, status).ShowOffice(office.Id);
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        line.Children.Add(open);
        line.Children.Add(new TextBlock { Text = words, VerticalAlignment = VerticalAlignment.Center });
        return line;
    }
}
