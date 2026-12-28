# What the tower's modelling scripts share (noon/noon.py; sea/sea.py came first and keeps its own copy): faces collected in
# groups by kind and zone, frames that place whole things, a few shapes, the strip of swatches, and the export.
# Metres. X east, Y north, Z up. Meshes come out named <Kind>_<zone>_<nn>; the kind picks the material in the build script.
import bpy, bmesh, math, random, struct, zlib, pathlib
from math import sin, cos, pi, tau, sqrt
from mathutils import Vector, Matrix
U = random.uniform; pick = random.choice
def V(x, y, h=0.0): return Vector((x, y, h))
Z, E, N = V(0,0,1), V(1,0), V(0,1)
def D(a): return V(cos(a), sin(a))
def around(n): return [i*tau/n for i in range(n)]
def clamp(x, a=0.0, b=1.0): return a if x < a else b if x > b else x
def smooth(a, b, x): t = clamp((x-a)/(b-a)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t

class State: zone = 'Place'; kind = 'Solid'; frames = [Matrix()]; groups = {}; records = []; cells = []; whole = ('Walk','Barrier')
def swatches(table, path, room=160):
    # one cell a colour, name sRGB glow; a colour keeps its place when others are added
    cells = [c.split() for c in table.replace('\n','|').split('|') if c.strip()]; cells += [['_%d'%i,'ff00ff','0'] for i in range(len(cells),room)]; State.cells = cells
    if len({c[0] for c in cells}) != len(cells): raise SystemExit('Error: a colour named twice')
    def chunk(t, v): return struct.pack('>I', len(v))+t+v+struct.pack('>I', zlib.crc32(t+v))
    row = b'\0'+b''.join((bytes.fromhex(h)+bytes([int(g)]))*8 for _,h,g in cells)
    data = b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR', struct.pack('>2I5B', 8*len(cells), 8, 8, 6, 0, 0, 0))+chunk(b'IDAT', zlib.compress(row*8))+chunk(b'IEND', b'')
    if not path.exists() or path.read_bytes() != data: path.write_bytes(data)
    return {n:i for i,(n,_,_) in enumerate(cells)}

class at_frame:
    def __init__(s, p, yaw=0, pitch=0, roll=0, scale=1):   # degrees: pitch lifts the +Y end, roll leans to the right
        s.m = Matrix.Translation(p) @ Matrix.Rotation(math.radians(yaw),4,'Z') @ Matrix.Rotation(math.radians(pitch),4,'X') @ Matrix.Rotation(math.radians(roll),4,'Y') @ Matrix.Scale(scale,4)
    def __enter__(s): State.frames.append(State.frames[-1] @ s.m); return s
    def __exit__(s, *a): State.frames.pop()
class of_kind:
    def __init__(s, k): s.k = k
    def __enter__(s): s.old = State.kind; State.kind = s.k
    def __exit__(s, *a): State.kind = s.old
class in_zone:
    def __init__(s, z): s.z = z
    def __enter__(s): s.old = State.zone; State.zone = s.z
    def __exit__(s, *a): State.zone = s.old
def group(z): State.zone = z
def world(p): return State.frames[-1] @ p
def put(k, pts, colour, sway=None):
    m = State.frames[-1]; name = k if k in State.whole else k+'_'+State.zone
    bins = State.groups.setdefault(name, [([],[],[],[])])
    if len(bins[-1][0]) > 60000: bins.append(([],[],[],[]))
    vs, fs, cs, sw = bins[-1]; fs.append(tuple(range(len(vs), len(vs)+len(pts)))); cs.append(colour)
    for i,p in enumerate(pts): vs.append((m @ p)[:]); sw.append(sway[i] if sway else (0.0, 0.0))
def face(c, *pts, k=None, sway=None): put(k or State.kind, pts, c, sway)
def walk(*pts): put('Walk', pts, 0)
def solidface(*pts): put('Barrier', pts, 0)
def record(k, *a):
    f = [k]
    for v in a: f += ['%.3f'%n for n in (v.x, v.z, v.y)] if isinstance(v, Vector) else [str(v)]
    State.records.append('|'.join(f))
def light(p, c='warm', r=11, v=5): record(c, world(p), r, v)

def col(c, i): return c if type(c) == int else c[i%len(c)]
def join(a, b, c, k=None):
    for i in range(len(a)): face(col(c,i), a[i-1], a[i], b[i], b[i-1], k=k)
def ring(p, x, y, r, n, turn=0): return [p+x*(cos(a+turn)*r)+y*(sin(a+turn)*r) for a in around(n)]
def axes(d):
    x = d.cross(Z); x = x.normalized() if x.length > 1e-4 else E.copy()
    return x, d.cross(x).normalized()
def tube(p, q, r, s, c, n=6, caps=True, k=None, turn=0):
    d = (q-p).normalized(); x, y = axes(d); a, b = ring(p,x,y,r,n,turn), ring(q,x,y,s,n,turn); join(a, b, c, k)
    if caps: face(col(c,0), *reversed(a), k=k); face(col(c,0), *b, k=k)
def path_tube(pts, radii, c, n=6, k=None, flat=1.0, caps=True, up=None):
    rings = []; ref = None
    for i,p in enumerate(pts):
        d = (pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized(); x, y = axes(d)
        if ref is not None: x = (ref-d*ref.dot(d)).normalized(); y = d.cross(x)   # no twist between one ring and the next
        ref = x; rr = radii if type(radii) in (int, float) else radii[i]; rings.append([p+x*(cos(a)*rr)+y*(sin(a)*rr*flat) for a in around(n)])
    for a,b in zip(rings, rings[1:]): join(a, b, c, k)
    if caps: face(col(c,0), *reversed(rings[0]), k=k); face(col(c,0), *rings[-1], k=k)
def cyl(p, r, h, c, s=None, n=10, k=None, turn=0): tube(p, p+Z*h, r, r if s is None else s, c, n, k=k, turn=turn)
def lathe(p, prof, n=12, k=None, turn=0, cap=True):   # prof: (radius, height, colour of the band up to it)
    rs = [[p+D(a+turn)*r+Z*h for a in around(n)] for r,h,_ in prof]
    for a,b,(_,_,c) in zip(rs, rs[1:], prof[1:]): join(a, b, c, k)
    if cap: face(col(prof[-1][2],0), *rs[-1], k=k)
def bar(p, q, w, h, c, k=None, up=Z):   # a squared timber, its middle on the line p-q
    d = (q-p).normalized(); x = d.cross(up); x = x.normalized() if x.length > 1e-4 else E.copy(); y = x.cross(d); x = x*w/2; y = y*h/2
    a = [p-x-y,p+x-y,p+x+y,p-x+y]; b = [v+q-p for v in a]; join(a, b, c, k); face(col(c,0), *reversed(a), k=k); face(col(c,0), *b, k=k)
def box(p, sx, sy, sz, c, k=None): bar(p+V(0,-sy/2,sz/2), p+V(0,sy/2,sz/2), sx, sz, c, k)
def slab(p, sx, sy, sz, c, top=None, k=None):   # a box standing on p, its top a colour of its own
    x, y = sx/2, sy/2; a = [p+V(-x,-y),p+V(x,-y),p+V(x,y),p+V(-x,y)]; b = [v+Z*sz for v in a]; join(a, b, c, k); face(col(c,0) if top is None else top, *b, k=k)
def barrier(p, r, h=3, n=8): cyl(p-Z*1.5, r, h+1.5, 0, n=n, k='Barrier')
def fence(p, q, w=.5, h=2.2):
    with of_kind('Barrier'): bar(p+Z*(h/2-.4), q+Z*(h/2-.4), w, h+.8, 0)
def blob(p, size, c, n=16, k=None, flat=0.0, seed=None, rough=(.82,1.12), jit=.14, sway=None):
    # a faceted boulder: the hull of points thrown on an ellipsoid; c from below to above
    rnd = random.Random(seed if seed is not None else random.random()); bm = bmesh.new()
    for i in range(n):
        z = 1-2*(i+.5)/n; a = i*2.39996+rnd.uniform(-.35,.35); r = sqrt(max(0,1-z*z)); m = rnd.uniform(*rough); zz = z*m
        if flat and zz > flat: zz = flat+(zz-flat)*.15
        bm.verts.new((cos(a)*r*m*size.x, sin(a)*r*m*size.y, zz*size.z))
    bmesh.ops.convex_hull(bm, input=bm.verts); bm.normal_update()
    for f in bm.faces:
        cc = c if type(c) == int else c[min(len(c)-1, int(clamp(f.normal.z*.5+.5+rnd.uniform(-jit,jit))*len(c)))]
        q = [p+v.co for v in f.verts]; face(cc, *q, k=k, sway=[sway(v) for v in q] if sway else None)
    bm.free()
def ball(p, r, c, u=8, v=5, k=None, squash=1.0):   # a plain round thing
    prof = [(r*sin(pi*(i+.0)/v) if 0 < i < v else r*.02, -r*squash*cos(pi*i/v), col(c,i)) for i in range(v+1)]; lathe(p, prof, u, k)

def build(out, here, place):
    total = 0
    for key,bins in State.groups.items():
        for i,(vs,fs,cs,sw) in enumerate(bins):
            name = '%s_%02d'%(key,i) if len(bins) > 1 or key in State.whole else key
            me = bpy.data.meshes.new(name); me.from_pydata(vs,[],fs)
            if key not in ('Walk','Barrier'):
                uv = me.uv_layers.new(name='Swatch'); u2 = me.uv_layers.new(name='Sway'); co = [0.0]*(2*len(me.loops))
                for p,c in zip(me.polygons,cs):
                    for l in p.loop_indices: co[2*l] = (c+.5)/len(State.cells); co[2*l+1] = .5
                uv.data.foreach_set('uv', co); u2.data.foreach_set('uv', [x for l in me.loops for x in sw[l.vertex_index]])
            bpy.context.collection.objects.link(bpy.data.objects.new(name, me)); t = sum(len(f)-2 for f in fs); total += t
            print('%-34s %7d tris'%(name, t))
    print('total', total)
    bpy.ops.export_scene.fbx(filepath=str(out/(place+'.fbx')), apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, object_types={'MESH'})
    (here/(place+'.txt')).write_text('\n'.join(State.records)+'\n', encoding='utf-8')
