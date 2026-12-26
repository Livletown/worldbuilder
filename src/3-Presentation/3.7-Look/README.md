# 3.7 Look

**What it does.** Holds the look of the whole interface in one place: every colour (`Colours.axaml`), every icon (`Icons.axaml`), the shared styles of buttons, bars and cards (`Styles.axaml`), and the list of themes a user can choose (`UiThemes.cs`).

**What it may use / must not do.** May use: nothing of the app. The other subsets of set 3 use it. It must not hold colours of the MAP (provinces, legends): those belong to the user's data.

**Why it is built this way.** The project owner wants several themes (light, dark, a cartographer's table...) in which nothing looks out of place. That only works when no window chooses a colour or draws a symbol by itself. The rules, checked by `LookTests`:

- a colour of the interface is a name of `Colours.axaml`, used as `{DynamicResource CardBrush}` in .axaml files and `UiColours.Paint(control, property, UiColours.CardBrush)` in code;
- an icon is a `UiIcon` with a name of `Icons.axaml`; it takes the colour of the text around it. No symbol typed as text ("★", "×", "▶").

**To add a theme:** add a `ThemeVariant` and a line in `UiThemes.cs`, then a dictionary with that key in `Colours.axaml` giving every name again. Icons can be replaced the same way. A theme based on Light needs only the names it changes.
