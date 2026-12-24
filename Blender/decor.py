"""
Models the decorations of the ship and saves them where Unity finds them (Assets/SpaceGame/Models).

    blender --background --python Blender/decor.py                      all of them
    blender --background --python Blender/decor.py -- bonsai telescope  only these

It also works without Blender itself, with "pip install bpy" and "python Blender/decor.py bonsai".

"Fabric" and "Accent" are the materials that change with the colour chosen in the game, so everything uses one of them.
What stands on the floor has its origin in the middle of the underside, what hangs on a wall in the middle of the back.
"""
import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Vector, noise

sys.path.insert(0, str(Path(__file__).resolve().parent))
from shapes import GOLDEN, Model, polar, ring, rounded, smooth  # noqa: E402

FOLDER = Path(__file__).resolve().parent.parent / "Assets/SpaceGame/Models"


# ---------------------------------------------------------------- Seats

def beanbag(m):
    def sack(p):
        height = p.z * 0.5 + 0.5
        wide = 1.0 - 0.42 * max(0.0, height - 0.35) ** 1.3  # narrow at the top
        seam = 1 - 0.035 * abs(math.cos(3 * math.atan2(p.y, p.x))) ** 24
        out = Vector((p.x * wide * seam, p.y * wide * seam + 0.24 * height ** 2, p.z))
        seat = math.exp(-((out.x / 0.55) ** 2 + ((out.y + 0.42) / 0.5) ** 2)) * max(0.0, p.z + 0.35)
        out = out * (1 + 0.025 * noise.noise(p * 2.5)) + Vector((0, 0.1, -0.62)) * seat
        out.z = max(out.z, -0.8)  # flat underneath
        return out

    size = Vector((0.45, 0.44, 0.42))
    with m.placed((0, 0, 0.336)):
        m.ball("Fabric", (0, 0, 0), size, 60, shape=sack)
        for i in range(6):
            points = []
            for step in range(2, 25):
                angle, down = math.radians(i * 60), math.pi * (1 - step / 24 * 0.985)
                p = sack(Vector((math.cos(angle) * math.sin(down), math.sin(angle) * math.sin(down), math.cos(down))))
                points.append([p.x * size.x, p.y * size.y, max(p.z * size.z, -0.33)])
            m.tube("Accent", points, 0.006, 6)
        top = Vector(a * b for a, b in zip(sack(Vector((0, 0, 1))), size))
        m.tube("Accent", smooth([top + Vector(p) for p in [(-0.04, 0, -0.01), (-0.035, 0, 0.045), (0.035, 0, 0.045), (0.04, 0, -0.01)]]), 0.011, 8)


# ---------------------------------------------------------------- Plants

def bonsai(m):
    outline = rounded(0.32, 0.21, 0.05)
    for height, thick, grow in [(0.034, 0.044, 1.0), (0.062, 0.014, 1.06)]:
        m.prism("Accent", [(x * grow, y * grow) for x, y in outline], thick, (0, 0, height), (90, 0, 0), 0.005, 2)
    m.prism("Soil", [(x * 0.93, y * 0.9) for x, y in outline], 0.01, (0, 0, 0.066), (90, 0, 0))
    for x in (-0.11, 0.11):
        for y in (-0.06, 0.06):
            m.box("Accent", (x, y, 0.008), (0.04, 0.03, 0.016), 0.004)
    chance = random.Random(4)
    m.blob("Leaf", (0.02, -0.005, 0.064), (0.12, 0.075, 0.018), 3, shape=lambda p: p * (1 + 0.25 * noise.noise(p * 3)))
    m.blob("Meteorite", (0.1, -0.04, 0.076), (0.026, 0.02, 0.022), 2, shape=lambda p: p * (1 + 0.4 * noise.noise(p * 2)), sharp=30)

    trunk = smooth([(-0.05, 0, 0.06), (-0.035, 0.005, 0.1), (0.015, 0, 0.14), (0.03, -0.005, 0.185), (-0.01, 0, 0.235), (-0.02, 0, 0.29)])
    m.tube("Wood", trunk, [0.026 * (1 - 0.68 * i / (len(trunk) - 1)) for i in range(len(trunk))], 10)
    for angle in range(0, 360, 60):
        m.tube("Wood", [Vector((-0.05, 0, 0.085)), Vector((-0.05, 0, 0.072)) + polar(angle, 0.026), Vector((-0.05, 0, 0.06)) + polar(angle, 0.05)], [0.014, 0.01, 0.003], 6)
    pads = [((0.115, -0.015, 0.205), 0.075), ((-0.115, 0.01, 0.235), 0.07), ((0.045, 0.045, 0.255), 0.06), ((-0.015, -0.005, 0.315), 0.085), ((-0.05, -0.055, 0.265), 0.05)]
    for (x, y, z), size in pads:
        start = trunk[min(len(trunk) - 1, int((z - 0.1) / 0.2 * len(trunk) * 0.8))]
        m.tube("Wood", smooth([start, (start + Vector((x, y, z))) / 2 + Vector((0, 0, -0.012)), (x, y, z - 0.005)], 4), 0.006, 6)
        for i in range(16):
            # Tufts that together make a flat cloud
            away = math.sqrt((i + 0.5) / 16)
            spot = Vector((x, y, z)) + polar(i * GOLDEN, away * size) + Vector((0, 0, (1 - away ** 2) * size * 0.35))
            seed = Vector((i * 3.1, x * 40, z * 20))
            m.blob("Leaf", spot, size * chance.uniform(0.34, 0.46), 2, shape=lambda p: Vector((p.x, p.y, p.z * 0.72)) * (1 + 0.5 * noise.noise(p * 2.6 + seed)), sharp=20)


def cactus(m):
    m.lathe("Accent", [(0.058, 0), (0.062, 0.004), (0.078, 0.085), (0.088, 0.087), (0.09, 0.093), (0.09, 0.112), (0.086, 0.116), (0.078, 0.116), (0.076, 0.1), (0, 0.1)], 32)
    m.lathe("Sand", [(0.077, 0.098), (0.05, 0.106), (0, 0.109)], 24)
    for i in range(7):
        m.blob("Meteorite", polar(i * 53, 0.062, 0.105), 0.008 + i % 3 * 0.002, 1, sharp=30)

    def column(at, radius, height, count, turn=(0, 0, 0)):
        with m.placed(at, turn):
            line = []
            for i in range(15):
                angle = math.pi / 2 * i / 14
                line.append((radius * math.cos(angle) if i < 14 else 0, height - radius + radius * math.sin(angle)))
            line = [(radius * 0.8, 0), (radius * 0.95, height * 0.25), (radius * 1.02, height * 0.6)] + line
            m.lathe("Leaf", line, count * 6, sharp=180, ribs=lambda a: 0.88 + 0.12 * abs(math.cos(math.radians(a) * count / 2)))
            rows = max(3, int(height / 0.02))
            for i in range(count):
                for row in range(1, rows):
                    z = height * row / rows
                    wide = radius if z < height - radius else math.sqrt(max(0, radius ** 2 - (z - height + radius) ** 2))
                    for lift in (-0.5, 0.6):
                        way = polar(i * 360 / count + lift * 22, 1, lift)
                        start = polar(i * 360 / count, wide * 0.98, z)
                        m.rod("Paper", start, start + way * 0.009, 0.0007, 0.0002, 3)

    column((0, 0, 0.1), 0.037, 0.185, 10)
    column((0.075, 0, 0.19), 0.019, 0.075, 8)
    column((-0.068, 0, 0.165), 0.017, 0.055, 8)
    m.tube("Leaf", smooth([(0.025, 0, 0.17), (0.055, 0, 0.172), (0.075, 0, 0.195)]), 0.0155, 10)
    m.tube("Leaf", smooth([(-0.025, 0, 0.148), (-0.052, 0, 0.15), (-0.068, 0, 0.17)]), 0.0135, 10)
    for layer, (count, length, lean) in enumerate([(9, 0.032, 62), (7, 0.027, 34)]):
        for i in range(count):
            m.leaf("Blossom", (0, 0, 0.283), i * 360 / count + layer * 20, lean, length, 0.013, 25, 0.3)
    m.ball("Brass", (0, 0, 0.29), 0.006, 10)


def flowers(m):
    m.lathe("Accent", [(0.034, 0), (0.037, 0.003), (0.052, 0.04), (0.056, 0.075), (0.046, 0.12), (0.027, 0.16), (0.024, 0.18), (0.031, 0.2),
                       (0.028, 0.2), (0.02, 0.18), (0.022, 0.16), (0, 0.15)], 36, sharp=60)
    for z, radius in ((0.045, 0.054), (0.105, 0.051)):
        m.torus("Brass", (0, 0, z), radius, 0.0018, sides=36, around=6)
    heads = [(0, 0.03, 0.42), (78, 0.09, 0.375), (150, 0.1, 0.35), (215, 0.085, 0.39), (290, 0.1, 0.345), (335, 0.13, 0.31), (110, 0.14, 0.29)]
    for i, (angle, away, height) in enumerate(heads):
        top = polar(angle, away, height)
        line = smooth([(0, 0, 0.155), polar(angle, 0.012, 0.2), polar(angle, away * 0.55, height * 0.82), top], 5)
        m.tube("Leaf", line, 0.0022, 6)
        tilt = (0, 12 + away * 330, angle)
        with m.placed(top, tilt):
            petals = "Blossom" if i % 3 == 0 else "Ceramic" if i % 3 == 1 else "Fabric"
            count = 12 if i % 3 == 1 else 8
            for layer in range(2):
                for j in range(count):
                    m.leaf(petals, (0, 0, 0.001 + layer * 0.002), (j + layer * 0.5) * 360 / count, 74 - layer * 22, 0.04 - layer * 0.008, 0.03 if count == 8 else 0.017, 22, 0.18)
            m.lathe("Brass", [(0.01, 0), (0.011, 0.005), (0.007, 0.0105), (0, 0.012)], 14, sharp=180)
            m.lathe("Leaf", [(0.0025, -0.01), (0.0075, -0.002), (0.004, 0.001)], 8)
        for j in (6, 9):
            m.leaf("Leaf", line[j], angle + 100 + j * 70, 42, 0.075, 0.024, 50, 0.3)
    for i in range(9):
        m.leaf("Leaf", (0, 0, 0.185), i * GOLDEN, 25 + i * 4, 0.12 + i % 3 * 0.02, 0.026, 55, 0.3)


# ---------------------------------------------------------------- Leisure

def arcade(m):
    # The side as seen from the right: (depth, height), with the front at the left
    side = [(-0.4, 0), (0.4, 0), (0.4, 1.78), (-0.3, 1.78), (-0.34, 1.74), (-0.34, 1.56), (-0.12, 1.5), (-0.02, 1.0), (-0.37, 0.9), (-0.42, 0.86), (-0.42, 0.78), (-0.33, 0.7), (-0.33, 0.12), (-0.4, 0.08)]
    for x in (-0.345, 0.345):
        m.prism("Wall Dark", side, 0.03, (x, 0, 0), (0, 0, 90), 0.004)
        m.tube("Accent", [(x, y, max(z, 0.0105)) for y, z in side], 0.0105, 6, True)
        stripe = [(-0.32, 0.2), (-0.1, 0.2), (0.39, 1.25), (0.39, 1.62)]
        outer = math.copysign(0.0165, x)
        m.prism("Accent", stripe, 0.004, (x + outer, 0, 0), (0, 0, 90))
        m.prism("Fabric", [(-0.02, 0.2), (0.1, 0.2), (0.39, 0.82), (0.39, 1.08)], 0.004, (x + outer, 0, 0), (0, 0, 90))
    body = [(-0.31, 0.1), (0.385, 0.1), (0.385, 1.76), (-0.29, 1.76), (-0.1, 1.51), (0.0, 0.98), (-0.355, 0.875), (-0.4, 0.8), (-0.31, 0.71)]
    m.prism("Console", body, 0.66, turn=(0, 0, 90))
    m.box("Console", (0, 0.02, 0.05), (0.66, 0.68, 0.1), 0)

    # Sign with a light behind it
    m.box("Lamp Glow", (0, -0.315, 1.65), (0.62, 0.02, 0.15), 0.003)
    m.box("Trim", (0, -0.315, 1.735), (0.66, 0.035, 0.018), 0.004)
    m.box("Trim", (0, -0.315, 1.565), (0.66, 0.035, 0.018), 0.004)
    m.text("Console", "STAR RAID", 0.125, (0, -0.327, 1.652))
    for x in (-0.18, 0.18):
        for i in range(5):
            m.box("Trim", (x, -0.215 - i * 0.018, 1.527 + i * 0.0049), (0.16, 0.007, 0.008), 0.001, (-15, 0, 0))

    # Screen, leaning back
    with m.placed((0, -0.055, 1.245), (-11.3, 0, 0)):
        m.box("Console", (0, 0.004, 0), (0.62, 0.03, 0.5), 0.004)
        for x in (-0.285, 0.285):
            m.box("Trim", (x, -0.016, 0), (0.03, 0.02, 0.47), 0.004)
        for z in (-0.22, 0.22):
            m.box("Trim", (0, -0.016, z), (0.6, 0.02, 0.03), 0.004)
        m.box("Screen", (0, -0.0125, 0), (0.54, 0.006, 0.41), 0)
        pixel = 0.0085

        def sprite(material, rows, x, z):
            for i, row in enumerate(rows):
                for j, dot in enumerate(row):
                    if dot == "#":
                        m.box(material, (x + (j - (len(row) - 1) / 2) * pixel, -0.0165, z - i * pixel), (pixel * 0.92, 0.003, pixel * 0.92), 0)

        saucer = ["..###..", ".#####.", "##.#.##", "#######", ".#...#."]
        squid = ["#..#..#", ".#####.", "##.#.##", "#######", "#.#.#.#"]
        for row, (material, shape) in enumerate([("Neon Pink", saucer), ("Reactor", squid), ("Tether Glow", saucer)]):
            for column in range(5):
                if (row, column) != (2, 3):
                    sprite(material, shape, -0.18 + column * 0.085, 0.145 - row * 0.065)
        sprite("Lamp Glow", ["...#...", "..###..", ".#####.", "#######", "##...##"], 0.05, -0.135)
        for z in (-0.1, -0.03):
            m.box("Lamp Glow", (0.05, -0.0165, z), (0.004, 0.003, 0.026), 0)
        for i in range(3):
            sprite("Tether Glow", [".####.", "######", "##..##"], -0.19 + i * 0.16, -0.085)

    # Controls
    with m.placed((0, -0.19, 0.938), (15.9, 0, 0)):
        m.box("Trim", (0, 0, 0.004), (0.62, 0.3, 0.008), 0.003)
        for x in (-0.2, 0.08):
            m.lathe("Console", [(0.03, 0.006), (0.03, 0.012), (0.012, 0.018), (0, 0.018)], 16, (x, 0, 0))
            m.rod("Trim", (x, 0, 0.01), (x, 0, 0.075), 0.006, sides=8)
            m.ball("Accent", (x, 0, 0.085), 0.019, 16)
            for i, material in enumerate(["Neon Pink", "Reactor", "Lamp Glow"]):
                spot = (x + 0.075 + i * 0.042, -0.012 + i % 2 * 0.03, 0)
                m.lathe("Console", [(0.018, 0.006), (0.018, 0.013), (0.013, 0.014), (0, 0.014)], 16, spot)
                m.lathe(material, [(0.012, 0.012), (0.012, 0.018), (0.009, 0.021), (0, 0.021)], 16, spot)

    # Coins
    m.box("Wall Dark", (0, -0.315, 0.42), (0.34, 0.02, 0.4), 0.005)
    m.box("Trim", (0, -0.322, 0.42), (0.3, 0.014, 0.36), 0.005)
    for x in (-0.07, 0.07):
        m.box("Console", (x, -0.33, 0.5), (0.075, 0.012, 0.1), 0.004)
        m.box("Lamp Glow", (x, -0.336, 0.515), (0.045, 0.006, 0.045), 0.002)
        m.box("Trim", (x, -0.337, 0.47), (0.006, 0.006, 0.024), 0)
        m.box("Console", (x, -0.33, 0.33), (0.07, 0.01, 0.055), 0.003)
    m.lathe("Brass", [(0.011, 0), (0.011, 0.006), (0.008, 0.008), (0, 0.008)], 14, (0, -0.328, 0.41), (90, 0, 0))


def telescope(m):
    top = 0.98
    for i, angle in enumerate((90, 210, 330)):
        foot, hip = polar(angle, 0.42, 0.012), polar(angle, 0.055, top - 0.03)
        knee = foot.lerp(hip, 0.42)
        side = polar(angle + 90, 0.017)
        for sign in (-1, 1):
            m.rod("Wood", knee + side * sign * 0.9, hip + side * sign, 0.0105, sides=8)
        m.rod("Wood", foot + Vector((0, 0, 0.03)), foot.lerp(hip, 0.55), 0.0115, 0.012, 8)
        m.rod("Console", foot - Vector((0, 0, 0.012)), foot + Vector((0, 0, 0.035)), 0.016, 0.013, 12)
        m.ball("Brass", knee, 0.027, 14)
        m.rod("Brass", hip - side * 1.8, hip + side * 1.8, 0.014, sides=12)
        m.rod("Brass", foot.lerp(hip, 0.36), Vector((0, 0, 0.42)), 0.005, sides=8)
    m.lathe("Brass", [(0.022, 0.405), (0.03, 0.41), (0.03, 0.43), (0.022, 0.435)], 16)
    m.lathe("Accent", [(0.05, top - 0.055), (0.066, top - 0.045), (0.066, top - 0.005), (0.055, top + 0.005)], 28)
    m.lathe("Brass", [(0.026, top), (0.026, top + 0.05), (0.034, top + 0.055), (0.034, top + 0.075), (0.02, top + 0.08)], 20)
    for x in (-0.066, 0.066):
        m.prism("Brass", [(-0.02, 0), (0.02, 0), (0.024, 0.09), (0.015, 0.112), (-0.015, 0.112), (-0.024, 0.09)], 0.012, (x, 0, top + 0.07), (0, 0, 90), 0.003)
        m.lathe("Console", [(0.024, 0), (0.024, 0.012), (0.019, 0.018), (0, 0.018)], 16, (x, 0, top + 0.16), (0, math.copysign(90, x), 0))
    m.box("Brass", (0, 0, top + 0.076), (0.144, 0.04, 0.012), 0.003)

    # Points at the sky in front of it
    with m.placed((0, 0, top + 0.165), (58, 0, 0)):
        m.lathe("Accent", [(0.045, -0.36), (0.045, 0.0), (0.052, 0.04), (0.052, 0.4)], 36, sharp=20)
        for z, radius in ((-0.35, 0.045), (-0.1, 0.045), (0.1, 0.052), (0.37, 0.052)):
            m.lathe("Brass", [(radius, z - 0.013), (radius + 0.006, z - 0.01), (radius + 0.006, z + 0.01), (radius, z + 0.013)], 36)
        m.lathe("Console", [(0.052, 0.39), (0.064, 0.4), (0.064, 0.53), (0.058, 0.53), (0.057, 0.43), (0, 0.43)], 36)
        m.lathe("Lens", [(0.056, 0.43), (0.054, 0.438), (0.03, 0.447), (0, 0.45)], 32, sharp=60)
        m.lathe("Brass", [(0.03, -0.44), (0.034, -0.435), (0.034, -0.4), (0.03, -0.395), (0.03, -0.355)], 24)
        m.lathe("Console", [(0.0, -0.545), (0.012, -0.545), (0.022, -0.55), (0.024, -0.53), (0.018, -0.5), (0.018, -0.44)], 24)
        for x in (-0.045, 0.045):
            m.rod("Brass", (0, 0, -0.415), (x, 0, -0.415), 0.004, sides=8)
            m.lathe("Console", [(0.014, 0), (0.014, 0.014), (0.011, 0.017), (0, 0.017)], 14, (x, 0, -0.415), (0, math.copysign(90, x), 0))
        with m.placed((0, 0.085, -0.13)):
            m.lathe("Trim", [(0.012, -0.12), (0.012, 0.08), (0.019, 0.1), (0.019, 0.16), (0.016, 0.16), (0.014, 0.12), (0, 0.12)], 18)
            m.lathe("Console", [(0, -0.15), (0.013, -0.15), (0.015, -0.145), (0.012, -0.118)], 16)
            for z in (-0.06, 0.05):
                m.rod("Brass", (0, -0.04, z), (0, 0, z), 0.005, sides=8)
                m.torus("Brass", (0, 0, z), 0.015, 0.004, sides=18, around=6)


def guitar(m):
    # Stand
    for x in (-1, 1):
        m.tube("Trim", smooth([(0.03 * x, 0.13, 0.52), (0.07 * x, 0.12, 0.3), (0.13 * x, 0.02, 0.1), (0.17 * x, -0.1, 0.015)]), 0.009, 8)
        m.tube("Trim", smooth([(0.14 * x, -0.015, 0.075), (0.12 * x, -0.07, 0.075), (0.1 * x, -0.15, 0.085), (0.1 * x, -0.16, 0.115)]), 0.009, 8)
        m.ball("Console", (0.17 * x, -0.1, 0.014), 0.014, 10)
    m.tube("Trim", smooth([(0, 0.13, 0.5), (0, 0.17, 0.3), (0, 0.24, 0.012)]), 0.009, 8)
    m.ball("Console", (0, 0.24, 0.014), 0.014, 10)
    m.rod("Trim", (0, 0.13, 0.48), (0, 0.13, 0.63), 0.009, sides=8)
    m.tube("Console", smooth([(-0.045, 0.045, 0.655), (-0.045, 0.095, 0.64), (0, 0.125, 0.63), (0.045, 0.095, 0.64), (0.045, 0.045, 0.655)]), 0.009, 8)
    m.rod("Trim", (-0.14, -0.015, 0.075), (0.14, -0.015, 0.075), 0.008, sides=8)

    with m.placed((0, -0.075, 0.1), (-10, 0, 0)):
        half = [(0, 0), (0.09, 0.006), (0.16, 0.05), (0.187, 0.12), (0.17, 0.19), (0.128, 0.245), (0.118, 0.29), (0.134, 0.345), (0.132, 0.4), (0.09, 0.45), (0.03, 0.465)]
        line = smooth([(x, 0, z) for x, z in half + [(-x, z) for x, z in half[:0:-1]]], 5, True)
        outline = [(p.x, p.z) for p in line]

        def shrunk(by):
            return [(x * (1 - by / 0.18), 0.23 + (z - 0.23) * (1 - by / 0.23)) for x, z in outline]

        m.prism("Accent", outline, 0.088, (0, 0.05, 0), sharp=50)
        m.prism("Wood", shrunk(0.004), 0.006, (0, 0.005, 0), sharp=50)
        for y in (0.004, 0.096):
            m.tube("Paper", [(x, y, z) for x, z in outline], 0.0035, 6, True)
        m.lathe("Console", [(0.048, 0), (0.048, 0.002), (0, 0.002)], 32, (0, 0.002, 0.3), (90, 0, 0))
        for radius in (0.05, 0.058):
            m.torus("Paper", (0, 0.002, 0.3), radius, 0.0015, (90, 0, 0), 36, 6)
        m.box("Console", (0, -0.003, 0.125), (0.13, 0.012, 0.024), 0.004)
        m.box("Paper", (0, -0.01, 0.13), (0.075, 0.006, 0.004), 0.001)
        # Neck
        m.box("Wood", (0, 0.016, 0.62), (0.05, 0.026, 0.37), 0.009)
        m.box("Console", (0, -0.001, 0.58), (0.052, 0.008, 0.46), 0.002)
        for i in range(15):
            z = 0.805 - 0.445 * (1 - 2 ** (-i / 12)) * 1.62
            if z > 0.36:
                m.box("Brass", (0, -0.0055, z), (0.05, 0.002, 0.002), 0)
            if i in (3, 5, 7, 9):
                m.lathe("Paper", [(0.0045, 0), (0.0045, 0.001), (0, 0.001)], 10, (0, -0.0048, z + 0.012), (90, 0, 0))
        m.box("Paper", (0, -0.004, 0.81), (0.052, 0.008, 0.005), 0.001)
        m.prism("Accent", [(-0.026, 0), (0.026, 0), (0.038, 0.04), (0.036, 0.15), (0.012, 0.165), (0, 0.158), (-0.012, 0.165), (-0.036, 0.15), (-0.038, 0.04)], 0.016, (0, 0.012, 0.812), (-9, 0, 0), 0.003)
        for i in range(6):
            x, z = math.copysign(0.024, i - 2.5), 0.86 + i % 3 * 0.042
            y = 0.004 + (z - 0.812) * 0.158
            m.rod("Trim", (x, y, z), (x, y - 0.018, z), 0.0035, sides=8)
            m.rod("Trim", (x, y + 0.012, z), (x * 2.1, y + 0.012, z), 0.003, sides=6)
            m.box("Ceramic", (x * 2.3, y + 0.012, z), (0.012, 0.008, 0.017), 0.003)
            string = (i - 2.5) * 0.0078
            m.tube("Trim", [(string * 1.25, -0.0135, 0.131), (string, -0.0095, 0.81), (x, y - 0.012, z)], 0.0008, 4)


def recordplayer(m):
    for x in (-0.18, 0.18):
        for y in (-0.13, 0.13):
            m.lathe("Console", [(0.018, 0), (0.022, 0.004), (0.022, 0.018)], 16, (x, y, 0))
    m.box("Wood", (0, 0, 0.055), (0.45, 0.35, 0.08), 0.008, steps=2)
    m.box("Accent", (0, 0, 0.097), (0.43, 0.33, 0.008), 0.003)
    with m.placed((-0.05, 0.005, 0.1)):
        m.lathe("Trim", [(0.15, 0), (0.153, 0.003), (0.153, 0.012), (0.15, 0.015), (0, 0.015)], 56)
        grooves = [(0.145, 0.015), (0.146, 0.0165), (0.145, 0.018)]
        for i in range(11):
            r = 0.14 - i * 0.0078
            grooves += [(r, 0.018), (r - 0.0016, 0.0172), (r - 0.0032, 0.018)]
        m.lathe("Console", grooves + [(0.05, 0.018), (0.049, 0.0174), (0, 0.0174)], 56, sharp=15)
        m.lathe("Fabric", [(0.048, 0.017), (0.048, 0.0186), (0, 0.0186)], 32)
        m.torus("Brass", (0, 0, 0.0186), 0.036, 0.001, sides=32, around=4)
        m.rod("Trim", (0, 0, 0.018), (0, 0, 0.028), 0.0035, 0.002, 8)
    # Arm
    with m.placed((0.165, 0.11, 0.1)):
        m.lathe("Trim", [(0.032, 0), (0.032, 0.01), (0.022, 0.014), (0.016, 0.04), (0.012, 0.045), (0, 0.045)], 24)
        m.tube("Trim", smooth([(0.006, 0.055, 0.04), (0, 0, 0.042), (-0.008, -0.13, 0.036), (-0.055, -0.19, 0.028)], 8), 0.0042, 8)
        m.rod("Console", (0.0055, 0.045, 0.04), (0.009, 0.078, 0.04), 0.013, sides=16)
        m.box("Console", (-0.066, -0.203, 0.025), (0.017, 0.034, 0.01), 0.003, (0, 0, -42))
    for i, x in enumerate((0.135, 0.18)):
        m.lathe("Brass", [(0.015, 0.1), (0.015, 0.112), (0.012, 0.115), (0, 0.115)], 20, (x, -0.13, 0))
    m.box("Lamp Glow", (0.2, -0.09, 0.102), (0.008, 0.008, 0.004), 0.001)


def chess(m):
    m.box("Wood", (0, 0, 0.0125), (0.42, 0.42, 0.025), 0.005, steps=2)
    m.box("Accent", (0, 0, 0.0255), (0.372, 0.372, 0.003), 0.001)
    cell = 0.045
    for x in range(8):
        for y in range(8):
            if (x + y) % 2:
                m.box("Paper", ((x - 3.5) * cell, (y - 3.5) * cell, 0.0275), (cell, cell, 0.0012), 0)
    foot = [(0.0155, 0), (0.0165, 0.003), (0.0155, 0.008), (0.011, 0.011)]
    outlines = {
        "pawn": (0.8, foot + [(0.0065, 0.018), (0.0055, 0.028), (0.0095, 0.031), (0.0055, 0.033), (0.0085, 0.038), (0.0085, 0.043), (0.005, 0.048), (0, 0.049)]),
        "rook": (0.95, foot + [(0.0085, 0.018), (0.008, 0.036), (0.0125, 0.039), (0.0125, 0.05), (0.0085, 0.05), (0.0085, 0.045), (0, 0.045)]),
        "knight": (1.0, foot + [(0.01, 0.014), (0, 0.016)]),
        "bishop": (1.0, foot + [(0.0065, 0.02), (0.0055, 0.04), (0.0105, 0.043), (0.006, 0.046), (0.0095, 0.053), (0.0085, 0.06), (0.003, 0.068), (0.004, 0.071), (0.002, 0.074), (0, 0.0745)]),
        "queen": (1.0, foot + [(0.0075, 0.022), (0.006, 0.052), (0.0115, 0.056), (0.0065, 0.059), (0.0115, 0.075), (0.008, 0.076), (0.004, 0.081), (0, 0.083)]),
        "king": (1.0, foot + [(0.008, 0.022), (0.0065, 0.057), (0.012, 0.061), (0.007, 0.064), (0.011, 0.079), (0.006, 0.084), (0, 0.085)])
    }
    back = ["rook", "knight", "bishop", "queen", "king", "bishop", "knight", "rook"]
    pieces = [(kind, x, 0) for x, kind in enumerate(back)] + [("pawn", x, 1) for x in range(8)]
    # A few moves into the game
    moves = {(False, 4, 1): (4, 3), (True, 4, 1): (4, 4), (False, 6, 0): (5, 2), (True, 1, 0): (2, 5), (False, 5, 0): (2, 3), (True, 3, 1): (3, 5)}
    for dark in (False, True):
        for kind, x, y in pieces:
            at = moves.get((dark, x, y), (x, 7 - y if dark else y))
            with m.placed(((at[0] - 3.5) * cell, (at[1] - 3.5) * cell, 0.028), (0, 0, 180 if dark else 0)):
                size, outline = outlines[kind]
                material = "Console" if dark else "Ceramic"
                m.lathe(material, [(r * size, z * size) for r, z in outline], 12, sharp=50)
                if kind == "knight":
                    head = [(-0.008, 0), (0.0085, 0), (0.0095, 0.018), (0.005, 0.034), (0.0, 0.044), (-0.003, 0.038), (-0.0125, 0.027), (-0.0135, 0.021), (-0.009, 0.019), (-0.002, 0.023), (-0.007, 0.01)]
                    m.prism(material, head, 0.0095, (0, 0, 0.013), (0, 0, 90), 0.0018)
                elif kind == "king":
                    m.box(material, (0, 0, 0.091), (0.003, 0.003, 0.015), 0.0005)
                    m.box(material, (0, 0, 0.0925), (0.0095, 0.003, 0.003), 0.0005)


# ---------------------------------------------------------------- Decor

def orrery(m):
    m.lathe("Accent", [(0.2, 0), (0.205, 0.006), (0.205, 0.028), (0.17, 0.045), (0.06, 0.06), (0.045, 0.075)], 40)
    m.torus("Brass", (0, 0, 0.03), 0.204, 0.006, sides=40)
    m.lathe("Wood", [(0.045, 0.07), (0.06, 0.12), (0.052, 0.18), (0.032, 0.24), (0.028, 0.5), (0.036, 0.6), (0.05, 0.64), (0.05, 0.66), (0.03, 0.68)], 28, sharp=60)
    for z, radius in ((0.24, 0.036), (0.6, 0.04), (0.665, 0.052)):
        m.torus("Brass", (0, 0, z), radius, 0.006, sides=28)
    m.rod("Brass", (0, 0, 0.67), (0, 0, 1.03), 0.012, sides=12)
    m.ball("Lamp Glow", (0, 0, 1.09), 0.075, 28)
    m.torus("Brass", (0, 0, 1.09), 0.1, 0.005, (68, 0, 20), 40, 6)

    def gear(z, radius, teeth):
        outline = []
        for i in range(teeth * 4):
            p = polar(i * 90 / teeth, radius if i % 4 < 2 else radius * 0.88)
            outline.append((p.x, p.y))
        m.prism("Brass", outline, 0.009, (0, 0, z), (90, 0, 0), sharp=20)

    #         angle  arm   height ball
    planets = [(265, 0.17, 0.99, 0.024), (20, 0.265, 0.935, 0.042), (170, 0.4, 0.86, 0.062)]
    for i, (angle, arm, height, size) in enumerate(planets):
        level = 0.84 - i * 0.055
        gear(level, 0.05 + i * 0.018, 16 + i * 6)
        end = polar(angle, arm)
        m.lathe("Brass", [(0.02, level + 0.004), (0.02, level + 0.02)], 16)
        m.tube("Brass", [Vector((0, 0, level + 0.014)), polar(angle, arm * 0.97, level + 0.014), polar(angle, arm, level + 0.03), end + Vector((0, 0, height))], 0.0055, 8)
        at = end + Vector((0, 0, height + size))
        if i == 0:
            m.ball("Meteorite", at, size, 20)
        elif i == 1:
            m.ball("Globe", at, size, 32, (0, 15, 0), globe=True)
            moon = at + polar(60, 0.075, 0.02)
            m.tube("Brass", smooth([at - Vector((0, 0, size + 0.004)), at + polar(60, 0.055, -0.045), moon]), 0.0025, 6)
            m.ball("Ceramic", moon, 0.012, 14)
        else:
            m.ball("Fabric", at, size, 32)
            with m.placed(at, (18, 10, 0)):
                for radius, wide in ((0.088, 0.012), (0.108, 0.005)):
                    m.lathe("Brass", [(radius - wide, -0.001), (radius + wide, -0.001), (radius + wide, 0.001), (radius - wide, 0.001)], 48, closed=True)


def lavalamp(m):
    m.lathe("Accent", [(0.07, 0), (0.074, 0.004), (0.048, 0.085), (0.046, 0.1), (0.055, 0.128)], 36)
    m.torus("Trim", (0, 0, 0.099), 0.0465, 0.004, sides=36)
    glass = [(0.053, 0.125), (0.064, 0.165), (0.066, 0.19), (0.056, 0.26), (0.04, 0.34), (0.033, 0.375)]
    m.lathe("Glass", glass, 36, sharp=180)
    m.lathe("Trim", [(0.034, 0.372), (0.036, 0.375), (0.03, 0.415), (0.026, 0.42), (0, 0.42)], 36)
    m.lathe("Lava", [(0.05, 0.127), (0.054, 0.14), (0.046, 0.15), (0.024, 0.158), (0.012, 0.172), (0, 0.176)], 24, sharp=180)

    def drop(p):
        return p * (1 + 0.16 * noise.noise(p * 1.4 + Vector((5, 2, 1))))

    for at, size in (((0.014, 0.004, 0.2), (0.026, 0.025, 0.03)), ((-0.022, -0.01, 0.238), (0.017, 0.017, 0.021)), ((0.008, 0.008, 0.274), (0.021, 0.02, 0.026)),
                     ((-0.008, -0.004, 0.318), (0.013, 0.013, 0.017)), ((-0.03, 0.016, 0.182), 0.009), ((0.012, -0.012, 0.35), 0.008)):
        m.ball("Lava", at, size, 20, shape=drop)


def crystals(m):
    m.lathe("Accent", [(0.105, 0), (0.11, 0.004), (0.11, 0.018), (0.1, 0.024), (0, 0.024)], 40)
    m.torus("Brass", (0, 0, 0.022), 0.104, 0.003, sides=40, around=6)
    m.blob("Meteorite", (0, 0, 0.03), (0.09, 0.085, 0.035), 3, shape=lambda p: Vector((p.x, p.y, max(p.z, -0.4))) * (1 + 0.35 * noise.noise(p * 2.2)), sharp=25)
    #          angle away lean length radius
    cluster = [(0, 0.0, 4, 0.23, 0.024), (30, 0.03, 20, 0.17, 0.018), (110, 0.035, 26, 0.145, 0.016), (185, 0.03, 18, 0.185, 0.019), (250, 0.035, 30, 0.13, 0.015),
               (315, 0.04, 34, 0.115, 0.014), (70, 0.055, 46, 0.09, 0.011), (150, 0.055, 44, 0.095, 0.012), (220, 0.058, 50, 0.075, 0.01), (285, 0.055, 48, 0.085, 0.011), (0, 0.06, 50, 0.08, 0.01)]
    for i, (angle, away, lean, length, radius) in enumerate(cluster):
        with m.placed(polar(angle, away, 0.035), (0, lean, angle)):
            with m.placed(turn=(0, 0, i * 25)):
                m.lathe("Crystal", [(radius * 0.8, -0.02), (radius, length * 0.72), (0, length)], 6, sharp=0)


def christmastree(m):
    chance = random.Random(12)
    m.lathe("Accent", [(0.135, 0), (0.14, 0.006), (0.17, 0.2), (0.18, 0.205), (0.18, 0.225), (0.165, 0.225), (0.16, 0.2), (0, 0.2)], 36)
    for z, radius in ((0.06, 0.1505), (0.15, 0.164)):
        m.torus("Brass", (0, 0, z), radius, 0.004, sides=36, around=6)
    m.lathe("Soil", [(0.163, 0.19), (0.1, 0.205), (0, 0.21)], 24)
    m.rod("Wood", (0, 0, 0.2), (0, 0, 1.6), 0.032, 0.006, 10)

    def reach(z):
        return 0.02 + 0.47 * (1 - (z - 0.36) / 1.32) ** 0.9

    layers = 17
    for layer in range(layers):
        z = 0.4 + 1.24 * (layer / (layers - 1)) ** 0.95
        count = max(5, round(17 * (1 - layer / layers) ** 0.7))
        for i in range(count):
            length = reach(z) * chance.uniform(0.92, 1.12)
            lean = 84 - 46 * (layer / layers) ** 2 + chance.uniform(-6, 6)
            m.leaf("Pine", (0, 0, z), i * 360 / count + layer * 47 + chance.uniform(-5, 5), lean, length, 0.07 + length * 0.36, 26, 0.3, 7, 0.42)
    for i in range(6):
        m.leaf("Pine", (0, 0, 1.6), i * 60, 14, 0.13, 0.05, 20, 0.3, 7, 0.42)

    # On the outside of the branches, winding up
    def outside(t, turns, start=0.0):
        z = 0.38 + t * 1.18
        return polar(start + t * turns * 360, reach(z + 0.07) * 0.93, z)

    for i in range(34):
        m.ball("Brass" if i % 3 == 0 else "Red" if i % 3 == 1 else "Accent", outside((i + 0.5) / 34, 34 * GOLDEN / 360, 40) - Vector((0, 0, 0.03)), 0.03 - 0.009 * i / 34, 14)
    for i in range(60):
        m.ball("Lamp Glow", outside((i + 0.5) / 60, 6), 0.0095, 8)
    m.tube("Trim", [outside(i / 150, 6) * 0.985 + Vector((0, 0, 0.004)) for i in range(151)], 0.0028, 4)
    star = [polar(90 + i * 36, 0.085 if i % 2 == 0 else 0.036) for i in range(10)]
    with m.placed((0, 0, 1.745)):
        points = [(p.x, 0, p.y) for p in star]
        for i in range(10):
            m.facet("Lamp Glow", [points[i], points[(i + 1) % 10], (0, -0.022, 0)], (0, -1, 0))
            m.facet("Lamp Glow", [points[i], points[(i + 1) % 10], (0, 0.022, 0)], (0, 1, 0))

    # Presents
    for at, size, turn, paper, ribbon in (((-0.3, -0.26, 0), (0.2, 0.17, 0.13), 20, "Red", "Brass"), ((0.27, -0.3, 0), (0.16, 0.16, 0.17), -25, "Fabric", "Accent"), ((0.02, -0.37, 0), (0.15, 0.11, 0.08), 6, "Accent", "Paper")):
        with m.placed(at, (0, 0, turn)):
            x, y, z = size
            m.box(paper, (0, 0, z / 2), size, 0.004)
            m.box(ribbon, (0, 0, z / 2), (0.022, y + 0.003, z + 0.003), 0)
            m.box(ribbon, (0, 0, z / 2), (x + 0.003, 0.022, z + 0.003), 0)
            for side in (-1, 1):
                m.tube(ribbon, smooth([(0, 0, z), (side * 0.03, 0.012, z + 0.032), (side * 0.052, 0, z + 0.022), (side * 0.03, -0.012, z + 0.008), (0, 0, z + 0.002)], 4), 0.005, 6)
            m.ball(ribbon, (0, 0, z + 0.006), 0.009, 10)


# ---------------------------------------------------------------- Ornaments

def rocket(m):
    m.lathe("Wood", [(0.085, 0), (0.088, 0.004), (0.088, 0.016), (0.08, 0.022), (0, 0.022)], 36)
    m.rod("Trim", (0, 0, 0.02), (0, 0, 0.12), 0.006, sides=10)
    with m.placed((0, 0, 0.115), (0, 0, 30)):
        body = [(0.03, 0.0), (0.042, 0.03), (0.054, 0.09), (0.058, 0.15), (0.053, 0.215), (0.0425, 0.265)]
        m.lathe("Ceramic", body, 36, sharp=60)
        m.lathe("Accent", [(0.0428, 0.264), (0.03, 0.305), (0.014, 0.342), (0.005, 0.358), (0, 0.36)], 36, sharp=60)
        m.rod("Trim", (0, 0, 0.355), (0, 0, 0.385), 0.003, 0.0012, 8)
        m.lathe("Trim", [(0.02, -0.018), (0.031, -0.02), (0.029, 0.002)], 28)
        m.lathe("Lamp Glow", [(0.024, -0.0215), (0.024, -0.0195), (0, -0.0195)], 20)
        for z, radius in ((0.03, 0.0425), (0.264, 0.0435)):
            m.torus("Brass", (0, 0, z), radius, 0.0022, sides=36, around=6)
        fin = [(0.036, 0.085), (0.055, 0.082), (0.088, 0.035), (0.1, -0.03), (0.099, -0.062), (0.088, -0.045), (0.066, -0.005), (0.034, 0.012)]
        outline = [(p.x, p.z) for p in smooth([(x, 0, z) for x, z in fin], 3, True)]
        for i in range(3):
            m.prism("Accent", outline, 0.007, turn=(0, 0, i * 120), bevel=0.002)
    for z, size in ((0.305, 0.017), (0.25, 0.012)):
        with m.placed((0, -0.0525, z), (90, 0, 0)):
            m.torus("Brass", (0, 0, 0.002), size, 0.0035, sides=24)
            m.lathe("Lens", [(size, -0.006), (size, 0.002), (size * 0.6, 0.005), (0, 0.006)], 24, sharp=60)


def robot(m):
    for x in (-0.04, 0.04):
        m.box("Trim", (x, -0.012, 0.014), (0.056, 0.092, 0.028), 0.009, steps=2)
        for i in range(4):
            m.lathe("Console", [(0.017, i * 0.011), (0.0195, i * 0.011 + 0.0055), (0.017, i * 0.011 + 0.011)], 16, (x, 0, 0.026))
    m.box("Fabric", (0, 0, 0.13), (0.15, 0.1, 0.125), 0.012, steps=2)
    m.box("Trim", (0, 0, 0.07), (0.13, 0.085, 0.014), 0.004)
    m.box("Console", (0, -0.05, 0.142), (0.108, 0.006, 0.068), 0.003)
    m.lathe("Paper", [(0.02, 0), (0.02, 0.003), (0, 0.003)], 24, (-0.025, -0.053, 0.148), (90, 0, 0))
    m.torus("Brass", (-0.025, -0.056, 0.148), 0.02, 0.002, (90, 0, 0), 24, 6)
    m.box("Red", (-0.02, -0.0572, 0.153), (0.002, 0.0015, 0.017), 0, (0, 40, 0))
    for i, material in enumerate(["Neon Pink", "Lamp Glow", "Tether Glow"]):
        m.ball(material, (0.03, -0.053, 0.165 - i * 0.02), 0.0058, 10)
    for x in (-0.045, -0.015, 0.015, 0.045):
        m.box("Accent", (x, -0.051, 0.09), (0.018, 0.004, 0.007), 0.001)
    # Arms
    for x in (-1, 1):
        m.lathe("Accent", [(0.022, 0), (0.022, 0.01), (0.015, 0.016), (0, 0.016)], 20, (0.075 * x, 0, 0.168), (0, 90 * x, 0))
        line = smooth([(0.085 * x, 0, 0.168), (0.108 * x, 0, 0.158), (0.112 * x, -0.006, 0.125), (0.108 * x, -0.03, 0.1)], 5)
        m.tube("Trim", line, 0.0095, 10)
        for i in range(1, len(line) - 1, 2):
            way = line[i + 1] - line[i - 1]
            m.rod("Console", line[i] - way * 0.12, line[i] + way * 0.12, 0.0115, sides=10)
        m.ball("Accent", (0.108 * x, -0.032, 0.098), 0.013, 14)
        for side in (-1, 1):
            m.tube("Trim", smooth([(0.108 * x, -0.036, 0.095), (0.108 * x + side * 0.016, -0.047, 0.088), (0.108 * x + side * 0.012, -0.064, 0.08), (0.108 * x + side * 0.003, -0.072, 0.077)], 4), 0.004, 6)
    # Head
    m.lathe("Trim", [(0.028, 0.19), (0.028, 0.198), (0.02, 0.202), (0.02, 0.21)], 20)
    m.box("Fabric", (0, 0, 0.245), (0.108, 0.082, 0.074), 0.011, steps=2)
    for x in (-0.026, 0.026):
        m.lathe("Trim", [(0.018, 0), (0.018, 0.007), (0.0145, 0.007), (0.0145, 0.003), (0, 0.003)], 20, (x, -0.04, 0.256), (90, 0, 0))
        m.ball("Lamp Glow", (x, -0.042, 0.256), (0.0135, 0.007, 0.0135), 16)
        m.lathe("Accent", [(0.014, 0), (0.014, 0.007), (0.008, 0.012), (0, 0.012)], 16, (math.copysign(0.053, x), 0, 0.247), (0, math.copysign(90, x), 0))
    m.box("Console", (0, -0.0405, 0.226), (0.056, 0.004, 0.014), 0.002)
    for i in range(5):
        m.box("Trim", (-0.02 + i * 0.01, -0.043, 0.226), (0.002, 0.002, 0.014), 0)
    m.tube("Trim", [(0, 0, 0.28), (0, 0, 0.318)], 0.0025, 8)
    m.lathe("Trim", [(0.012, 0.281), (0.009, 0.288), (0, 0.289)], 14)
    m.ball("Neon Pink", (0, 0, 0.322), 0.0085, 14)
    # Key to wind it up
    m.rod("Brass", (0, 0.05, 0.135), (0, 0.076, 0.135), 0.004, sides=8)
    for x in (-0.013, 0.013):
        m.torus("Brass", (x, 0.08, 0.135), 0.011, 0.003, (90, 0, 0), 18, 6)


def helmet(m):
    m.lathe("Wood", [(0.125, 0), (0.13, 0.005), (0.13, 0.018), (0.12, 0.025), (0, 0.025)], 40)
    m.box("Brass", (0, -0.127, 0.0115), (0.07, 0.006, 0.012), 0.001)
    m.lathe("Trim", [(0.045, 0.024), (0.03, 0.034), (0.026, 0.06), (0.05, 0.07)], 24)
    m.lathe("Trim", [(0.118, 0.066), (0.13, 0.068), (0.132, 0.074), (0.132, 0.088), (0.126, 0.094)], 48)
    m.lathe("Accent", [(0.126, 0.092), (0.135, 0.095), (0.135, 0.107), (0.126, 0.111)], 48)
    for i in range(12):
        m.box("Trim", polar(i * 30 + 15, 0.133, 0.081), (0.006, 0.018, 0.01), 0.002, (0, 0, i * 30 + 15))
    middle, size = Vector((0, 0.005, 0.232)), Vector((0.152, 0.158, 0.155))
    m.ball("Ceramic", middle, size, 48, shape=lambda p: Vector((p.x, p.y, max(p.z, -0.83))))

    def around(angle, grow, out):
        """A place on the edge of the visor. The angle goes around it."""
        c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
        side = math.radians(66) * grow * math.copysign(abs(c) ** 0.75, c)
        up = math.radians(38) * grow * math.copysign(abs(s) ** 0.8, s) + math.radians(3)
        p = Vector((math.sin(side) * math.cos(up), -math.cos(side) * math.cos(up), math.sin(up)))
        return middle + Vector(a * b * out for a, b in zip(p, size))

    # The visor bulges out of its frame
    steps = 8
    rows = [[around(j * 7.5, 1 - i / steps, 1.012 + 0.045 * math.sin(math.pi / 2 * i / steps)) for j in range(48)] for i in range(steps)]
    m.dome("Visor", rows, around(0, 0, 1.057))
    m.tube("Accent", [around(j * 7.5, 1.0, 1.012) for j in range(48)], 0.0085, 8, True)
    m.tube("Trim", [around(j * 7.5, 1.09, 1.0) for j in range(48)], 0.004, 6, True)
    for x in (-1, 1):
        with m.placed((0.146 * x, 0.03, 0.225), (0, 90 * x, 0)):
            m.lathe("Trim", [(0.042, -0.02), (0.042, 0.008), (0.036, 0.014), (0, 0.014)], 28)
            m.lathe("Accent", [(0.027, 0.01), (0.027, 0.019), (0.022, 0.023), (0, 0.023)], 24)
    with m.placed((0.13, -0.035, 0.335), (0, 0, 0)):
        m.box("Trim", (0, 0.01, 0), (0.034, 0.06, 0.028), 0.006, (0, 40, 0))
        m.lathe("Lamp Glow", [(0.0105, 0), (0.0105, 0.004), (0, 0.006)], 14, (0, -0.02, 0), (90, 0, 0))
    m.tube("Accent", [middle + Vector((0, math.sin(a) * 0.159, math.cos(a) * 0.156)) for a in [math.radians(-30 + i * 9) for i in range(16)]], 0.0065, 8)


def meteorite(m):
    m.lathe("Accent", [(0.1, 0), (0.104, 0.004), (0.104, 0.022), (0.094, 0.03), (0, 0.03)], 40)
    m.box("Brass", (0, -0.101, 0.0135), (0.06, 0.008, 0.013), 0.001)
    for i in range(3):
        base = polar(90 + i * 120, 0.05, 0.028)
        m.tube("Brass", smooth([base, polar(90 + i * 120, 0.066, 0.055), polar(90 + i * 120, 0.075, 0.1)], 4), 0.004, 8)
        m.ball("Brass", polar(90 + i * 120, 0.075, 0.102), 0.0065, 10)
    chance = random.Random(9)
    pits = []
    for _ in range(26):
        way = Vector((chance.gauss(0, 1), chance.gauss(0, 1), chance.gauss(0, 1))).normalized()
        pits.append((way, chance.uniform(0.16, 0.42)))

    def rough(p):
        out = 1 + 0.42 * noise.noise(p * 1.1 + Vector((3, 0, 7))) + 0.12 * noise.noise(p * 3.2) + 0.035 * noise.noise(p * 8)
        for way, wide in pits:
            away = p.angle(way) / wide
            if away < 1.25:
                out += -0.3 * wide * (1 - away ** 2) if away < 1 else 0.05 * wide
        return p * out

    m.blob("Meteorite", (0, 0, 0.135), (0.1, 0.082, 0.084), 5, (0, 20, 30), rough)


def snowglobe(m):
    m.lathe("Wood", [(0.066, 0), (0.07, 0.004), (0.068, 0.016), (0.058, 0.026), (0.058, 0.036), (0.062, 0.042), (0.054, 0.05), (0, 0.05)], 40)
    m.lathe("Accent", [(0.0705, 0.006), (0.0725, 0.009), (0.0705, 0.014)], 40)
    m.box("Brass", (0, -0.0615, 0.0305), (0.04, 0.006, 0.009), 0.001)
    middle, radius = Vector((0, 0, 0.108)), 0.072
    m.lathe("Glass", [(radius * math.cos(a), middle.z + radius * math.sin(a)) for a in [math.radians(-52 + i * 142 / 16) for i in range(16)]] + [(0, middle.z + radius)], 40, sharp=180)
    m.lathe("Ceramic", [(0.047, 0.049), (0.052, 0.062), (0.044, 0.067), (0.024, 0.071), (0, 0.073)], 32, sharp=180)
    with m.placed((0.012, 0.004, 0.069), (0, 0, -18)):
        m.box("Red", (0, 0, 0.012), (0.034, 0.028, 0.024), 0.001)
        m.prism("Red", [(-0.017, 0.023), (0.017, 0.023), (0, 0.038)], 0.028, turn=(0, 0, 0))
        for x in (-1, 1):
            m.box("Ceramic", (x * 0.0105, 0, 0.0325), (0.029, 0.035, 0.005), 0.0015, (0, x * 41, 0))
        m.box("Wood", (0.004, -0.0145, 0.008), (0.009, 0.002, 0.016), 0)
        m.box("Lamp Glow", (-0.008, -0.0145, 0.013), (0.008, 0.002, 0.008), 0)
        m.box("Accent", (0.009, 0.004, 0.038), (0.006, 0.006, 0.016), 0.001)
    for x, y, size in ((-0.026, 0.006, 1.0), (-0.012, 0.027, 1.2), (0.034, 0.02, 0.8), (-0.022, -0.024, 0.65)):
        with m.placed((x, y, 0.066), scale=size):
            m.rod("Wood", (0, 0, 0), (0, 0, 0.012), 0.0025, sides=6)
            for i in range(3):
                m.lathe("Pine", [(0.0135 - i * 0.003, 0.009 + i * 0.011), (0, 0.026 + i * 0.012)], 9, sharp=30)
                m.lathe("Ceramic", [(0.0065 - i * 0.0015, 0.0182 + i * 0.0115), (0, 0.0268 + i * 0.012)], 9, sharp=30)
    chance = random.Random(3)
    for _ in range(46):
        way = Vector((chance.gauss(0, 1), chance.gauss(0, 1), chance.gauss(0.5, 1))).normalized() * chance.uniform(0.3, 0.92) * radius
        if way.z > -0.02 and (way.z > 0.012 or abs(way.x) > 0.04):
            m.blob("Ceramic", middle + way, chance.uniform(0.0009, 0.0016), 1)


def books(m):
    #        size                    turn  shift          cover
    stack = [((0.27, 0.2, 0.04), 3, (0, 0), "Accent"), ((0.25, 0.185, 0.03), -7, (0.006, 0.004), "Wall Dark"), ((0.235, 0.17, 0.045), 9, (-0.006, 0), "Fabric"),
             ((0.22, 0.155, 0.024), -3, (0.008, 0.005), "Red"), ((0.19, 0.135, 0.032), 16, (0, 0.006), "Accent")]
    z = 0
    for i, ((x, y, high), turn, (left, back), cover) in enumerate(stack):
        with m.placed((left, back, z), (0, 0, turn)):
            for side in (0.0015, high - 0.0015):
                m.box(cover, (0, 0.004, side), (x, y - 0.008, 0.003), 0.001)
            m.box("Paper", (0, 0.004, high / 2), (x - 0.012, y - 0.02, high - 0.006), 0)
            # The round back faces the front
            arc = [(-y / 2 + 0.004 - math.sin(math.radians(a)) * 0.008, high / 2 - math.cos(math.radians(a)) * high / 2) for a in range(0, 181, 20)]
            m.prism(cover, arc, x, turn=(0, 0, 90), sharp=50)
            for at in (-0.38, -0.32, 0.32, 0.38):
                m.prism("Brass", [((a + y / 2) * 1.12 - y / 2 - 0.0004, high / 2 + (b - high / 2) * 1.02) for a, b in arc], 0.0025, (x * at, 0, 0), (0, 0, 90), sharp=50)
            m.box("Brass", (0, -y / 2 - 0.004, high / 2), (x * 0.36, 0.0018, high * 0.24), 0)
        z += high


def teaset(m):
    m.lathe("Wood", [(0.2, 0), (0.212, 0.004), (0.216, 0.02), (0.21, 0.022), (0.202, 0.01), (0, 0.009)], 56)
    m.torus("Brass", (0, 0, 0.0215), 0.213, 0.0025, sides=56, around=6)
    with m.placed((-0.05, 0.05, 0.009), (0, 0, 20)):
        m.lathe("Accent", [(0.034, 0), (0.038, 0.004), (0.058, 0.024), (0.066, 0.05), (0.058, 0.078), (0.036, 0.096), (0.034, 0.1)], 40, sharp=60)
        m.lathe("Accent", [(0.036, 0.099), (0.036, 0.103), (0.022, 0.113), (0.006, 0.117), (0.004, 0.121), (0, 0.121)], 32, sharp=60)
        m.ball("Brass", (0, 0, 0.128), 0.009, 16)
        for z, radius in ((0.1, 0.036), (0.05, 0.0665)):
            m.torus("Brass", (0, 0, z), radius, 0.0018, sides=40, around=6)
        line = smooth([(0.05, 0, 0.034), (0.078, 0, 0.044), (0.092, 0, 0.076), (0.112, 0, 0.099)], 5)
        m.tube("Accent", line, [0.017 - 0.0095 * i / (len(line) - 1) for i in range(len(line))], 14)
        m.tube("Brass", smooth([(-0.054, 0, 0.082), (-0.085, 0, 0.093), (-0.108, 0, 0.068), (-0.094, 0, 0.036), (-0.06, 0, 0.032)]), 0.005, 10)
    for x, y, turn in ((0.105, -0.055, -40), (0.0, -0.125, -110), (0.11, 0.075, 30)):
        with m.placed((x, y, 0.009), (0, 0, turn)):
            m.lathe("Ceramic", [(0.024, 0), (0.044, 0.007), (0.043, 0.0095), (0.022, 0.0045), (0, 0.0045)], 32, sharp=60)
            m.lathe("Ceramic", [(0.014, 0.004), (0.016, 0.007), (0.026, 0.018), (0.031, 0.042), (0.029, 0.042), (0.0245, 0.02), (0, 0.018)], 32, sharp=60)
            m.lathe("Tea", [(0.0285, 0.0345), (0.0285, 0.036), (0, 0.036)], 28)
            m.torus("Accent", (0, 0, 0.0415), 0.0302, 0.0014, sides=32, around=6)
            m.tube("Ceramic", smooth([(0.028, 0, 0.035), (0.043, 0, 0.035), (0.043, 0, 0.018), (0.026, 0, 0.016)], 5), 0.003, 8)


# ---------------------------------------------------------------- Walls

def neon(m):
    m.prism("Console", rounded(0.96, 0.66, 0.05), 0.014, (0, -0.007, 0), bevel=0.003)
    m.tube("Accent", [(x, -0.012, z) for x, z in rounded(0.96, 0.66, 0.05)], 0.006, 6, True)

    def neon_tube(material, line, closed=False):
        """A glowing tube in front of the board."""
        m.tube(material, [(x, -0.045, z) for x, z in line], 0.0095, 8, closed)

    # The ring goes behind the planet, so both have a gap
    def on_ring(angle, grow=1.0):
        x, z = math.cos(math.radians(angle)) * 0.36 * grow, math.sin(math.radians(angle)) * 0.095 * grow
        c, s = math.cos(math.radians(18)), math.sin(math.radians(18))
        return x * c - z * s - 0.02, x * s + z * c - 0.02

    neon_tube("Neon Blue", [on_ring(a) for a in range(-236, 57, 4)])
    circle = [(math.cos(math.radians(a)) * 0.19 - 0.02, math.sin(math.radians(a)) * 0.19 - 0.02) for a in range(0, 360, 5)]
    upper = [p for i, p in enumerate(circle) if 0 <= i * 5 - 14 <= 188]
    lower = [p for i, p in enumerate(circle) if 0 <= i * 5 - 226 <= 122]
    neon_tube("Neon Pink", upper)
    neon_tube("Neon Pink", lower)
    neon_tube("Neon Pink", [(-0.1, 0.09), (-0.045, 0.105), (0.01, 0.1)])
    for x, z, size in ((0.33, 0.215, 0.06), (-0.35, 0.2, 0.035), (0.36, -0.2, 0.03)):
        star = []
        for i in range(8):
            p = polar(90 + i * 45, size if i % 2 == 0 else size * 0.32)
            star.append((x + p.x, z + p.y))
        neon_tube("Lamp Glow", star, True)
    for x, z in (on_ring(-236), on_ring(56), upper[0], upper[-1], lower[0], lower[-1], on_ring(-90), (0.33, 0.155), (-0.35, 0.165), (0.36, -0.23), (-0.02, 0.17)):
        m.rod("Trim", (x, -0.012, z), (x, -0.05, z), 0.0065, 0.0075, 8)
    m.box("Accent", (-0.36, -0.024, -0.25), (0.13, 0.026, 0.06), 0.005)
    m.tube("Trim", smooth([(-0.3, -0.024, -0.25), (-0.24, -0.03, -0.27), (-0.18, -0.025, -0.24), (-0.14, -0.03, -0.21)]), 0.003, 6)


def fairylights(m):
    hooks = [(-1.0 + i * 2 / 3, 0.13) for i in range(4)]
    line = []
    for (x0, z0), (x1, _) in zip(hooks, hooks[1:]):
        steps = 18
        for i in range(steps + (1 if x1 == hooks[-1][0] else 0)):
            t = i / steps
            line.append(Vector((x0 + (x1 - x0) * t, -0.022 - 0.008 * math.sin(math.pi * t), z0 - 0.2 * 4 * t * (1 - t))))
    m.tube("Console", line, 0.0035, 6)
    m.tube("Console", [p + Vector((0, 0.004 * math.sin(i * 1.9), 0.004 * math.cos(i * 1.9))) for i, p in enumerate(line)], 0.0025, 5)
    for x, z in hooks:
        m.lathe("Accent", [(0.017, 0), (0.017, 0.006), (0.01, 0.01), (0, 0.01)], 16, (x, 0, z + 0.006), (90, 0, 0))
        m.tube("Accent", smooth([(x, -0.006, z + 0.006), (x, -0.028, z - 0.002), (x, -0.036, z + 0.012)], 4), 0.004, 6)
    for i in range(3, len(line) - 1, 3):
        if i % 18 == 0:
            continue
        with m.placed(line[i], (0, 14 * math.sin(i * 2.3), 0)):
            m.lathe("Accent", [(0.0075, -0.024), (0.0085, -0.02), (0.0085, -0.002), (0.005, 0.003)], 10)
            m.lathe("Lamp Glow", [(0, -0.064), (0.009, -0.06), (0.0155, -0.046), (0.0135, -0.033), (0.007, -0.023)], 14, sharp=180)


def hangingplant(m):
    m.box("Trim", (0, -0.006, 0.3), (0.05, 0.012, 0.16), 0.003)
    m.tube("Trim", smooth([(0, -0.01, 0.24), (0, -0.07, 0.27), (0, -0.13, 0.35), (0, -0.17, 0.355), (0, -0.175, 0.325)]), 0.007, 8)
    m.rod("Trim", (0, -0.01, 0.35), (0, -0.145, 0.353), 0.006, sides=8)
    pot = Vector((0, -0.175, 0.0))
    for i in range(3):
        rim = pot + polar(90 + i * 120, 0.1, 0.11)
        m.tube("Paper", [Vector((0, -0.175, 0.328)), rim, pot + polar(90 + i * 120, 0.075, 0.03), pot + Vector((0, 0, -0.012))], 0.003, 6)
    m.ball("Brass", pot + Vector((0, 0, 0.322)), 0.012, 14)
    m.ball("Paper", pot + Vector((0, 0, -0.02)), 0.013, 12)
    m.lathe("Paper", [(0.004, -0.09), (0.011, -0.085), (0.007, -0.03), (0.004, -0.02)], 10, pot)
    m.lathe("Accent", [(0.045, -0.01), (0.062, 0), (0.09, 0.05), (0.097, 0.1), (0.101, 0.104), (0.101, 0.116), (0.092, 0.116), (0.088, 0.1), (0, 0.1)], 36, pot, sharp=50)
    m.lathe("Soil", [(0.09, 0.098), (0.05, 0.106), (0, 0.108)], 24, pot)
    chance = random.Random(21)
    for i in range(13):
        # Trails over the edge. At the back there is only the wall.
        angle, length = 180 + (i + 0.5) * 180 / 13 + chance.uniform(-6, 6), chance.uniform(0.18, 0.52)
        if i % 4 == 3:
            length *= 0.5
        away = 0.115 + chance.uniform(0, 0.02)
        line = smooth([pot + polar(angle, 0.05, 0.1), pot + polar(angle, 0.095, 0.135), pot + polar(angle, away, 0.09),
                       pot + polar(angle + chance.uniform(-7, 7), away + 0.012, 0.09 - length * 0.5), pot + polar(angle + chance.uniform(-10, 10), away + 0.004, 0.09 - length)], 6)
        m.tube("Leaf", line, 0.0022, 5)
        for j in range(3, len(line), 2):
            m.leaf("Leaf", line[j], angle + (62 if j % 4 == 1 else -62) + chance.uniform(-15, 15), 78 + chance.uniform(0, 25), 0.05 + chance.uniform(0, 0.014), 0.038, 45, 0.25, 4)
    for i in range(16):
        angle = 180 + i * 180 / 15 if i % 2 else i * GOLDEN
        m.leaf("Leaf", pot + polar(angle, 0.03, 0.1), angle, 22 + i % 5 * 7, 0.095, 0.045, 50, 0.25, 4)


def wreath(m):
    middle, radius = Vector((0, -0.0388, 0)), 0.2
    m.torus("Wood", middle, radius, 0.018, (90, 0, 0), 40, 8)
    chance = random.Random(8)
    count = 150
    for i in range(count):
        # Twigs all lie the same way round, and stick out to the front and the sides
        angle, out = i * 360 / count, (i * GOLDEN) % 220 - 110
        c, s = math.cos(math.radians(out)), math.sin(math.radians(out))
        with m.placed(middle, (0, -angle, 0)):
            with m.placed((radius + s * 0.018, -c * 0.018, 0), (0, 0, 0)):
                m.leaf("Pine", (0, 0, 0), -90 + out, 34 + chance.uniform(-8, 10), 0.115 + chance.uniform(-0.015, 0.02), 0.05, 12, 0.3, 8, 0.42)
    for i in range(12):
        angle = i * 30 + 8
        if 245 < angle < 295:
            continue
        side = (i % 2 - 0.5) * 0.05
        at = middle + Vector((math.cos(math.radians(angle)) * (radius + side), -0.05, math.sin(math.radians(angle)) * (radius + side)))
        m.ball("Brass" if i % 3 == 0 else "Red" if i % 3 == 1 else "Accent", at, 0.019 + i % 2 * 0.004, 16)
        m.ball("Lamp Glow", middle + Vector((math.cos(math.radians(angle + 14)) * (radius - side), -0.055, math.sin(math.radians(angle + 14)) * (radius - side))), 0.007, 8)
    # Bow
    with m.placed((0, -0.1, -0.2)):
        def ribbon(line, wide):
            m.sheet("Accent", [[p + up * wide / 2 * side for side in (-1, 1)] for p, up in line])

        for x in (-1, 1):
            loop = smooth([(0, 0, 0), (0.05 * x, -0.022, 0.026), (0.1 * x, -0.012, 0.03), (0.112 * x, 0.002, 0.012), (0.085 * x, 0.008, -0.002), (0, 0.004, 0)], 5)
            ribbon([(p, Vector((0, 0, 1))) for p in loop], 0.042)
            tail = smooth([(0, 0.002, 0), (0.03 * x, -0.012, -0.05), (0.045 * x, -0.004, -0.11), (0.066 * x, -0.012, -0.16)], 5)
            ribbon([(p, Vector((1, 0, 0.35 * x))) for p in tail], 0.036)
        m.box("Accent", (0, -0.004, 0), (0.034, 0.026, 0.04), 0.009, steps=2)


MODELS = [beanbag, bonsai, cactus, flowers, arcade, telescope, guitar, recordplayer, chess, orrery, lavalamp, crystals, christmastree,
          rocket, robot, helmet, meteorite, snowglobe, books, teaset, neon, fairylights, hangingplant, wreath]
ON_WALLS = (neon, fairylights, hangingplant, wreath)


def build(make):
    model = Model(make.__name__)
    make(model)
    return model.finish()


def check(model, on_wall):
    """Nothing may stick into the floor or the wall."""
    points = [v.co for v in model.data.vertices]
    if on_wall:
        assert abs(max(p.y for p in points)) < 0.002, f"{model.name}: its back is at {max(p.y for p in points):.4f} instead of 0"
    else:
        assert abs(min(p.z for p in points)) < 0.002, f"{model.name}: its underside is at {min(p.z for p in points):.4f} instead of 0"
    assert {"Fabric", "Accent"} & {m.name for m in model.data.materials}, f"{model.name}: nothing changes colour"


def save(model):
    bpy.ops.object.select_all(action="DESELECT")
    model.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(FOLDER / f"{model.name}.fbx"), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, mesh_smooth_type="OFF", bake_anim=False)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.preferences.addon_enable(module="io_scene_fbx")
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [a for a in sys.argv[1:] if not a.startswith("-") and not a.endswith(".py")]
    unknown = set(wanted) - {make.__name__ for make in MODELS}
    if unknown:
        sys.exit(f"There is no {', '.join(sorted(unknown))}. There are: {', '.join(make.__name__ for make in MODELS)}")
    FOLDER.mkdir(exist_ok=True)
    for make in MODELS:
        if wanted and make.__name__ not in wanted:
            continue
        model = build(make)
        check(model, make in ON_WALLS)
        save(model)
        size = model.dimensions
        print(f"{model.name}: {len(model.data.polygons)} triangles, {size.x:.2f} x {size.y:.2f} x {size.z:.2f} m")


if __name__ == "__main__":
    main()
