"""The Hub: the sugar island where every run starts, the characters who live there and the icons of what they sell.

Used by build.py. The shape of the island, its obstacles and where things go end up in assets/isle.json.
"""
import math

from mathutils import Vector

from kit import Part

ISLE = {"points": [], "walls": [], "spots": {}}
SWEETS = ("candyred", "candyblue", "lime", "sun", "lilac", "mint")


def star(tips, outer, inner):
    points = []
    for i in range(tips * 2):
        a, r = math.pi / 2 + i * math.pi / tips, outer if i % 2 == 0 else inner
        points.append((math.cos(a) * r, math.sin(a) * r))
    return points


def token():
    """Worth much more than a coin: a purple arcade token with a star."""
    part = Part((0, 0, 0.7))
    part.lathe([(0, -0.08), (0.46, -0.08), (0.52, -0.12), (0.66, -0.12), (0.7, 0), (0.66, 0.12), (0.52, 0.12), (0.46, 0.08), (0, 0.08)],
               "token", at=(0, 0, 0.7), turn=(90, 0, 0), segments=32, wave=lambda a, z: 1.06 if math.sin(a * 8) > 0 else 1)
    part.outline(star(5, 0.36, 0.17), 0.28, "goldlight", at=(0, 0, 0.7), bevel=0.02, smooth=False, gradient=False)
    return {"body": part}


# ---------------------------------------------------------------- characters

def eldercandy():
    """A sweet old lady: a wrapped candy with glasses, a bun, a shawl and a cane."""
    body = Part((0, 0, 0.2))
    body.ball((0, 0, 1.55), (1.15, 1.05, 1.1), "candyred", segments=28, rings=18)
    # Swirls from top to bottom, like on a mint.
    for i in range(6):
        path = []
        for n in range(9):
            t, b = math.radians(-75 + n * 18.75), i * math.pi / 3 + n * 0.16
            path.append((math.cos(b) * math.cos(t) * 1.15, math.sin(b) * math.cos(t) * 1.05, 1.55 + math.sin(t) * 1.1))
        body.tube(path, [0.05, 0.1, 0.14, 0.16, 0.17, 0.16, 0.14, 0.1, 0.05], "sugar", segments=8)
    for side in (-1, 1):
        # The two ends of the wrapper, gathered and open like a fan.
        body.lathe([(0.3, 0), (0.2, 0.16), (0.34, 0.34), (0.78, 0.86), (0.84, 0.9), (0.5, 0.7), (0, 0.5)], "icing2", at=(side * 0.98, 0.05, 1.6),
                   turn=(0, side * 90, 0), segments=28, wave=lambda a, z: 1 + (0.13 * math.sin(a * 9) if z > 0.5 else 0))
        body.ball((side * 0.6, -0.84, 1.25), (0.17, 0.08, 0.12), "cheek", turn=(0, 0, side * 30), segments=12, rings=8)
        body.ball((side * 0.42, -0.25, 0.22), (0.3, 0.4, 0.22), "hair", segments=14, rings=8)
    # Shawl with a brooch.
    body.lathe([(1.02, 0.5), (1.24, 0.6), (1.27, 0.86), (1.16, 1.0)], "lilac", segments=34, scale=(1, 0.94, 1),
               wave=lambda a, z: 1 + 0.03 * math.sin(a * 12))
    body.ball((0, -1.2, 0.84), (0.17, 0.1, 0.17), "gold", segments=14, rings=8)
    # Hair, parted in the middle, with a bun and a hairpin.
    for side in (-1, 1):
        body.ball((side * 0.42, 0.02, 2.36), (0.62, 0.72, 0.4), "silver", turn=(0, side * 22, 0), segments=18, rings=10)
    body.ball((0, 0.22, 2.95), (0.46, 0.46, 0.4), "silver", segments=18, rings=10)
    body.lathe([(0.3, 0), (0.36, 0.06), (0.3, 0.12)], "lilac", at=(0, 0.2, 2.62), segments=18)
    body.tube([(-0.65, 0.1, 3.12), (0.65, 0.3, 2.86)], 0.05, "gold", segments=8)
    body.ball((-0.68, 0.1, 3.13), 0.11, "candyblue", segments=10, rings=8)
    # A small kind mouth.
    body.tube([(-0.16, -1.04, 1.18), (0, -1.08, 1.11), (0.16, -1.04, 1.18)], 0.035, "ink", segments=6)
    eyes = Part((0, -0.95, 1.65)).eyes(0.37, -0.97, 1.62, 0.16)
    for side in (-1, 1):
        eyes.lathe([(0.27, 0), (0.33, 0.03), (0.33, 0.07), (0.27, 0.09)], "gold", at=(side * 0.38, -0.99, 1.6), turn=(82, 0, side * 14), segments=22)
        eyes.tube([(side * 0.16, -0.99, 2.0), (side * 0.38, -0.98, 2.1), (side * 0.6, -0.86, 2.02)], [0.04, 0.07, 0.04], "silver", segments=8)
    eyes.tube([(-0.1, -1.1, 1.64), (0.1, -1.1, 1.64)], 0.03, "gold", segments=6)
    cane = Part((1.45, -0.6, 0.9))
    cane.tube([(1.55, -0.72, 0.0), (1.55, -0.72, 0.6), (1.55, -0.72, 1.2), (1.55, -0.72, 1.75), (1.5, -0.8, 2.02), (1.36, -0.96, 2.1),
               (1.2, -1.12, 1.98), (1.16, -1.16, 1.78)], 0.1, "sugar", segments=10)
    for z in (0.2, 0.55, 0.9, 1.25, 1.6):
        cane.lathe([(0.1, -0.08), (0.115, -0.07), (0.115, 0.07), (0.1, 0.08)], "candyred", at=(1.55, -0.72, z), turn=(22, 0, 0), segments=12)
    cane.ball((1.5, -0.74, 1.02), (0.24, 0.24, 0.22), "icing2", segments=12, rings=8)
    return {"body": body, "eyes": eyes, "cane": cane}


PIPS = {1: ((0, 0),), 2: ((-1, -1), (1, 1)), 3: ((-1, -1), (0, 0), (1, 1)), 4: ((-1, -1), (1, 1), (-1, 1), (1, -1)),
        5: ((-1, -1), (1, 1), (-1, 1), (1, -1), (0, 0)), 6: ((-1, -1), (-1, 0), (-1, 1), (1, -1), (1, 0), (1, 1))}


class Die:
    """One die, with a way to place things on its faces."""

    def __init__(self, x, y, size, color, pips, top, sides, turn):
        self.x, self.y, self.half, self.z, self.turn = x, y, size / 2, size / 2 + 0.3, turn
        self.part = part = Part((x, y, 0))
        part.box((x, y, self.z), (size, size, size), color, turn=(0, 0, turn), bevel=size * 0.14, smooth=True)
        r, gap = size * 0.085, size * 0.26
        for u, v in PIPS[top]:
            part.ball(self.at(u * gap, v * gap, self.half), (r, r, r * 0.4), pips, segments=12, rings=6)
        for side, number in zip((-1, 1), sides):
            for u, v in PIPS[number]:
                part.ball(self.at(side * self.half, u * gap, v * gap), (r * 0.4, r, r), pips, turn=(0, 0, turn), segments=12, rings=6)
            part.ball((*self.at(side * size * 0.27, -0.1, 0)[:2], 0.17), (size * 0.15, size * 0.21, 0.19), "ink", segments=12, rings=8)

    def at(self, dx, dy, dz):
        c, s = math.cos(math.radians(self.turn)), math.sin(math.radians(self.turn))
        return self.x + c * dx - s * dy, self.y + s * dx + c * dy, self.z + dz

    def face(self, dx, dz, out=0.0):
        """A point on the front, sticking out a little."""
        return self.at(dx, -self.half - out, dz)


def dice():
    """Three dice that have been rolled once too often."""
    # Big red one: eyes of different sizes, tongue out.
    red = Die(-1.5, 0.1, 1.7, "candyred", "sugar", 6, (3, 2), 10)
    for dx, dz, s, gaze in ((-0.34, 0.24, 0.3, 0.08), (0.36, 0.3, 0.2, -0.05)):
        red.part.ball(red.face(dx, dz), (s, s * 0.35, s), "white", segments=16, rings=10)
        red.part.ball(red.face(dx + gaze, dz - gaze, s * 0.3), (s * 0.36, s * 0.16, s * 0.36), "ink", segments=10, rings=8)
    red.part.ball(red.face(0.02, -0.36), (0.46, 0.1, 0.2), "ink", segments=16, rings=10)
    red.part.ball(red.face(0.14, -0.52, 0.1), (0.17, 0.1, 0.27), "tongue", segments=12, rings=8)
    # Blue one: a huge grin and spinning eyes.
    blue = Die(0.65, -0.35, 1.45, "candyblue", "sugar", 5, (4, 6), -8)
    for dx, dz in ((-0.32, 0.22), (0.32, 0.26)):
        blue.part.ball(blue.face(dx, dz), (0.25, 0.09, 0.25), "white", segments=16, rings=10)
        for r in (0.19, 0.1):
            blue.part.lathe([(r - 0.03, 0), (r, 0.025), (r + 0.03, 0)], "ink", at=blue.face(dx, dz, 0.08), turn=(90, 0, -8), segments=16)
    blue.part.ball(blue.face(0, -0.26), (0.5, 0.09, 0.21), "ink", segments=18, rings=10)
    for i in range(5):
        blue.part.box(blue.face(-0.32 + i * 0.16, -0.19, 0.07), (0.13, 0.08, 0.15), "fang", turn=(0, 0, -8), bevel=0.02)
    # Little yellow one: one wild eye, the other squeezed shut.
    gold = Die(2.15, 0.3, 1.15, "sun", "ink", 3, (2, 5), 14)
    gold.part.ball(gold.face(-0.18, 0.12), (0.28, 0.1, 0.3), "white", segments=16, rings=10)
    gold.part.ball(gold.face(-0.1, 0.2, 0.09), (0.09, 0.05, 0.09), "ink", segments=10, rings=8)
    gold.part.tube([gold.face(dx, dz, 0.02) for dx, dz in ((0.16, 0.24), (0.34, 0.15), (0.16, 0.06))], 0.035, "ink", segments=6)
    gold.part.tube([gold.face(-0.28 + i * 0.14, -0.28 + 0.1 * (i % 2), 0.02) for i in range(5)], 0.04, "ink", segments=6)
    return {"red": red.part, "blue": blue.part, "gold": gold.part}


def cookbook():
    """The book of spells, open on a stand between two candles."""
    stand = Part()
    stand.lathe([(0, 0), (1.0, 0), (1.05, 0.14), (0.8, 0.28), (0.34, 0.4), (0.26, 0.9), (0.26, 1.3), (0.5, 1.6), (0, 1.62)], "choco2", segments=22)
    stand.box((0, 0.02, 1.82), (2.3, 1.6, 0.16), "biscuit", turn=(28, 0, 0), bevel=0.05)
    for side in (-1, 1):
        stand.cone((side * 1.5, 0.35, 0.28), 0.3, 0.26, 0.56, "biscuit2", segments=16)
        stand.cone((side * 1.5, 0.35, 0.86), 0.17, 0.16, 0.66, "sugar", segments=14)
        stand.lathe([(0.12, 0), (0.15, 0.1), (0.07, 0.3), (0, 0.42)], "orange", at=(side * 1.5, 0.35, 1.22), segments=12)
        stand.ball((side * 1.5, 0.3, 1.34), (0.07, 0.07, 0.12), "sun", segments=8, rings=6)
    book = Part((0, 0, 1.95))
    book.box((0, 0, 1.94), (2.1, 1.42, 0.1), "night", turn=(28, 0, 0), bevel=0.04)
    for side in (-1, 1):
        book.ball((side * 0.5, 0, 2.02), (0.52, 0.64, 0.13), "paper", turn=(28, 0, 0), segments=20, rings=10)
        for i in range(4):
            y = 0.3 - i * 0.2
            book.box((side * 0.5, y * 0.88 - 0.04, 2.15 + y * 0.47), (0.44 if i == 3 else 0.56, 0.05, 0.02), "hair", turn=(28, 0, 0), bevel=0)
    spark = Part((0, -0.1, 3.1))
    spark.outline(star(4, 0.42, 0.14), 0.12, "sun", at=(0, -0.1, 3.1), bevel=0.02, smooth=False, gradient=False)
    return {"stand": stand, "book": book, "spark": spark}


def sword():
    """The Master Sword: a wise old blade stuck in a candy rock. It only shows itself to those who have a talent."""
    rock = Part()
    rock.lathe([(0, 0), (1.45, 0), (1.5, 0.22), (1.25, 0.34), (1.12, 0.36), (1.15, 0.6), (0.9, 0.72), (0, 0.74)], "stone", segments=9, smooth=False)
    rock.ball((0, 0.05, 0.72), (0.85, 0.62, 0.36), "stone", segments=9, rings=6, smooth=False)
    for x, y, z, size, color in ((-0.98, -0.75, 0.35, 0.28, "candyred"), (1.06, -0.62, 0.33, 0.24, "sun"), (0.95, 0.75, 0.4, 0.3, "mint"), (-1.02, 0.7, 0.38, 0.28, "lilac")):
        rock.ball((x, y, z), size, color, segments=12, rings=8)
    for x, y in ((-0.55, -1.02), (0.16, -1.16), (0.66, -1.0)):
        rock.ball((x, y, 0.3), (0.3, 0.16, 0.14), "icing2", segments=10, rings=6)
    blade = Part((0, 0, 1.0))
    shape = [(-0.16, 0.7), (0.16, 0.7), (0.62, 1.15), (0.6, 2.0), (0.7, 3.05), (-0.7, 3.05), (-0.6, 2.0), (-0.62, 1.15)]
    blade.outline(shape, 0.3, "silver", bevel=0.09, smooth=False)
    blade.outline([(x * 0.42, 1.0 + (z - 0.7) * 0.8) for x, z in shape], 0.4, "glass", bevel=0.05, smooth=False)
    # Guard, like two wings, with a gem.
    for side in (-1, 1):
        blade.tube([(side * 0.1, 0, 3.2), (side * 0.75, 0, 3.2), (side * 1.25, 0, 3.42), (side * 1.6, 0, 3.85)], [0.3, 0.28, 0.21, 0.06], "gold", segments=12)
        blade.tube([(side * 0.5, -0.04, 3.2), (side * 0.95, -0.04, 3.12), (side * 1.35, -0.04, 3.22)], [0.2, 0.16, 0.04], "goldlight", segments=10)
    blade.outline(star(4, 0.42, 0.26), 0.72, "candyred", at=(0, 0, 3.24), bevel=0.06, smooth=False)
    # A grip striped like a candy cane, and a moustache of wisdom.
    blade.cone((0, 0, 3.98), 0.2, 0.2, 1.1, "night", segments=14)
    for z in (3.66, 3.92, 4.18):
        blade.lathe([(0.2, -0.07), (0.235, -0.05), (0.235, 0.05), (0.2, 0.07)], "sugar", at=(0, 0, z), turn=(24, 0, 0), segments=14)
    blade.ball((0, 0, 4.62), (0.31, 0.31, 0.27), "gold", segments=16, rings=10)
    for side in (-1, 1):
        blade.tube([(side * 0.03, -0.27, 1.98), (side * 0.26, -0.3, 1.94), (side * 0.48, -0.26, 1.74), (side * 0.6, -0.2, 1.78)], [0.1, 0.12, 0.08, 0.02], "sugar", segments=8)
    eyes = Part((0, -0.2, 2.42)).eyes(0.27, -0.22, 2.4, 0.16)
    for side in (-1, 1):
        eyes.tube([(side * 0.08, -0.26, 2.68), (side * 0.28, -0.28, 2.8), (side * 0.52, -0.22, 2.74)], [0.04, 0.08, 0.04], "sugar", segments=8)
    glint = Part((0, 0, 5.5))
    glint.outline(star(4, 0.4, 0.13), 0.12, "goldlight", at=(0, 0, 5.5), bevel=0.02, smooth=False, gradient=False)
    return {"rock": rock, "sword": blade, "eyes": eyes, "star": glint}


def chest():
    """What treasure rooms are about: hollow, with a lid that opens backwards.

    Faces of different colors never lie on the same plane, or they'd flicker in the game.
    """
    body = Part()
    body.box((0, 0, 0.1), (2.34, 1.58, 0.2), "gold", bevel=0.05)
    body.box((0, 0, 0.22), (2.0, 1.24, 0.1), "ink", bevel=0)
    for side in (-1, 1):
        # Walls, their dark inside, and the rim.
        body.box((0, side * 0.65, 0.62), (2.2, 0.14, 1.0), "wood", bevel=0.03)
        body.box((side * 1.03, 0, 0.62), (0.14, 1.4, 1.0), "wood", bevel=0.03)
        body.box((0, side * 0.7, 0.6), (2.02, 0.1, 0.8), "wood2", bevel=0.03)
        body.box((0, side * 0.565, 0.64), (1.94, 0.05, 0.92), "wooddark", bevel=0)
        body.box((side * 0.945, 0, 0.64), (0.05, 1.16, 0.92), "wooddark", bevel=0)
        body.box((0, side * 0.67, 1.1), (2.34, 0.24, 0.18), "gold", bevel=0.05)
        body.box((side * 1.05, 0, 1.1), (0.24, 1.58, 0.18), "gold", bevel=0.05)
        # Strips of metal.
        body.box((0, side * 0.74, 0.6), (0.26, 0.1, 0.94), "gold", bevel=0.03)
        for x in (-1.0, 1.0):
            body.box((x * 1.03, side * 0.685, 0.6), (0.2, 0.2, 0.94), "gold", bevel=0.03)
            body.box((x * 0.99, side * 0.74, 0.6), (0.28, 0.1, 0.94), "gold", bevel=0.03)

    lid = Part((0, 0.72, 1.2))

    def arch(outer, inner, length, color, x=0.0, z=1.21, bevel=0.03):
        """Half a pipe along X; solid if there's no inner radius."""
        angles = [math.pi * k / 12 for k in range(13)]
        points = [(math.cos(a) * outer, math.sin(a) * outer) for a in angles]
        points += [(math.cos(a) * inner, math.sin(a) * inner) for a in reversed(angles)] if inner else []
        lid.outline(points, length, color, at=(x, 0, z), turn=(0, 0, 90), bevel=bevel)
    arch(0.74, 0.62, 2.2, "wood2")
    arch(0.64, 0.58, 1.92, "wooddark", z=1.225, bevel=0)
    for x in (-1, 1):
        arch(0.7, 0, 0.12, "wood2", x * 1.02, z=1.215)
        arch(0.63, 0, 0.06, "wooddark", x * 0.95, z=1.235, bevel=0)
        arch(0.8, 0.7, 0.3, "gold", x * 0.98, z=1.19)
    arch(0.78, 0.7, 0.26, "gold", z=1.19)
    lid.box((0, -0.8, 1.16), (0.62, 0.16, 0.66), "goldlight", bevel=0.07)
    lid.ball((0, -0.9, 1.22), (0.11, 0.05, 0.11), "ink", segments=12, rings=8)
    lid.box((0, -0.89, 1.08), (0.08, 0.06, 0.2), "ink", bevel=0.01)
    return {"body": body, "lid": lid}


# ---------------------------------------------------------------- the island

def outline():
    """Counterclockwise. A wide rounded shape with a path to the gate at the top."""
    corners = [(-24, 2), (-23, -7), (-16, -12.5), (-6, -14), (6, -14.5), (16, -12.5), (23, -6.5), (24.5, 2), (22, 9.5), (14, 13.5), (6.5, 13.2),
               (5.4, 16), (5.2, 20), (0, 21.5), (-5.2, 20), (-5.4, 16), (-6.5, 13.2), (-14, 14), (-22, 10)]
    points, steps, n = [], 8, len(corners)
    for i in range(n):
        a, b, c, d = (Vector(corners[(i + k) % n]) for k in (-1, 0, 1, 2))
        for s in range(steps):
            t = s / steps
            p = 0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
            points.append((round(p.x, 3), round(p.y, 3)))
    return points


def wall(x, y, width, height=0, turn=0):
    """An obstacle: a circle if there's only one size (its radius), otherwise a box."""
    ISLE["walls"].append([x, y, width, height, turn])


def lollipop(part, x, y, height, size, color, turn):
    tilt, c, s = math.radians(72), math.cos(math.radians(turn)), math.sin(math.radians(turn))
    top = height + size * 0.7
    part.cone((x, y, height / 2), 0.13, 0.12, height, "sugar", segments=10)
    part.lathe([(0, -0.28), (size * 0.8, -0.26), (size, 0), (size * 0.8, 0.26), (0, 0.28)], color, at=(x, y, top), turn=(72, 0, turn), segments=28)
    path = []
    for i in range(26):
        a, r = i * 0.5, size * (0.06 + i * 0.03)
        # The spiral lies on the flat face, tilted like the candy.
        u, v, w = math.cos(a) * r, math.sin(a) * r, 0.28
        yy, zz = v * math.cos(tilt) - w * math.sin(tilt), v * math.sin(tilt) + w * math.cos(tilt)
        path.append((x + c * u - s * yy, y + s * u + c * yy, top + zz))
    part.tube(path, size * 0.075, "sugar", segments=6)


def candycane(part, x, y, height, reach, turn=0, radius=0.3):
    c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    bend = [(reach / 2 - math.cos(a) * reach / 2, height + math.sin(a) * abs(reach) / 2) for a in (math.pi * k / 7 for k in range(1, 8))]
    flat = [(0, 0), (0, height * 0.35), (0, height * 0.7), (0, height)] + bend + [(reach, height - abs(reach) * 0.35)]
    part.tube([(x + c * u, y + s * u, z) for u, z in flat], radius, "sugar", segments=14)
    ring = [(radius * 0.99, -0.2), (radius * 1.07, -0.18), (radius * 1.07, 0.18), (radius * 0.99, 0.2)]
    for i in range(int(height / 0.9)):
        part.lathe(ring, "candyred", at=(x, y, 0.5 + i * 0.9), turn=(24, 0, turn), segments=16)
    for a in (0.5, 1.2, 1.9, 2.6):
        u, z = reach / 2 - math.cos(a) * reach / 2, height + math.sin(a) * abs(reach) / 2
        part.lathe(ring, "candyred", at=(x + c * u, y + s * u, z), turn=(0, math.copysign(math.degrees(a), reach), turn), segments=16)


def gumdrop(part, x, y, size, color):
    part.lathe([(0, 0), (size, 0), (size * 1.02, size * 0.2), (size * 0.8, size * 0.8), (size * 0.5, size * 1.15), (0, size * 1.3)],
               color, at=(x, y, 0), segments=20)
    for i in range(int(14 * size)):
        a, z = i * 2.4, (i * 0.37) % 1
        r = size * (1.0 - 0.45 * z * z)
        part.ball((x + math.cos(a) * r, y + math.sin(a) * r, size * (0.15 + z)), size * 0.06, "sugar", segments=6, rings=4)


def land(points):
    ground = Part()
    ground.island(points, "icing", "biscuit", drip=lambda i: 0.45 * max(0, math.sin(i * 1.05)) ** 2 + 0.5 * max(0, math.sin(i * 0.37 + 1)) ** 4)
    # Lighter icing, sprinkles and a path of cookies from the middle to the gate.
    for x, y, sx, sy, turn in ((-12, 4, 8, 4.6, 10), (13, 4.5, 7.6, 4.8, -8), (0, -7.5, 9.5, 4.2, 0), (-15, -6.5, 4.4, 3, 20), (15.5, -6.5, 4.6, 3, -25)):
        ground.lathe([(0, 0.035), (0.97, 0.035), (1, 0.0)], "icing2", at=(x, y, 0), scale=(sx, sy, 1), turn=(0, 0, turn), segments=40,
                     wave=lambda a, z: 1 + 0.05 * math.sin(a * 5 + 1) + 0.03 * math.sin(a * 9), gradient=False)
    for i in range(150):
        a, r = i * 2.39996, math.sqrt((i + 0.5) / 150)
        ground.box((math.cos(a) * r * 22.5, math.sin(a) * r * 12.4 - 0.4, 0.04), (0.62, 0.17, 0.1), SWEETS[i % 6], turn=(0, 0, i * 77), bevel=0.04)
    for i, (x, y) in enumerate(((0.5, 5.2), (-0.5, 7.6), (0.45, 10.0), (-0.4, 12.4), (0.3, 14.7))):
        ground.lathe([(0, 0.12), (0.95, 0.12), (1.1, 0.06), (1.12, 0)], "biscuit2", at=(x, y, 0), segments=22, wave=lambda a, z: 1 + 0.03 * math.sin(a * 6 + i))
        for k in range(6):
            a, r = k * 1.9 + i, 0.3 + 0.1 * k
            ground.ball((x + math.cos(a) * r, y + math.sin(a) * r, 0.12), (0.12, 0.12, 0.07), "choco", segments=8, rings=6)
    return ground


def decorations():
    """Lollipops and gumdrops around the edge, out of the way."""
    props = Part()
    for x, y, height, size, color, turn in ((-21.3, 6.2, 3.6, 1.5, "lilac", 12), (-19.2, 9.6, 4.6, 1.8, "candyred", 6), (21.6, 6.6, 4.2, 1.7, "candyblue", -8),
                                            (19.3, 10.2, 3.4, 1.4, "orange", -4), (-21.6, -4.6, 3.0, 1.3, "lime", 18), (21.8, -4.4, 3.3, 1.4, "candyred", -14)):
        lollipop(props, x, y, height, size, color, turn)
        wall(x, y, 0.8)
    for x, y, size, color in ((-19.9, 4.3, 0.8, "mint"), (-22.6, 1.4, 1.0, "orange"), (22.9, 1.6, 0.95, "lilac"), (20.9, 8.6, 0.7, "lime"),
                              (-17.4, -9.8, 1.05, "candyblue"), (-19, -8, 0.7, "candyred"), (18.2, -9.3, 1.1, "lime"), (20.2, -7.4, 0.75, "orange"),
                              (8.6, 12.1, 0.8, "mint"), (-8.4, 12.3, 0.75, "sun"), (-3.6, 19.9, 0.6, "orange"), (3.7, 19.9, 0.65, "candyblue")):
        gumdrop(props, x, y, size, color)
        wall(x, y, size)
    return props


def cottage(x, y):
    """The Elder Candy's home: gingerbread walls, an icing roof and a candy for a doorknob."""
    house = Part()
    house.box((x, y, 1.9), (6.0, 3.6, 3.8), "biscuit", bevel=0.12)
    house.outline([(-3, 0), (3, 0), (0, 2.3)], 3.5, "biscuit", at=(x, y, 3.75), bevel=0.05, smooth=False)
    for side in (-1, 1):
        house.box((x + side * 1.78, y - 0.1, 5.05), (4.5, 4.5, 0.34), "icing2", turn=(0, side * 37.5, 0), bevel=0.14, smooth=True)
        for k in range(8):
            house.ball((x + side * (0.25 + k * 0.46), y - 2.36, 6.2 - k * 0.355), 0.22, SWEETS[k % 6], segments=12, rings=8)
        window = x + side * 1.85
        house.box((window, y - 1.82, 2.1), (1.2, 0.14, 1.2), "sugar", bevel=0.06)
        house.box((window, y - 1.87, 2.1), (0.94, 0.12, 0.94), "sun", bevel=0.04)
        house.box((window, y - 1.92, 2.1), (0.1, 0.1, 0.94), "sugar", bevel=0)
        house.box((window, y - 1.92, 2.1), (0.94, 0.1, 0.1), "sugar", bevel=0)
        candycane(house, x + side * 3.1, y - 1.9, 2.6, 0.9 * side, radius=0.2)
    house.box((x, y - 1.82, 1.3), (1.5, 0.16, 2.6), "choco", bevel=0.1)
    house.lathe([(0, -0.08), (0.75, -0.08), (0.75, 0.08), (0, 0.08)], "choco", at=(x, y - 1.82, 2.6), turn=(90, 0, 0), segments=24)
    house.ball((x + 0.48, y - 1.95, 1.3), 0.13, "candyred", segments=12, rings=8)
    house.ball((x, y - 1.88, 2.5), (0.32, 0.1, 0.32), "sun", segments=14, rings=8)
    house.box((x + 1.9, y + 0.7, 5.6), (0.9, 0.9, 2.2), "candyred", bevel=0.08)
    house.lathe([(0, 0.3), (0.5, 0.26), (0.66, 0), (0.6, -0.16), (0, -0.16)], "sugar", at=(x + 1.9, y + 0.7, 6.8), segments=18)
    wall(x, y, 7.2, 4.2)
    return house


def table(x, y):
    """The dice's corner: a felt mat with cards, chips and giant dominoes."""
    felt = Part()
    felt.lathe([(0, 0.1), (0.98, 0.1), (1, 0)], "felt", at=(x, y, 0), scale=(5.6, 3.7, 1), segments=44, gradient=False)
    felt.lathe([(0.9, 0.11), (0.93, 0.13), (0.96, 0.11)], "gold", at=(x, y, 0), scale=(5.6, 3.7, 1), segments=44, gradient=False)
    for cx, cy, turn, suit in ((-3.6, -1.1, 25, "candyred"), (-3.0, -1.8, -10, "ink"), (3.5, -1.4, -30, "ink"), (2.8, -2.1, 12, "candyred")):
        felt.box((x + cx, y + cy, 0.16), (0.95, 1.35, 0.05), "sugar", turn=(0, 0, turn), bevel=0.02)
        felt.ball((x + cx, y + cy, 0.19), (0.2, 0.24, 0.03), suit, turn=(0, 0, turn), segments=10, rings=6)
    for cx, cy, pile, color in ((4.1, 1.2, 5, "token"), (3.3, 2.0, 3, "candyred"), (-3.8, 1.5, 4, "candyblue"), (-3.0, 2.2, 6, "token")):
        for k in range(pile):
            felt.lathe([(0, 0), (0.5, 0), (0.53, 0.07), (0.5, 0.15), (0, 0.15)], color if k % 2 == 0 else "sugar",
                       at=(x + cx + 0.04 * math.sin(k * 3), y + cy, 0.1 + k * 0.16), segments=20)
        wall(x + cx, y + cy, 0.55)
    for dx, dy, turn, high, low in ((-2.2, 3.8, 8, 3, 5), (0, 4.2, 0, 6, 2), (2.2, 3.8, -8, 4, 1)):
        cx, cy = x + dx, y + dy
        felt.box((cx, cy, 1.75), (1.8, 0.5, 3.5), "sugar", turn=(-6, 0, turn), bevel=0.12)
        felt.box((cx, cy - 0.31, 1.75), (1.4, 0.06, 0.08), "ink", turn=(-6, 0, turn), bevel=0)
        for number, middle in ((high, 2.6), (low, 0.9)):
            for u, v in PIPS[number]:
                z = middle + v * 0.46
                felt.ball((cx + u * 0.46, cy - 0.27 + (z - 1.75) * 0.1 + u * 0.46 * math.sin(math.radians(turn)), z), (0.15, 0.06, 0.15),
                          "ink", segments=12, rings=6)
        wall(cx, cy, 2.0, 0.8, turn)
    return felt


def arch(x, y):
    """The gate: two canes, a wafer sign and a boomerang on it."""
    gate = Part()
    for side in (-1, 1):
        candycane(gate, x + side * 3.6, y, 4.6, -side * 2.0, radius=0.42)
        gumdrop(gate, x + side * 3.6, y, 0.85, "lilac")
        wall(x + side * 3.6, y, 0.95)
        gate.ball((x + side * 1.9, y - 0.52, 5.5), 0.22, "candyred", segments=12, rings=8)
    gate.box((x, y - 0.1, 5.5), (5.2, 0.5, 1.5), "biscuit2", bevel=0.16)
    gate.box((x, y - 0.38, 5.5), (4.7, 0.16, 1.06), "choco", bevel=0.06)
    gate.tube([(x + dx, y - 0.6, z) for dx, z in ((-1.15, 5.15), (-0.35, 5.92), (0, 6.02), (0.35, 5.92), (1.15, 5.15))], [0.14, 0.24, 0.26, 0.24, 0.14], "sun", segments=12)
    return gate


def fountain():
    """Chocolate. The flow is a part of its own, so that it can move."""
    basin = Part()
    basin.lathe([(0, 0), (2.5, 0), (2.7, 0.2), (2.7, 0.75), (2.5, 0.9), (2.3, 0.85), (2.25, 0.55), (0, 0.55)], "biscuit2", segments=36)
    basin.lathe([(0, 0.7), (2.32, 0.7), (2.32, 0.62)], "choco", segments=36, gradient=False)
    basin.cone((0, 0, 1.6), 0.34, 0.26, 2.2, "biscuit", segments=16)
    for k in range(12):
        a = k * math.pi / 6
        basin.ball((math.cos(a) * 2.7, math.sin(a) * 2.7, 0.5), 0.2, SWEETS[k % 6], segments=10, rings=8)
    wall(0, 0, 2.75)
    flow = Part()
    flow.lathe([(0, 2.55), (1.35, 2.5), (1.5, 2.36), (1.52, 1.9), (1.46, 1.2), (1.55, 0.72), (1.36, 0.72), (1.32, 1.4), (1.3, 2.2), (0.3, 2.3)],
               "choco2", segments=40, wave=lambda a, z: 1 + (0.06 * math.sin(a * 11) if z < 2.4 else 0))
    flow.lathe([(0, 3.75), (0.5, 3.7), (0.68, 3.5), (0.7, 3.1), (0.76, 2.5), (0.55, 2.5), (0.4, 3.4), (0, 3.5)],
               "choco2", segments=30, wave=lambda a, z: 1 + (0.07 * math.sin(a * 8) if z < 3.6 else 0))
    flow.ball((0, 0, 3.8), (0.36, 0.36, 0.26), "choco2", segments=14, rings=8)
    return basin, flow


def isle():
    points = ISLE["points"] = outline()
    foam = Part()
    foam.band(points, -1.0, lambda i: 0.75 + 0.22 * math.sin(i * 0.8) + 0.15 * math.sin(i * 2.1), -1.42, "foam")
    foam.band(points, lambda i: 1.25 + 0.2 * math.sin(i * 0.8 + 0.6), lambda i: 1.45 + 0.24 * math.sin(i * 0.8 + 0.6), -1.42, "foam")
    ISLE["spots"].update(candy=[-12.6, 4.6], dice=[13.1, 6.6], book=[-9.6, -6.6], sword=[10.4, -6.4], exit=[0, 15.6], start=[0.5, -7.5])
    basin, flow = fountain()
    return {"ground": land(points), "foam": foam, "props": decorations(), "house": cottage(-13.5, 9.8), "table": table(13.2, 6.4),
            "gate": arch(0, 17.6), "basin": basin, "flow": flow}


# ---------------------------------------------------------------- only seen as icons

def shield():
    part = Part()
    shape = [(-0.78, 0.72), (-0.4, 0.8), (0, 0.95), (0.4, 0.8), (0.78, 0.72), (0.78, 0.0), (0.56, -0.5), (0, -0.95), (-0.56, -0.5), (-0.78, 0.0)]
    part.outline(shape, 0.3, "silver", bevel=0.08)
    part.outline([(x * 0.8, z * 0.8) for x, z in shape], 0.42, "candyblue", bevel=0.06)
    part.outline([(x * 0.32, z * 0.6) for x, z in shape], 0.5, "glass", bevel=0.05)
    return {"body": part}


def armor():
    """A cooking pot worn as a helmet."""
    part = Part()
    part.lathe([(0, 0.95), (0.5, 0.92), (0.82, 0.7), (0.95, 0.25), (0.95, -0.35), (1.08, -0.42), (1.08, -0.56), (0.85, -0.56), (0.85, 0)], "silver", segments=32)
    part.lathe([(0.97, -0.1), (1.0, 0), (0.97, 0.1)], "candyred", segments=32)
    for side in (-1, 1):
        part.tube([(side * 0.9, 0, 0.25), (side * 1.3, 0, 0.3), (side * 1.36, 0, 0.0), (side * 0.95, 0, -0.1)], 0.1, "ink", segments=10)
    part.ball((0, 0, 1.0), (0.2, 0.2, 0.16), "ink", segments=14, rings=8)
    return {"body": part}


def boomerang():
    part = Part()
    part.outline([(-1.0, -0.62), (-0.82, -0.86), (-0.55, -0.8), (0, 0.12), (0.55, -0.8), (0.82, -0.86), (1.0, -0.62), (0.4, 0.62),
                  (0.18, 0.86), (-0.18, 0.86), (-0.4, 0.62)], 0.28, "sun", bevel=0.1)
    for side in (-1, 1):
        part.box((side * 0.71, 0, -0.42), (0.5, 0.34, 0.16), "candyred", turn=(0, side * 28, 0), bevel=0.04)
    return {"body": part}


def beam():
    part = Part()
    part.tube([(-0.95, 0, -0.75), (-0.3, 0, -0.22), (0.4, 0, 0.35)], [0.16, 0.25, 0.36], "sun", segments=18)
    part.tube([(-0.98, -0.22, -0.77), (-0.3, -0.26, -0.22), (0.4, -0.3, 0.35)], [0.06, 0.12, 0.2], "white", segments=14)
    part.outline(star(8, 0.66, 0.36), 0.3, "orange", at=(0.45, -0.2, 0.4), bevel=0.03, smooth=False)
    part.ball((0.45, -0.3, 0.4), (0.36, 0.2, 0.36), "white", segments=20, rings=12)
    return {"body": part}


def slow():
    part = Part()
    part.lathe([(0, -0.2), (0.86, -0.2), (1.0, -0.1), (1.0, 0.1), (0.86, 0.2), (0, 0.2)], "candyblue", turn=(90, 0, 0), segments=36)
    part.lathe([(0, 0), (0.78, 0), (0.78, 0.06), (0, 0.06)], "white", at=(0, -0.18, 0), turn=(90, 0, 0), segments=36)
    for i in range(12):
        a = i * math.pi / 6
        part.ball((math.cos(a) * 0.64, -0.26, math.sin(a) * 0.64), 0.065 if i % 3 == 0 else 0.04, "ink", segments=8, rings=6)
    part.tube([(0, -0.3, 0), (0, -0.3, 0.5)], 0.065, "ink", segments=8)
    part.tube([(0, -0.32, 0), (0.34, -0.32, -0.2)], 0.065, "candyred", segments=8)
    part.ball((0, -0.32, 0), 0.1, "ink", segments=10, rings=8)
    for side in (-1, 1):
        part.ball((side * 0.62, 0, 0.98), (0.32, 0.22, 0.24), "gold", turn=(0, side * 34, 0), segments=14, rings=8)
    return {"body": part}


def heal():
    part = Part()
    points = []
    for i in range(44):
        a = 2 * math.pi * i / 44
        points.append((0.98 * math.sin(a) ** 3, (13 * math.cos(a) - 5 * math.cos(2 * a) - 2 * math.cos(3 * a) - math.cos(4 * a)) * 0.06 + 0.14))
    part.puff(points, 0.8, "heart")
    part.box((0, -0.36, 0.05), (0.86, 0.3, 0.3), "white", bevel=0.07)
    part.box((0, -0.36, 0.05), (0.3, 0.3, 0.86), "white", bevel=0.07)
    part.outline(star(4, 0.3, 0.1), 0.14, "lime", at=(0.82, -0.3, 0.78), bevel=0.02, smooth=False)
    part.outline(star(4, 0.2, 0.07), 0.14, "lime", at=(-0.9, -0.3, -0.62), bevel=0.02, smooth=False)
    return {"body": part}


def explosion():
    part = Part()
    part.outline(star(11, 1.1, 0.72), 0.26, "candyred", bevel=0.05, smooth=False)
    part.outline(star(11, 0.86, 0.56), 0.4, "orange", bevel=0.05, smooth=False)
    part.outline(star(9, 0.6, 0.4), 0.54, "sun", bevel=0.04, smooth=False)
    part.ball((0, -0.26, 0), (0.28, 0.12, 0.28), "white", segments=16, rings=10)
    for x, z, r in ((-0.98, 0.72, 0.12), (1.02, 0.62, 0.1), (0.8, -0.9, 0.13), (-0.84, -0.86, 0.1)):
        part.ball((x, 0, z), r, "orange", segments=10, rings=8)
    return {"body": part}


def immunity():
    """A star in a bubble."""
    part = Part()
    part.lathe([(0.9, -0.08), (1.06, 0), (0.9, 0.08), (0.96, 0)], "glass", turn=(90, 0, 0), segments=44)
    part.outline(star(5, 0.78, 0.4), 0.34, "gold", at=(0, 0, 0.02), bevel=0.08)
    part.outline(star(5, 0.5, 0.26), 0.44, "goldlight", at=(0, 0, 0.02), bevel=0.04)
    for side in (-1, 1):
        part.ball((side * 0.15, -0.26, 0.02), (0.06, 0.05, 0.12), "ink", segments=10, rings=8)
    part.tube([(-0.66, -0.1, 0.58), (-0.5, -0.1, 0.73), (-0.3, -0.1, 0.84)], [0.03, 0.06, 0.03], "white", segments=8)
    return {"body": part}


def ice():
    part = Part()
    for k in range(6):
        a = k * math.pi / 3
        c, s = math.cos(a), math.sin(a)
        part.tube([(0, 0, 0), (c, 0, s)], [0.15, 0.11], "candyblue", segments=8)
        part.ball((c, 0, s), 0.15, "glass", segments=10, rings=8)
        for side in (-1, 1):
            b = a + side * 0.9
            part.tube([(c * 0.52, 0, s * 0.52), (c * 0.52 + math.cos(b) * 0.34, 0, s * 0.52 + math.sin(b) * 0.34)], [0.1, 0.07], "candyblue", segments=8)
    part.outline([(math.cos(k * math.pi / 3 + 0.52) * 0.34, math.sin(k * math.pi / 3 + 0.52) * 0.34) for k in range(6)], 0.44, "glass", bevel=0.06, smooth=False)
    return {"body": part}


def flame_points(size):
    shape = [(0, -0.95), (0.5, -0.85), (0.78, -0.45), (0.74, 0.05), (0.5, 0.42), (0.52, 0.12), (0.34, 0.5), (0.02, 1.08), (-0.04, 0.6), (-0.3, 0.22), (-0.4, 0.5),
             (-0.68, 0.1), (-0.8, -0.4), (-0.5, -0.85)]
    return [(x * size, -0.95 + (z + 0.95) * size) for x, z in shape]


def fire():
    part = Part()
    part.outline(flame_points(1.0), 0.3, "candyred", bevel=0.1)
    part.outline(flame_points(0.74), 0.46, "orange", at=(0, 0, 0.04), bevel=0.08)
    part.outline(flame_points(0.45), 0.6, "sun", at=(0, 0, 0.08), bevel=0.05)
    return {"body": part}


def magnet():
    part = Part()
    part.tube([(math.cos(a) * 0.62, 0, 0.18 + math.sin(a) * 0.62) for a in (math.pi * k / 12 for k in range(13))], 0.27, "candyred", segments=14)
    for side in (-1, 1):
        part.cone((side * 0.62, 0, 0.0), 0.285, 0.285, 0.42, "candyred", segments=14)
        part.cone((side * 0.62, 0, -0.42), 0.3, 0.3, 0.42, "silver", segments=14)
    for x, z, r in ((-0.22, -0.92, 0.2), (0.34, -0.86, 0.24)):
        part.lathe([(0, -0.06), (r, -0.05), (r * 1.1, 0), (r, 0.05), (0, 0.06)], "gold", at=(x, 0, z), turn=(90, 0, 0), segments=18)
    return {"body": part}


def ricochet():
    """A bolt that goes from one monster to the next."""
    part = Part()
    for x, z, r in ((-0.86, -0.66, 0.34), (0.06, 0.74, 0.36), (0.9, -0.5, 0.34)):
        part.ball((x, 0, z), r, "mold", segments=16, rings=10)
        for side in (-1, 1):
            part.ball((x + side * r * 0.36, -r * 0.86, z + 0.04), (0.055, 0.04, 0.09), "ink", segments=8, rings=6)
    for a, b in (((-0.72, -0.34), (-0.14, 0.4)), ((0.26, 0.42), (0.78, -0.2))):
        dx, dz = b[0] - a[0], b[1] - a[1]
        n = math.hypot(dx, dz)
        ox, oz = -dz / n * 0.16, dx / n * 0.16
        path = [a, (a[0] + dx * 0.4 + ox, a[1] + dz * 0.4 + oz), (a[0] + dx * 0.55 - ox, a[1] + dz * 0.55 - oz), b]
        part.tube([(x, -0.2, z) for x, z in path], [0.05, 0.12, 0.12, 0.04], "sun", segments=8)
    return {"body": part}


def ghost():
    """Half a boomerang is already out of the wall."""
    part = Part()
    for z, offset in ((-0.82, 0), (-0.41, 0.3), (0, 0), (0.41, 0.3), (0.82, 0)):
        for k in range(2):
            part.box((-0.62 + (k - 0.5) * 0.72 + offset * 0.5, 0.25, z), (0.66, 0.3, 0.36), "stone", bevel=0.05)
    shape = [(-1.0, -0.62), (-0.82, -0.86), (-0.55, -0.8), (0, 0.12), (0.55, -0.8), (0.82, -0.86), (1.0, -0.62), (0.4, 0.62), (0.18, 0.86), (-0.18, 0.86), (-0.4, 0.62)]
    part.outline([(x * 0.92, z * 0.92) for x, z in shape], 0.26, "glass", at=(0.2, -0.12, 0.02), bevel=0.09)
    for side in (-1, 1):
        part.ball((0.2 + side * 0.14, -0.27, 0.55), (0.07, 0.05, 0.12), "ink", segments=10, rings=8)
    for x, z in ((-0.95, 0.75), (-0.95, -0.55)):
        part.ball((x, -0.1, z), (0.24, 0.12, 0.14), "white", segments=12, rings=8)
    return {"body": part}


MODELS = (token, eldercandy, dice, cookbook, sword, chest, isle)
PICTURES = (shield, armor, boomerang, beam, slow, heal, explosion, immunity, ice, fire, magnet, ricochet, ghost)
# Name, middle, size and direction of the camera.
ICONS = (("token", (0, 0, 0.7), 1.65, (-0.28, 1, -0.12)), ("eldercandy", (0.05, 0, 1.7), 4.2, (-0.12, 1, -0.12)), ("dice", (0.2, 0, 0.9), 5.8, (-0.1, 1, -0.3)),
         ("cookbook", (0, 0, 1.75), 4.0, (-0.1, 1, -0.55)), ("shield", (0, 0, 0), 2.2, (-0.2, 1, -0.1)), ("armor", (0, 0, 0.2), 3.0, (-0.2, 1, -0.2)),
         ("boomerang", (0, 0, 0), 2.3, (-0.2, 1, -0.1)), ("beam", (0.05, 0, 0.05), 2.4, (0, 1, 0)), ("slow", (0, 0, 0.1), 2.5, (-0.15, 1, -0.05)),
         ("sword", (0, 0, 2.75), 5.9, (-0.12, 1, -0.12)), ("chest", (0, 0, 0.95), 2.9, (-0.35, 1, -0.45)), ("heal", (0, 0, 0.05), 2.4, (-0.15, 1, -0.05)),
         ("explosion", (0, 0, 0), 2.4, (0, 1, 0)), ("immunity", (0, 0, 0), 2.35, (0, 1, 0)), ("ice", (0, 0, 0), 2.5, (-0.2, 1, -0.1)), ("fire", (0, 0, 0.05), 2.3, (-0.1, 1, 0)),
         ("magnet", (0, 0, -0.05), 2.3, (-0.2, 1, -0.1)), ("ricochet", (0, 0, 0.08), 2.6, (0, 1, 0)), ("ghost", (-0.08, 0, 0), 2.75, (0.15, 1, -0.1)))
