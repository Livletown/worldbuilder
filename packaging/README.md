# Packaging

**What it does.** Turns the compiled app into files friends can download and
install: a Windows installer (plus a portable zip) and a macOS app for Apple
Silicon and for Intel Macs. The Mac app is made only for some versions: see `docs/mac-later.md`.

**Who runs it.** GitHub Actions (`.github/workflows/release.yml`) runs these
scripts on its build machines. They can also be run by hand
on Windows and on a Mac.

**Why the apps are unsigned.** Signing costs money (Apple: 99 USD per year).
Unsigned apps work, but each friend clicks through one warning the first
time; see `docs/INSTALL.md`.

- `windows/make-windows.ps1` and `windows/Worldbuilder.iss`: Windows installer (Inno Setup), the light one with which the app updates itself, and zip.
- `windows/test-update.ps1`: installs the app on a test machine, updates it and checks the result. Run by `.github/workflows/installer.yml` when the packaging changes.
- `macos/make-macos.sh` and `macos/Info.plist`: macOS `.app`, zipped.
- `fonts/`: letters put inside the app when it is built, all under the free SIL Open Font License (texts beside them). Alegreya: the interface in the "Cartographer" theme. IM Fell English: its titles, and the Cartography layer. UnifrakturMaguntia: the Cartography layer.
- `textures/`: the parchment and the wood of the same theme. Made by the project's own program, `make-textures.py` (Python with numpy and Pillow), so there is no foreign licence; run it again to change them.
