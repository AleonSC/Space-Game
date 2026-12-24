"""Shapes to build models from, in metres. Z is up and the front faces -Y, which becomes +Z in Unity."""
import math
from contextlib import contextmanager

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

GOLDEN = 137.508  # turning by this many degrees each time spreads things evenly


def matrix(at=(0, 0, 0), turn=(0, 0, 0), scale=1.0):
    """Turns are in degrees, first around X, then Y, then Z."""
    return Matrix.LocRotScale(Vector(at), Euler([math.radians(a) for a in turn]), Vector((scale,) * 3))


def polar(angle, radius, z=0.0):
    """Degrees, counter-clockwise from +X when seen from above."""
    return Vector((math.cos(math.radians(angle)) * radius, math.sin(math.radians(angle)) * radius, z))


def smooth(points, steps=6, closed=False):
    """A flowing line through the points."""
    points = [Vector(p) for p in points]
    count = len(points)

    def at(i):
        return points[i % count] if closed else points[max(0, min(count - 1, i))]

    line = []
    for i in range(count if closed else count - 1):
        a, b, c, d = at(i - 1), at(i), at(i + 1), at(i + 2)
        for step in range(steps):
            t = step / steps
            line.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return line if closed else line + [points[-1]]


def ring(radius, count=32, start=0.0):
    return [polar(start + i * 360 / count, radius) for i in range(count)]


def rounded(width, height, radius, steps=4):
    """The outline of a rectangle with round corners."""
    line = []
    for i, (x, y) in enumerate([(1, 1), (-1, 1), (-1, -1), (1, -1)]):
        corner = Vector((x * (width / 2 - radius), y * (height / 2 - radius), 0))
        line += [corner + polar(i * 90 + 90 * step / steps, radius) for step in range(steps + 1)]
    return [(p.x, p.y) for p in line]


class Model:
    """
    Collects shapes into one mesh. Materials are the names of the files in Generated/Materials of the game.
    Texture coordinates are in metres, like those of the MeshBuilder in Unity.
    """

    def __init__(self, name):
        self.name = name
        self.materials = []
        self.mesh = bmesh.new()
        self.space = Matrix.Identity(4)

    @contextmanager
    def placed(self, at=(0, 0, 0), turn=(0, 0, 0), scale=1.0):
        """Everything added inside is moved along."""
        saved = self.space
        self.space = saved @ matrix(at, turn, scale)
        yield
        self.space = saved

    # ---------------------------------------------------------------- Shapes

    def box(self, material, at, size, bevel=0.006, turn=(0, 0, 0), steps=1):
        piece = bmesh.new()
        bmesh.ops.create_cube(piece, size=1.0)
        for vertex in piece.verts:
            vertex.co = Vector(a * b for a, b in zip(vertex.co, size))
        self._bevel(piece, piece.edges[:], min(bevel, min(size) * 0.45), steps)
        self._add(material, piece, matrix(at, turn), 60)

    def prism(self, material, outline, depth, at=(0, 0, 0), turn=(0, 0, 0), bevel=0.0, steps=1, sharp=40):
        """An outline (x, z) as seen from the front, with some thickness."""
        piece = bmesh.new()
        front = piece.faces.new([piece.verts.new((x, -depth / 2, z)) for x, z in outline])
        back = bmesh.ops.extrude_face_region(piece, geom=[front])["geom"]
        for item in back:
            if isinstance(item, bmesh.types.BMVert):
                item.co.y += depth
        if bevel > 0:
            rims = [e for e in piece.edges if abs(e.verts[0].co.y - e.verts[1].co.y) < 1e-6]
            self._bevel(piece, rims, bevel, steps)
            sharp = max(sharp, 60)
        self._add(material, piece, matrix(at, turn), sharp)

    def lathe(self, material, outline, sides=32, at=(0, 0, 0), turn=(0, 0, 0), sharp=40, ribs=None, closed=False):
        """
        Turns an outline (distance from the axis, height), from bottom to top, around the axis. Ribs change the distance
        by angle. Closed is for a ring: the end of the outline is joined to its start.
        """
        piece, rows = bmesh.new(), []
        for radius, z in outline:
            if radius < 1e-6:
                rows.append([piece.verts.new((0, 0, z))])
            else:
                angles = [i * 360 / sides for i in range(sides)]
                rows.append([piece.verts.new(polar(a, radius * (ribs(a) if ribs else 1), z)) for a in angles])
        self._skin(piece, rows, closed)
        self._add(material, piece, matrix(at, turn), max(sharp, 360 / sides + 5))

    def rod(self, material, start, end, radius, end_radius=None, sides=12):
        """A straight bar or cone between two points."""
        self.tube(material, [start, end], [radius, radius if end_radius is None else end_radius], sides)

    def tube(self, material, line, radius, sides=8, closed=False):
        """Follows a line. The radius can be a list with one for each point."""
        line = [Vector(p) for p in line]
        count = len(line)
        radii = radius if isinstance(radius, (list, tuple)) else [radius] * count
        ways = []
        for i in range(count):
            before = line[i - 1] if closed or i > 0 else line[i]
            after = line[(i + 1) % count] if closed or i < count - 1 else line[i]
            ways.append((after - before).normalized())
        side = ways[0].orthogonal().normalized()
        frames = []
        for i, way in enumerate(ways):
            if i > 0:
                side = ways[i - 1].rotation_difference(way) @ side
            side = (side - way * side.dot(way)).normalized()
            frames.append((side, way.cross(side)))
        twist = 0.0
        if closed:
            # Back at the start it has to line up again
            last = ways[-1].rotation_difference(ways[0]) @ frames[-1][0]
            twist = math.atan2(last.dot(frames[0][1]), last.dot(frames[0][0]))
        piece, rows = bmesh.new(), []
        for i, (point, (u, v)) in enumerate(zip(line, frames)):
            row = []
            for j in range(sides):
                angle = j * math.tau / sides - twist * i / count
                row.append(piece.verts.new(point + (u * math.cos(angle) + v * math.sin(angle)) * radii[i]))
            rows.append(row)
        self._skin(piece, rows, closed)
        self._add(material, piece, matrix(), 360 / sides + 15)

    def torus(self, material, at, radius, thickness, turn=(0, 0, 0), sides=32, around=8):
        with self.placed(at, turn):
            self.tube(material, ring(radius, sides), thickness, around, True)

    def ball(self, material, at, size, sides=24, turn=(0, 0, 0), shape=None, globe=False):
        """
        The size is a radius, or one for each axis. The shape can move the points of a ball with radius 1.
        For a globe, the texture is a map of the world.
        """
        size = Vector((size,) * 3 if isinstance(size, (int, float)) else size)
        piece, rows, half = bmesh.new(), [], sides // 2
        for i in range(half + 1):
            height, radius = -math.cos(math.pi * i / half), math.sin(math.pi * i / half)
            points = [Vector((0, 0, height))] if i in (0, half) else [polar(j * 360 / sides, radius, height) for j in range(sides)]
            if shape:
                points = [shape(p) for p in points]
            rows.append([piece.verts.new(a * b for a, b in zip(p, size)) for p in points])
        self._skin(piece, rows)
        self._add(material, piece, matrix(at, turn), 180, globe)

    def blob(self, material, at, size, detail=3, turn=(0, 0, 0), shape=None, sharp=180):
        """Like a ball, but with its points spread evenly, for rough shapes."""
        size = Vector((size,) * 3 if isinstance(size, (int, float)) else size)
        piece = bmesh.new()
        bmesh.ops.create_icosphere(piece, subdivisions=detail, radius=1.0)
        for vertex in piece.verts:
            moved = shape(vertex.co.copy()) if shape else vertex.co
            vertex.co = Vector(a * b for a, b in zip(moved, size))
        self._add(material, piece, matrix(at, turn), sharp)

    def leaf(self, material, at, heading, lean, length, width, bend=30, fold=0.25, steps=4, teeth=0.0):
        """
        A leaf that starts at a point, leans over by some degrees from upright, and bends further along the way.
        Teeth make the edge jagged, like a branch of a fir.
        """
        rows, point, place = [], Vector((0, 0, 0)), matrix(at, (0, 0, heading))
        for i in range(steps + 1):
            along = i / steps
            tilt = math.radians(lean + bend * along)
            way, up = Vector((math.sin(tilt), 0, math.cos(tilt))), Vector((-math.cos(tilt), 0, math.sin(tilt)))
            wide = width / 2 * max(0.04, math.sin(math.pi * min(1, 0.12 + along * 0.88) ** 0.8))
            if teeth:
                wide = width / 2 * (1 - along * 0.92) * (1 if i % 2 else 1 - teeth)
            side = Vector((0, wide, 0)) + up * wide * fold
            rows.append([place @ (point - side + up * wide * fold * 2), place @ point, place @ (point + side)])
            point = point + way * (length / steps)
        self.sheet(material, rows)

    def facet(self, material, points, facing):
        """One flat side of something that is closed by other ones."""
        piece = bmesh.new()
        face = piece.faces.new([piece.verts.new(p) for p in points])
        face.normal_update()
        if face.normal.dot(Vector(facing)) < 0:
            face.normal_flip()
        self._add(material, piece, matrix(), 0, closed=False)

    def dome(self, material, rows, tip):
        """Rings of points that get smaller towards a tip."""
        piece = bmesh.new()
        self._skin(piece, [[piece.verts.new(p) for p in row] for row in rows] + [[piece.verts.new(tip)]])
        self._add(material, piece, matrix(), 60)

    def text(self, material, words, height, at=(0, 0, 0), turn=(0, 0, 0), depth=0.004):
        """Upright letters around a point, facing the front."""
        curve = bpy.data.curves.new("Text", "FONT")
        curve.body, curve.size, curve.extrude, curve.resolution_u = words, height, depth / 2, 2
        curve.align_x, curve.align_y = "CENTER", "CENTER"
        holder = bpy.data.objects.new("Text", curve)
        bpy.context.scene.collection.objects.link(holder)
        piece = bmesh.new()
        piece.from_mesh(holder.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh())
        bpy.data.objects.remove(holder)
        bpy.data.curves.remove(curve)
        bmesh.ops.remove_doubles(piece, verts=piece.verts[:], dist=1e-5)
        self._add(material, piece, matrix(at, turn) @ matrix(turn=(90, 0, 0)), 30)

    # ---------------------------------------------------------------- Putting it together

    @staticmethod
    def _bevel(piece, edges, size, steps):
        if size > 0:
            bmesh.ops.bevel(piece, geom=edges, offset=size, offset_type="OFFSET", segments=steps, profile=0.5, affect="EDGES", clamp_overlap=True)

    @staticmethod
    def _skin(piece, rows, closed=False):
        """Faces between rows of points. A row of one point is a tip. Open ends are closed."""
        for a, b in zip(rows, rows[1:] + rows[:1] if closed else rows[1:]):
            count = max(len(a), len(b))
            for i in range(count):
                j = (i + 1) % count
                corners = [a[i % len(a)], a[j % len(a)], b[j % len(b)], b[i % len(b)]]
                piece.faces.new(list(dict.fromkeys(corners)))
        if not closed:
            for end in (rows[0], rows[-1]):
                if len(end) > 2:
                    piece.faces.new(end)

    def sheet(self, material, rows):
        """Rows of points. It is thin, so it needs a front and a back."""
        for back in (False, True):
            piece = bmesh.new()
            grid = [[piece.verts.new(p) for p in row] for row in rows]
            for a, b in zip(grid, grid[1:]):
                for i in range(len(a) - 1):
                    corners = [a[i], a[i + 1], b[i + 1], b[i]]
                    piece.faces.new(corners[::-1] if back else corners)
            self._add(material, piece, matrix(), 180, closed=False)

    def _add(self, material, piece, place, sharp, globe=False, closed=True):
        if closed:
            bmesh.ops.recalc_face_normals(piece, faces=piece.faces[:])
        self._map(piece, globe)
        if material not in self.materials:
            self.materials.append(material)
        for face in piece.faces:
            face.smooth = True
            face.material_index = self.materials.index(material)
        for edge in piece.edges:
            edge.smooth = len(edge.link_faces) == 2 and edge.calc_face_angle(math.pi) <= math.radians(sharp)
        bmesh.ops.transform(piece, matrix=self.space @ place, verts=piece.verts[:])
        mesh = bpy.data.meshes.new("Piece")
        piece.to_mesh(mesh)
        piece.free()
        self.mesh.from_mesh(mesh)
        bpy.data.meshes.remove(mesh)

    @staticmethod
    def _map(piece, globe):
        layer = piece.loops.layers.uv.new("UVMap")
        piece.normal_update()
        size = [max(v.co[i] for v in piece.verts) - min(v.co[i] for v in piece.verts) for i in range(3)]
        for face in piece.faces:
            if globe:
                spots = [(math.atan2(c.vert.co.y, c.vert.co.x) / math.tau + 0.5, c.vert.co.normalized().z) for c in face.loops]
                wraps = max(u for u, _ in spots) - min(u for u, _ in spots) > 0.5
                for corner, (u, z) in zip(face.loops, spots):
                    corner[layer].uv = (u + 1 if wraps and u < 0.5 else u, math.asin(max(-1, min(1, z))) / math.pi + 0.5)
                continue
            # Flat from the side it faces most. The grain of wood goes along the longest side.
            facing = max(range(3), key=lambda i: abs(face.normal[i]))
            u, v = sorted((i for i in range(3) if i != facing), key=lambda i: -size[i])
            for corner in face.loops:
                corner[layer].uv = (corner.vert.co[u], corner.vert.co[v])

    def finish(self):
        """The finished object, in the open scene."""
        bmesh.ops.triangulate(self.mesh, faces=self.mesh.faces[:])
        mesh = bpy.data.meshes.new(self.name)
        self.mesh.to_mesh(mesh)
        self.mesh.free()
        for name in self.materials:
            mesh.materials.append(bpy.data.materials.get(name) or bpy.data.materials.new(name))
        model = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(model)

        # Large faces look flat and their edges round
        bpy.context.view_layer.objects.active = model
        normals = model.modifiers.new("Normals", "WEIGHTED_NORMAL")
        normals.keep_sharp = True
        bpy.ops.object.modifier_apply(modifier=normals.name)
        return model
