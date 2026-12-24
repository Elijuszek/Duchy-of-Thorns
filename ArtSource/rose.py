"""The shape of the rose of the Duchy. Everything that shows a rose gets its petals from here.

It is only the shape, because each picture draws it in its own way: build_icons.rose() renders petals with bright rims,
build_characters.py makes a few coloured faces of them for a weapon, and build_loading_art.py paints them on a banner.
"""
import math

# From the outside to the heart: how many petals, where they start and how long and wide they are, how high they are at
# the stem and at the lip, and how far the lip bends outwards.
RINGS = ((5, 0.50, 0.50, 0.50, 0.00, 0.30, 0.55), (5, 0.32, 0.46, 0.42, 0.14, 0.50, 0.42),
         (4, 0.17, 0.38, 0.34, 0.30, 0.68, 0.26), (3, 0.06, 0.24, 0.24, 0.46, 0.82, 0.10))


def petal(turn, start, long, wide, low, high, curl):
    """A petal that stands in a ring around the heart: it rises from the middle and bends outwards at its lip."""
    def where(u, v):
        side = (u - 0.5) * 2
        out = start + long * v * (1 - 0.16 * side * side)
        way = side * wide * math.sin(math.pi * (0.20 + 0.42 * v)) / max(out, 0.12)
        up = low + (high - low) * math.sin(min(v * 1.25, 1) * math.pi / 2) - curl * max(v - 0.72, 0) ** 2 * 9
        # One side lies over the next petal, the other under the one before.
        return out * math.cos(turn + way), out * math.sin(turn + way), up + 0.05 * side + 0.03 * side * side
    return where


def petals():
    """The ring of every petal, counted from the outside, and its shape: where(u, v) is a point, u from side to side and v
    from the stem to the lip. The rose has a radius of 1 and looks along +z."""
    return [(ring, petal(k * math.tau / count + ring * 0.68 + 0.3, *shape))
            for ring, (count, *shape) in enumerate(RINGS) for k in range(count)]
