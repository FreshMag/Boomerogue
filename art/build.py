"""Builds every Boomerogue model, texture and icon.

    blender --background --factory-startup --python art/build.py [-- sheet.png]

Writes assets/models/*.obj, assets/palette.png, assets/rig.json, assets/isle.json, assets/icons/*.png and art/boomerogue.blend.
With a path after "--" it also renders an overview of all the models there, and of the Hub next to it.
"""
import json
import math
import os
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hub
import kit
from kit import Part

bpy.ops.wm.read_factory_settings(use_empty=True)
image = kit.palette_image()
mat = kit.material(image)
models = {}


# ---------------------------------------------------------------- monsters

def foot(x, color, y=-0.1, size=0.34):
    return Part((x, y, 0.25)).ball((x, y - 0.1, 0.17), (size, size * 1.35, 0.2), color, segments=14, rings=8)


def moldling():
    body = Part((0, 0, 0.2))
    body.ball((0, 0, 1.12), (1.02, 0.95, 0.95), "mold", segments=22, rings=14)
    body.spikes((0, 0, 1.12), (1.0, 0.93, 0.93), 64, 0.34, 0.2, "mold",
                skip=lambda n: n.y < -0.55 and -0.45 < n.z < 0.62)
    for at, s in (((0.62, 0.25, 1.75), 0.26), ((-0.75, 0.1, 1.45), 0.2), ((0.1, 0.62, 1.75), 0.22), ((0.8, -0.35, 0.8), 0.17)):
        body.ball(at, s, "mold2")
    # Toadstool tuft on the head.
    body.tube([(-0.2, 0.05, 1.95), (-0.24, 0.02, 2.2), (-0.34, 0, 2.38)], [0.1, 0.08, 0.07], "stem")
    body.lathe([(0, 0.3), (0.16, 0.26), (0.28, 0.12), (0.3, 0), (0.12, -0.02), (0, -0.02)], "mold2", at=(-0.35, 0, 2.34), turn=(0, -18, 0), segments=16)
    # Grumpy mouth with one fang.
    body.ball((0, -0.9, 0.82), (0.3, 0.12, 0.17), "ink")
    body.ball((0, -0.97, 0.75), (0.17, 0.07, 0.08), "tongue")
    body.cone((0.14, -1.01, 0.9), 0.07, 0.01, 0.17, "fang", turn=(180, 0, 0), segments=8)
    eyes = Part((0, -0.85, 1.28)).eyes(0.36, -0.86, 1.28, 0.2, tilt=20, brow="ink")
    return {"body": body, "eyes": eyes, "footL": foot(-0.45, "mold"), "footR": foot(0.45, "mold")}


def fly():
    body = Part((0, 0, 0.9))
    body.ball((0, 0.42, 0.86), (0.5, 0.78, 0.48), "flybelly", turn=(-14, 0, 0))
    for y, s in ((0.18, 0.5), (0.52, 0.505), (0.84, 0.4)):
        body.lathe([(s, -0.09), (s * 1.06, 0), (s, 0.09)], "fly", at=(0, y, 0.9 - y * 0.16), turn=(76, 0, 0), segments=20)
    body.ball((0, -0.35, 1.08), (0.56, 0.5, 0.5), "fly")
    for side in (-1, 1):
        body.ball((side * 0.36, -0.6, 1.22), (0.33, 0.32, 0.38), "flyeye", turn=(0, side * 18, 0))
        body.ball((side * 0.3, -0.88, 1.36), 0.08, "white", segments=8, rings=6)
        body.tube([(side * 0.12, -0.62, 1.5), (side * 0.2, -0.8, 1.78), (side * 0.32, -0.95, 1.88)], [0.04, 0.035, 0.05], "bug")
        for i, y in enumerate((-0.2, 0.1, 0.38)):
            body.tube([(side * 0.35, y, 0.7), (side * 0.66, y - 0.05, 0.62), (side * 0.72, y - 0.1 + i * 0.06, 0.26)], [0.06, 0.05, 0.04], "bug", segments=7)
    body.tube([(0, -0.72, 0.9), (0, -0.98, 0.72), (0, -1.02, 0.56)], [0.09, 0.07, 0.11], "bug")

    def wing(side):
        part = Part((side * 0.2, 0.05, 1.42))
        part.ball((side * 0.85, 0.4, 1.46), (0.72, 0.36, 0.045), "wing", turn=(0, 0, side * 28))
        part.tube([(side * 0.2, 0.05, 1.43), (side * 0.8, 0.32, 1.5), (side * 1.35, 0.66, 1.49)], [0.05, 0.035, 0.015], "white", segments=6)
        return part
    return {"body": body, "wingL": wing(-1), "wingR": wing(1)}


def spitter():
    stem = Part((0, 0, 0))
    stem.lathe([(0, 0), (0.82, 0.02), (0.92, 0.2), (0.78, 0.6), (0.66, 1.05), (0.68, 1.4), (0, 1.45)], "stem")
    for i in range(7):
        a = i * 2 * math.pi / 7 + 0.3
        stem.ball((math.cos(a) * 0.78, math.sin(a) * 0.78, 0.1), (0.24, 0.24, 0.17), "stem", segments=10, rings=8)
    # Puckered mouth, ready to spit.
    stem.lathe([(0.1, 0.2), (0.2, 0.24), (0.27, 0.14), (0.26, 0)], "capspot", at=(0, -0.66, 0.68), turn=(84, 0, 0), segments=16)
    stem.ball((0, -0.76, 0.69), (0.16, 0.12, 0.16), "ink")
    for side in (-1, 1):
        stem.ball((side * 0.5, -0.55, 0.78), (0.14, 0.08, 0.09), "cheek", segments=10, rings=8)
    cap = Part((0, 0, 1.3))
    cap.lathe([(0.3, 1.32), (1.15, 1.22), (1.36, 1.28), (1.4, 1.42), (1.22, 1.84), (0.85, 2.2), (0.4, 2.4), (0, 2.45)], "cap", segments=28)
    for a, r, z, s in ((-95, 0.85, 2.12, 0.25), (-28, 1.2, 1.75, 0.2), (30, 0.9, 2.06, 0.25), (95, 1.1, 1.86, 0.24),
                       (165, 0.95, 2.02, 0.28), (212, 1.2, 1.74, 0.2), (-35, 0.62, 2.28, 0.17), (130, 0.35, 2.38, 0.22)):
        a = math.radians(a)
        n = Vector((math.cos(a) * r, math.sin(a) * r, (z - 1.2) * 1.2)).normalized().to_track_quat("Z", "Y").to_euler()
        cap.ball((math.cos(a) * r, math.sin(a) * r, z), (s, s, 0.09), "capspot", turn=[math.degrees(v) for v in n], segments=14, rings=8)
    eyes = Part((0, 0, 1.3)).eyes(0.42, -1.27, 1.62, 0.2, tilt=18, brow="ink")
    return {"body": stem, "eyes": eyes, "cap": cap}


def beetle():
    body = Part((0, 0, 0.3))
    body.ball((0, 0.2, 0.75), (0.98, 1.1, 0.52), "bug")
    body.ball((0, -0.85, 0.78), (0.66, 0.5, 0.46), "bug")
    body.tube([(0, -1.15, 0.92), (0, -1.6, 1.02), (0, -1.88, 1.42), (0, -1.86, 1.72)], [0.2, 0.17, 0.11, 0.03], "horn")
    for side in (-1, 1):
        body.tube([(side * 0.28, -1.2, 0.6), (side * 0.5, -1.5, 0.55), (side * 0.3, -1.75, 0.55)], [0.1, 0.08, 0.02], "horn")
    eyes = Part((0, -1.2, 0.95)).eyes(0.36, -1.2, 0.98, 0.16, tilt=24, brow="shell")
    shell = Part((0, 0.2, 0.75))
    for side in (-1, 1):
        shell.ball((side * 0.07, 0.3, 0.92), (1.06, 1.18, 0.86), "shell", segments=24, rings=14)
    shell.tube([(0, -0.82, 1.22), (0, -0.4, 1.62), (0, 0.3, 1.8), (0, 1.0, 1.62), (0, 1.44, 1.05)], 0.075, "bug", segments=8)
    for side in (-1, 1):
        for x, y, z, s in ((0.55, -0.15, 1.6, 0.22), (0.68, 0.6, 1.5, 0.26), (0.32, 1.02, 1.5, 0.17)):
            n = Vector((x, y - 0.3, (z - 0.9) * 1.3)).normalized().to_track_quat("Z", "Y").to_euler()
            shell.ball((side * x, y, z), (s, s, 0.08), "shell2", turn=(math.degrees(n.x), side * math.degrees(n.y), side * math.degrees(n.z)), segments=12, rings=8)

    def legs(phase):
        part = Part((0, 0, 0.6))
        for side in (-1, 1):
            for i, y in enumerate((-0.45, 0.2, 0.85)):
                if (i + (side > 0)) % 2 == phase:
                    part.tube([(side * 0.7, y, 0.6), (side * 1.25, y - 0.06, 0.68), (side * 1.42, y - 0.1, 0.06)], [0.13, 0.11, 0.07], "bug", segments=8)
        return part
    return {"body": body, "eyes": eyes, "shell": shell, "legsA": legs(0), "legsB": legs(1)}


def moldking():
    body = Part((0, 0, 0.2))
    body.lathe([(0, 0.15), (1.5, 0.2), (1.85, 0.7), (1.8, 1.4), (1.4, 2.25), (0.85, 2.75), (0, 2.95)], "moldking", segments=30,
               wave=lambda a, z: 1 + 0.05 * math.sin(a * 7 + z * 3))
    body.spikes((0, 0, 1.45), (1.75, 1.68, 1.5), 110, 0.46, 0.26, "moldking",
                skip=lambda n: (n.y < -0.5 and -0.5 < n.z < 0.62) or n.z > 0.86 or n.z < -0.8)
    for at, s in (((1.25, -0.2, 2.1), 0.36), ((-1.45, 0.35, 1.7), 0.42), ((0.4, 1.35, 2.0), 0.4), ((1.7, 0.5, 1.0), 0.3), ((-1.5, -0.75, 0.8), 0.28)):
        body.ball(at, s, "moldking2")
    body.ball((0, -1.62, 1.02), (0.72, 0.22, 0.4), "ink")
    body.ball((0, -1.74, 0.82), (0.42, 0.14, 0.17), "tongue")
    for x in (-0.42, 0.42):
        body.cone((x, -1.8, 1.22), 0.13, 0.015, 0.34, "fang", turn=(180, 0, 0), segments=8)
    for x in (-0.16, 0.18):
        body.cone((x, -1.83, 0.78), 0.09, 0.015, 0.22, "fang", segments=8)
    eyes = Part((0, -1.5, 1.75)).eyes(0.6, -1.42, 1.8, 0.31, tilt=22, brow="ink")
    crown = Part((0, 0, 2.75))
    crown.lathe([(0.78, 2.66), (0.86, 3.0), (0.74, 3.0), (0.66, 2.66)], "gold", segments=20)
    for i in range(5):
        a = i * 2 * math.pi / 5 - math.pi / 2
        x, y = math.cos(a) * 0.8, math.sin(a) * 0.8
        crown.cone((x, y, 3.18), 0.24, 0.02, 0.56, "gold", segments=8)
        crown.ball((x, y, 3.48), 0.1, "goldlight", segments=10, rings=8)
        crown.ball((x * 1.06, y * 1.06, 2.86), 0.1, "heart", segments=10, rings=8)

    def arm(side):
        part = Part((side * 1.6, -0.2, 1.35))
        part.tube([(side * 1.6, -0.2, 1.35), (side * 2.1, -0.4, 1.15), (side * 2.3, -0.75, 0.85)], [0.34, 0.32, 0.36], "moldking")
        part.ball((side * 2.34, -0.85, 0.78), 0.44, "moldking")
        for i in (-1, 0, 1):
            part.cone((side * 2.34 + i * 0.24, -1.24, 0.66), 0.1, 0.01, 0.28, "fang", turn=(100, 0, i * 12), segments=8)
        return part
    return {"body": body, "eyes": eyes, "crown": crown, "armL": arm(-1), "armR": arm(1),
            "footL": foot(-0.8, "moldking", -0.4, 0.55), "footR": foot(0.8, "moldking", -0.4, 0.55)}


# ---------------------------------------------------------------- merchant

def merchant():
    """An old teapot with a moustache, a monocle and a coin for a lid knob."""
    body = Part((0, 0, 0.2))
    body.lathe([(0, 0.12), (0.85, 0.14), (1.12, 0.45), (1.32, 1.0), (1.26, 1.6), (0.98, 2.1), (0.7, 2.32), (0.72, 2.4), (0, 2.4)], "teapot", segments=30)
    body.lathe([(1.33, 0.86), (1.37, 0.98), (1.35, 1.1)], "teapot2", segments=30)
    body.lathe([(0.9, 0.1), (0.98, 0.0), (0.94, 0.22)], "gold", segments=24)
    body.tube([(1.05, 0, 1.1), (1.6, 0, 1.2), (1.82, 0, 1.7), (2.12, 0, 2.1)], [0.36, 0.27, 0.19, 0.16], "teapot")
    body.lathe([(0.15, 0), (0.23, 0.05), (0.15, 0.1)], "gold", at=(2.1, 0, 2.07), turn=(0, 38, 0), segments=14)
    body.tube([(-0.98, 0, 1.95), (-1.6, 0, 2.05), (-1.95, 0, 1.6), (-1.75, 0, 0.95), (-1.15, 0, 0.75)], [0.15, 0.16, 0.16, 0.15, 0.14], "gold")
    for side in (-1, 1):
        body.ball((side * 0.66, -1.12, 1.18), (0.2, 0.08, 0.13), "cheek", segments=12, rings=8)
        body.tube([(0, -1.33, 1.22), (side * 0.28, -1.42, 1.1), (side * 0.6, -1.34, 1.06), (side * 0.86, -1.18, 1.26)], [0.12, 0.18, 0.12, 0.02], "hair")
    body.lathe([(0.23, 0), (0.29, 0.03), (0.29, 0.07), (0.23, 0.09)], "gold", at=(0.4, -1.17, 1.6), turn=(74, 0, 14), segments=20)
    body.tube([(0.64, -1.15, 1.5), (0.82, -1.1, 1.2), (0.98, -0.9, 0.9)], 0.025, "gold", segments=6)
    eyes = Part((0, -1.15, 1.6)).eyes(0.39, -1.13, 1.6, 0.17)
    for side in (-1, 1):
        eyes.tube([(side * 0.2, -1.16, 1.9), (side * 0.42, -1.14, 1.98), (side * 0.62, -1.02, 1.9)], [0.04, 0.08, 0.04], "hair", segments=8)
    lid = Part((0, 0, 2.4))
    lid.lathe([(0.86, 2.36), (0.88, 2.46), (0.7, 2.66), (0.3, 2.8), (0, 2.84)], "teapot2", segments=26)
    lid.lathe([(0.86, 2.36), (0.92, 2.4), (0.88, 2.47)], "gold", segments=26)
    lid.lathe([(0.09, 2.78), (0.07, 2.92)], "gold", segments=10)
    lid.lathe([(0, -0.06), (0.24, -0.06), (0.28, 0), (0.24, 0.06), (0, 0.06)], "gold", at=(0, 0, 3.12), turn=(90, 0, 0), segments=20)

    def hand(side):
        return Part((side * 1.3, -0.55, 0.95)).ball((side * 1.32, -0.75, 0.95), (0.26, 0.3, 0.24), "teapot2", segments=14, rings=10)
    return {"body": body, "eyes": eyes, "lid": lid, "handL": hand(-1), "handR": hand(1)}


def stall():
    part = Part()
    for x in (-2.75, 2.75):
        part.cone((x, 1.25, 2.1), 0.14, 0.12, 4.2, "wooddark", segments=10)
        part.cone((x, -0.55, 1.75), 0.13, 0.11, 3.5, "wooddark", segments=10)
    stripes = 9
    width = 6.6 / stripes
    for i in range(stripes):
        x = -3.3 + width * (i + 0.5)
        color = "awning" if i % 2 == 0 else "cloth"
        part.box((x, 0.2, 3.95), (width + 0.01, 2.5, 0.14), color, turn=(19, 0, 0), bevel=0.03)
        part.lathe([(width / 2, 0), (width / 2, 0.14), (0, 0.14)], color, at=(x, -0.98, 3.42), turn=(90, 0, 0), segments=18, scale=(1, 1.15, 1))
    part.tube([(-3.35, 1.4, 4.38), (3.35, 1.4, 4.38)], 0.12, "wood", segments=10)
    # Shelf behind the merchant, with a few jars.
    part.box((0, 1.5, 1.5), (5.4, 0.5, 0.14), "wood", bevel=0.04)
    for x, c in ((-2.2, "heart"), (-1.5, "leaf"), (1.5, "spore"), (2.2, "gold")):
        part.lathe([(0, 0), (0.24, 0.02), (0.28, 0.2), (0.22, 0.5), (0.13, 0.6), (0.16, 0.7), (0, 0.72)], c, at=(x, 1.45, 1.57), segments=14)
        part.cone((x, 1.45, 2.33), 0.12, 0.14, 0.14, "cork", segments=10)
    for x in (-2.45, 2.45):
        part.box((x, -0.1, 0.5), (0.95, 0.95, 1.0), "wood2", bevel=0.07)
        part.box((x, -0.1, 0.5), (1.02, 1.02, 0.2), "wood", bevel=0.05)
    return {"body": part}


# ---------------------------------------------------------------- objects

def pedestal():
    part = Part()
    part.lathe([(0, 0), (0.95, 0), (1.0, 0.12), (0.78, 0.26), (0.66, 0.5), (0.72, 0.72), (0.95, 0.82), (0.97, 0.94), (0, 0.94)], "stone", segments=20)
    part.lathe([(0, 0.95), (0.8, 0.95), (0.84, 1.02), (0, 1.1)], "awning", segments=20)
    return {"body": part}


def mystery():
    body = Part()
    body.box((0, 0, 0.55), (1.15, 1.15, 1.0), "box", bevel=0.1)
    body.box((0, 0, 0.55), (0.28, 1.2, 1.04), "ribbon", bevel=0.04)
    body.box((0, 0, 0.55), (1.2, 0.28, 1.04), "ribbon", bevel=0.04)
    lid = Part((0, 0, 1.05))
    lid.box((0, 0, 1.15), (1.35, 1.35, 0.3), "box", bevel=0.09)
    lid.box((0, 0, 1.16), (0.3, 1.39, 0.32), "ribbon", bevel=0.04)
    lid.box((0, 0, 1.16), (1.39, 0.3, 0.32), "ribbon", bevel=0.04)
    for side in (-1, 1):
        lid.tube([(0, 0, 1.32), (side * 0.3, 0, 1.66), (side * 0.58, 0, 1.6), (side * 0.42, 0, 1.36), (0, 0, 1.33)], [0.07, 0.12, 0.13, 0.1, 0.07], "ribbon", segments=8)
    return {"body": body, "lid": lid}


def heart_points(size, n=40):
    points = []
    for i in range(n):
        a = 2 * math.pi * i / n
        points.append((size * 16 * math.sin(a) ** 3 / 17,
                       size * (13 * math.cos(a) - 5 * math.cos(2 * a) - 2 * math.cos(3 * a) - math.cos(4 * a)) / 17 + size * 0.15))
    return points


def heart():
    part = Part((0, 0, 1))
    part.puff(heart_points(0.85), 0.8, "heart", at=(0, 0, 1))
    part.ball((-0.38, -0.27, 1.4), (0.17, 0.08, 0.12), "heartlight", turn=(0, 35, 0), segments=12, rings=8)
    return {"body": part}


def wingheart():
    """Brings a teammate back: a heart with little wings and a halo."""
    part = heart()["body"]
    for side in (-1, 1):
        for i, (length, z) in enumerate(((0.8, 1.5), (0.66, 1.25), (0.48, 1.02))):
            part.ball((side * (0.75 + length * 0.5), 0.1, z), (length * 0.62, 0.1, 0.17), "white", turn=(0, side * (-28 + i * 16), 0), segments=12, rings=8)
    part.lathe([(0.42, 0), (0.5, 0.06), (0.42, 0.12), (0.36, 0.06)], "goldlight", at=(0, 0, 2.15), segments=20)
    return {"body": part}


def coin():
    part = Part((0, 0, 0.6))
    part.lathe([(0, -0.07), (0.4, -0.07), (0.46, -0.1), (0.56, -0.1), (0.6, 0), (0.56, 0.1), (0.46, 0.1), (0.4, 0.07), (0, 0.07)],
               "gold", at=(0, 0, 0.6), turn=(90, 0, 0), segments=28)
    # A small boomerang on both faces.
    for y in (-0.09, 0.09):
        part.tube([(-0.24, y, 0.46), (-0.06, y, 0.75), (0.02, y, 0.78), (0.26, y, 0.5)], [0.05, 0.08, 0.08, 0.05], "goldlight", segments=8)
    return {"body": part}


def crate():
    part = Part()
    part.box((0, 0, 0.85), (1.56, 1.56, 1.56), "wood2", bevel=0.05)
    for a in (0, 90, 180, 270):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))

        def put(x, z, size, turn=0):
            part.box((c * x + s * 0.8, s * x - c * 0.8, z), size, "wood", turn=(0, turn, a), bevel=0.035)
        put(0, 0.17, (1.74, 0.16, 0.3))
        put(0, 1.53, (1.74, 0.16, 0.3))
        put(-0.72, 0.85, (0.3, 0.11, 1.1))
        put(0.72, 0.85, (0.3, 0.11, 1.1))
        put(0, 0.85, (1.35, 0.1, 0.22), 44)
    for x in (-0.48, 0, 0.48):
        part.box((x, 0, 1.64), (0.44, 1.6, 0.1), "wood2", bevel=0.03)
    return {"body": part}


def jar():
    part = Part()
    part.lathe([(0, 0), (0.62, 0.01), (0.74, 0.14), (0.78, 0.6), (0.72, 1.05), (0.52, 1.25), (0.52, 1.36), (0, 1.36)], "jar", segments=20)
    part.lathe([(0.8, 0.36), (0.83, 0.6), (0.78, 0.84)], "paper", segments=20)
    part.lathe([(0, 1.34), (0.6, 1.34), (0.63, 1.44), (0.58, 1.58), (0, 1.62)], "cork", segments=18)
    # The label shows a cookie.
    part.ball((0, -0.83, 0.6), (0.19, 0.04, 0.19), "cookie", segments=14, rings=8)
    for x, z in ((-0.07, 0.66), (0.08, 0.62), (0, 0.51)):
        part.ball((x, -0.87, z), 0.032, "hair", segments=6, rings=5)
    return {"body": part}


def shard(color, inner):
    """A broken piece, thrown around when an object is smashed."""
    part = Part()
    part.box((0, 0, 0), (0.62, 0.3, 0.12), color, bevel=0.03)
    part.box((0.1, 0.05, 0.07), (0.3, 0.14, 0.04), inner, bevel=0.01)
    return {"body": part}


def sign():
    """Signpost for an exit. The board lies flat, so that it can point anywhere on the map."""
    post = Part()
    post.cone((0, 0, 1.15), 0.15, 0.12, 2.3, "wooddark", segments=10)
    post.ball((0, 0, 0.06), (0.5, 0.5, 0.14), "leaf", segments=12, rings=8)
    arrow = Part((0, 0, 2.3))
    shape = [(-1.15, -0.42), (0.5, -0.42), (0.5, -0.8), (1.5, 0), (0.5, 0.8), (0.5, 0.42), (-1.15, 0.42), (-0.9, 0)]
    arrow.outline([(x, z) for x, z in shape], 0.26, "wood2", at=(0, 0, 2.3), turn=(90, 0, -90), bevel=0.05, smooth=False, gradient=False)
    arrow.outline([(x * 0.82 + 0.05, z * 0.66) for x, z in shape], 0.34, "awning", at=(0, 0, 2.3), turn=(90, 0, -90), bevel=0.03, smooth=False, gradient=False)
    return {"post": post, "arrow": arrow}


def spore():
    part = Part()
    part.ball((0, 0, 0), 0.42, "spore", segments=16, rings=10)
    part.spikes((0, 0, 0), (0.4, 0.4, 0.4), 20, 0.2, 0.11, "sporelight")
    return {"body": part}


for build in (moldling, fly, spitter, beetle, moldking, merchant, stall, pedestal, mystery, heart, wingheart, coin,
              crate, jar, sign, spore, *hub.MODELS, *hub.PICTURES):
    models[build.__name__] = build()
models["plank"] = shard("wood2", "wood")
models["glass"] = shard("jar", "paper")

pictures = {build.__name__ for build in hub.PICTURES}
shown = kit.finish(models, mat, skip=pictures)
with open(os.path.join(kit.ASSETS, "isle.json"), "w", encoding="utf-8", newline="\n") as file:
    json.dump(hub.ISLE, file)
    file.write("\n")

# ---------------------------------------------------------------- renders

scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.eevee.taa_render_samples = 32
scene.view_settings.view_transform = "Standard"
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
world = bpy.data.worlds.new("World")
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.82, 1, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.55
scene.world = world


def light(direction, energy, color=(1, 1, 1)):
    data = bpy.data.lights.new("Sun", "SUN")
    data.energy, data.color, data.angle = energy, color, 0.15
    lamp = bpy.data.objects.new("Sun", data)
    lamp.rotation_euler = Vector(direction).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(lamp)


light((0.5, 0.8, -1), 3.2, (1, 0.95, 0.86))
light((-0.8, 0.3, -0.3), 0.8, (0.8, 0.85, 1))
camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
scene.collection.objects.link(camera)
scene.camera = camera


def look(target, direction, size=None, distance=40, lens=None):
    direction = Vector(direction).normalized()
    camera.location = Vector(target) - direction * distance
    camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    if size:
        camera.data.type, camera.data.ortho_scale = "ORTHO", size
    else:
        camera.data.type, camera.data.lens = "PERSP", lens


def only(*names):
    for collection in scene.collection.children:
        hidden = bool(names) and collection.name not in names
        collection.hide_render = hidden


def render(path, width, height, transparent):
    scene.render.resolution_x, scene.render.resolution_y = width, height
    scene.render.film_transparent = transparent
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


icons = os.path.join(kit.ASSETS, "icons")
for name, target, size, direction in (("coin", (0, 0, 0.6), 1.4, (-0.28, 1, -0.12)), ("heart", (0, 0, 1.0), 1.95, (0, 1, -0.1)),
                                      ("wingheart", (0, 0, 1.25), 3.4, (0, 1, -0.1)), ("mystery", (0, 0, 0.82), 2.3, (-0.45, 1, -0.5)),
                                      ("moldling", (0, 0, 1.2), 3.1, (-0.2, 1, -0.25)), ("merchant", (0.05, 0, 1.65), 4.3, (-0.15, 1, -0.15)),
                                      ("jar", (0, 0, 0.8), 2.2, (0, 1, -0.3)), ("beetle", (0, 0.2, 0.9), 3.5, (-0.25, 1, -0.45)), ("moldking", (0, 0, 1.75), 5.2, (-0.15, 1, -0.2)),
                                      *hub.ICONS):
    only(name)
    look(target, direction, size)
    render(os.path.join(icons, name + ".png"), 192, 192, True)
only()

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(kit.HERE, "boomerogue.blend"), compress=True)

if "--" in sys.argv:
    x, y, row = 0, 0, 0
    for name, parts in shown.items():
        if name == "isle" or name in pictures:
            for obj in parts:
                obj.hide_render = True
            continue
        width = {"stall": 8, "moldking": 6.5, "merchant": 6}.get(name, 4.2)
        if x + width > 30:
            x, y = 0, y - 6.5
        for obj in parts:
            obj.location += Vector((x + width / 2, y, 0))
        x += width
    look((15, y / 2 + 1, 0), (0, 1, -0.95), 32, 80)
    path = sys.argv[sys.argv.index("--") + 1]
    render(path, 1800, 1100, False)
    # The Hub, seen more or less as in the game.
    for name, parts in shown.items():
        for obj in parts:
            obj.hide_render = name != "isle"
    look((0, 3, 0), (0, 0.56, -0.83), 54, 120)
    render(os.path.splitext(path)[0] + "-hub.png", 1800, 1100, False)
print("DONE", len(models), "models")
