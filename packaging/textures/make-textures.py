# make-textures.py
#
# WHAT: draws the two pictures of the "Cartographer" theme, in this folder:
#   - parchment.jpg: the sheets the interface is written on;
#   - wood.jpg: the table the sheets lie on.
# Each is a tile: put side by side with itself, no seam shows.
# USAGE: python3 packaging/textures/make-textures.py   (needs the libraries
#   numpy and Pillow: pip install numpy pillow; tools for this script only,
#   not part of the app). The same numbers always give the same pictures.
#
# WHY MADE BY A SCRIPT: a photograph has an owner, a licence and a seam at
# its edges. These pictures are ours, and the numbers below can be tuned.
#
# HOW: "smooth noise" is random grey dots, blurred. The blur is done with a
# Fourier transform, which treats the picture as if it went round and round:
# that is why the left edge continues the right one.

import os
import numpy
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))


def smooth_noise(random, height, width, size_y, size_x):
    """Random stains about size_y pixels high and size_x wide, average 0, spread 1."""
    dots = random.standard_normal((height, width))
    down = numpy.fft.fftfreq(height)[:, None] * size_y
    across = numpy.fft.fftfreq(width)[None, :] * size_x
    blur = numpy.exp(-2 * numpy.pi ** 2 * (down ** 2 + across ** 2) / 4)
    stains = numpy.fft.ifft2(numpy.fft.fft2(dots) * blur).real
    return (stains - stains.mean()) / stains.std()


def save(name, picture, quality):
    picture = numpy.clip(picture, 0, 255).astype(numpy.uint8)
    Image.fromarray(picture).save(os.path.join(HERE, name), quality=quality, subsampling=0)


def make_parchment():
    """Pale animal skin: large faint stains, small mottling, fine fibres. Kept faint: people read text on it."""
    random = numpy.random.default_rng(1492)
    size = 1024  # a smaller tile shows: the eye finds the same stain again and again
    light = 1.8 * smooth_noise(random, size, size, 170, 170)
    light += 1.5 * smooth_noise(random, size, size, 34, 34)
    light += 0.8 * smooth_noise(random, size, size, 3, 14)
    light += 0.9 * smooth_noise(random, size, size, 1.5, 1.5)
    colour = numpy.array([240.0, 226.0, 194.0])
    # A darker place is also a warmer one: blue goes down faster than red.
    strength = numpy.array([1.0, 1.35, 1.9])
    save("parchment.jpg", colour + light[:, :, None] * strength, 88)


def make_wood():
    """A walnut table: four long boards, each with its own shade and grain, dark joints between them."""
    random = numpy.random.default_rng(1507)
    height, width, boards = 512, 1024, 4
    board_height = height // boards
    picture = numpy.zeros((height, width, 3))
    colour = numpy.array([82.0, 52.0, 32.0])
    for board in range(boards):
        # The grain: rings of the tree cut lengthwise, that is waves across the board, bent by smooth noise.
        bend = smooth_noise(random, height, width, 90, 700)[:board_height]
        fibres = smooth_noise(random, height, width, 1.6, 120)[:board_height]
        pores = smooth_noise(random, height, width, 1.2, 22)[:board_height]
        rows = numpy.arange(board_height)[:, None]
        rings = numpy.sin(rows / 6.5 + 5.5 * bend + board * 2.0)
        light = 3.2 * rings + 4.2 * fibres + 2.4 * pores + 3.5 * bend
        light += random.uniform(-5, 5)
        # The joint: a dark line, and an edge that catches a little light under it.
        light[0:2] -= 30
        light[2:4] += 7
        light[-2:] -= 14
        top = board * board_height
        picture[top:top + board_height] = colour + light[:, :, None] * numpy.array([1.0, 0.72, 0.5])
    save("wood.jpg", picture, 88)


if __name__ == "__main__":
    make_parchment()
    make_wood()
