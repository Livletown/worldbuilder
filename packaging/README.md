# Packaging

**What it does.** Turns the compiled app into files friends can download and
install: a Windows installer (plus a portable zip) and a macOS app for Apple
Silicon and for Intel Macs.

**Who runs it.** GitHub Actions (`.github/workflows/release.yml`) runs these
scripts on its Windows and macOS build machines. They can also be run by hand
on those systems.

**Why the apps are unsigned.** Signing costs money (Apple: 99 USD per year).
Unsigned apps work, but each friend clicks through one warning the first
time; see `docs/INSTALL.md`.

- `windows/make-windows.ps1` and `windows/Worldbuilder.iss`: Windows installer (Inno Setup) and zip.
- `macos/make-macos.sh` and `macos/Info.plist`: macOS `.app`, zipped.
- `fonts/`: the lettering of the Cartography layer, put inside the app when it is built. IM Fell English and UnifrakturMaguntia, both under the free SIL Open Font License (texts beside them).
