"""Small modeling kit for Boomerogue, used by build.py inside Blender.

Every piece is a mesh colored through a shared palette texture: one swatch per color,
with a soft vertical gradient, so the whole mod needs a single texture.

Conventions: 1 Blender unit = 1 game unit, Z is up, models look towards -Y.
A player's character is about 3 units tall.
"""
import json
import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.normpath(os.path.join(HERE, "..", "assets"))

# Name: (light, dark), as sRGB hex.
PALETTE = {
    "mold": ("8FD98B", "3F9E78"), "mold2": ("C9F2A5", "7CCB7F"), "moldking": ("B58BE0", "6646A8"),
    "moldking2": ("DDB8F5", "9A6FD0"), "ink": ("2E2A38", "201C2A"), "white": ("FFFFFF", "E6E4F2"),
    "fang": ("FFFDF2", "EADFC8"), "tongue": ("FF8C9A", "D9536F"), "fly": ("5F6FA8", "39406F"),
    "flyeye": ("FF6B5E", "C42F45"), "wing": ("E4F6FF", "A9D6F0"), "flybelly": ("F4C95D", "D99A36"),
    "cap": ("F26B5E", "B83252"), "capspot": ("FFF3DC", "F0D3B0"), "stem": ("FFEBCB", "E0B88E"),
    "shell": ("F2933C", "B9502F"), "shell2": ("FFC163", "E08A3A"), "bug": ("5A4254", "35263B"),
    "horn": ("FFE3A8", "D9A860"), "teapot": ("6FC3D6", "35799E"), "teapot2": ("F7F1E3", "D6C9B4"),
    "gold": ("FFD95A", "E8992A"), "goldlight": ("FFF0A0", "FFD45A"), "heart": ("FF6F7D", "CF2E56"),
    "heartlight": ("FFC2C6", "FF98A4"), "wood": ("C98A5A", "8B5140"), "wood2": ("E2AB74", "B4744F"),
    "wooddark": ("83503F", "5C3636"), "awning": ("F0595B", "BD3350"), "cloth": ("FFF6E6", "EBD9C2"),
    "jar": ("A7DDD8", "5FA9B8"), "cork": ("D8A873", "A97650"), "cookie": ("D99A5B", "A9683E"),
    "spore": ("F08CC8", "B0468F"), "sporelight": ("FFD3EE", "F5A3D6"), "box": ("8C6BE8", "5A3FB5"),
    "ribbon": ("FFD95A", "F0A93A"), "leaf": ("8ED36B", "4E9A53"), "stone": ("A9A5E0", "6E6BB0"),
    "cheek": ("FFA9A0", "F28A86"), "hair": ("6B4A3A", "46302B"), "paper": ("FFF4DC", "E8D3AE"),
    "icing": ("F9B9CC", "E58AAA"), "icing2": ("FFD6E1", "F3B1C6"), "biscuit": ("E8B673", "A8693C"),
    "biscuit2": ("F3CF94", "C98F56"), "choco": ("8A5442", "4F2C28"), "choco2": ("B0745A", "774436"),
    "mint": ("BFF2DA", "6CC7A6"), "candyred": ("FF6B7F", "CF3560"), "candyblue": ("7CC9F5", "3C7FC9"),
    "lime": ("C6EC6E", "7DB33F"), "lilac": ("CFB4F7", "8E6CD0"), "sugar": ("FFFFFF", "F3DFEA"),
    "silver": ("F1F1FA", "B4B2CF"), "felt": ("5FC08A", "2F8465"), "token": ("B98CF5", "6C43C4"),
    "foam": ("E2FBFF", "C4F0FA"), "glass": ("D8F4FF", "9FD3F0"), "night": ("5C5FB0", "33356F"),
    "sun": ("FFF3B0", "FFC94D"), "orange": ("FFB35C", "E57A2E"),
}
NAMES = list(PALETTE)
COLUMNS = 8
ROWS = math.ceil(len(NAMES) / COLUMNS)
CELL = 16


def _rgb(code):
    return tuple(int(code[i:i + 2], 16) / 255 for i in (0, 2, 4))


def palette_image():
    """Draws the palette texture and saves it among the assets."""
    width, height = COLUMNS * CELL, ROWS * CELL
    pixels = [0.0] * (width * height * 4)
    for index, name in enumerate(NAMES):
        light, dark = (_rgb(c) for c in PALETTE[name])
        left, bottom = index % COLUMNS * CELL, index // COLUMNS * CELL
        for y in range(CELL):
            t = min(1, max(0, (y - 2) / (CELL - 5)))
            color = [d + (l - d) * t for l, d in zip(light, dark)]
            for x in range(CELL):
                at = ((bottom + y) * width + left + x) * 4
                pixels[at:at + 4] = (*color, 1.0)
    image = bpy.data.images.new("palette", width, height)
    image.pixels = pixels
    image.filepath_raw = os.path.join(ASSETS, "palette.png")
    image.file_format = "PNG"
    image.save()
    return image


def material(image):
    """The palette as a material, only for Blender's own renders."""
    mat = bpy.data.materials.new("palette")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    shader = nodes["Principled BSDF"]
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = image
    links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    links.new(texture.outputs["Color"], shader.inputs["Emission Color"])
    shader.inputs["Emission Strength"].default_value = 0.22
    shader.inputs["Roughness"].default_value = 0.62
    return mat


class Part:
    """A piece that moves on its own in the game. Its origin is the pivot."""

    def __init__(self, pivot=(0, 0, 0)):
        self.pivot = Vector(pivot)
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")

    def _add(self, build, color, smooth=True, matrix=None, gradient=True):
        before = set(self.bm.faces)
        made = build(self.bm)
        verts = list({v for v in made})
        if matrix is not None:
            bmesh.ops.transform(self.bm, matrix=matrix, verts=verts)
        faces = [f for f in self.bm.faces if f not in before]
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        low = min(v.co.z for v in verts)
        span = max(max(v.co.z for v in verts) - low, 1e-4)
        index = NAMES.index(color)
        for face in faces:
            face.smooth = smooth
            for loop in face.loops:
                t = (loop.vert.co.z - low) / span if gradient else 0.8
                loop[self.uv].uv = ((index % COLUMNS + 0.5) / COLUMNS, (index // COLUMNS + 0.12 + 0.76 * t) / ROWS)
        return self

    @staticmethod
    def _place(at, scale=(1, 1, 1), turn=(0, 0, 0)):
        from mathutils import Euler
        euler = Euler([math.radians(a) for a in turn])
        return Matrix.Translation(at) @ euler.to_matrix().to_4x4() @ Matrix.Diagonal((*scale, 1))

    def ball(self, at, size, color, turn=(0, 0, 0), segments=18, rings=12, **k):
        size = (size, size, size) if isinstance(size, (int, float)) else size
        return self._add(lambda bm: bmesh.ops.create_uvsphere(bm, u_segments=segments, v_segments=rings, radius=1)["verts"],
                         color, matrix=self._place(at, size, turn), **k)

    def cone(self, at, r1, r2, height, color, turn=(0, 0, 0), segments=16, **k):
        return self._add(lambda bm: bmesh.ops.create_cone(bm, cap_ends=True, segments=segments, radius1=r1,
                                                          radius2=r2, depth=height)["verts"],
                         color, matrix=self._place(at, turn=turn), **k)

    def box(self, at, size, color, turn=(0, 0, 0), bevel=0.08, **k):
        def build(bm):
            verts = bmesh.ops.create_cube(bm, size=1)["verts"]
            bmesh.ops.scale(bm, vec=size, verts=verts)
            if bevel:
                edges = {e for v in verts for e in v.link_edges}
                return bmesh.ops.bevel(bm, geom=list(edges), offset=bevel, segments=2, affect="EDGES", profile=0.6)["verts"]
            return verts
        before = set(self.bm.verts)

        def whole(bm):
            build(bm)
            return [v for v in bm.verts if v not in before]
        return self._add(whole, color, smooth=k.pop("smooth", False), matrix=self._place(at, turn=turn), **k)

    def lathe(self, profile, color, at=(0, 0, 0), turn=(0, 0, 0), scale=(1, 1, 1), segments=24, wave=None, **k):
        """Revolves (radius, height) points around Z. wave(angle, height) scales the radius."""
        def build(bm):
            rings = []
            for radius, z in profile:
                if radius < 1e-5:
                    rings.append([bm.verts.new((0, 0, z))])
                    continue
                ring = []
                for i in range(segments):
                    a = 2 * math.pi * i / segments
                    r = radius * (wave(a, z) if wave else 1)
                    ring.append(bm.verts.new((r * math.cos(a), r * math.sin(a), z)))
                rings.append(ring)
            for low, high in zip(rings, rings[1:]):
                for i in range(segments):
                    j = (i + 1) % segments
                    quad = [low[i % len(low)], low[j % len(low)], high[j % len(high)], high[i % len(high)]]
                    corner = list(dict.fromkeys(quad))
                    if len(corner) > 2:
                        bm.faces.new(corner)
            return [v for ring in rings for v in ring]
        return self._add(build, color, matrix=self._place(at, scale, turn), **k)

    def tube(self, points, radius, color, segments=10, **k):
        """A pipe through some points; radius can be a list, one value per point."""
        pts = [Vector(p) for p in points]
        radii = radius if isinstance(radius, (list, tuple)) else [radius] * len(pts)

        def build(bm):
            rings, up = [], Vector((0.13, 0.31, 0.94)).normalized()
            for i, p in enumerate(pts):
                along = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
                side = along.cross(up).normalized()
                other = side.cross(along)
                rings.append([bm.verts.new(p + (side * math.cos(a) + other * math.sin(a)) * radii[i])
                              for a in (2 * math.pi * s / segments for s in range(segments))])
            for low, high in zip(rings, rings[1:]):
                for s in range(segments):
                    t = (s + 1) % segments
                    bm.faces.new((low[s], low[t], high[t], high[s]))
            bm.faces.new(rings[0])
            bm.faces.new(rings[-1])
            return [v for ring in rings for v in ring]
        return self._add(build, color, **k)

    def outline(self, points, depth, color, at=(0, 0, 0), turn=(0, 0, 0), bevel=0.06, scale=(1, 1, 1), **k):
        """Extrudes a flat shape given in X/Z, with rounded edges, thick along Y."""
        before = set(self.bm.verts)

        def build(bm):
            front = [bm.verts.new((x, -depth / 2, z)) for x, z in points]
            back = [bm.verts.new((x, depth / 2, z)) for x, z in points]
            a, b = bm.faces.new(front), bm.faces.new(list(reversed(back)))
            for i in range(len(points)):
                j = (i + 1) % len(points)
                bm.faces.new((front[j], front[i], back[i], back[j]))
            if bevel:
                edges = list(a.edges) + list(b.edges)
                bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=3, affect="EDGES", profile=0.6)
            return [v for v in bm.verts if v not in before]
        return self._add(build, color, matrix=self._place(at, scale, turn), **k)

    def puff(self, points, depth, color, at=(0, 0, 0), rings=7, **k):
        """Inflates a flat shape given in X/Z around its own middle, like a cushion."""
        def build(bm):
            verts = []
            for side in (-1, 1):
                previous = None
                for r in range(rings + 1):
                    s = math.cos(math.pi / 2 * r / rings)
                    y = side * depth / 2 * math.sin(math.pi / 2 * r / rings)
                    ring = [bm.verts.new((0, y, 0))] if r == rings else [bm.verts.new((x * s, y, z * s)) for x, z in points]
                    verts += ring
                    for i in range(len(points)) if previous else ():
                        j = (i + 1) % len(points)
                        quad = dict.fromkeys((previous[i], previous[j], ring[j % len(ring)], ring[i % len(ring)]))
                        bm.faces.new(list(quad))
                    previous = ring
            bmesh.ops.remove_doubles(bm, verts=verts, dist=1e-5)
            return [v for v in verts if v.is_valid]
        return self._add(build, color, matrix=self._place(at), **k)

    def eyes(self, x, y, z, size, tilt=0, look=-90, brow=None):
        """The game's faces: two glossy dark ovals with a sparkle. They follow the surface around (0, 0)."""
        for side in (-1, 1):
            self.ball((side * x, y, z), (size * 0.72, size * 0.4, size), "ink", segments=14, rings=10)
            self.ball((side * x + size * 0.2, y - size * 0.34, z + size * 0.4), size * 0.26, "white", segments=8, rings=6)
            if brow:
                self.box((side * (x + size * 0.05), y - size * 0.12, z + size * 1.15), (size * 1.7, size * 0.4, size * 0.42),
                         brow, turn=(0, side * -tilt, 0), bevel=size * 0.12, smooth=True)
        return self

    def spikes(self, center, size, count, length, radius, color, skip=None):
        """Little tufts spread evenly over an ellipsoid."""
        center, size = Vector(center), Vector(size)
        for i in range(count):
            z = 1 - 2 * (i + 0.5) / count
            a = i * math.pi * (3 - math.sqrt(5))
            r = math.sqrt(1 - z * z)
            n = Vector((r * math.cos(a), r * math.sin(a), z))
            if skip and skip(n):
                continue
            p = center + Vector((n.x * size.x, n.y * size.y, n.z * size.z))
            turn = n.to_track_quat("Z", "Y").to_euler()
            self.cone(p + n * length * 0.3, radius, radius * 0.18, length, color,
                      turn=[math.degrees(v) for v in turn], segments=7, gradient=False)
        return self


    def island(self, points, top, side, drip, deep=5.0):
        """A piece of land: flat in z = 0, with icing that drips over steep sides. Points go around counterclockwise."""
        self._add(lambda bm: self._skin(bm, points, [(-0.9, 0), (-0.35, -0.05), (0, -0.28), (0.12, lambda i: -0.6 - drip(i)),
                                                     (-0.05, lambda i: -0.8 - drip(i))], True), top, gradient=False)
        self._add(lambda bm: self._skin(bm, points, [(-0.1, -0.5), (0, -1.0), (-0.12, -1.9), (-0.5, -deep)], False), side)
        return self

    def band(self, points, inner, outer, z, color):
        """A flat strip that follows an outline, like foam around an island."""
        return self._add(lambda bm: self._skin(bm, points, [(inner, z), (outer, z)], False), color, gradient=False)

    @staticmethod
    def _skin(bm, points, rows, close):
        """Joins copies of an outline, each one (distance outwards, height); both can depend on the point's index."""
        count = len(points)
        flat = [Vector(p) for p in points]
        rings = []
        for out, z in rows:
            ring = []
            for i in range(count):
                along = (flat[(i + 1) % count] - flat[i - 1]).normalized()
                at = flat[i] + Vector((along.y, -along.x)) * (out(i) if callable(out) else out)
                ring.append(bm.verts.new((at.x, at.y, z(i) if callable(z) else z)))
            rings.append(ring)
        for high, low in zip(rings, rings[1:]):
            for i in range(count):
                j = (i + 1) % count
                bm.faces.new((high[i], low[i], low[j], high[j]))
        if close:
            bm.faces.new(rings[0])
        return [v for ring in rings for v in ring]


def finish(models, mat, skip=()):
    """Turns the parts into objects, exports one OBJ per part and the pivots to rig.json. The models to skip are only for icons."""
    rig, shown = {}, {}
    folder = os.path.join(ASSETS, "models")
    os.makedirs(folder, exist_ok=True)
    for old in os.listdir(folder):
        os.remove(os.path.join(folder, old))
    for model, parts in models.items():
        if model not in skip:
            rig[model] = {}
        collection = bpy.data.collections.new(model)
        bpy.context.scene.collection.children.link(collection)
        shown[model] = []
        for name, part in parts.items():
            mesh = bpy.data.meshes.new(model + "_" + name)
            bmesh.ops.translate(part.bm, verts=part.bm.verts, vec=-part.pivot)
            part.bm.to_mesh(mesh)
            part.bm.free()
            mesh.materials.append(mat)
            obj = bpy.data.objects.new(mesh.name, mesh)
            collection.objects.link(obj)
            shown[model].append(obj)
            if model in skip:
                obj.location = part.pivot
                continue
            bpy.ops.object.select_all(action="DESELECT")
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            bpy.ops.wm.obj_export(filepath=os.path.join(folder, mesh.name + ".obj"), export_selected_objects=True,
                                  apply_modifiers=True, export_triangulated_mesh=True, export_normals=True, export_uv=True,
                                  export_materials=False, forward_axis="NEGATIVE_Z", up_axis="Y")
            obj.location = part.pivot
            # Blender (x, y, z) is (-x, z, -y) in the game, see Smile's ObjMesh.
            rig[model][name] = [round(v, 4) for v in (-part.pivot.x, part.pivot.z, -part.pivot.y)]
    with open(os.path.join(ASSETS, "rig.json"), "w", encoding="utf-8", newline="\n") as file:
        json.dump(rig, file, indent=1)
        file.write("\n")
    return shown
