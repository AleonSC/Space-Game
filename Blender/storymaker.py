"""
Turns set pieces of Custom Story Maker into furniture for the ship, and saves them where Unity finds them (Assets/SpaceGame/Models).

    blender --background --python Blender/storymaker.py                      all of them
    blender --background --python Blender/storymaker.py -- jukebox pizza     only these
    blender --background --python Blender/storymaker.py -- --list            every piece there is, also those that are not used yet

It also works without Blender itself, with "pip install bpy" and "python Blender/storymaker.py jukebox".

storymaker.json.gz has all pieces of Custom Story Maker: which shapes they consist of, and the shapes. To use another one, add it to
PIECES below, run this and add it to the list in Assets/SpaceGame/Editor/ShipBuilder.Furniture.cs.

Colours that the player can change become the materials "Fabric" and "Accent". Wood, glass and stone use the materials of the game. Everything
else is "Paint": one material for all pieces, that finds its colour, shine and glow in the pictures Textures/Palette*.png.
"""
import gzip
import json
import math
import struct
import sys
import zlib
from pathlib import Path

import bpy
from mathutils import Quaternion, Vector

HERE = Path(__file__).resolve().parent
ASSETS = HERE.parent / "Assets/SpaceGame"
CELLS, CELL = 32, 2  # colours in a row of the palette, and the pixels of each
BRIGHTEST = 1.6  # the glow of a white pixel in PaletteGlow.png. AssetLibrary.cs has the same number


class Piece:
    """
    source: its name in Custom Story Maker, without spaces. Fabric and accent: the colours that the player can change.
    without: parts to leave out, by number. solid: see-through colours that should not be. wall: hangs on a wall.
    """

    def __init__(self, source=None, fabric="", accent="", without=(), solid="", scale=1.0, wall=False):
        self.source, self.fabric, self.accent, self.without = source, fabric.split(), accent.split(), set(without)
        self.solid, self.scale, self.wall = solid.split(), scale, wall


# Add new ones at the end, so the others keep their place in the palette
PIECES = {
    # Beds and seats
    "sleepingpod": Piece(fabric="5B7FA8", accent="E8803A"),
    "officechair": Piece(fabric="33373D"),
    "barstool": Piece(fabric="C93A34"),
    "rockingchair": Piece(fabric="A8564A"),
    "cornersofa": Piece(fabric="D8D3C8 E4E0D6", accent="3E5C76 B0764A"),
    "dinerbooth": Piece(fabric="C93A34", without=(11, 12)),
    "cinemaseats": Piece(fabric="8E2F3A"),
    "sunlounger": Piece(fabric="E9E6DF", accent="3E5C76"),
    "throne": Piece(fabric="8E2F3A", scale=0.88),
    "operatingchair": Piece("robotarmchair", fabric="2B3240"),
    # Tables. What stands on them is left out, so there is room for something else
    "roundtable": Piece(),
    "coffeetable": Piece(without=(3, 4, 5)),
    "receptiondesk": Piece(),
    "nightstand": Piece(fabric="8E2622", accent="5F8FB5"),
    "dressingtable": Piece(fabric="D98AA8"),
    # Kitchen
    "stove": Piece(),
    "kitchensink": Piece(fabric="E4DFD3"),
    "kitchenisland": Piece(without=(5, 6, 7, 8, 9)),
    "coffeemachine": Piece(),
    "watercooler": Piece(solid="8CC8EC"),
    "drinksfridge": Piece(),
    "vendingmachine": Piece(accent="C93A34"),
    "homebar": Piece(without=range(14, 24)),
    # Bathroom
    "toilet": Piece(),
    "bathroomsink": Piece(),
    "bathtub": Piece(),
    "hottub": Piece(),
    "washingmachine": Piece(),
    "standingmirror": Piece(),
    # Storage
    "bookshelf": Piece(),
    "wardrobe": Piece(),
    "drawers": Piece(),
    "filingcabinet": Piece(),
    "safe": Piece(),
    "supplycrate": Piece(accent="E8803A"),
    "suitlocker": Piece(accent="E8803A"),
    "coatrack": Piece(fabric="6E5A3E", accent="A8322C"),
    "treasurechest": Piece(),
    # Work
    "controlconsole": Piece(accent="E8803A"),
    "computer": Piece(),
    "laptop": Piece(),
    "telephone": Piece(accent="A8221E 8E1C18"),
    "whiteboard": Piece(),
    "copier": Piece(),
    "heartmonitor": Piece(),
    "firstaidkit": Piece(),
    "toolbox": Piece(accent="C93A34 A82E2A"),
    # Leisure
    "pooltable": Piece(fabric="2F8A5A"),
    "grandpiano": Piece(),
    "drumkit": Piece(accent="A8322C"),
    "microphone": Piece("microphonestand"),
    "jukebox": Piece(),
    "boombox": Piece(fabric="3A3E45"),
    "radio": Piece(),
    "tv": Piece(),
    "easel": Piece("easelwithpainting"),
    "punchingbag": Piece(accent="A8221E"),
    "weightbench": Piece(accent="A8221E"),
    "dartboard": Piece(without=(19, 20), wall=True),
    # Vehicles
    "moonrover": Piece(fabric="C7B58A", accent="E8803A"),
    "motorbike": Piece(accent="1F5FA8"),
    # Decoration
    "grandfatherclock": Piece(),
    "hologramkoi": Piece(solid="FF6FAE"),
    "bigrobot": Piece("robot", accent="E8803A"),
    "bigcrystals": Piece("crystals"),
    "skeleton": Piece(),
    "snowman": Piece(accent="B8433A"),
    "balloons": Piece(),
    "presents": Piece(),
    "spaceflag": Piece(fabric="2F5F8C"),
    "phonebooth": Piece(scale=0.94),
    "trafficcone": Piece(),
    # Ornaments
    "candelabra": Piece(),
    "candles": Piece(),
    "lantern": Piece(),
    "teddybear": Piece(accent="C93A34"),
    "jackolantern": Piece(),
    "goldbars": Piece(),
    "openbook": Piece(fabric="8E2622"),
    "potions": Piece(),
    # Food
    "coffee": Piece("cupofcoffee", accent="F6F4EE"),
    "breakfast": Piece("friedbreakfast"),
    "pizza": Piece(),
    "burger": Piece("burgerandfries", accent="A8322C"),
    "noodles": Piece("bowlofnoodles", accent="C2263A"),
    "roast": Piece("roastdinner"),
    "bread": Piece("breadandcheese"),
    "fruitbowl": Piece(),
    "doughnuts": Piece(),
    "cake": Piece("birthdaycake"),
    "popcorn": Piece("sodaandpopcorn"),
    "wine": Piece("wineandglasses"),
    "beer": Piece("beermugs"),
}

# How much darker a pattern is on average than its colour. The patterns themselves stay behind
SHADE = {"Plain": 1.0, "Stripes": 0.72, "Checker": 0.68, "Dots": 0.85, "Carpet": 0.86, "Fabric": 0.88, "Metal": 0.92, "Hull panels": 0.93}


# ---------------------------------------------------------------- Shapes

class Shapes:
    """The building blocks, with fewer triangles for small parts."""

    def __init__(self, data):
        self.data, self.made = data, {}

    def get(self, name, size):
        shape = self.data[name]
        triangles = len(shape["t"]) // 3
        width = sorted(abs(s) for s in size)[1]
        limit = next((n for metres, n in ((0.03, 80), (0.08, 180), (0.2, 420), (0.5, 800)) if width < metres), triangles)
        if name.startswith("Row") or name.startswith("Pile"):
            limit = triangles  # many small things in one shape
        if triangles <= limit * 1.25:
            limit = triangles
        if (name, limit) not in self.made:
            self.made[name, limit] = self.full(shape) if limit == triangles else self.reduced(shape, limit)
        return self.made[name, limit]

    @staticmethod
    def full(shape):
        points, normals, t = [Vector(v) for v in shape["v"]], [Vector(n) for n in shape["n"]], shape["t"]
        return [([points[i] for i in t[k:k + 3]], [normals[i] for i in t[k:k + 3]]) for k in range(0, len(t), 3)]

    @staticmethod
    def reduced(shape, limit):
        index, points, faces = {}, [], []
        for v in shape["v"]:
            if tuple(v) not in index:
                index[tuple(v)] = len(points)
                points.append(v)
        t = [index[tuple(shape["v"][i])] for i in shape["t"]]
        faces = [t[k:k + 3] for k in range(0, len(t), 3) if len(set(t[k:k + 3])) == 3]
        mesh = bpy.data.meshes.new("Shape")
        mesh.from_pydata(points, [], faces)
        model = bpy.data.objects.new("Shape", mesh)
        bpy.context.scene.collection.objects.link(model)
        fewer = model.modifiers.new("Fewer", "DECIMATE")
        fewer.ratio = limit / len(faces)
        fewer.use_collapse_triangulate = True
        result = model.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        points = [v.co.copy() for v in result.vertices]
        faces = [tuple(p.vertices) for p in result.polygons]
        bpy.data.objects.remove(model)
        bpy.data.meshes.remove(mesh)
        # Smooth where faces meet at less than the angle of the shape
        flat = [(points[b] - points[a]).cross(points[c] - points[a]) for a, b, c in faces]
        around = [[] for _ in points]
        for f, corners in enumerate(faces):
            for v in corners:
                around[v].append(f)
        sharp = math.cos(math.radians(max(shape["angle"], 1)))
        made = []
        for f, corners in enumerate(faces):
            if flat[f].length < 1e-9:
                continue
            facing = flat[f].normalized()
            normals = [sum((flat[g] for g in around[v] if flat[g].length > 1e-9 and flat[g].normalized().dot(facing) >= sharp), Vector()).normalized() for v in corners]
            made.append(([points[v] for v in corners], normals))
        return made


# ---------------------------------------------------------------- Colours

def linear(v):
    return ((v + 0.055) / 1.055) ** 2.4 if v > 0.04045 else v / 12.92


def display(v):
    return 1.055 * v ** (1 / 2.4) - 0.055 if v > 0.0031308 else v * 12.92


def rgb(code):
    return [int(code[i:i + 2], 16) / 255 for i in (0, 2, 4)]


class Palette:
    """One square per colour, in three pictures: the colour, its surface (red: metal, alpha: smoothness) and its glow."""

    def __init__(self):
        self.cells = {}

    def place(self, part):
        """The texture coordinate of the colour of a part."""
        key = (part["color"], SHADE.get(part.get("pattern", "Plain"), 0.88), part.get("metal", 0), part.get("smooth", 0.25), part.get("glow", 0))
        cell = self.cells.setdefault(key, len(self.cells))
        assert cell < CELLS * CELLS, "The palette is full"
        return (cell % CELLS + 0.5) / CELLS, 1 - (cell // CELLS + 0.5) / CELLS

    def save(self, folder):
        color, surface, glow = (bytearray((0, 0, 0, 255) * (CELLS * CELLS)) for _ in range(3))
        for (code, shade, metal, smooth, shine), cell in self.cells.items():
            base = [v * shade for v in rgb(code)]
            base = [v * (1 - 0.3 * max(0.0, max(base) - 0.5)) for v in base]  # white is not as bright in this game
            light = [min(1.0, linear(v) * min(shine, 2.0) * 0.8 / BRIGHTEST) for v in rgb(code)]
            if shine:
                base = [display(linear(v) * (1 - 0.8 * min(1.0, shine / 0.6))) for v in base]
            k = cell * 4
            color[k:k + 3] = bytes(round(v * 255) for v in base)
            surface[k:k + 4] = bytes((round(metal * 255), 0, 0, round(min(smooth, 0.95) * 255)))
            glow[k:k + 3] = bytes(round(display(v) * 255) for v in light)
        for name, pixels in (("Palette", color), ("PaletteSurface", surface), ("PaletteGlow", glow)):
            write_png(folder / f"{name}.png", pixels)


def write_png(path, cells):
    rows = []
    for y in range(CELLS):
        row = b"".join(bytes(cells[(y * CELLS + x) * 4:(y * CELLS + x) * 4 + 4]) * CELL for x in range(CELLS))
        rows += [b"\0" + row] * CELL
    chunk = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    size = CELLS * CELL
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(b"".join(rows), 9)) + chunk(b"IEND", b""))


def material(piece, part):
    code, pattern, alpha, glow = part["color"], part.get("pattern", "Plain"), part.get("alpha", 1), part.get("glow", 0)
    if code in piece.fabric:
        return "Fabric"
    if code in piece.accent:
        return "Accent"
    if pattern == "Water" and glow:
        return "Water"
    if alpha < 0.8 and code not in piece.solid:
        return "Hologram" if glow else "Glass"
    if pattern in ("Stone", "Moon dust"):
        return "Meteorite"
    if pattern in ("Wood", "Planks", "Bark"):
        color = rgb(code)
        if max(color) - min(color) > 0.08:  # otherwise it is painted
            light = sum(color) / 3
            return "Dark Wood" if light < 0.37 else "Wood" if light < 0.54 else "Light Wood"
    return "Paint"


# ---------------------------------------------------------------- Pieces

def to_blender(v):
    """From Unity: the front of a piece is +Z there and -Y here. It is a mirror image, so triangles turn around."""
    return Vector((-v.x, -v.z, v.y))


def flat_sides(shape, size, turn, at):
    """The flat sides of a part: where they face, how far from the origin, the space they take up, and the axis of the part they belong to."""
    sides = {}
    for points, _ in shape:
        points = [p * size for p in points]
        out = (points[1] - points[0]).cross(points[2] - points[0])
        area = out.length / 2
        if area < 1e-9:
            continue
        axis = max(range(3), key=lambda i: abs(out[i]))
        out = turn @ out.normalized()
        points = [turn @ p + at for p in points]
        side = sides.setdefault((*(round(v, 2) for v in out), round(out.dot(points[0]), 4)), [0, [], axis])
        side[0] += area
        side[1] += points
    return [(Vector(key[:3]), key[3], [min(p[i] for p in points) for i in range(3)], [max(p[i] for p in points) for i in range(3)], axis)
            for key, (area, points, axis) in sides.items() if area > 1e-5]


def separate(shape, size, turn, at, others):
    """Makes a part a hair bigger where one of its sides lies exactly on a side of another part, which would flicker."""
    for _ in range(12):
        sides = flat_sides(shape, size, turn, at)
        axes = {axis for out, far, low, high, axis in sides for out2, far2, low2, high2, _ in others
                if abs(far - far2) < 0.00025 and out.dot(out2) > 0.999 and all(min(high[i], high2[i]) - max(low[i], low2[i]) > (0.001 if abs(out[i]) < 0.7 else -0.001) for i in range(3))}
        if not axes:
            break
        size = Vector(size[i] + math.copysign(0.0008, size[i]) if i in axes else size[i] for i in range(3))
    others += sides
    return size


def build(name, data, shapes, palette):
    piece = PIECES[name]
    source = data["pieces"][piece.source or name]
    corners, normals, uvs, kinds, names, sides = [], [], [], [], [], []
    for number, part in enumerate(source["parts"]):
        if number in piece.without:
            continue
        kind = material(piece, part)
        if kind not in names:
            names.append(kind)
        size, at = Vector(part["size"]), Vector(part["at"])
        x, y, z, w = part["turn"]
        turn = Quaternion((w, x, y, z))
        size = separate(shapes.get(part["shape"], size), size, turn, at, sides)
        spot = palette.place(part) if kind == "Paint" else None
        mirrored = size.x * size.y * size.z < 0
        for points, facing in shapes.get(part["shape"], size):
            points = [p * size for p in points]
            if (points[1] - points[0]).cross(points[2] - points[0]).length < 1e-10:
                continue
            order = (0, 1, 2) if mirrored else (0, 2, 1)
            if spot:
                places = [spot] * 3
            else:
                # From the side that the triangle faces most, with the grain of wood along the part
                flat = (points[1] - points[0]).cross(points[2] - points[0])
                axis = max(range(3), key=lambda i: abs(flat[i]))
                along, across = sorted((i for i in range(3) if i != axis), key=lambda i: -abs(size[i]))
                places = [(p[along] + number * 0.37, p[across] + number * 0.23) for p in points]
            for i in order:
                corners.append(to_blender((turn @ points[i] + at) * piece.scale))
                n = Vector(facing[i][k] / size[k] if abs(size[k]) > 1e-6 else 0 for k in range(3))
                normals.append(to_blender(turn @ n.normalized()))
                uvs.append(places[i])
            kinds.append(names.index(kind))

    # Standing on the floor, or hanging with its back against the wall, with its middle on the origin
    if not piece.wall:
        for p in corners:
            p.z = max(p.z, 0.0)
    low, high = (Vector(f(p[i] for p in corners) for i in range(3)) for f in (min, max))
    move = Vector((-(low.x + high.x) / 2, -high.y, -(low.z + high.z) / 2) if piece.wall else (-(low.x + high.x) / 2, -(low.y + high.y) / 2, -low.z))
    index, points, faces, used = {}, [], [], []
    for p in corners:
        key = tuple(round(v, 5) for v in p + move)
        if key not in index:
            index[key] = len(points)
            points.append(key)
        used.append(index[key])
    keep = [f for f in range(len(kinds)) if len(set(used[f * 3:f * 3 + 3])) == 3]
    faces = [used[f * 3:f * 3 + 3] for f in keep]

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    for kind in names:
        mesh.materials.append(bpy.data.materials.get(kind) or bpy.data.materials.new(kind))
    mesh.polygons.foreach_set("material_index", [kinds[f] for f in keep])
    mesh.polygons.foreach_set("use_smooth", [True] * len(faces))
    layer = mesh.uv_layers.new(name="UV")
    layer.data.foreach_set("uv", [v for f in keep for uv in uvs[f * 3:f * 3 + 3] for v in uv])
    assert len(mesh.polygons) == len(faces)
    mesh.normals_split_custom_set([normals[f * 3 + i] for f in keep for i in range(3)])
    model = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(model)
    return model


def save(model):
    bpy.ops.object.select_all(action="DESELECT")
    model.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(ASSETS / f"Models/{model.name}.fbx"), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, mesh_smooth_type="OFF", bake_anim=False)


def read():
    return json.loads(gzip.decompress((HERE / "storymaker.json.gz").read_bytes()))


def main():
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [a for a in sys.argv[1:] if not a.endswith(".py")]
    data = read()
    if "--list" in wanted:
        taken = {piece.source or name for name, piece in PIECES.items()}
        for key, piece in data["pieces"].items():
            print(f"{'*' if key in taken else ' '} {key:32}{piece['category']}")
        return
    unknown = set(wanted) - set(PIECES)
    if unknown:
        sys.exit(f"There is no {', '.join(sorted(unknown))}. There are: {', '.join(PIECES)}")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.preferences.addon_enable(module="io_scene_fbx")
    shapes, palette = Shapes(data["shapes"]), Palette()
    for name in PIECES:
        model = build(name, data, shapes, palette)  # all of them, for the palette
        if not wanted or name in wanted:
            save(model)
            size = model.dimensions
            print(f"{name}: {len(model.data.polygons)} triangles, {size.x:.2f} x {size.y:.2f} x {size.z:.2f} m, {', '.join(m.name for m in model.data.materials)}")
        bpy.data.objects.remove(model)
    palette.save(ASSETS / "Textures")
    print(f"{len(palette.cells)} colours in the palette")


if __name__ == "__main__":
    main()
