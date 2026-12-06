// AttributeDialogStates.cs (subset 3.3 Interface)
//
// WHAT: the part of the attribute window ("partial class") for attributes
// of kind States (format 1.12): the list of kinds of link between states,
// one row each (a name, "drawn in the upper state's colour", Remove), and
// "Add a kind of link". The states themselves are made in the side panel
// and the States window (AttributeDraftStates.cs says why).
//
// WHY THE TICK BOX: the project owner's choice B2: each kind says whether
// a state linked this way is drawn in its upper state's colour (a substate
// usually is; a vassal may keep its own colour on the map).

using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The States part of the attribute window (see the file header).</summary>
public sealed partial class AttributeDialog
{
    // The kinds of link, rebuilt when one is added or removed.
    private void FillStatesArea()
    {
        kindArea.Children.Add(new TextBlock
        {
            Text = "States can lie inside other states, at any depth. Each link between two states has a kind that you create here, "
                + "for example Substate, Vassal or Tributary. States are made in the side panel (select provinces, type a new state's name) "
                + "and in the States window, opened from the side panel.",
            TextWrapping = TextWrapping.Wrap,
        });
        kindArea.Children.Add(new TextBlock { Text = "Kinds of link:", FontWeight = FontWeight.SemiBold });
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

    private Control MakeLinkKindRow(LinkKindDraft kind)
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        TextBox nameBox = new TextBox { Text = kind.Name, Width = 160, PlaceholderText = "Name, e.g. Vassal" };
        nameBox.TextChanged += (sender, e) => kind.Name = nameBox.Text ?? "";
        row.Children.Add(nameBox);
        CheckBox drawn = new CheckBox { Content = "Drawn in the upper state's colour", IsChecked = kind.DrawnInUpperColour };
        drawn.IsCheckedChanged += (sender, e) => kind.DrawnInUpperColour = drawn.IsChecked == true;
        ToolTip.SetTip(drawn, "Ticked: on the map modes above it, a state linked this way takes its upper state's colour (a substate). "
            + "Not ticked: it keeps its own colour (for example a vassal).");
        row.Children.Add(drawn);
        Button remove = new Button { Content = "Remove" };
        ToolTip.SetTip(remove, "States linked by this kind then lie under no state (Ctrl+Z after OK brings everything back).");
        remove.Click += (sender, e) =>
        {
            draft.LinkKinds.Remove(kind);
            kindArea.Children.Clear();
            FillStatesArea();
        };
        row.Children.Add(remove);
        return row;
    }
}
