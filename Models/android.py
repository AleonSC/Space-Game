"""
Models, rigs and animates the android that lives on the ship.

    blender -b -P Models/android.py

Needs Blender 5.

Writes Models/Android.blend, to look at or edit in Blender, and Assets/SpaceGame/Models/Android.fbx for the game.
Metres, Z is up, and it faces -Y, so its left is +X. Every part follows one bone completely: it is a machine.
"""
import math
import os

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
BLEND = os.path.join(HERE, "Android.blend")
FBX = os.path.join(HERE, "..", "Assets", "SpaceGame", "Models", "Android.fbx")
FPS = 30
DETAIL = 0.72  # how many corners there are around round parts

# Where the joints are. The right side mirrors the left.
JOINTS = {
    "hips": (0, 0.005, 0.955), "waist": (0, 0.005, 1.035), "chest": (0, 0.01, 1.175),
    "neck": (0, 0.018, 1.445), "head": (0, 0.008, 1.525), "crown": (0, 0.008, 1.74),
    "shoulder": (0.166, 0.013, 1.383), "elbow": (0.212, 0.025, 1.120), "wrist": (0.228, -0.010, 0.880), "fingers": (0.230, -0.030, 0.790),
    "hip": (0.086, 0.005, 0.905), "knee": (0.092, -0.002, 0.495), "ankle": (0.094, 0.018, 0.085), "toe": (0.100, -0.110, 0.030),
}
# Name: from, to, parent
BONES = {
    "Hips": ("hips", "waist", None), "Spine": ("waist", "chest", "Hips"), "Chest": ("chest", "neck", "Spine"),
    "Neck": ("neck", "head", "Chest"), "Head": ("head", "crown", "Neck"),
    "UpperArm": ("shoulder", "elbow", "Chest"), "ForeArm": ("elbow", "wrist", "UpperArm"), "Hand": ("wrist", "fingers", "ForeArm"),
    "Thigh": ("hip", "knee", "Hips"), "Shin": ("knee", "ankle", "Thigh"), "Foot": ("ankle", "toe", "Shin"),
}
PAIRED = {"UpperArm", "ForeArm", "Hand", "Thigh", "Shin", "Foot"}


def joint(name):
    return np.array(JOINTS[name], float)


# ---------------------------------------------------------------- Surfaces

def smooth_through(keys, at):
    """A smooth curve through rows of (position, values...) that never overshoots them."""
    keys = np.asarray(keys, float)
    x, y = keys[:, 0], keys[:, 1:]
    step = np.diff(x)[:, None]
    slope = np.diff(y, axis=0) / step
    tangent = np.zeros_like(y)
    tangent[0], tangent[-1] = slope[0], slope[-1]
    if len(x) > 2:
        a, b = slope[:-1], slope[1:]
        w1, w2 = 2 * step[1:] + step[:-1], step[1:] + 2 * step[:-1]
        with np.errstate(divide="ignore", invalid="ignore"):
            mean = (w1 + w2) / (w1 / a + w2 / b)
        tangent[1:-1] = np.where(a * b > 0, mean, 0)
    at = np.clip(np.asarray(at, float), x[0], x[-1])
    i = np.clip(np.searchsorted(x, at, side="right") - 1, 0, len(x) - 2)
    h = (x[i + 1] - x[i])[..., None]
    t = (at - x[i])[..., None] / h
    return ((1 + 2 * t) * (1 - t) ** 2 * y[i] + t * (1 - t) ** 2 * h * tangent[i]
            + t * t * (3 - 2 * t) * y[i + 1] + t * t * (t - 1) * h * tangent[i + 1])


class Loft:
    """
    A body around an axis. The keys are rows of (distance along the axis, offset to the front, half width, depth to the
    front, depth to the back). u goes around it from 0 to 1, starting at the front and to its left; v is the distance.
    """

    def __init__(self, keys, start=(0, 0, 0), axis=(0, 0, 1), round_start=0.0, round_end=0.0, square=2.0, crown=None, shape=None):
        self.keys = np.asarray(keys, float)
        self.start = np.asarray(start, float)
        self.axis = np.asarray(axis, float) / np.linalg.norm(axis)
        front = np.array([0, -1.0, 0]) if abs(self.axis[1]) < 0.9 else np.array([0, 0, 1.0])
        self.front = front - self.axis * front.dot(self.axis)
        self.front /= np.linalg.norm(self.front)
        self.left = np.cross(self.axis, self.front) * (1 if self.axis[2] < 0 or abs(self.axis[1]) >= 0.9 else -1)
        if self.left[0] < 0:
            self.left = -self.left
        self.low, self.high = self.keys[0, 0], self.keys[-1, 0]
        self.round_start, self.round_end = round_start, round_end
        self.square = square
        self.crown = crown  # above this distance it closes like an egg
        self.shape = shape

    def __call__(self, u, v):
        u, v = np.broadcast_arrays(np.asarray(u, float), np.asarray(v, float))
        offset, width, ahead, behind = np.moveaxis(smooth_through(self.keys, v), -1, 0)
        cut = np.zeros_like(v)
        for size, depth in ((self.round_start, v - self.low), (self.round_end, self.high - v)):
            if size > 0:
                inside = np.clip(1 - depth / size, 0, 1)
                cut = cut + size * (1 - np.sqrt(np.clip(1 - inside ** 2, 0, 1)))
        if self.crown is not None:
            up = np.clip((v - self.crown) / (self.high - self.crown), 0, 1)
            width, ahead, behind = (r * np.sqrt(1 - up * up) for r in (width, ahead, behind))
        width, ahead, behind = (np.maximum(r * (1 - np.minimum(cut / np.maximum(np.minimum(r, width), 1e-6), 1)), 1e-5) for r in (width, ahead, behind))
        angle = u * 2 * np.pi
        c, s = np.cos(angle), np.sin(angle)
        power = 2 / self.square
        across = width * np.sign(s) * np.abs(s) ** power
        forward = offset + np.where(c >= 0, ahead, behind) * np.sign(c) * np.abs(c) ** power
        point = (self.start + self.axis * v[..., None] + self.left * across[..., None] + self.front * forward[..., None])
        return point if self.shape is None else self.shape(point)

    def rings(self, count):
        """Distances for the rings, closer together where the ends are rounded."""
        parts = []
        low, high = self.low + self.round_start, self.high - self.round_end
        def quarter(size):
            return size * (1 - np.cos(np.linspace(0, np.pi / 2, 3 if size < 0.004 else 4 if size < 0.008 else 6 if size < 0.03 else 9)))

        if self.round_start > 0:
            parts.append(self.low + quarter(self.round_start))
        parts.append(np.linspace(low, max(low, high), count))
        if self.round_end > 0:
            parts.append(self.high - quarter(self.round_end)[::-1])
        rings = np.unique(np.round(np.concatenate(parts), 6))
        return rings[(rings >= self.low) & (rings <= self.high)]

    def normal(self, u, v):
        e = 1e-4
        du = self(u + e, v) - self(u - e, v)
        dv = self(u, np.minimum(v + e, self.high)) - self(u, np.maximum(v - e, self.low))
        n = np.cross(du, dv)
        n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-12)
        middle = self.start + self.axis * np.asarray(v, float)[..., None] + self.front * smooth_through(self.keys, v)[..., :1]
        flip = np.sum(n * (self(u, v) - middle), axis=-1, keepdims=True) < 0
        return np.where(flip, -n, n)


# ---------------------------------------------------------------- Building

class Body:
    """Collects the parts, sorted by material and by the bone they follow."""

    def __init__(self):
        self.parts = []

    def add(self, material, bone, points, faces):
        points = np.asarray(points, float).reshape(-1, 3)
        both = bone in PAIRED
        self.parts.append((material, bone + (".L" if both else ""), points, faces))
        if both:
            self.parts.append((material, bone + ".R", points * (-1, 1, 1), [f[::-1] for f in faces]))

    def loft(self, material, bone, surface, around=48, rings=16):
        around = max(10, round(around * DETAIL))
        v = surface.rings(max(2, round(rings * DETAIL)))
        u = np.arange(around) / around
        points = surface(u[None, :], v[:, None])
        n = len(v)
        faces = [(i * around + j, i * around + (j + 1) % around, (i + 1) * around + (j + 1) % around, (i + 1) * around + j)
                 for i in range(n - 1) for j in range(around)]
        points = points.reshape(-1, 3)
        ends = [points[:around].mean(0), points[-around:].mean(0)]
        first, last = len(points), len(points) + 1
        faces += [(first, (j + 1) % around, j) for j in range(around)]
        top = (n - 1) * around
        faces += [(last, top + j, top + (j + 1) % around) for j in range(around)]
        self.add(material, bone, np.vstack([points, ends]), self.outward(np.vstack([points, ends]), faces))
        return surface

    @staticmethod
    def outward(points, faces):
        """Turns all faces of a closed part to the outside."""
        volume = 0.0
        for f in faces:
            for k in range(1, len(f) - 1):
                volume += np.dot(points[f[0]], np.cross(points[f[k]], points[f[k + 1]]))
        return faces if volume > 0 else [f[::-1] for f in faces]

    def tube(self, material, bone, start, end, radius, end_radius=None, edge=0.002, around=20, rings=2):
        start, end = np.asarray(start, float), np.asarray(end, float)
        length = np.linalg.norm(end - start)
        b = radius if end_radius is None else end_radius
        edge = min(edge, length * 0.5)
        return self.loft(material, bone, Loft([(0, 0, radius, radius, radius), (length, 0, b, b, b)], start, end - start, edge, edge), around, rings)

    def ball(self, material, bone, middle, radius, around=28):
        middle = np.asarray(middle, float)
        return self.tube(material, bone, middle - (0, 0, radius), middle + (0, 0, radius), radius, edge=radius, around=around)

    def ring(self, material, bone, surface, at, height, thickness, around=56):
        """A band around a body."""
        self.plate(material, bone, surface, 0, 1, at - height / 2, at + height / 2, thickness, around, 2, closed=True)

    def plate(self, material, bone, surface, u0, u1, v0, v1, thickness, across=24, along=16, bevel=0.0035, closed=False):
        """A panel on top of a body. Its left and right edge can be functions of the height in the panel, 0 to 1."""
        across = max(10, round(across * DETAIL))
        size = v1 - v0
        b = min(bevel / size, 0.3)
        rows = np.concatenate([[0, 0], [b * 0.3], np.linspace(b, 1 - b, along), [1 - b * 0.3], [1, 1]])
        row_height = np.concatenate([[-0.3, 0.45], [0.85], np.ones(along), [0.85], [0.45, -0.3]])
        if closed:
            columns, column_height = np.arange(across) / across, np.ones(across)
        else:
            c = 0.035
            columns = np.concatenate([[0, 0], [c * 0.3], np.linspace(c, 1 - c, across), [1 - c * 0.3], [1, 1]])
            column_height = np.concatenate([[-0.3, 0.45], [0.85], np.ones(across), [0.85], [0.45, -0.3]])
        left = np.array([u0(r) if callable(u0) else u0 for r in rows])[:, None]
        right = np.array([u1(r) if callable(u1) else u1 for r in rows])[:, None]
        u = left + (right - left) * columns[None, :]
        v = np.broadcast_to((v0 + size * rows)[:, None], u.shape)
        height = np.minimum(row_height[:, None], column_height[None, :]) * thickness
        points = surface(u, v) + surface.normal(u, v) * height[..., None]
        n, m = u.shape
        faces = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j)
                 for i in range(n - 1) for j in range(m if closed else m - 1)]
        flat = points.reshape(-1, 3)
        # Compare one face in the middle with the direction of the surface
        i, j = n // 2, m // 2
        f = faces[i * (m if closed else m - 1) + j]
        turned = np.dot(np.cross(flat[f[1]] - flat[f[0]], flat[f[3]] - flat[f[0]]), surface.normal(u[i, j], v[i, j])) < 0
        self.add(material, bone, flat, [f[::-1] for f in faces] if turned else faces)


def limb(start, end, keys, **options):
    """A loft between two joints. Distances in the keys are fractions of the length."""
    a, b = joint(start), joint(end)
    length = np.linalg.norm(b - a)
    options = {k: v * length if k.startswith("round") else v for k, v in options.items()}
    return Loft([(k[0] * length, *k[1:]) for k in keys], a, b - a, **options)


# ---------------------------------------------------------------- The parts

def build_head(body):
    chin = 1.508
    # An egg-shaped skull over a narrow jaw
    keys = [(0.000, 0.010, 0.026, 0.050, 0.030), (0.012, 0.010, 0.036, 0.062, 0.040), (0.035, 0.008, 0.047, 0.070, 0.054),
            (0.065, 0.004, 0.057, 0.076, 0.072), (0.095, 0.001, 0.0645, 0.081, 0.086), (0.130, -0.002, 0.069, 0.085, 0.094), (0.236, -0.002, 0.069, 0.085, 0.094)]

    def face(points):
        x, z = points[..., 0], points[..., 2] - chin
        front = np.clip((-points[..., 1] - 0.015) / 0.03, 0, 1)

        def bump(cx, cz, sx, sz, height):
            return height * np.exp(-((x - cx) / sx) ** 2 - ((z - cz) / sz) ** 2)

        out = bump(0, 0.0765, 0.0105, 0.0105, 0.0110) + bump(0, 0.094, 0.0085, 0.016, 0.0070)  # nose
        out += bump(0, 0.0505, 0.017, 0.0042, 0.0050) + bump(0, 0.0405, 0.015, 0.0045, 0.0055)  # lips
        out -= bump(0, 0.0455, 0.020, 0.0016, 0.0030) + bump(0, 0.030, 0.016, 0.0060, 0.0018)
        out += bump(0, 0.012, 0.016, 0.0110, 0.0055)  # chin
        out += bump(0.040, 0.078, 0.018, 0.018, 0.0030) + bump(-0.040, 0.078, 0.018, 0.018, 0.0030)  # cheeks
        moved = points.copy()
        moved[..., 1] -= out * front
        return moved

    head = Loft(keys, (0, 0.004, chin), round_start=0.012, crown=0.130, shape=face)
    v = np.concatenate([[0, 0.0006, 0.002, 0.005, 0.009], np.linspace(0.014, 0.11, 52), 0.130 + 0.106 * np.sin(np.linspace(0, np.pi / 2, 22))])
    head.rings = lambda count: v
    body.loft("Chrome", "Head", head, around=104)

    # The visor: a dark band from ear to ear between two rims, with a line of light in it
    smooth = Loft(keys, (0, 0.004, chin), crown=0.130)
    body.plate("Visor", "Head", smooth, -0.262, 0.262, 0.0985, 0.1235, 0.0065, 48, 5, bevel=0.002)
    body.plate("Chrome", "Head", smooth, -0.270, 0.270, 0.1225, 0.1310, 0.0095, 48, 2, bevel=0.002)
    body.plate("Chrome", "Head", smooth, -0.255, 0.255, 0.0935, 0.0990, 0.0080, 48, 2, bevel=0.002)
    body.plate("Glow", "Head", smooth, -0.135, 0.135, 0.1090, 0.1130, 0.0076, 32, 2, bevel=0.001)
    # Seams of the skull plate
    body.plate("Chrome", "Head", smooth, 0.285, 0.715, 0.040, 0.118, 0.0030, 28, 8)

    for side in (-1, 1):
        ear = np.array([side * 0.064, 0.004, chin + 0.111])
        out = np.array([side, 0, 0])
        body.tube("Chrome", "Head", ear, ear + out * 0.016, 0.0215, 0.017, edge=0.004, around=32)
        body.tube("Joint", "Head", ear + out * 0.014, ear + out * 0.021, 0.0125, edge=0.002)
        body.tube("Chrome", "Head", ear + out * 0.019, ear + out * 0.034, 0.0085, 0.0040, edge=0.002)
        body.tube("Chrome", "Head", ear + out * 0.030, ear + out * 0.102, 0.0022, edge=0.0015, around=12)

    # Neck: bellows between two collars, with a strut on each side
    a, b = joint("neck"), joint("head")
    for i in range(7):
        middle = a + (b - a) * (i / 6 * 1.12 - 0.12)
        body.tube("Joint", "Neck", middle - (0, 0, 0.0068), middle + (0, 0, 0.0068), 0.0365, edge=0.0062, around=28)
    for x, y in ((0.030, -0.026), (-0.030, -0.026), (0.034, 0.024), (-0.034, 0.024)):
        body.tube("Chrome", "Neck", a + (x * 1.1, y * 1.1, -0.015), b + (x * 0.86, y * 0.86, 0.004), 0.0052, around=14)
    body.tube("Chrome", "Neck", a + (0, 0, -0.018), a + (0, 0, 0.007), 0.050, 0.044, edge=0.005, around=48)


def build_torso(body):
    # One smooth armoured shell for the chest
    bottom = 1.165
    chest = Loft([(0.000, 0.000, 0.100, 0.075, 0.072), (0.050, 0.000, 0.117, 0.090, 0.080), (0.110, 0.000, 0.136, 0.106, 0.088),
                  (0.165, -0.001, 0.146, 0.109, 0.092), (0.215, -0.006, 0.147, 0.097, 0.092), (0.250, -0.012, 0.128, 0.078, 0.083),
                  (0.275, -0.016, 0.092, 0.060, 0.066), (0.288, -0.018, 0.060, 0.049, 0.052)],
                 (0, 0.010, bottom), round_start=0.010, round_end=0.004, square=2.25)
    body.loft("Chrome", "Chest", chest, around=72, rings=26)
    # Armour over it. The front plates leave a dark V open that runs down from the collar.
    body.plate("Joint", "Chest", chest, lambda r: -0.012 - 0.075 * r ** 1.6, lambda r: 0.012 + 0.075 * r ** 1.6, 0.075, 0.262, 0.0016, 14, 18)
    for side in (1, -1):
        inner = lambda r: 0.020 + 0.076 * np.clip((r - 0.24) / 0.76, 0, 1) ** 1.5
        outer = lambda r: 0.205 - 0.020 * r
        if side > 0:
            body.plate("Chrome", "Chest", chest, inner, outer, 0.028, 0.250, 0.0055, 18, 22)
        else:
            body.plate("Chrome", "Chest", chest, lambda r: -outer(r), lambda r: -inner(r), 0.028, 0.250, 0.0055, 18, 22)
        body.plate("Chrome", "Chest", chest, 0.5 + side * 0.022 if side > 0 else 0.305, 0.695 if side > 0 else 0.478, 0.060, 0.245, 0.0045, 14, 14)
    # The spine
    for i in range(7):
        at = np.array([0, 0.0, bottom + 0.045 + i * 0.030])
        back = chest(0.5, at[2] - bottom)
        body.tube("Joint", "Chest", back + (0, -0.006, 0), back + (0, 0.0045, 0), 0.0105, 0.0085, edge=0.003, around=16)
    light = chest(0.0, 0.150)
    body.tube("Chrome", "Chest", light + (0, 0.004, 0), light + (0, -0.0055, 0), 0.0135, 0.0115, edge=0.002, around=32)
    body.tube("Glow", "Chest", light + (0, 0.000, 0), light + (0, -0.0068, 0), 0.0075, edge=0.001, around=24)

    # Overlapping bands around the waist, which let it bend
    body.loft("Joint", "Spine", Loft([(0, 0, 0.084, 0.062, 0.062), (0.17, 0, 0.088, 0.066, 0.064)], (0, 0.008, 1.020)), 48, 4)
    for i, (z, width, front, back) in enumerate(((1.022, 0.107, 0.080, 0.080), (1.056, 0.099, 0.074, 0.074), (1.090, 0.095, 0.071, 0.071), (1.124, 0.097, 0.073, 0.071))):
        band = Loft([(0, 0, width, front, back), (0.041, 0, width - 0.0045, front - 0.0045, back - 0.0045)], (0, 0.008, z), round_start=0.006, round_end=0.010, square=2.15)
        body.loft("Chrome", "Spine", band, 60, 2)

    # Hips: a shell with a belt, and a joint for each leg
    hips = Loft([(0.000, 0.000, 0.020, 0.040, 0.040), (0.030, 0.000, 0.052, 0.062, 0.066), (0.070, 0.000, 0.098, 0.080, 0.086),
                 (0.110, 0.000, 0.126, 0.087, 0.093), (0.150, 0.000, 0.127, 0.087, 0.089), (0.190, 0.000, 0.114, 0.082, 0.082)],
                (0, 0.008, 0.838), round_start=0.012, round_end=0.012, square=2.2)
    body.loft("Chrome", "Hips", hips, 64, 20)
    body.ring("Joint", "Hips", hips, 0.160, 0.014, 0.0030, 64)
    body.plate("Chrome", "Hips", hips, -0.105, 0.105, 0.045, 0.146, 0.0045, 16, 10)
    body.plate("Chrome", "Hips", hips, 0.395, 0.605, 0.045, 0.146, 0.0045, 16, 10)
    for side in (1, -1):
        middle = hips(0.25 * side, 0.118)
        body.tube("Joint", "Hips", middle - (side * 0.012, 0, 0), middle + (side * 0.006, 0, 0), 0.026, edge=0.003, around=36)
        body.tube("Chrome", "Hips", middle, middle + (side * 0.010, 0, 0), 0.017, 0.015, edge=0.002, around=32)


def build_arm(body):
    shoulder, elbow, wrist = joint("shoulder"), joint("elbow"), joint("wrist")
    body.tube("Joint", "Chest", (0.10, 0.012, 1.383), (0.160, 0.013, 1.383), 0.038, edge=0.004)
    body.tube("Joint", "Chest", (-0.10, 0.012, 1.383), (-0.160, 0.013, 1.383), 0.038, edge=0.004)
    dome = Loft([(0, 0, 0.040, 0.043, 0.043), (0.045, 0, 0.0475, 0.0500, 0.0500), (0.092, 0, 0.0470, 0.0495, 0.0495)], shoulder + (0.006, 0, -0.044), (-0.06, 0, 1), round_start=0.012, round_end=0.047)
    body.loft("Chrome", "UpperArm", dome, 48, 8)
    upper = limb("shoulder", "elbow", [(0.10, 0, 0.0395, 0.0415, 0.0415), (0.35, 0.001, 0.0400, 0.0425, 0.0415), (0.62, 0.001, 0.0360, 0.0385, 0.0375), (0.90, 0, 0.0325, 0.0345, 0.0345)],
                 round_start=0.02, round_end=0.03)
    body.loft("Chrome", "UpperArm", upper, 36, 10)
    length = np.linalg.norm(elbow - shoulder)
    body.ring("Joint", "UpperArm", upper, length * 0.27, 0.006, 0.0012, 48)
    body.ring("Chrome", "UpperArm", upper, length * 0.83, 0.018, 0.0028, 48)
    # Elbow: a hinge with a cap on both sides
    body.tube("Joint", "UpperArm", elbow - (0.029, 0, 0), elbow + (0.029, 0, 0), 0.0270, edge=0.004, around=36)
    body.tube("Chrome", "UpperArm", elbow + (0.027, 0, 0), elbow + (0.035, 0, 0), 0.0190, 0.0165, edge=0.003, around=32)
    body.tube("Chrome", "UpperArm", elbow - (0.027, 0, 0), elbow - (0.035, 0, 0), 0.0190, 0.0165, edge=0.003, around=32)
    fore = limb("elbow", "wrist", [(0.09, 0, 0.0310, 0.0330, 0.0330), (0.28, 0.001, 0.0360, 0.0385, 0.0375), (0.55, 0.001, 0.0315, 0.0335, 0.0325), (0.93, 0, 0.0225, 0.0245, 0.0235)],
                round_start=0.03, round_end=0.02)
    body.loft("Chrome", "ForeArm", fore, 36, 12)
    length = np.linalg.norm(wrist - elbow)
    body.plate("Chrome", "ForeArm", fore, 0.06, 0.44, length * 0.18, length * 0.76, 0.0032, 14, 10)
    body.ring("Chrome", "ForeArm", fore, length * 0.86, 0.018, 0.0030, 48)
    body.ring("Joint", "ForeArm", fore, length * 0.805, 0.006, 0.0014, 48)

    # Hand, relaxed. The thumb is on the inner front side.
    body.ball("Joint", "Hand", wrist, 0.0190, 28)
    down = (joint("fingers") - wrist) / np.linalg.norm(joint("fingers") - wrist)
    palm = Loft([(0.010, 0, 0.0125, 0.021, 0.020), (0.035, 0.001, 0.0140, 0.030, 0.027), (0.065, 0.001, 0.0135, 0.036, 0.032), (0.088, 0.001, 0.0110, 0.036, 0.032)],
                wrist, down, round_start=0.006, round_end=0.006, square=2.7)
    body.loft("Chrome", "Hand", palm, 28, 8)
    body.plate("Chrome", "Hand", palm, 0.13, 0.37, 0.028, 0.078, 0.0022, 8, 6)
    for i, (scale, spread) in enumerate(((0.95, 0.07), (1.05, 0.02), (1.0, -0.03), (0.82, -0.08))):
        base = wrist + down * (0.092 - abs(i - 1.2) * 0.0022) + palm.front * (0.0275 - i * 0.0180)
        direction = down + palm.front * spread
        finger(body, base, direction, np.array([-1.0, 0, 0]), scale, 0.0072 if i < 3 else 0.0064, (0.10, 0.34, 0.30))
    thumb = wrist + down * 0.036 + palm.front * 0.027 + np.array([-0.008, 0, 0])
    finger(body, thumb, down * 0.80 + palm.front * 0.52 + np.array([-0.30, 0, 0]), np.array([-0.5, 0.5, -0.3]), 0.95, 0.0080, (0.0, 0.22, 0.20))


def finger(body, base, direction, inward, scale, radius, bends):
    direction = np.asarray(direction, float) / np.linalg.norm(direction)
    for size, bend in zip((0.036, 0.025, 0.021), bends):
        side = np.cross(direction, inward)
        side /= np.linalg.norm(side)
        turn = np.array(Matrix.Rotation(bend, 3, Vector(side)))
        direction = turn @ direction
        body.ball("Joint", "Hand", base, radius * 0.94, 10)
        tip = base + direction * size * scale
        body.tube("Chrome", "Hand", base + direction * radius * 0.55, tip - direction * radius * 0.35, radius, radius * 0.90, edge=radius * 0.62, around=12)
        base, radius = tip, radius * 0.92


def build_leg(body):
    hip, knee, ankle = joint("hip"), joint("knee"), joint("ankle")
    body.ball("Joint", "Hips", hip, 0.062, 28)
    body.ball("Joint", "Hips", hip * (-1, 1, 1), 0.062, 28)
    thigh = limb("hip", "knee", [(-0.060, 0.000, 0.063, 0.074, 0.074), (0.07, 0.001, 0.0715, 0.0800, 0.0800), (0.24, 0.002, 0.0690, 0.0790, 0.0770), (0.52, 0.004, 0.0585, 0.0690, 0.0640),
                                 (0.80, 0.003, 0.0475, 0.0545, 0.0520), (0.925, 0.000, 0.0445, 0.0480, 0.0480)], round_start=0.10, round_end=0.03)
    body.loft("Chrome", "Thigh", thigh, 48, 20)
    length = np.linalg.norm(knee - hip)
    for i in range(3):  # bands around the top
        body.ring("Chrome", "Thigh", thigh, length * (0.165 + i * 0.042), 0.0125, 0.0030, 64)
    body.plate("Chrome", "Thigh", thigh, 0.07, 0.43, length * 0.34, length * 0.80, 0.0036, 18, 12)
    body.ring("Joint", "Thigh", thigh, length * 0.855, 0.007, 0.0014, 64)
    # Knee: a hinge behind a cap
    body.tube("Joint", "Thigh", knee - (0.039, 0, 0), knee + (0.039, 0, 0), 0.0365, edge=0.005, around=40)
    for side in (1, -1):
        body.tube("Chrome", "Thigh", knee + (side * 0.036, 0, 0), knee + (side * 0.0465, 0, 0), 0.0260, 0.0225, edge=0.003, around=36)
    cap = Loft([(0, 0, 0.026, 0.0480, 0.010), (0.035, 0, 0.0320, 0.0535, 0.010), (0.075, 0, 0.0250, 0.0490, 0.010)], knee - (0, 0, 0.040), round_start=0.016, round_end=0.016)
    body.loft("Chrome", "Shin", cap, 48, 14)
    shin = limb("knee", "ankle", [(0.075, -0.002, 0.0430, 0.0440, 0.0480), (0.22, -0.006, 0.0490, 0.0450, 0.0610), (0.36, -0.006, 0.0485, 0.0435, 0.0610), (0.62, -0.002, 0.0385, 0.0385, 0.0455),
                                  (0.86, 0.000, 0.0305, 0.0335, 0.0340), (0.955, 0.000, 0.0315, 0.0345, 0.0355)], round_start=0.03, round_end=0.02)
    body.loft("Chrome", "Shin", shin, 48, 20)
    length = np.linalg.norm(ankle - knee)
    body.plate("Chrome", "Shin", shin, -0.125, 0.125, length * 0.17, length * 0.84, 0.0040, 14, 16)
    body.plate("Chrome", "Shin", shin, 0.30, 0.70, length * 0.13, length * 0.56, 0.0034, 16, 12)
    body.ring("Joint", "Shin", shin, length * 0.885, 0.007, 0.0014, 64)
    # Foot: a closed boot on a dark sole
    body.ball("Joint", "Foot", ankle, 0.0285, 32)
    foot = Loft([(-0.058, 0.000, 0.024, 0.052, 0.033), (-0.030, 0.000, 0.0325, 0.066, 0.034), (0.008, 0.000, 0.0345, 0.066, 0.034), (0.050, -0.004, 0.0370, 0.046, 0.030),
                 (0.095, -0.012, 0.0410, 0.030, 0.022), (0.130, -0.016, 0.0380, 0.022, 0.018), (0.158, -0.018, 0.0270, 0.015, 0.016)],
                (0.096, 0.018, 0.0455), (0.02, -1, 0), round_start=0.018, round_end=0.012, square=2.5)
    body.loft("Chrome", "Foot", foot, 40, 20)
    sole = Loft([(-0.060, 0, 0.025, 0.007, 0.007), (-0.030, 0, 0.0335, 0.007, 0.007), (0.040, 0, 0.0365, 0.007, 0.007), (0.095, 0, 0.0420, 0.007, 0.007), (0.130, 0, 0.0390, 0.007, 0.007), (0.161, 0, 0.027, 0.007, 0.007)],
                (0.096, 0.018, 0.0072), (0.02, -1, 0), round_start=0.004, round_end=0.004, square=5)
    body.loft("Joint", "Foot", sole, 36, 14)


# ---------------------------------------------------------------- Blender objects

def material(name, color, metallic, roughness, glow=0.0):
    made = bpy.data.materials.new(name)
    shader = next(n for n in made.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    if glow:
        shader.inputs["Emission Color"].default_value = (*color, 1)
        shader.inputs["Emission Strength"].default_value = glow
    made.diffuse_color = (*color, 1)
    return made


def build_rig():
    data = bpy.data.armatures.new("Android")
    rig = bpy.data.objects.new("Android", data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (start, end, parent) in BONES.items():
        for suffix in ((".L", ".R") if name in PAIRED else ("",)):
            side = np.array((-1 if suffix == ".R" else 1, 1, 1))
            bone = data.edit_bones.new(name + suffix)
            bone.head, bone.tail = Vector(joint(start) * side), Vector(joint(end) * side)
            if parent:
                bone.parent = data.edit_bones[parent + (suffix if parent in PAIRED else "")]
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def build_meshes(body, rig):
    """One object for each material, so that the game can tell them apart by name."""
    looks = {
        "Chrome": material("Chrome", (0.62, 0.63, 0.66), 1.0, 0.16), "Joint": material("Joint", (0.055, 0.058, 0.066), 0.85, 0.36),
        "Visor": material("Visor", (0.006, 0.006, 0.009), 0.0, 0.05), "Glow": material("Glow", (0.35, 0.85, 1.0), 0.0, 0.4, 5.0),
    }
    for name, look in looks.items():
        points, faces, groups = [], [], {}
        for made_of, bone, part, part_faces in body.parts:
            if made_of != name:
                continue
            first = len(points)
            points.extend(map(tuple, part))
            faces.extend(tuple(first + i for i in f) for f in part_faces)
            groups.setdefault(bone, []).extend(range(first, len(points)))
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(points, [], faces)
        mesh.materials.append(look)
        mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
        mesh.update()
        mesh.set_sharp_from_angle(angle=math.radians(50))
        thing = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(thing)
        for bone, members in groups.items():
            thing.vertex_groups.new(name=bone).add(members, 1.0, "REPLACE")
        thing.parent = rig
        thing.modifiers.new("Armature", "ARMATURE").object = rig


# ---------------------------------------------------------------- Animation

WALK_FRAMES, WALK_SPEED = 33, 0.85  # the game has to know this speed: CrewMember.stride
THIGH, SHIN = (joint(b)[1:] - joint(a)[1:] for a, b in (("hip", "knee"), ("knee", "ankle")))


def turn(axis, degrees):
    return Quaternion({"x": (1, 0, 0), "y": (0, 1, 0), "z": (0, 0, 1)}[axis], math.radians(degrees))


def forward(degrees):
    """Swings something that hangs down to the front."""
    return turn("x", -degrees)


def angle_of(v):
    """How far a direction in the plane from front to back is turned around X."""
    return math.atan2(v[1], v[0])


def around_x(v, a):
    return np.array((v[0] * math.cos(a) - v[1] * math.sin(a), v[0] * math.sin(a) + v[1] * math.cos(a)))


class Pose:
    """Turns of the bones, along the axes of the whole body and relative to the bone they are attached to."""

    def __init__(self):
        self.turns = {}
        self.offset = Vector((0, 0, 0))

    def set(self, bone, *turns):
        whole = Quaternion()
        for t in turns:
            whole = whole @ t
        self.turns[bone] = whole

    def leg(self, side, ankle, pitch=0.0):
        """Puts the ankle in a place, seen from the side, with the toes turned down by a pitch. The hips have to be set first."""
        hips = self.turns.get("Hips", Quaternion())
        out = 1 if side == "L" else -1
        pivot = Vector(joint("hips"))
        hip = pivot + self.offset + hips @ (Vector(joint("hip") * (out, 1, 1)) - pivot)
        to = np.asarray(ankle, float) - np.array((hip.y, hip.z))
        a, b = np.linalg.norm(THIGH), np.linalg.norm(SHIN)
        distance = np.linalg.norm(to)
        distance = min(distance, (a + b) * 0.9995)
        bend = math.acos(np.clip((a * a + distance * distance - b * b) / (2 * a * distance), -1, 1))
        thigh = around_x(to / np.linalg.norm(to) * a, -bend)  # the knee goes to the front
        shin = to / np.linalg.norm(to) * distance - thigh
        thigh_turn = Quaternion((1, 0, 0), angle_of(thigh) - angle_of(THIGH))
        shin_turn = Quaternion((1, 0, 0), angle_of(shin) - angle_of(SHIN))
        # The feet stay where they are when the hips sway
        lean = Quaternion((0, 1, 0), (hip.x - out * JOINTS["hip"][0]) / -to[1])
        self.set(f"Thigh.{side}", hips.inverted(), lean, thigh_turn)
        self.set(f"Shin.{side}", thigh_turn.inverted(), shin_turn)
        self.set(f"Foot.{side}", shin_turn.inverted(), lean.inverted(), turn("x", pitch))


def standing(t):
    """A relaxed stance that is never quite still. t goes from 0 to 1."""
    wave, slow = math.sin(2 * math.pi * t * 2), math.sin(2 * math.pi * t)
    pose = Pose()
    pose.offset = Vector((0.007 * slow, 0, -0.010 + 0.0015 * wave))
    pose.set("Hips", turn("y", 0.5 * slow))
    pose.set("Spine", turn("y", -0.5 * slow), forward(-0.6))
    pose.set("Chest", forward(-0.9 - 0.5 * wave), turn("z", 0.7 * slow))
    pose.set("Neck", forward(0.8 + 0.3 * wave))
    pose.set("Head", turn("z", 2.5 * math.sin(2 * math.pi * t + 1.0)), forward(0.7 + 0.2 * wave))
    for side, out in (("L", 1), ("R", -1)):
        pose.set(f"UpperArm.{side}", turn("y", -out * (1.0 + 0.3 * wave)), forward(-2 + 0.4 * wave))
        pose.set(f"ForeArm.{side}", forward(9 + 0.7 * wave))
        pose.set(f"Hand.{side}", forward(2))
        pose.leg(side, joint("ankle")[1:])
    return pose


def walking(t):
    """One step with each leg. The foot on the ground moves back at exactly the walking speed."""
    seconds = WALK_FRAMES / FPS
    on_ground, front = 0.60, -0.235
    back = front + WALK_SPEED * seconds * on_ground
    ankle, heel, toe = joint("ankle")[1:], np.array((0.076, 0.0)), np.array((-0.138, 0.0))
    pitches = [(-0.10, 6), (0.0, -15), (0.11, 0), (0.33, 0), (0.50, 13), (0.60, 27), (0.70, 24), (0.80, 6), (0.90, -13), (1.0, -15), (1.11, 0)]

    pose = Pose()
    phase = 2 * math.pi * t
    pose.offset = Vector((0.016 * math.sin(phase + 0.06 * math.pi), 0, -0.024 - 0.011 * math.cos(2 * phase - 0.3)))
    twist = 4.5 * math.cos(phase)
    pose.set("Hips", turn("z", -twist), turn("y", 1.6 * math.sin(phase)), forward(2))
    pose.set("Spine", turn("z", twist), turn("y", -1.2 * math.sin(phase)))
    pose.set("Chest", turn("z", twist * 0.9), forward(-0.5))
    pose.set("Neck", turn("z", -twist * 0.45))
    pose.set("Head", turn("z", -twist * 0.45), forward(-1.5 + 0.7 * math.cos(2 * phase)))
    for side, out, shift in (("L", 1, 0.0), ("R", -1, 0.5)):
        at = (t + shift) % 1.0
        pitch = float(smooth_through(pitches, at)[0])
        pivot = heel if pitch < 0 else toe
        rolled = pivot + around_x(ankle - pivot, math.radians(pitch))
        if at < on_ground:
            rolled[0] += front + (back - front) * at / on_ground
        else:
            swing = (at - on_ground) / (1 - on_ground)
            # Leaves and reaches the ground at the speed of the ground
            slope = (back - front) / on_ground * (1 - on_ground)
            s2, s3 = swing * swing, swing ** 3
            rolled[0] += (2 * s3 - 3 * s2 + 1) * back + (s3 - 2 * s2 + swing) * slope + (3 * s2 - 2 * s3) * front + (s3 - s2) * slope
            rolled[1] += 0.045 * math.sin(math.pi * swing) ** 2
        pose.leg(side, rolled, pitch)
        swing_arm = -17 * math.cos(2 * math.pi * (at - 0.03))
        pose.set(f"UpperArm.{side}", turn("y", -out * 1.5), forward(swing_arm - 1))
        pose.set(f"ForeArm.{side}", forward(13 + 0.40 * swing_arm))
        pose.set(f"Hand.{side}", forward(3))
    return pose


def talking(t):
    """Explains something with the right hand."""
    pose = standing(t)
    beat, slow = math.sin(2 * math.pi * t * 3), math.sin(2 * math.pi * t)
    pose.set("Chest", forward(-0.9), turn("z", 2.5 * slow))
    pose.set("Head", turn("z", -2.5 * slow), turn("y", 2.0 * slow), forward(1.5 - 2.2 * beat))
    pose.set("UpperArm.R", turn("y", 5), forward(17 + 4 * slow))
    pose.set("ForeArm.R", turn("z", 16 + 9 * slow), forward(72 + 8 * beat))
    pose.set("Hand.R", forward(8 - 9 * beat))
    pose.set("UpperArm.L", turn("y", -2), forward(3 + 1.5 * slow))
    pose.set("ForeArm.L", turn("z", -6), forward(20 + 4 * math.sin(2 * math.pi * t * 2)))
    return pose


CLIPS = {"Idle": (standing, 120), "Walk": (walking, WALK_FRAMES), "Talk": (talking, 90)}


def animate(rig):
    """Every clip is an action in its own strip, and ends where it begins."""
    rig.animation_data_create()
    bones = {bone.name: bone for bone in rig.pose.bones}
    for bone in bones.values():
        bone.rotation_mode = "QUATERNION"
    for name, (pose_at, frames) in CLIPS.items():
        rig.animation_data.action = bpy.data.actions.new(name)
        before = {}
        for frame in range(frames + 1):
            pose = pose_at(frame / frames % 1.0)
            for key, bone in bones.items():
                rest = bone.bone.matrix_local.to_quaternion()
                rotation = rest.inverted() @ pose.turns.get(key, Quaternion()) @ rest
                if key in before:
                    rotation.make_compatible(before[key])
                before[key] = rotation
                bone.rotation_quaternion = rotation
                bone.keyframe_insert("rotation_quaternion", frame=frame)
                if key == "Hips":
                    bone.location = rest.inverted() @ pose.offset
                    bone.keyframe_insert("location", frame=frame)
        action = rig.animation_data.action
        slot = rig.animation_data.action_slot
        track = rig.animation_data.nla_tracks.new()
        track.name = name
        strip = track.strips.new(name, 0, action)
        strip.action_slot = slot
        track.mute = name != "Idle"
        rig.animation_data.action = None
    bpy.context.scene.frame_start, bpy.context.scene.frame_end = 0, CLIPS["Idle"][1]


def save(rig):
    os.makedirs(os.path.dirname(FBX), exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    for track in rig.animation_data.nla_tracks:
        track.mute = False
    bpy.ops.export_scene.fbx(
        filepath=FBX, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        use_mesh_modifiers=False, mesh_smooth_type="OFF", add_leaf_bones=False, use_armature_deform_only=True,
        bake_anim=True, bake_anim_use_nla_strips=True, bake_anim_use_all_actions=False, bake_anim_simplify_factor=0.0)


def build_model():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS
    body = Body()
    build_head(body)
    build_torso(body)
    build_arm(body)
    build_leg(body)
    rig = build_rig()
    build_meshes(body, rig)
    animate(rig)
    return rig


if __name__ == "__main__":
    save(build_model())
    count = sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == "MESH" for p in o.data.polygons)
    print("triangles", count)
