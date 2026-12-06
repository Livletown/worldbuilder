# make-icons.py
#
# WHAT: makes the app icon files from the 1024 x 1024 picture
# (worldbuilder-icon-1024.png), all in this folder:
#   - worldbuilder.ico: Windows (the program file, the installer, the
#     window's corner), sizes 16 to 256 pixels in one file;
#   - worldbuilder.icns: macOS (the .app bundle), sizes 16 to 1024 pixels.
# USAGE: python3 packaging/icon/make-icons.py   (needs the Pillow library:
#   pip install pillow; it is a tool for this script only, not part of the app)
#
# WHY A PNG IN BETWEEN: the project owner drew the icon as an SVG
# (worldbuilder-icon.svg, 0.18.0). Pillow cannot read SVG, so the SVG was
# first drawn at 1024 x 1024 by a web browser (Chromium, through
# Playwright: open the .svg file, take a screenshot with a transparent
# background). To change the icon: replace the SVG, make the PNG again the
# same way, then run this script and commit the four files.

import os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, "worldbuilder-icon-1024.png")


def main():
    picture = Image.open(SOURCE).convert("RGBA")
    if picture.size != (1024, 1024):
        raise SystemExit("The picture must be 1024 x 1024 pixels, not %d x %d." % picture.size)

    # Windows: one .ico holds several sizes; Windows picks the nearest one.
    sizes = [(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)]
    picture.save(os.path.join(HERE, "worldbuilder.ico"), sizes=sizes)

    # macOS: Pillow writes every size an .icns file needs, from 16 to 1024.
    picture.save(os.path.join(HERE, "worldbuilder.icns"))
    print("Made worldbuilder.ico and worldbuilder.icns in " + HERE)


if __name__ == "__main__":
    main()
