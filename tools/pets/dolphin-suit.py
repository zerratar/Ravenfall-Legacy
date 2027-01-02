"""
Eddie's spacesuit (the "dolphin" pet; wchwexford on Discord asked for a dolphin in a spacesuit): helmet, collar, chest
box and jetpack modelled here, and the suit painted onto the dolphin's own texture by where each face sits on the body.

    blender -b --factory-startup -P tools/pets/dolphin-suit.py -- <project root> <preview folder>

Writes tools/pets/dolphin-suit.json (the parts, our own model, in git) and the three stages' textures beside the prefabs
in Assets/Resources/Pets/Animals (made from the pack's texture, so not in git). Then tools/pets/dolphin-prefabs.cs
(eval_file in the editor) puts the prefabs together.
"""
import bpy, bmesh, sys, os, json, math
import numpy as np
from mathutils import Vector, Matrix

root, preview = sys.argv[sys.argv.index('--') + 1:][:2]
pack = root + "/Assets/Low Poly Animated Animals/"
out = root + "/Assets/Resources/Pets/Animals/"

# suit, trim, dark parts, glass tint, and which parts a stage wears
STAGES = [
    dict(name="Dolphin_Calf", suit=(238, 240, 244), trim=(92, 176, 232), dark=(70, 84, 104), metal=(190, 198, 208), glass=(190, 228, 255), parts=("collar", "glass", "chest")),
    dict(name="Dolphin_Cadet", suit=(240, 238, 232), trim=(240, 122, 40), dark=(62, 66, 78), metal=(196, 200, 206), glass=(190, 228, 255), parts=("collar", "glass", "chest", "pack")),
    dict(name="Dolphin_Commander", suit=(40, 52, 92), trim=(244, 190, 64), dark=(26, 30, 48), metal=(226, 196, 120), glass=(255, 224, 150), parts=("collar", "glass", "chest", "pack", "wings")),
]
NECK = -0.72  # where the suit starts: everything in front of it is dolphin

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=pack + "- Meshes/Animals/Dolphin/SKM_Dolphin_Animations.fbx")
body = bpy.data.objects["Dolphin"]
rig = bpy.data.objects["DeformationSystem"]
me = body.data
W = body.matrix_world.copy()
P = np.array([W @ v.co for v in me.vertices])


def section(y):
    """Centre (x, z) and half sizes of the trunk where the body is cut at y (fins left out)."""
    pts = []
    for e in me.edges:
        a, b = P[e.vertices[0]], P[e.vertices[1]]
        if (a[1] - y) * (b[1] - y) < 0:
            p = a + (b - a) * (y - a[1]) / (b[1] - a[1])
            if abs(p[0]) < 0.36: pts.append(p)
    pts = np.array(pts)
    return (pts[:, 2].max() + pts[:, 2].min()) / 2, pts[:, 0].max(), (pts[:, 2].max() - pts[:, 2].min()) / 2


for y in (-1.2, -1.1, -1.0, -0.9, -0.8, NECK, -0.6, -0.4, -0.2, 0, 0.2): print("SECTION", y, [round(float(x), 3) for x in section(y)])

# ------------------------------------------------------------------ the painted suit
img = bpy.data.images.load(pack + "- Textures/Animals/Dolphin_COL_2k.png")
N = 1024
img.scale(N, N)
src = np.array(img.pixels[:]).reshape(N, N, 4)
uv = me.uv_layers[0].data
pos = np.full((N, N, 3), np.nan)
me.calc_loop_triangles()
for t in me.loop_triangles:
    q = np.array([uv[l].uv[:] for l in t.loops]) * N
    p = P[list(t.vertices)]
    d = (q[1, 1] - q[2, 1]) * (q[0, 0] - q[2, 0]) + (q[2, 0] - q[1, 0]) * (q[0, 1] - q[2, 1])
    if abs(d) < 1e-9: continue
    x0, x1 = int(max(0, q[:, 0].min() - 4)), int(min(N, q[:, 0].max() + 5))
    y0, y1 = int(max(0, q[:, 1].min() - 4)), int(min(N, q[:, 1].max() + 5))
    gx, gy = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
    a = ((q[1, 1] - q[2, 1]) * (gx - q[2, 0]) + (q[2, 0] - q[1, 0]) * (gy - q[2, 1])) / d
    b = ((q[2, 1] - q[0, 1]) * (gx - q[2, 0]) + (q[0, 0] - q[2, 0]) * (gy - q[2, 1])) / d
    c = 1 - a - b
    h = 4 / max(1.0, math.sqrt(abs(d)))  # a little over the edge, so seams do not show
    inside = (a >= -1e-6) & (b >= -1e-6) & (c >= -1e-6)
    near = (a >= -h) & (b >= -h) & (c >= -h)
    at = a[..., None] * p[0] + b[..., None] * p[1] + c[..., None] * p[2]
    have = pos[y0:y1, x0:x1]
    empty = np.isnan(have[..., 0])
    have[inside] = at[inside]
    have[near & empty & ~inside] = at[near & empty & ~inside]


def paint(stage):
    def col(c): return (np.array(c) / 255.0)
    x, y, z = np.abs(pos[..., 0]), pos[..., 1], pos[..., 2]
    res = src.copy()
    on = y > NECK
    res[on, :3] = col(stage["suit"])
    def put(mask, c): res[on & mask, :3] = col(c)
    put((z < 0.02) & (x < 0.3) & (y < 0.27), tuple(int(v * 0.86) for v in stage["suit"]))    # the belly, a shade darker, down to the belt
    put((np.abs(y + 0.30) < 0.022) & (x < 0.34), stage["dark"])                             # seams of the soft suit
    put((np.abs(y - 0.62) < 0.018) & (x < 0.34), stage["dark"])
    put((np.abs(y - 0.33) < 0.060) & (x < 0.34), stage["trim"])                             # a belt
    put((np.abs(y - 0.33) < 0.016) & (x < 0.34), stage["dark"])
    put(x > 0.50, stage["trim"])                                                            # gloves
    put((x > 0.465) & (x <= 0.50), stage["dark"])
    put((z > 0.80) & (y < 0.5) & (y > -0.3), stage["trim"])                                 # the dorsal fin's tip
    put(y > 1.16, stage["trim"])                                                            # boots, sort of
    put((y > 1.10) & (y <= 1.16), stage["dark"])
    im = bpy.data.images.new(stage["name"], N, N)
    im.pixels = res.astype(np.float32).ravel()
    im.filepath_raw = out + stage["name"] + ".png"
    im.file_format = "PNG"
    im.save()
    return im


# ------------------------------------------------------------------ the parts, in the dolphin's rest pose
parts = {}  # name: (bone, [(color key, verts, faces)])


def add(name, bone, color, build):
    bm = bmesh.new()
    build(bm)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.verts.ensure_lookup_table()
    parts.setdefault(name, (bone, []))[1].append((color, [v.co.copy() for v in bm.verts], [[v.index for v in f.verts] for f in bm.faces]))
    bm.free()


def torus(c, rx, rz, tube, depth, tilt=0, n=20, m=6):
    """A ring around the body (the y axis), flattened to the body's shape."""
    def build(bm):
        rows = []
        for i in range(n):
            a = 2 * math.pi * i / n
            row = []
            for j in range(m):
                b = 2 * math.pi * (j + 0.5) / m
                r = 1 + tube * math.cos(b) / rx
                v = Vector((math.cos(a) * rx * r, math.sin(b) * depth, math.sin(a) * rz * r))
                row.append(bm.verts.new(Matrix.Rotation(tilt, 3, 'X') @ v + Vector(c)))
            rows.append(row)
        for i in range(n):
            for j in range(m):
                bm.faces.new((rows[i][j], rows[(i + 1) % n][j], rows[(i + 1) % n][(j + 1) % m], rows[i][(j + 1) % m]))
    return build


def ball(c, r, cut=None, seg=18, ring=12):
    def build(bm):
        bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=ring, radius=1)
        for v in bm.verts: v.co = Vector((v.co.x * r[0], v.co.z * r[1], v.co.y * r[2])) + Vector(c)
        if cut is not None: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, cut, 0), plane_no=(0, 1, 0), clear_outer=True)
    return build


def box(c, s, bevel=0.02, rot=None):
    def build(bm):
        bmesh.ops.create_cube(bm, size=1)
        for v in bm.verts: v.co = Vector((v.co.x * s[0], v.co.y * s[1], v.co.z * s[2]))
        if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, affect='EDGES')
        for v in bm.verts: v.co = (rot @ v.co if rot else v.co) + Vector(c)
    return build


def cyl(a, b, r0, r1, n=10):
    a, b = Vector(a), Vector(b)
    def build(bm):
        bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r0, radius2=r1, depth=(b - a).length)
        m = Matrix.Translation((a + b) / 2) @ (b - a).to_track_quat('Z', 'Y').to_matrix().to_4x4()
        for v in bm.verts: v.co = m @ v.co
    return build


nz, nx, nh = [float(v) for v in section(NECK)]
add("collar", "Root_M", "metal", torus((0, NECK, nz), nx + 0.045, nh + 0.045, 0.045, 0.055))
add("collar", "Root_M", "trim", torus((0, NECK + 0.075, nz), nx + 0.03, nh + 0.03, 0.035, 0.035))
top = nz + nh


def bulb(front, size, drop, n=18, rows=12):
    """The helmet's glass: a bulb from the collar to in front of the beak, lower at the front, where the beak is when the head nods."""
    def build(bm):
        last = None
        mid = NECK - 0.30
        for i in range(rows + 1):
            t = i / rows
            y = NECK - 0.01 + (front - NECK) * t
            if y > mid:  # from the ring out to the widest place
                k = math.sin(math.pi / 2 * (NECK - 0.01 - y) / (NECK - 0.01 - mid))
            else: k = 1
            fall = math.sqrt(max(0.0, 1 - ((mid - y) / (mid - front)) ** 2)) if y < mid else 1
            rx = (nx + 0.02 + (size - nx - 0.02) * k) * fall
            rz = (nh + 0.02 + (size - nh - 0.02) * k) * fall
            z = nz - drop * k
            if i == rows:
                tip = bm.verts.new((0, front, nz - drop))
                for j in range(n): bm.faces.new((last[j], last[(j + 1) % n], tip))
                break
            row = [bm.verts.new((math.cos(2 * math.pi * j / n) * rx, y, z + math.sin(2 * math.pi * j / n) * rz)) for j in range(n)]
            if last:
                for j in range(n): bm.faces.new((last[j], last[(j + 1) % n], row[(j + 1) % n], row[j]))
            last = row
    return build


add("glass", "Head_M", "glass", bulb(-1.50, 0.40, 0.09))
# an antenna on the collar's right side
add("collar", "Root_M", "dark", cyl((0.20, NECK + 0.03, top - 0.03), (0.27, NECK + 0.12, top + 0.25), 0.012, 0.009, 6))
add("collar", "Root_M", "trim", ball((0.27, NECK + 0.12, top + 0.27), (0.033, 0.033, 0.033), seg=8, ring=6))

cz, cx, ch = [float(v) for v in section(-0.48)]
low = cz - ch
tilt = Matrix.Rotation(0.0, 3, 'X')
add("chest", "Root_M", "metal", box((0, -0.47, low - 0.005), (0.24, 0.20, 0.10), 0.02))
for i, c in enumerate(("red", "green", "trim")): add("chest", "Root_M", c, box((-0.065 + i * 0.065, -0.50, low - 0.06), (0.042, 0.042, 0.03), 0.008))
add("chest", "Root_M", "dark", box((0, -0.42, low - 0.055), (0.17, 0.035, 0.02), 0.004))

bz, bx, bh = [float(v) for v in section(-0.30)]
back = bz + bh
add("pack", "Spine_1_M", "metal", box((0, -0.31, back + 0.045), (0.26, 0.30, 0.15), 0.03))
add("pack", "Spine_1_M", "trim", box((0, -0.31, back + 0.125), (0.12, 0.20, 0.03), 0.01))
for s in (-1, 1):
    x = s * 0.155
    z = back + 0.055
    add("pack", "Spine_1_M", "suit", cyl((x, -0.46, z), (x, -0.16, z), 0.075, 0.075))
    add("pack", "Spine_1_M", "trim", cyl((x, -0.53, z), (x, -0.46, z), 0.03, 0.075))
    add("pack", "Spine_1_M", "dark", cyl((x, -0.16, z), (x, -0.07, z), 0.045, 0.085))
    add("wings", "Spine_1_M", "trim", box((s * 0.29, -0.24, back + 0.05), (0.20, 0.13, 0.025), 0.01, Matrix.Rotation(s * -0.35, 3, 'Y') @ Matrix.Rotation(s * -0.5, 3, 'Z')))

# the colors, in this order, are the columns of the palette texture dolphin-prefabs.cs makes
KEYS = ["suit", "trim", "dark", "metal", "red", "green"]
inv = W.inverted()
data = dict(
    about="Eddie's spacesuit, made by dolphin-suit.py: vertices in the dolphin mesh's own space as Blender has it, three per triangle index",
    check=[[round(c, 5) for c in v.co] for v in me.vertices][:8],
    low=[min(v.co[i] for v in me.vertices) for i in range(3)], high=[max(v.co[i] for v in me.vertices) for i in range(3)],
    colors=KEYS,
    stages=[dict(name=s["name"], parts=list(s["parts"]), glass=s["glass"], palette=[list(s.get(k, {"red": (224, 64, 56), "green": (88, 200, 96)}.get(k))) for k in KEYS]) for s in STAGES],
    parts=[])
for name, (bone, chunks) in parts.items():
    v, f, c = [], [], []
    for color, vs, fs in chunks:
        o = len(v)
        v += [[round(x, 5) for x in inv @ p] for p in vs]
        f += [[i + o for i in t] for t in fs]
        c += [KEYS.index(color) if color in KEYS else 0] * len(vs)
    data["parts"].append(dict(name=name, bone=bone, color=c, vertices=[x for p in v for x in p], triangles=[x for t in f for x in t]))
    print("PART", name, bone, len(v), "verts", len(f), "tris")
json.dump(data, open(root + "/tools/pets/dolphin-suit.json", "w"), separators=(",", ":"))

# ------------------------------------------------------------------ previews
def mat(name, color=None, image=None, glass=False):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Roughness"].default_value = 0.6
    if image:
        t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = image; m.node_tree.links.new(t.outputs[0], b.inputs[0])
    else:
        b.inputs[0].default_value = tuple((c / 255) ** 2.2 for c in color) + (1,)
    if glass: b.inputs["Alpha"].default_value = 0.14; b.inputs["Roughness"].default_value = 0.05
    return m


sc = bpy.context.scene
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.42, 0.62, 0.50, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.8
sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; sun.rotation_euler = (0.7, 0.3, 0.6); sc.collection.objects.link(sun)
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
sc.render.engine = "CYCLES"; sc.cycles.samples = 20; sc.render.resolution_x = 520; sc.render.resolution_y = 520; sc.view_settings.view_transform = "Standard"
acts = {a.name.split("|")[1]: a for a in bpy.data.actions}
for s in STAGES:
    im = paint(s)
    me.materials.clear(); me.materials.append(mat(s["name"], image=im))
    made = []
    for name, (bone, chunks) in parts.items():
        if name not in s["parts"]: continue
        for color, vs, fs in chunks:
            m = bpy.data.meshes.new(name); m.from_pydata([inv @ p for p in vs], [], fs)
            o = bpy.data.objects.new(name, m); sc.collection.objects.link(o); o.parent = rig; o.matrix_world = body.matrix_world
            o.vertex_groups.new(name=bone).add(range(len(vs)), 1, "REPLACE"); o.modifiers.new("a", "ARMATURE").object = rig
            c = s["glass"] if color == "glass" else {"red": (224, 64, 56), "green": (88, 200, 96)}.get(color) or s[color]
            m.materials.append(mat(color, c, glass=color == "glass")); made.append(o)
    for act, frame, view in (("Dolphine_Idle", 10, (1, -1.1, 0.35)), ("Dolphine_Swimming", 230, (1.3, -0.7, 0.7)), ("Dolphine_Attack", 395, (1.2, -0.5, 0.2))):
        rig.animation_data.action = acts[act]
        if hasattr(rig.animation_data, "action_slot") and acts[act].slots: rig.animation_data.action_slot = acts[act].slots[0]
        sc.frame_set(frame); bpy.context.view_layer.update()
        ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get()); q = np.array([ev.matrix_world @ v.co for v in ev.data.vertices])
        c = Vector((q.min(0) + q.max(0)) / 2); r = float(np.linalg.norm(q.max(0) - q.min(0)))
        cam.location = c + Vector(view).normalized() * r * 1.35; cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler(); cam.data.clip_end = r * 20
        sc.render.filepath = preview + "/" + s["name"] + "-" + act + ".png"; bpy.ops.render.render(write_still=True)
    for o in made: bpy.data.objects.remove(o)
