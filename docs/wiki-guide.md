# How to keep the wiki right

The wiki is in `docs/wiki`. GitHub shows it, and the build puts it inside the app (**Help > Wiki**). One text serves both.

## When a feature changes

1. Change its page, and the table of `docs/wiki/8-app/commands.md` when a menu entry changes.
2. A new page: add it to the list in `docs/wiki/README.md`. That list is the order of the pages in the app.
3. Take the pictures again when the window changed (below).
4. Run the tests of the folder `tests/Presentation.Tests/WikiTests`. They fail when:
   - a name in bold is not in the app, or a button or menu entry of the app is not in the wiki;
   - a key is not the usual key of a command;
   - a link or a picture leads nowhere, or a page is not in the list;
   - a page uses a mark that the app does not read.

## What is new in each version

`docs/wiki/8-app/whats-new.md` is also shown by the app before an update. For each new version, a title `## 0.98.0` at the top, then one line `- ...` for each change that a user can notice, in one sentence. No bold, link or key in these lines: the app shows them as they are, and a name may change later. A test fails when the current version has no lines.

## How to write

- For someone who does not program. Short sentences, one idea each.
- First what it does, then how. Steps as a numbered list, choices as a table.
- **Bold** only for a name written on the screen, exactly as there. The test finds invented names, not a real name put in the wrong window: look at the app.
- `<kbd>Ctrl+S</kbd>` for the usual keys of a command: the app shows the reader's own keys instead. Other keys (Esc, Shift + click) are ordinary words.
- One paragraph is one line. The marks known by the app are listed at the top of `src/3-Presentation/3.8-Wiki/WikiReader.cs`.

## How to take the pictures again

```
dotnet build
tests/Presentation.Tests/bin/Debug/net10.0/Worldbuilder.Presentation.Tests -class "*WikiPictures"
cp artifacts/wiki-pictures/*.jpg docs/wiki/pictures/
```

The pictures show the real windows on an invented world (`ExampleWorld.cs`, subset 1.16; also File > Demo map).
