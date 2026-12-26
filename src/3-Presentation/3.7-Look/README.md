# 3.7 Look

**What it does.** Holds the look of the whole interface in one place: every colour (`Colours.axaml`), every icon (`Icons.axaml`), the shared styles of buttons, bars and cards (`Styles.axaml`), and the list of themes a user can choose (`UiThemes.cs`).

**The two looks.** "Sober" (light, dark or like the computer): flat colours and line icons. "Cartographer", the one of a new computer: sheets of parchment on a wooden table. `CartographerColours.axaml` holds its colours, sizes and fonts, `CartographerIcons.axaml` its icons in ink and watercolour (`InkIcon.cs`), `CartographerControls.cs` lends Avalonia's own controls a parchment palette, `MapFrame.cs` draws the scale border round the map.

**What it may use / must not do.** May use: nothing of the app. The other subsets of set 3 use it. It must not hold colours of the MAP (provinces, legends): those belong to the user's data.

**Why it is built this way.** The project owner wants several themes (light, dark, a cartographer's table...) in which nothing looks out of place. That only works when no window chooses a colour or draws a symbol by itself. The rules, checked by `LookTests`:

- a colour of the interface is a name of `Colours.axaml`, used as `{DynamicResource CardBrush}` in .axaml files and `UiColours.Paint(control, property, UiColours.CardBrush)` in code;
- an icon is a `UiIcon` with a name of `Icons.axaml`; it takes the colour of the text around it. No symbol typed as text ("★", "×", "▶").

**To add a theme:** add a `ThemeVariant` and a line in `UiThemes.cs`, then a dictionary with that key giving the names of `Colours.axaml` again. A theme based on Light needs only the names it changes. `CartographerThemeTests` opens every menu, tool and small window and refuses cold colours. It does not open the large windows (States, Characters, trees...): look at them yourself in this theme.

**A new icon** is drawn twice, under the same name: a line in `Icons.axaml`, an ink drawing in `CartographerIcons.axaml` (a test checks it).
