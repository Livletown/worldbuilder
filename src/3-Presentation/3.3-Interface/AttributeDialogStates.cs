// AttributeDialogStates.cs (subset 3.3 Interface)
//
// WHAT: the part of the attribute window ("partial class") for attributes
// of kind States (format 1.12): the list of kinds of link between states,
// two rows each (a name and Remove; the colour and the name on the map),
// and "Add a kind of link". The states themselves are made in the side panel
// and the States window (AttributeDraftStates.cs says why).
//
// WHY THE LOOK IS CHOSEN HERE: the project owner's choice B2: each kind says
// whether a state linked this way is drawn in its upper state's colour (a
// substate usually is; a vassal may keep its own colour on the map). Since
// format 1.33 there are four ways to colour it, and its name can be written
// in italic with its overlord in brackets (LinkKind.cs in subset 1.3).

using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The States part of the attribute window (see the file header).</summary>
public sealed partial class AttributeDialog
{
    // The four ways to colour a lower state, in the order of LinkColouring.
    private static readonly string[] ColouringNames =
    {
        "Overlord's colour", "Own colour", "Own colour, striped with the overlord's", "Shade of the overlord's colour",
    };

    // The kinds of link, rebuilt when one is added or removed.
    private void FillStatesArea()
    {
        kindArea.Children.Add(InfoButton.Line("States inside states", "States can lie inside other states, at any depth. Each link between two states has a kind that you create here, "
            + "for example Substate, Vassal or Tributary. States are made in the Selection tab (select provinces, type a new state's name) "
            + "and in the States window, under World."));
        kindArea.Children.Add(new TextBlock { Text = "Kinds of link", FontWeight = FontWeight.SemiBold });
        foreach (LinkKindDraft kind in draft.LinkKinds)
        {
            kindArea.Children.Add(MakeLinkKindRow(kind));
        }

        Button add = new Button { Content = "Add a kind of link" };
        add.Click += (sender, e) =>
        {
            draft.AddLinkKind();
            kindArea.Children.Clear();
            FillStatesArea();
        };
        kindArea.Children.Add(add);
    }

    // Two lines: "[name] [Remove]", then how such a state looks on the map.
    private Control MakeLinkKindRow(LinkKindDraft kind)
    {
        StackPanel naming = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        TextBox nameBox = new TextBox { Text = kind.Name, Width = 160, PlaceholderText = "Name, e.g. Vassal" };
        nameBox.TextChanged += (sender, e) => kind.Name = nameBox.Text ?? "";
        naming.Children.Add(nameBox);
        Button remove = new Button { Content = "Remove" };
        ToolTip.SetTip(remove, "States linked by this kind then lie under no state (Ctrl+Z after OK brings everything back).");
        remove.Click += (sender, e) =>
        {
            draft.LinkKinds.Remove(kind);
            kindArea.Children.Clear();
            FillStatesArea();
        };
        naming.Children.Add(remove);

        StackPanel both = new StackPanel { Spacing = 4, Margin = new Avalonia.Thickness(0, 0, 0, 8) };
        both.Children.Add(naming);
        both.Children.Add(MakeLinkLookRow(kind));
        return both;
    }

    private static Control MakeLinkLookRow(LinkKindDraft kind)
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        ComboBox colours = new ComboBox { ItemsSource = ColouringNames, SelectedIndex = (int)kind.Colouring, Width = 300 };
        colours.SelectionChanged += (sender, e) =>
        {
            if (colours.SelectedIndex >= 0)
            {
                kind.Colouring = (LinkColouring)colours.SelectedIndex;
            }
        };
        ToolTip.SetTip(colours, "The colour of a state linked this way, on the map of its overlord's level (\"top states\").");
        row.Children.Add(colours);
        CheckBox named = new CheckBox { Content = "Overlord in its name", IsChecked = kind.NamedWithUpper };
        named.IsCheckedChanged += (sender, e) => kind.NamedWithUpper = named.IsChecked == true;
        ToolTip.SetTip(named, "Its name on the map is in italic, with its overlord in small letters under it: (France) under Burgundy.");
        row.Children.Add(named);
        return row;
    }
}
