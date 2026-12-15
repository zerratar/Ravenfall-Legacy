# The Starfall Court's silver trees and flower beds (tower floor 7), modelled here from nothing (no pack's mesh or
# texture in them, so they may be in the repo):
#   Silver_Tree_A/B/C  an elven tree 7 to 8 m tall: a bent pale trunk that forks, pads of big folded silver leaves
#   Silver_Tree_Small  the same 4.5 m tall, for inside the places (the game's camera looks over it)
#   Silver_Giant       the Bough Bridges' tree: origin at the platforms' height, its trunk 75 m down into the mist
#   Star_Flowers_A/B   a low bed of dark leaves with white star flowers, 2.6 m
# each with two levels of detail, coloured from one little palette (Silver_Palette.png, drawn here too).
# blender --background --python tools/tower/blender/elven_trees.py -- <project root>
import bpy, math, os, random, sys
from mathutils import Vector, Quaternion

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = argv[0] if argv else os.getcwd()
OUT = os.path.join(ROOT, "Assets", "World", "Tower", "ElvenTrees")

# the palette: 8 swatches in a row
PAL = [(0.50, 0.47, 0.56), (0.66, 0.63, 0.72), (0.52, 0.54, 0.78), (0.68, 0.72, 0.93), (0.82, 0.86, 1.00), (0.95, 0.97, 1.00),
       (0.10, 0.22, 0.20), (0.16, 0.34, 0.27), (1.00, 1.00, 1.00), (1.00, 0.86, 0.45)]
BARK_D, BARK, LEAF_D, LEAF_M, LEAF_L, LEAF_W, GREEN_D, GREEN, WHITE, GOLD = range(10)


def palette():
    n = len(PAL); px = 4
    img = bpy.data.images.new("Silver_Palette", n * px, px)
    data = []
    for _ in range(px):
        for c in PAL:
            data += [c[0], c[1], c[2], 1.0] * px
    img.pixels = data
    img.filepath_raw = os.path.join(OUT, "Silver_Palette.png"); img.file_format = "PNG"; img.save()


class Build:
    def __init__(self):
        self.v = []; self.f = []; self.c = []; self.n = []

    def tri(self, pts, normals, col):
        i = len(self.v)
        self.v += [tuple(p) for p in pts]; self.f.append((i, i + 1, i + 2)); self.c.append(col); self.n += [tuple(x.normalized()) for x in normals]

    def tube(self, path, radii, sides, col, ridge=0.0, ridges=5, twist=0.0):
        rings = []
        for k, p in enumerate(path):
            d = (path[min(k + 1, len(path) - 1)] - path[max(k - 1, 0)]).normalized()
            q = Vector((0, 0, 1)).rotation_difference(d)
            ring = []
            for s in range(sides):
                a = s * 2 * math.pi / sides
                r = radii[k] * (1 + ridge * math.cos(ridges * a + twist * k))
                ring.append(p + q @ Vector((math.cos(a) * r, math.sin(a) * r, 0)))
            rings.append(ring)
        for k in range(len(rings) - 1):
            for s in range(sides):
                a, b = rings[k][s], rings[k][(s + 1) % sides]; c, d = rings[k + 1][(s + 1) % sides], rings[k + 1][s]
                fn = (b - a).cross(d - a)
                if fn.length < 1e-9: fn = (c - b).cross(d - b)
                co = BARK_D if (col == BARK and (s + k) % 3 == 0) else col
                self.tri((a, b, c), (fn, fn, fn), co); self.tri((a, c, d), (fn, fn, fn), co)

    def blob(self, centre, rad, col, rng):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1)
        o = bpy.context.object
        vs = [Vector((p.co.x * rad.x, p.co.y * rad.y, p.co.z * rad.z)) * (0.9 + rng.random() * 0.2) for p in o.data.vertices]
        for p in o.data.polygons:
            a, b, c = (vs[i] + centre for i in p.vertices)
            fn = (b - a).cross(c - a); self.tri((a, b, c), (fn, fn, fn), col)
        bpy.data.objects.remove(o, do_unlink=True)

    # a leaf folded along its rib: base, left, tip, right
    def leaf(self, at, out, droop, size, col, centre, rng):
        side = out.cross(Vector((0, 0, 1)))
        side = side.normalized() if side.length > 0.05 else Vector((1, 0, 0))
        along = (out * 0.75 + Vector((0, 0, -droop)) + side * rng.uniform(-0.6, 0.6)).normalized()
        across = along.cross(out)
        across = across.normalized() if across.length > 0.05 else side
        lift = across.cross(along).normalized()
        if lift.dot(out) < 0: lift = -lift
        b = at; t = at + along * size; w = size * 0.33
        l = at + along * size * 0.42 + across * w - lift * size * 0.12; r = at + along * size * 0.42 - across * w - lift * size * 0.12
        m = at + along * size * 0.45 + lift * size * 0.04
        soft = (at - centre).normalized()
        for pts, s in (((b, l, m), 1), ((l, t, m), 1), ((b, m, r), -1), ((m, t, r), -1)):
            fn = (lift + across * 0.45 * s).normalized()
            n = (soft * 0.55 + fn * 0.6 + Vector((0, 0, 0.15))).normalized()
            self.tri(pts, (n, n, n), col)

    # a pad of leaves: a flat dome, darker inside and under
    def pad(self, centre, rad, count, size, rng):
        self.blob(centre - Vector((0, 0, rad.z * 0.12)), rad * 0.74, LEAF_D, rng)
        for k in range(count):
            # even over the dome (a sunflower), fewer under it
            y = 1 - (k + 0.5) / count * 1.45
            a = k * 2.39996 + rng.random() * 0.3; r = math.sqrt(max(0.0, 1 - y * y))
            d = Vector((math.cos(a) * r, math.sin(a) * r, y))
            at = centre + Vector((d.x * rad.x, d.y * rad.y, d.z * rad.z)) * rng.uniform(0.72, 0.94)
            q = rng.random()
            col = LEAF_M if y < 0.05 else LEAF_W if y > 0.5 and q < 0.45 else LEAF_L if q < 0.72 else LEAF_M
            self.leaf(at, d.normalized(), 0.45 + rng.random() * 0.35, size * rng.uniform(0.8, 1.2), col, centre - Vector((0, 0, rad.z * 0.6)), rng)

    def make(self, name):
        me = bpy.data.meshes.new(name); me.from_pydata(self.v, [], self.f)
        uv = me.uv_layers.new(name="UVMap"); n = len(PAL)
        for fi, c in enumerate(self.c):
            for li in me.polygons[fi].loop_indices: uv.data[li].uv = ((c + 0.5) / n, 0.5)
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        me.normals_split_custom_set([self.n[l.vertex_index] for l in me.loops])
        m = bpy.data.materials.get("Silver_Tree") or bpy.data.materials.new("Silver_Tree")
        me.materials.append(m)
        o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
        return o


def bent(a, b, sag, rng, n=5):
    side = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)) * (b - a).length * 0.10
    return [a.lerp(b, k / (n - 1)) + (side + Vector((0, 0, sag))) * math.sin(math.pi * k / (n - 1)) for k in range(n)]


def tree(name, seed, height, spread, trunk, pads, leaf, count, lod):
    rng = random.Random(seed); b = Build()
    fork = Vector((rng.uniform(-0.35, 0.35), rng.uniform(-0.35, 0.35), 0)) * trunk * 4 + Vector((0, 0, height * 0.36))
    sides = 7 if lod == 0 else 5
    path = bent(Vector((0, 0, -0.5)), fork, 0, rng, 6 if lod == 0 else 4)
    radii = [trunk * (1.9 if k == 0 else 1.25 - 0.45 * k / (len(path) - 1)) for k in range(len(path))]
    b.tube(path, radii, sides, BARK, 0.10, 3, 0.4)
    leafrng = random.Random(seed + 5)
    for k in range(pads):
        top = k == pads - 1
        a = k * 2 * math.pi / (pads - 1) + rng.uniform(-0.25, 0.25)
        r = 0 if top else spread * rng.uniform(0.58, 0.72)
        z = height * (0.88 if top else rng.uniform(0.60, 0.74))
        rad = Vector((1, 1, 0)) * spread * (0.50 if top else rng.uniform(0.42, 0.52)); rad.z = height * rng.uniform(0.12, 0.15)
        c = Vector((math.cos(a) * r, math.sin(a) * r, z))
        br = bent(fork - Vector((0, 0, trunk * 0.4)), c - Vector((0, 0, rad.z * 0.2)), -height * 0.05 if not top else 0, rng, 5 if lod == 0 else 3)
        b.tube(br, [trunk * (0.62 - 0.42 * j / (len(br) - 1)) for j in range(len(br))], 5 if lod == 0 else 4, BARK)
        b.pad(c, rad, count if lod == 0 else int(count * 0.42), leaf if lod == 0 else leaf * 1.5, leafrng)
    return b.make(name)


def giant(name, seed, lod):
    rng = random.Random(seed); b = Build()
    sides = 20 if lod == 0 else 12
    zs = [-75, -45, -20, -6, 0, 5, 12, 20, 29, 37]; rs = [13.5, 11.5, 11.0, 11.6, 12.6, 11.2, 9.2, 7.8, 7.4, 8.0]
    path = [Vector((math.sin(z * 0.05) * 1.2, math.cos(z * 0.06) * 1.0 - 1.0, z)) for z in zs]
    b.tube(path, rs, sides, BARK, 0.11, 6, 0.35)
    # roots gripping the ring of stone
    for k in range(7):
        a = k * 2 * math.pi / 7 + 0.45; d = Vector((math.cos(a), math.sin(a), 0))
        if d.y < -0.9: continue   # the star is in the bark there
        b.tube([d * 7.5 + Vector((0, 0, 8)), d * 11.5 + Vector((0, 0, 3.4)), d * 14.2 + Vector((0, 0, 0.6)), d * 15.2 + Vector((0, 0, -5))], [2.6, 2.0, 1.3, 0.7], 6, BARK)
    fork = path[-1]; leafrng = random.Random(seed + 5)
    n = 8
    for k in range(n + 4):
        inner = k >= n
        a = (k * 2 * math.pi / n if not inner else (k - n) * math.pi / 2 + 0.4) + rng.uniform(-0.15, 0.15)
        r = 33 * rng.uniform(0.85, 1.1) if not inner else 12
        z = rng.uniform(50, 57) if not inner else rng.uniform(66, 72)
        rad = Vector((1, 1, 0)) * (rng.uniform(13, 16) if not inner else 14); rad.z = rng.uniform(6, 7.5)
        c = Vector((math.cos(a) * r, math.sin(a) * r, z))
        br = bent(fork - Vector((0, 0, 3)), c - Vector((0, 0, 2)), -3 if not inner else 0, rng, 6 if lod == 0 else 4)
        b.tube(br, [4.2 - 3.2 * j / (len(br) - 1) for j in range(len(br))], 8 if lod == 0 else 5, BARK, 0.08, 3, 0.5)
        if not inner and lod == 0:
            t = br[3]; tip = t + Vector((math.cos(a + 0.8), math.sin(a + 0.8), 0.55)) * 9
            b.tube(bent(t, tip, 0, rng, 4), [1.5, 1.1, 0.7, 0.3], 5, BARK)
            b.pad(tip + Vector((0, 0, 1)), Vector((6.5, 6.5, 3.4)), 70, 2.0, leafrng)
        b.pad(c, rad, 210 if lod == 0 else 80, 2.7 if lod == 0 else 4.2, leafrng)
    return b.make(name)


def flowers(name, seed, lod):
    rng = random.Random(seed); b = Build()
    for k in range(64 if lod == 0 else 24):
        a = k * 2.39996; r = math.sqrt((k + 0.5) / (64 if lod == 0 else 24)); size = rng.uniform(0.38, 0.6) * (1 if lod == 0 else 1.7)
        at = Vector((math.cos(a) * r * 1.2, math.sin(a) * r * 0.85, 0.08 + 0.34 * (1 - r * r) + rng.random() * 0.10))
        out = Vector((math.cos(a) * r, math.sin(a) * r, 0.9)).normalized()
        b.leaf(at, out, 0.15, size, GREEN if rng.random() < 0.5 else GREEN_D, Vector((0, 0, -1)), rng)
    for k in range(13 if lod == 0 else 7):
        a = k * 2.39996 + 1; r = math.sqrt((k + 0.5) / 13) * 0.95
        c = Vector((math.cos(a) * r * 1.2, math.sin(a) * r * 0.85, 0.62 - 0.25 * r * r + rng.random() * 0.12))
        tilt = Quaternion((math.cos(a + 1.57), math.sin(a + 1.57), 0), 0.5 * r); up = tilt @ Vector((0, 0, 1)); s = rng.uniform(0.17, 0.24)
        for p in range(5):
            pa = p * 2 * math.pi / 5 + k
            def P(ang, rr, h): return c + tilt @ Vector((math.cos(ang) * rr, math.sin(ang) * rr, h))
            b.tri((P(pa, s * 0.1, 0), P(pa - 0.42, s * 0.75, s * 0.2), P(pa, s * 1.25, s * 0.12)), (up, up, up), WHITE)
            b.tri((P(pa, s * 0.1, 0), P(pa, s * 1.25, s * 0.12), P(pa + 0.42, s * 0.75, s * 0.2)), (up, up, up), WHITE)
        if lod == 0:
            for p in range(3): b.tri((c + up * s * 0.35, P(p * 2.094, s * 0.28, s * 0.1), P(p * 2.094 + 2.094, s * 0.28, s * 0.1)), (up, up, up), GOLD)
    return b.make(name)


def export(name, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="OFF", add_leaf_bones=False, bake_anim=False, object_types={"MESH"})
    print(name, [len(o.data.polygons) for o in objs])


bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()
os.makedirs(OUT, exist_ok=True)
palette()
T = [("Silver_Tree_A", 3, 8.0, 4.2, 0.42, 6, 0.95, 74), ("Silver_Tree_B", 11, 7.2, 3.8, 0.38, 5, 0.9, 78), ("Silver_Tree_C", 27, 8.6, 3.6, 0.40, 7, 0.9, 62), ("Silver_Tree_Small", 41, 4.6, 2.3, 0.24, 5, 0.62, 48)]
for n, seed, h, s, t, p, lf, c in T: export(n, [tree(n + "_LOD%d" % l, seed, h, s, t, p, lf, c, l) for l in (0, 1)])
export("Silver_Giant", [giant("Silver_Giant_LOD%d" % l, 8, l) for l in (0, 1)])
export("Star_Flowers_A", [flowers("Star_Flowers_A_LOD%d" % l, 4, l) for l in (0, 1)])
export("Star_Flowers_B", [flowers("Star_Flowers_B_LOD%d" % l, 9, l) for l in (0, 1)])
