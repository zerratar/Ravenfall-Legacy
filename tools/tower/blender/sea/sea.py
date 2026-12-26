# blender --background --python sea.py -- <project> ShipGraveyard
# Floor 8, the Sunken Fleet: everything on the sea floor, modelled from scratch (nothing from a pack in here).
# Metres. X east, Y north, Z up; a place's layout is <Place>.py, run at the end of this file. Out come
#   Assets/World/Tower/Sea/Own/<Place>.fbx   meshes named <Kind>_<zone>_<nn>; the kind picks the material (tower-sea-build.cs)
#   Assets/World/Tower/Sea/Own/Swatches.png  the colours, one cell each; alpha is how much a colour glows by itself
#   tools/tower/blender/sea/<Place>.txt      lights, spots, arrival, boss, shafts of light, bubbles (x|height|y in Unity's axes)
# Kinds: Sand, Solid (wood, stone, iron: grows green on top), Live (coral, shells, lamps), Sway (kelp, sails), Far (no shadow),
# Walk and Barrier (colliders only), Surface (the sea overhead), Whale, Fish<n>, Jelly<n> (at their own origin, swum by TowerSea).
import bpy, bmesh, sys, math, random, struct, zlib, pathlib
from math import sin, cos, pi, tau, sqrt, exp
from mathutils import Vector, Matrix, Euler
root, place = sys.argv[sys.argv.index('--')+1:][:2]
out = pathlib.Path(root)/'Assets/World/Tower/Sea/Own'; out.mkdir(parents=True, exist_ok=True)
here = pathlib.Path(__file__).parent
random.seed(808)
U = random.uniform; pick = random.choice
def V(x, y, h=0.0): return Vector((x, y, h))
Z, E, N = V(0,0,1), V(1,0), V(0,1)
def D(a): return V(cos(a), sin(a))
def around(n): return [i*tau/n for i in range(n)]
def clamp(x, a=0.0, b=1.0): return a if x < a else b if x > b else x
def smooth(a, b, x): t = clamp((x-a)/(b-a)); return t*t*(3-2*t)

# ---- colours: name, sRGB, glow ----
table = '''w1 6b4a35 0|w2 7d5940 0|w3 8f6b4c 0|w4 5c4030 0|w5 4b3429 0|w6 a07d5a 0|w7 85604a 0|rib 94643f 0|ribd 6d4932 0|dark 1f2a30 0
r1 3d5a62 0|r2 48696f 0|r3 567b7d 0|r4 304a52 0|r5 6a8f8c 0
pink f2617d 0|pinkd c8425f 0|orange f78d3d 0|oranged d0672a 0|purple 9d67da 0|purpled 7547b3 0|yellow f3c44f 0|mint 52d3c2 0|mintd 2f9f98 0|rose f7a3b0 0
k1 6c9a2f 0|k2 88b63b 0|k3 4b7a2c 0|k4 abd24e 0|grass 3f8f5a 0|grassl 5fb56b 0
i1 5a596a 0|i2 6d6c7e 0|i3 444353 0|i4 82818f 0|rust 8f5b45 0
rope c9a56e 0|roped 9a7a4e 0|barn dcd6c6 0|barnd 76695f 0|hole 2b2726 0|sail e6dfce 0|saild c6bda9 0|gold eabb4b 0|goldd b8882e 0
sand d9c19d 0|sandl e6d1b0 0|sandd b99a74 0|bone e8e0cf 0|boned bfb39d 0
lamp ffd98a 255|window ffc25e 190|window2 ee8a35 150|aqua 86f5e8 190|blue 5cc8ff 200|pearl fbe6ea 45|star ff8b47 0|shell f1cbc2 0|shelld d79c9c 0
s1 6796a5 0|s2 7dabb7 0|s3 517b8b 0|s4 93bfc8 0|glass 86e6ea 110
wh1 2f5d77 0|wh2 3b6f8a 0|wh3 afcbd1 0|eye 101820 0|fg f8b740 0|fo f58446 0|fb 5bb6d8 0|fw f3efe2 0|red b8443c 0|redd 8d322f 0|teal 2f7f86 0|teald 235f69 0
jb c3a5f5 95|jl eadcff 150|jd 9678e6 80|jt dba6f7 110|fan f07a9a 0|fand dc5b82 0|fanl f9a3b4 0|bra e8738a 0|brad b5405f 0|gk1 2f7d40 0|gk2 4fa044 0|gk3 cf9f2b 0|gk4 f0cd4a 0|gk5 235536 0
cin ffb9b4 75|cinl ffd9a0 150|cind e08aa6 45|cout f3d9cb 0|coutd d9aaa0 0
pk1 ee919b 0|pk2 e27f8b 0|ye1 f3c767 0|ye2 e6b553 0|bl1 7db1de 0|bl2 6a9dcb 0|gr1 a9cfa0 0|gr2 97bd90 0|tr1 f1e8d8 0|tr2 ddd1bd 0
te1 cb5e46 0|te2 b64f3c 0|te3 dc7455 0|sh1 3f846c 0|sh2 326a57 0|st1 8199a6 0|st2 6f8794 0|st3 96acb6 0|st4 5c7280 0|nv1 36559b 0|nv2 2b437c 0|pv1 8f9ea5 0|pv2 7d8c94 0|pv3 a0aeb2 0
mz1 d3c9b2 0|mz2 6b8890 0|mz3 c79f55 0|mz4 4c8d9b 0|mz5 c2b79f 0|foam e4fbf7 55|foaml b5ecea 45|wt1 1d8a95 30|wt2 19767f 25|wt3 27a0a2 35|wt4 145f6d 20
tn1 8d4a9e 0|tn2 723a88 0|tn3 a35fb4 0|tn4 5c2e72 0|sk1 f2b9c8 0|sk2 d88da6 0|car 8f2a3a 0|card 6f2030 0|carl aa3b48 0|pan1 35525a 0|pan2 2c454d 0
pool 1b9c97 14|pooll 9ff5ea 160|spk 7a6a84 0|spkd 63556f 0|spkl 917f98 0|coin ffd24e 60|flame ffdc7a 255'''
cells = [c.split() for c in table.replace('\n','|').split('|')]; named = len(cells)
cells += [['_%d'%i,'ff00ff','0'] for i in range(named,160)]   # room for more: a colour keeps its place when others are added
C = {n:i for i,(n,_,_) in enumerate(cells)}
globals().update(C)
def swatches():
    def chunk(t, v): return struct.pack('>I', len(v))+t+v+struct.pack('>I', zlib.crc32(t+v))
    row = b'\0'+b''.join((bytes.fromhex(h)+bytes([int(g)]))*8 for _,h,g in cells)
    data = b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR', struct.pack('>2I5B', 8*len(cells), 8, 8, 6, 0, 0, 0))+chunk(b'IDAT', zlib.compress(row*8))+chunk(b'IEND', b'')
    p = out/'Swatches.png'
    if not p.exists() or p.read_bytes() != data: p.write_bytes(data)
swatches()
woods = [w1,w1,w2,w2,w3,w7,w4,w6]
rocks = [r1,r2,r2,r3,r1,r4]

# ---- faces go into groups; a stack of frames places whole things ----
groups = {}; records = []; zone = 'Seabed'; kind = 'Solid'; frames = [Matrix()]
class at_frame:
    def __init__(s, p, yaw=0, pitch=0, roll=0, scale=1):   # degrees: pitch lifts the +Y end, roll leans to the right
        s.m = Matrix.Translation(p) @ Matrix.Rotation(math.radians(yaw),4,'Z') @ Matrix.Rotation(math.radians(pitch),4,'X') @ Matrix.Rotation(math.radians(roll),4,'Y') @ Matrix.Scale(scale,4)
    def __enter__(s): frames.append(frames[-1] @ s.m); return s
    def __exit__(s, *a): frames.pop()
class of_kind:
    def __init__(s, k): s.k = k
    def __enter__(s):
        global kind
        s.old = kind; kind = s.k
    def __exit__(s, *a):
        global kind
        kind = s.old
def world(p): return frames[-1] @ p
def group(z):
    global zone
    zone = z
def put(k, pts, colour, sway=None):
    m = frames[-1]
    name = k if k[0] == 'J' or k[0] in 'WBF' and (k in ('Walk','Barrier','Whale') or k.startswith('Fish')) else k+'_'+zone
    bins = groups.setdefault(name, [([],[],[],[])])
    if len(bins[-1][0]) > 60000: bins.append(([],[],[],[]))
    vs, fs, cs, sw = bins[-1]
    fs.append(tuple(range(len(vs), len(vs)+len(pts))))
    for i,p in enumerate(pts): vs.append((m @ p)[:]); sw.append(sway[i] if sway else (0.0, 0.0))
    cs.append(colour)
def face(c, *pts, k=None, sway=None): put(k or kind, pts, c, sway)
def solidface(*pts): put('Barrier', pts, dark)
def walk(*pts): put('Walk', pts, dark)
def record(k, *a):
    f = [k]
    for v in a:
        if isinstance(v, Vector): f += ['%.3f'%n for n in (v.x, v.z, v.y)]
        else: f.append(str(v))
    records.append('|'.join(f))
def light(p, c='warm', r=11, v=5): record(c, world(p), r, v)

# ---- shapes ----
def join(a, b, c, k=None):
    for i in range(len(a)): face(c if type(c) == int else c[i%len(c)], a[i-1], a[i], b[i], b[i-1], k=k)
def ring(p, x, y, r, n, turn=0): return [p+x*(cos(a+turn)*r)+y*(sin(a+turn)*r) for a in around(n)]
def axes(d):
    x = d.cross(Z)
    x = x.normalized() if x.length > 1e-4 else E.copy()
    return x, d.cross(x).normalized()
def tube(p, q, r, s, c, n=6, caps=True, k=None, turn=0):
    d = (q-p).normalized(); x, y = axes(d)
    a, b = ring(p,x,y,r,n,turn), ring(q,x,y,s,n,turn); join(a, b, c, k)
    if caps:
        cc = c if type(c) == int else c[0]
        face(cc, *reversed(a), k=k); face(cc, *b, k=k)
def path_tube(pts, radii, c, n=6, k=None, flat=1.0, caps=True):
    rings = []; ref = None
    for i,p in enumerate(pts):
        d = (pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        x, y = axes(d)
        if ref is not None:   # no twist between one ring and the next
            x = (ref-d*ref.dot(d)).normalized(); y = d.cross(x)
        ref = x
        rr = radii if type(radii) in (int, float) else radii[i]
        rings.append([p+x*(cos(a)*rr)+y*(sin(a)*rr*flat) for a in around(n)])
    for a,b in zip(rings, rings[1:]): join(a, b, c, k)
    if caps:
        cc = c if type(c) == int else c[0]
        face(cc, *reversed(rings[0]), k=k); face(cc, *rings[-1], k=k)
def cyl(p, r, h, c, s=None, n=10, k=None): tube(p, p+Z*h, r, r if s is None else s, c, n, k=k)
def bar(p, q, w, h, c, k=None, up=Z):   # a squared timber, its middle on the line p-q
    d = (q-p).normalized(); x = d.cross(up)
    x = x.normalized() if x.length > 1e-4 else E.copy()
    y = x.cross(d); x = x*w/2; y = y*h/2
    a = [p-x-y,p+x-y,p+x+y,p-x+y]; b = [v+q-p for v in a]
    join(a, b, c, k); cc = c if type(c) == int else c[0]
    face(cc, *reversed(a), k=k); face(cc, *b, k=k)
def box(p, sx, sy, sz, c, k=None): bar(p+V(0,-sy/2,sz/2), p+V(0,sy/2,sz/2), sx, sz, c, k)
def barrier(p, r, h=3, n=8): cyl(p-Z*1.5, r, h+1.5, dark, n=n, k='Barrier')
def fence(p, q, w=.5, h=2.2):
    with of_kind('Barrier'): bar(p+Z*(h/2-.4), q+Z*(h/2-.4), w, h+.8, dark)
def blob(p, size, c, n=16, k=None, flat=0.0, seed=None):
    # a faceted boulder: the hull of points thrown on an ellipsoid, its underside cut off
    rnd = random.Random(seed if seed is not None else random.random()); bm = bmesh.new()
    for i in range(n):
        z = 1-2*(i+.5)/n; a = i*2.39996+rnd.uniform(-.35,.35); r = sqrt(max(0,1-z*z)); m = rnd.uniform(.82,1.12)
        zz = z*m
        if flat and zz > flat: zz = flat+(zz-flat)*.15
        bm.verts.new((cos(a)*r*m*size.x, sin(a)*r*m*size.y, zz*size.z))
    res = bmesh.ops.convex_hull(bm, input=bm.verts)
    bm.normal_update()
    for f in bm.faces:
        col = c if type(c) == int else (c[min(len(c)-1, int(clamp(f.normal.z*.5+.5+rnd.uniform(-.14,.14))*len(c)))])
        face(col, *[p+v.co for v in f.verts], k=k)
    bm.free()

# ---- the sea floor's own things ----
def barnacles(p, up, n=7, r=.8, s=1.0):
    x, y = axes(up)
    for i in range(n):
        a, d = i*2.4+U(0,.8), r*sqrt((i+.4)/n); q = p+x*cos(a)*d+y*sin(a)*d; z = U(.16,.34)*s; o = U(.13,.27)*s
        t = (up+x*U(-.3,.3)+y*U(-.3,.3)).normalized(); xx, yy = axes(t)
        a0, a1, a2 = ring(q-t*.08,xx,yy,o*1.5,6), ring(q+t*z,xx,yy,o*.85,6), ring(q+t*z*.75,xx,yy,o*.45,6)
        join(a0, a1, [barn,barn,barnd], 'Live'); join(a1, a2, bone, 'Live'); face(hole, *a2, k='Live')
def rock(p, s, tall=.7, dress=True, block=True, flat=.55, c=None):
    size = V(s*U(.85,1.2), s*U(.8,1.15), s*tall*U(.85,1.15))
    blob(p-Z*size.z*.22, size, c or [r4,r1,r1,r2,r3], n=13 if s < 1.2 else 20, flat=flat)
    if block and s > .8: barrier(p, s*.86, s*tall)
    if dress and s > 1.6:
        for _ in range(2 if s > 3 else 1):
            a = U(0,tau); barnacles(p+D(a)*size.x*.62+Z*size.z*.36, (D(a)*.8+Z*.7).normalized(), pick([5,7,9]), .7, 1.15)
def branch(p, d, l, r, c, tip, depth):
    q = p+d*l
    tube(p, q, r, r*.8, c, 5, caps=False, k='Live')
    if depth == 0:
        x, y = axes(d); a = ring(q,x,y,r*.8,5); b = ring(q+d*r*.7,x,y,r*.55,5); join(a, b, tip, 'Live'); face(tip, *b, k='Live'); return
    x, y = axes(d); n = 2 if depth > 1 or random.random() < .6 else 3; t = U(0,tau)
    for i in range(n):
        a = t+i*tau/n
        branch(q-d*r*.3, (d+(x*cos(a)+y*sin(a))*U(.55,.85)+Z*.28).normalized(), l*U(.68,.86), r*.78, c, tip, depth-1)
def coral(p, s=1.0, c=None):
    a, b = c or pick([(pink,rose),(pink,rose),(orange,yellow),(purple,rose),(mint,barn)])
    for i in range(pick([2,3,3])):
        t = U(0,tau); branch(p+D(t)*.22*s-Z*.15*s, (Z+D(t)*U(.25,.6)).normalized(), .8*s*U(.8,1.15), .19*s, a, b, 3 if s > .8 else 2)
def pipes(p, s=1.0, c=None):
    a, b = c or pick([(purple,purpled),(purple,purpled),(orange,oranged),(mint,mintd),(yellow,oranged)])
    for i in range(pick([6,8,10])):
        t = i*2.4; d = .27*s*sqrt(i); q = p+D(t)*d-Z*.2; h = s*U(.7,1.7)*(1-.05*i); r = s*U(.16,.25); u = (Z+D(t)*.11*sqrt(i)).normalized()
        x, y = axes(u); base, top, lip, deep = ring(q,x,y,r*.75,7), ring(q+u*h,x,y,r,7), ring(q+u*(h+.06*s),x,y,r*.72,7), ring(q+u*(h-.25*s),x,y,r*.6,7)
        join(base, top, a, 'Live'); join(top, lip, rose if a == purple else barn, 'Live'); join(lip, deep, b, 'Live'); face(b, *deep, k='Live')
def brain(p, s=1.0, c=None):   # a low dome, its winding ridges a shade of their own
    a, b = c or pick([(mint,mintd),(yellow,orange),(rose,pink)]); s *= .8; n = 14; lo = {rose:pink,barn:mintd,yellow:orange,mint:mintd}.get(b, b); R = [s*sin(t*pi/2)*1.0 for t in (1,.93,.78,.56,.3)]; H = [s*.62*cos(t*pi/2) for t in (1,.93,.78,.56,.3)]; tw = U(0,1)
    rg = [[p+D(k*tau/n+tw+.12*sin(q*2.2+k))*R[q]*(1+.06*sin(k*1.7))+Z*(H[q]+(.07*s if k%2 else 0)-.08*s) for k in range(n)] for q in range(5)]
    for q,(u,v) in enumerate(zip(rg,rg[1:])):
        for k in range(n): face(a if (k+q)%2 else lo, u[k-1], u[k], v[k], v[k-1], k='Live')
    face(a, *rg[-1], k='Live')
def table(p, s=1.0, c=None):
    a, b = c or pick([(orange,oranged),(purple,purpled),(pink,pinkd),(mint,mintd)])
    h = 0
    for i in range(pick([2,3])):
        q = p+V(U(-.25,.25),U(-.25,.25))*s*i+Z*h; hh = s*U(.45,.7); r = s*(1.25-.28*i)
        cyl(q-Z*.1, .16*s, hh+.1, b, .3*s, 6, 'Live'); rim = [q+Z*(hh+U(0,.1)*s)+D(t)*r*U(.8,1.1) for t in around(11)]
        low = [v*1.0-Z*.13*s+(q+Z*hh-v)*.16 for v in rim]; join(low, rim, b, 'Live'); face(a, *rim, k='Live'); face(b, *reversed(low), k='Live'); h += hh*.85
def tuft(p, s=1.0, c=None):
    for i in range(7):
        a = i*2.4; d = D(a); b = p+d*.16*s; h = s*U(.6,1.25); w = Z.cross(d)*.07*s; m = b+d*.12*s+Z*h*.55; t = b+d*.4*s+Z*h; ph = p.x*.4+p.y*.3
        cc = c or pick([grass,grass,grassl])
        face(cc, b-w, b+w, m+w*.8, m-w*.8, k='Sway', sway=[(0,ph),(0,ph),(.07*s,ph+.5),(.07*s,ph+.5)]); face(cc, m-w*.8, m+w*.8, t, k='Sway', sway=[(.07*s,ph+.5),(.07*s,ph+.5),(.2*s,ph+1)])
def kelp(p, h=9.0, s=1.0, strands=3):   # a stem with long blades up it, each strand leaning its own way
    for j in range(strands):
        a0 = U(0,tau); q = p+D(a0)*.7*s*(j>0); ph = U(0,tau); lean = D(U(0,tau))*U(.03,.10)*h; hh = h*U(.62,1.05); n = max(5, int(hh/(.5*s))); tw = U(0,tau); cs = pick([(k1,k2),(k1,k2),(k3,k1),(k2,k4)])
        def mid(t): return q+lean*t*t+D(tw+t*6)*.35*s*sin(t*pi)+Z*(hh*t-.3)
        def sw(t, x=0.0): return (.055*hh*t**1.4+x, ph+t*3.2+x)
        for i in range(n):
            t = i/n; T = (i+1)/n; A, B = mid(t), mid(T); d = D(tw+i*2.4); e = Z.cross(d); w = .09*s
            face(k3, A-e*w, A+e*w, B+e*w, B-e*w, k='Sway', sway=[sw(t),sw(t),sw(T),sw(T)])
            l = s*(1.75-.95*t)*U(.85,1.15); b = .25*s*(1.15-.4*t); M = A+d*l*.45+Z*l*.42; K = A+d*l*.95+Z*l*(.55+.5*t); c = cs[i%2] if t < .8 else k4
            face(c, A, M-e*b, K, k='Sway', sway=[sw(t),sw(t,.05),sw(t,.14)]); face(cs[(i+1)%2], A, K, M+e*b, k='Sway', sway=[sw(t),sw(t,.14),sw(t,.05)])
def starfish(p, up=Z, s=.6, c=star, k='Live'):
    x, y = axes(up); t = U(0,tau); o = p+up*.17*s
    for i in range(5):
        a = t+i*tau/5; tip = p+(x*cos(a)+y*sin(a))*s; l, r = [p+(x*cos(b)+y*sin(b))*s*.36 for b in (a-.63,a+.63)]
        face(c, o, l, tip, k=k); face(oranged if c == star else c, o, tip, r, k=k)
def scallop(p, s=.5, yaw=0, tilt=28, c=(shell,shelld)):
    with at_frame(p, yaw, tilt):
        rim = [V(cos(a)*s, sin(a)*s*1.05, .05) for a in [pi*(i/10)*1.16-.08*pi for i in range(11)]]; hinge = V(0,-.32*s,.05)
        for i,(a,b) in enumerate(zip(rim, rim[1:])):
            m = (a+b)/2*.6+Z*.3*s; face(c[i%2], hinge, a, m, k='Live'); face(c[i%2], a, b, m, k='Live'); face(c[(i+1)%2], b, hinge, m, k='Live')
def clam(p, yaw=0, s=1.0):   # a giant one, half open round its pearl
    with at_frame(p, yaw, scale=s):
        for lid in (0,1):
            with at_frame(V(0,-1.6,.75 if lid else .35), 0, 48 if lid else 0):
                sg = 1 if lid else -1; n = 14
                rim = [V(cos(a)*2.7, 1.6+sin(a)*2.1, .34*(i%2)*1.0) for i,a in enumerate([-.42+(pi+.84)*i/n for i in range(n+1)])]; back = V(0,-.25,0); top = V(0,1.3,1.15*sg)
                for i,(a,b) in enumerate(zip(rim,rim[1:])):
                    o1, o2 = a*.72+top*.45, b*.72+top*.45
                    face([shelld,barn][i%2], a, b, o2, o1, k='Live'); face([shelld,shell][i%2], o1, o2, top, k='Live'); face([rose,purple][i%2], a, b, V(0,1.3,.1*sg), k='Live')
                face(shelld, back, rim[0], top, k='Live'); face(shelld, back, top, rim[-1], k='Live')
        blob(V(0,.35,1.0), V(.72,.72,.72), pearl, 40, 'Live'); barrier(V(0,0,0), 2.7, 3)
        light(V(0,1.6,2.0), 'cold', 11, 5)
def lantern(p, s=1.0, lit=True, hang=True, r=11, v=5):
    for h,a,b,t,c in [(0,.30,.36,.12,goldd),(.12,.25,.31,.55,lamp),(.67,.40,.36,.09,gold),(.76,.34,.08,.28,goldd)]: tube(p+Z*h*s, p+Z*(h+t)*s, a*s, b*s, c, 6, k='Live')
    for a in around(6): tube(p+(D(a)*.27+Z*.1)*s, p+(D(a)*.33+Z*.68)*s, .035*s, .035*s, goldd, 4, k='Live', caps=False)
    if hang: tube(p+Z*1.04*s, p+Z*1.5*s, .05*s, .05*s, i2, 4, k='Live')
    if lit: light(p+Z*.4*s, 'warm', r, v)
def lamp_post(p, yaw=0, h=4.2, lit=True):   # a leaning timber with a crooked arm, a lantern on it
    with at_frame(p, yaw, U(-5,5), U(-6,6)):
        bar(V(0,0,-1), V(0,0,h), .34, .34, w4, up=N); bar(V(0,-.3,h-.35), V(0,1.7,h-.05), .22, .24, w1); bar(V(0,.05,h-1.3), V(0,.95,h-.3), .16, .16, w5)
        for z in (.5,h-1.4): cyl(V(0,0,z), .27, .3, rope, n=6)
        lantern(V(0,1.5,h-1.55), 1.05, lit); barrier(V(0,0,0), .35, 3, 6)
def chain(pts, s=1.0, c=(i1,i3)):   # links along a line, each turned a quarter from the last
    L = 1.5*s; seg = 0; pos = pts[0].copy(); i = 1; k = 0
    while i < len(pts):
        rest = pts[i]-pos
        if rest.length < L: i += 1; continue
        d = rest.normalized(); m = pos+d*L*.5; x, y = axes(d); a = x if k%2 else (y*.94+x*.3).normalized()
        path_tube([m+d*(cos(t)*L*.74)+a*(sin(t)*L*.42) for t in around(8)]+[m+d*L*.74], .2*s, [c[k%2],i2,c[k%2]], 5, caps=False)
        pos += d*L; k += 1
def anchor(s=1.0):   # stands on its crown at the origin, shank up, arms along X
    oc = [i1,i2,i1,i3]
    path_tube([V(0,0,0),V(0,0,5),V(0,0,13.4)], [1.25,1.0,.78], oc, 8)
    for sg in (-1,1):   # arms and flukes
        arc = [V(sg*7.2*sin(t), 0, 7.2*(1-cos(t))-.4) for t in [i*1.30/7 for i in range(8)]]
        path_tube(arc, [1.45,1.42,1.36,1.25,1.12,.98,.82,.66], oc, 8, flat=.8)
        e = arc[-1]; d = (arc[-1]-arc[-2]).normalized(); inn = V(-sg*d.z,0,sg*d.x)
        tip, a, b, bk = e+d*2.4, e-d*1.9+N*1.9+inn*.5, e-d*1.9-N*1.9+inn*.5, e+inn*1.1-d*.4; lo = e-d*1.0-inn*.9
        for c,f in ((i4,(tip,a,bk)),(i2,(tip,bk,b)),(i1,(a,b,bk)),(i3,(tip,lo,a)),(i1,(tip,b,lo)),(i3,(a,lo,b))): face(c, *f)
    for z,r in ((12.6,.95),(10.4,1.02)): cyl(V(0,0,z), r, .5, i3, n=8)
    path_tube([V(0,-5.6,11.9),V(0,-3,11.75),V(0,0,11.7),V(0,3,11.75),V(0,5.6,11.9)], [.55,.78,.95,.78,.55], [w1,w2,w4,w2], 8)   # the stock
    for y in (-4.6,-2.2,2.2,4.6): tube(V(0,y-.25,11.74), V(0,y+.25,11.74), .92, .92, i3, 8)
    path_tube([V(1.75*sin(t),0,15.1-1.75*cos(t)) for t in around(12)]+[V(0,0,13.35)], .38, [i2,i1,i3], 6, caps=False)
def barrel(p, yaw=0, lying=False, s=1.0):
    with at_frame(p, yaw, 90 if lying else U(-4,4), 0, s):
        with at_frame(V(0,.75 if lying else 0,-.7 if lying else 0)):
            prof = [(0,.48),(.35,.6),(.7,.64),(1.05,.6),(1.4,.48)]
            for (a,ra),(b,rb) in zip(prof,prof[1:]): tube(V(0,0,a),V(0,0,b),ra,rb,[w2,w3,w1,w2,w7],10,caps=False)
            for z in (.2,1.08): cyl(V(0,0,z), .62, .12, i3, n=10)
            for z in (.03,1.36): face(w4, *ring(V(0,0,z),E,N,.48,10))
    barrier(p, .7*s, 1.4)
def crate(p, yaw=0, s=1.3, tilt=0):
    with at_frame(p, yaw, tilt, tilt*.6):
        box(V(0,0,0), s*.94, s*.94, s*.94, [w2,w3,w2,w7])
        for x in (-1,1):
            for y in (-1,1): bar(V(x*s*.45,y*s*.45,-.02), V(x*s*.45,y*s*.45,s), .17, .17, w4, up=N)
            for z in (.08,s-.08): bar(V(x*s*.45,-s*.5,z), V(x*s*.45,s*.5,z), .15, .15, w4); bar(V(-s*.5,x*s*.45,z), V(s*.5,x*s*.45,z), .15, .15, w4)
        barrier(V(0,0,0), s*.7, s)
def chest(p, yaw=0, s=1.0, open_=True):
    with at_frame(p, yaw, U(-6,4), U(-5,5), s):
        box(V(0,0,0), 1.7, 1.05, .75, [w2,w3,w1,w3])
        for x in (-.78,0,.78): box(V(x,0,-.02), .16, 1.12, .8, gold)
        with at_frame(V(0,.5,.75), 0, 62 if open_ else 0):
            pr = [(-1.04+.52*(1-cos(a)),.42*sin(a)) for a in [i*pi/5 for i in range(6)]]
            for i,((a,h),(b,g)) in enumerate(zip(pr,pr[1:])): face([w3,w2][i%2], V(-.85,a,h), V(.85,a,h), V(.85,b,g), V(-.85,b,g))
            for x in (-.85,.85): face(w4, *[V(x,a,h) for a,h in pr])
        if open_:
            for i in range(16): cyl(V(U(-.7,.7),U(-.4,.4),.62+U(0,.3)), .14, .05, gold, n=6, k='Live')
            blob(V(.2,0,.72), V(.75,.42,.32), [goldd,gold,gold], 22, 'Live')
        barrier(V(0,0,0), 1.0, 1.4)
def cannon(p, yaw=0, tilt=-8, s=1.0):
    with at_frame(p, yaw, tilt, U(-14,14), s):
        prof = [(-1.5,.2),(-1.35,.46),(-1.2,.52),(-.3,.45),(-.25,.52),(-.1,.52),(-.05,.42),(1.5,.33),(1.55,.44),(1.85,.42)]
        for (a,ra),(b,rb) in zip(prof,prof[1:]): tube(V(0,a,.55),V(0,b,.55),ra,rb,[i1,i2,i1,i3],9,caps=False)
        face(dark, *ring(V(0,1.85,.55),E,Z,.42,9)); tube(V(-.7,.1,.5), V(.7,.1,.5), .13, .13, i3, 6); tube(V(0,-1.75,.55), V(0,-1.5,.55), .17, .17, i2, 6)
        barrier(V(0,-.6,0), .7, 1); barrier(V(0,.9,0), .6, 1)
def wheel(p, r, yaw=0, depth=.32, spokes=8):   # a giant ship's wheel lying in the sand; walked over
    with at_frame(p, yaw):
        def band(a, b, z, c, n=48):
            for i in range(n):
                s, t = D(tau*i/n), D(tau*(i+1)/n); cc = c if type(c) == int else c[(i//3)%len(c)]
                face(cc, s*a+Z*z, t*a+Z*z, t*b+Z*z, s*b+Z*z); face(w5, s*b+Z*z, t*b+Z*z, t*b-Z*.5, s*b-Z*.5); face(w5, t*a+Z*z, s*a+Z*z, s*a-Z*.5, t*a-Z*.5)
        band(r*.74, r*.9, depth, [w2,w3,w2,w7]); band(r*.80, r*.84, depth+.04, gold, 48); band(r*.05, r*.2, depth+.05, [w3,w2]); band(0.01, r*.09, depth+.1, gold, 12)
        for i in range(spokes):
            d = D(tau*(i+.5)/spokes); e = Z.cross(d)
            for a,b,w1_,w2_,c in ((.19,.75,.045,.03,w3),(.36,.44,.05,.05,gold),(.89,1.0,.03,.045,w2),(1.0,1.12,.045,.032,w3)):
                q = [d*r*a-e*r*w1_, d*r*a+e*r*w1_, d*r*b+e*r*w2_, d*r*b-e*r*w2_]; face(c, *[v+Z*(depth+(.03 if c == gold else -.02)) for v in q])
                for u,v in ((q[1],q[2]),(q[3],q[0])): face(w5, u+Z*(depth-.02), v+Z*(depth-.02), v-Z*.5, u-Z*.5)
def cloth(a, b, drop, c=(sail,saild), n=9, m=5, torn=.55, belly=.9, out_=None):   # a torn sail hanging from a yard a-b
    o = out_ or Z.cross(b-a).normalized(); ph = U(0,tau); ends = [clamp(U(1-torn,1.05)+.12*sin(i*2.1)) for i in range(n+1)]
    def P(i, j): t = j/m*ends[i]; return a.lerp(b, i/n)+(b-a)*(.5-i/n)*.12*t-Z*drop*t+o*(belly*sin(t*pi*.8)*(1-.5*abs(2*i/n-1)))
    def S(i, j): t = j/m*ends[i]; return (.34*t*t, ph+t*2.5+i*.35)
    for i in range(n):
        for j in range(m):
            if (j == m-1 and random.random() < .3) or (j > 1 and random.random() < .07): continue
            face(c[(i//2+(j > 3))%2], P(i,j), P(i+1,j), P(i+1,j+1), P(i,j+1), k='Sway', sway=[S(i,j),S(i+1,j),S(i+1,j+1),S(i,j+1)])
def mast(base, top, r=.75, yards=((.55,11,6),(.82,7.5,4.5)), yaw=0, nest=True, ropes=True):
    d = (top-base).normalized(); L = (top-base).length; f = V(cos(math.radians(yaw)), sin(math.radians(yaw)))
    path_tube([base+d*L*t for t in (0,.3,.6,.85,1)], [r,r*.93,r*.8,r*.6,r*.42], [w1,w2,w4,w2,w7], 8)
    for t in (.08,.24,.42,.6,.74,.9): tube(base+d*L*t, base+d*(L*t+.45), r*1.12*(1-.45*t), r*1.12*(1-.45*t), pick([rope,roped,i3]), 8)
    for t,w,drop in yards:
        c = base+d*L*t; y = (f+Z*U(-.12,.12)).normalized()
        path_tube([c-y*w/2, c-y*w*.2, c+y*w*.2, c+y*w/2], [.16,.27,.27,.16], [w2,w3,w4], 6)
        for q in (-.42,-.2,.2,.42): tube(c+y*w*q-y*.15, c+y*w*q+y*.15, .33, .33, rope, 6)
        if drop: cloth(c-y*w*.45, c+y*w*.45, drop)
    if nest:
        c = base+d*L*.66
        with of_kind('Solid'): cyl(c, .9, 1.1, [w2,w3,w1], 1.45, 8); cyl(c+Z*1.1, 1.55, .16, w4, n=8)

# ---- a ship: planks over ribs, whole or broken ----
class Hull:
    # t 0 stern .. 1 bow along +Y (its middle at the origin), u 0 keel .. 1 rail
    def __init__(s, L, B, H, keel=-3.0, strakes=16, seed=1): s.L, s.B, s.H, s.keel, s.strakes, s.r = L, B/2, H, keel, strakes, random.Random(seed)
    def half(s, t): return s.B*max(.02, (.74+.26*smooth(0,.34,t)) if t < .5 else 1-clamp((t-.5)/.5)**2.7)
    def low(s, t): return s.keel+s.H*(.42*clamp((t-.80)/.20)**2+.18*clamp((.10-t)/.10)**2)
    def rail(s, t): return s.keel+s.H*(1+.20*(2*t-1)**2+.05*t)
    def p(s, t, u, side, inset=0.0):
        b, k, g = s.half(t), s.low(t), s.rail(t); f = u/.62
        if f < 1: x, z = b*sin(f*pi/2)**.8, .52*(1-cos(f*pi/2))
        else: v = (u-.62)/.38; x, z = b*(1-.11*v*v), .52+.48*v
        q = V(side*max(0,x-inset), (t-.5)*s.L, k+(g-k)*z+(inset*.6 if u < .3 else 0)); return q
    def skin(s, t0=0.0, t1=1.0, u0=0.0, whole=None, ragged=.05, col=None, stripe=None, ports=(), miss=.03, seglen=8.5, thick=.16, lo=False):
        whole = whole or (lambda t,u,side: True); col = col or woods; r = s.r
        for side in (-1,1):
            for i in range(s.strakes):
                a, b = i/s.strakes, (i+1)/s.strakes
                if b <= u0: continue
                n = max(2, round(s.L*(t1-t0)/seglen)); lo_, hi = t0+(r.uniform(0,ragged) if t0 > 0 else 0), t1-(r.uniform(0,ragged) if t1 < 1 else 0)
                cuts = [lo_]+[t0+(j+(i*.37)%1+r.uniform(-.12,.12))/n*(t1-t0) for j in range(0,n)]+[hi]; base = i*5+r.randint(0,2)
                cuts = sorted(c for c in cuts if lo_ <= c <= hi)
                for c,d in zip(cuts,cuts[1:]):
                    if d-c < .004 or not whole((c+d)/2, (a+b)/2, side) or r.random() < miss: continue
                    if any(abs((c+d)/2-pt) < .55/n and a <= pu < b for pt,pu in ports):   # a gunport: frame and dark inside
                        q = [s.p(c,a,side),s.p(d,a,side),s.p(d,b,side),s.p(c,b,side)]; face(dark, *[v-V(side*.5,0,0) for v in q])
                        for e,f in ((0,1),(1,2),(2,3),(3,0)): bar(q[e], q[f], .2, .34, w5)
                        continue
                    o = thick+r.uniform(-.03,.05); g = .006/n; w = (b-a)*.03; colour = stripe[1] if stripe and stripe[0] <= (a+b)/2 < stripe[0]+1.6/s.strakes else col[base%len(col)] if r.random() < .6 else r.choice(col)
                    I = [s.p(c+g,a+w,side), s.p(d-g,a+w,side), s.p(d-g,b-w,side), s.p(c+g,b-w,side)]
                    nn = (I[1]-I[0]).cross(I[3]-I[0]); nn = nn.normalized() if nn.length > 1e-5 else E*side
                    if nn.x*side < 0: nn = -nn
                    warp = [r.uniform(-.05,.07) for _ in range(4)]; O = [v+nn*(o+x) for v,x in zip(I,warp)]
                    face(colour, *(O if side > 0 else reversed(O)))
                    if not lo:
                        face(w5, *I)
                        for e in range(4): face(w4, I[e-1], I[e], O[e], O[e-1])
    def ribs(s, t0, t1, step=2.6, top=lambda t,side: 1.0, w=.46, inset=.35, col=(rib,ribd,rib,ribd)):
        n = max(1, round((t1-t0)*s.L/step))
        for j in range(n+1):
            t = t0+(t1-t0)*j/n
            for side in (-1,1):
                e = top(t, side)
                if e <= .05: continue
                m = max(3, int(e*11)); pts = [s.p(t, .02+(e-.02)*i/m, side, inset) for i in range(m+1)]
                path_tube(pts, [w*(1-.25*i/m) for i in range(m+1)], list(col), 4)
        a, b = s.p(t0,0,1), s.p(t1,0,1); k = 14
        path_tube([V(0,(t0+(t1-t0)*i/k-.5)*s.L,s.low(t0+(t1-t0)*i/k)) for i in range(k+1)], .62, [w4,w5,w4,w5], 4)
    def deck_z(s, t, u=.86): return s.p(t,u,1).z
    def deck(s, t0, t1, u=.86, ragged=.02, col=(w3,w6,w2,w3,w7), whole=None, w=.74):
        n = int(s.B*2/w); r = s.r
        for i in range(n):
            x = -s.B+(i+.5)*w; ts = [t0+(t1-t0)*j/12 for j in range(13)]; ts[0] += r.uniform(0,ragged)*(t0 > 0); ts[-1] -= r.uniform(0,ragged)*(t1 < 1)
            j = 0
            while j < 12:
                k = min(12, j+r.choice([2,3,4])); a, b = ts[j], ts[k]; j = k
                if min(s.p(a,u,1).x, s.p(b,u,1).x) < abs(x)+w*.4 or (whole and not whole((a+b)/2, x)): continue
                z = r.uniform(-.03,.04); za, zb, zm = s.deck_z(a,u)+z, s.deck_z(b,u)+z, 0
                bar(V(x,(a-.5)*s.L+.03,za-.1), V(x,(b-.5)*s.L-.03,zb-.1), w-.06, .2, r.choice(col))
    def rails(s, t0, t1, col=w4, whole=None, cap=.5):
        n = max(1, round((t1-t0)*s.L/2.4))
        for side in (-1,1):
            for j in range(n):
                a, b = t0+(t1-t0)*j/n, t0+(t1-t0)*(j+1)/n
                if whole and not whole((a+b)/2, side): continue
                bar(s.p(a,1,side)+Z*.1, s.p(b,1,side)+Z*.1, cap, .28, col)
                bar(s.p(a,.995,side)-Z*1.3-V(side*.2,0,0), s.p(a,1,side)-V(side*.2,0,0), .26, .26, w5, up=N)
    def window(s, x, y, z, w, h, on, posts=True):
        up = [(-1,-.05),(1,-.05),(1,.45),(.6,.8),(0,.95),(-.6,.8),(-1,.45)]
        face(window if on else teald, *[V(x+a*w,y,z+b*h) for a,b in up], k='Live'); face(window2 if on else dark, *[V(x+a*w,y,z+b*h) for a,b in ((-1,-1),(1,-1),(1,-.05),(-1,-.05))], k='Live')
        if posts:
            for a,b in zip(up,up[1:]+up[:1]):
                if a[1] >= .4 or b[1] >= .4: bar(V(x+a[0]*w*1.06,y-.06,z+a[1]*h), V(x+b[0]*w*1.06,y-.06,z+b[1]*h), .16, .2, w5, up=N)
            for a in (-1.05,0,1.05): bar(V(x+a*w,y-.06,z-h), V(x+a*w,y-.06,z+h*(.9 if a == 0 else .5)), .16, .16, w5, up=N)
            for b in (-1,-.05): bar(V(x-w,y-.06,z+b*h), V(x+w,y-.06,z+b*h), .16, .16, w5)
    def transom(s, rows=((.55,5),(.80,5)), trim=gold, body=(red,redd,red), lit=.7, lanterns=2, crest=.2, turrets=True):
        # the stern, facing -Y: boards, a gallery with a railing for every row of windows, a turret at each corner, and
        # over it a curved crest with a gilt compass and the lanterns
        n = 18; y = -s.L/2-.12; r = s.r; H = s.H; k = H/28
        lev = [s.p(0, i/n, 1) for i in range(n+1)]; top = lev[-1]
        for a,b in zip(lev,lev[1:]): face(r.choice(woods if a.z < s.keel+H*.44 else body), V(-a.x,y,a.z), V(a.x,y,a.z), V(b.x,y,b.z), V(-b.x,y,b.z))
        first = s.p(0,rows[0][0],1).z-H*.09
        for ri,(u,count) in enumerate(rows):
            q = s.p(0,u,1); W = q.x*1.62; h = H*.07; w = W/count; o = (1.5+.5*ri)*max(.6,k)
            for i in range(count):
                x = -W/2+(i+.5)*w; on = r.random() < lit; s.window(x, y-.14, q.z, w*.33, h, on)
                if on and i%2 == 0: light(V(x,y-3,q.z), 'warm', 9+7*k, 4)
            z = q.z-h*1.45   # the gallery: a floor on brackets, balusters, a gilt rail
            bar(V(-W/2-.6,y-o/2,z), V(W/2+.6,y-o/2,z), o, .35*max(.7,k), w4); bar(V(-W/2-.7,y-o,z+.1), V(W/2+.7,y-o,z+.1), .3, .4*max(.7,k), trim); bar(V(-W/2-.7,y-o,z+h*.72), V(W/2+.7,y-o,z+h*.72), .3, .22, trim)
            for i in range(count*3+1): x = -W/2-.5+(W+1)*i/(count*3); cyl(V(x,y-o,z), .11*max(.8,k), h*.7, w6, .07*max(.8,k), 5)
            for i in range(count+1): x = -W/2+i*w; bar(V(x,y-.2,z), V(x,y-.2,q.z+h*1.25), .4*max(.7,k), .5, trim if i in (0,count) else w4, up=N); face(w4, V(x-.15,y,z-h*.9), V(x-.15,y-o*.9,z), V(x-.15,y,z)); face(w5, V(x+.15,y,z-h*.9), V(x+.15,y,z), V(x+.15,y-o*.9,z))
            bar(V(-W/2-.3,y-.3,q.z+h*1.3), V(W/2+.3,y-.3,q.z+h*1.3), .5, .34, trim)
        if turrets:
            for sx in (-1,1):
                rad = H*.085; cx = sx*(s.p(0,.7,1).x+rad*.15); cy = y+rad*.4; zt = top.z+H*.02
                tube(V(cx*.96,cy,first-H*.10), V(cx,cy,first), .1, rad*1.12, [w4,w5], 8); tube(V(cx,cy,first), V(cx,cy,zt), rad, rad, list(body)+[body[0]], 8, turn=pi/8)
                for z in (first,(first+zt)/2,zt): tube(V(cx,cy,z-.2), V(cx,cy,z+.25), rad*1.14, rad*1.14, trim, 8, turn=pi/8)
                for lo,hi in ((first,(first+zt)/2),((first+zt)/2,zt)):
                    for a in (-pi/2,-pi/2+sx*pi/4,-pi/2+sx*pi/2):
                        d = D(a); e = Z.cross(d); m = V(cx,cy,(lo+hi)/2)+d*(rad*.955); hw, hh = rad*.21, (hi-lo)*.25; on = r.random() < lit
                        face(window if on else teald, *[m+e*x*hw+Z*z*hh for x,z in ((-1,.1),(1,.1),(1,.6),(0,1.1),(-1,.6))], k='Live'); face(window2 if on else dark, *[m+e*x*hw+Z*z*hh for x,z in ((-1,-1),(1,-1),(1,.1),(-1,.1))], k='Live')
                        fr = [m+d*.06+e*x*hw*1.08+Z*z*hh for x,z in ((-1,-1.05),(1,-1.05),(1,.6),(0,1.14),(-1,.6))]
                        for u,v in zip(fr,fr[1:]+fr[:1]): bar(u, v, .13*max(.6,k), .16, trim, up=d)
                        bar(m+d*.06-Z*hh, m+d*.06+Z*hh, .1*max(.6,k), .12, w5, up=d)
                        for z in (-.45,.1): bar(m+d*.06-e*hw+Z*z*hh, m+d*.06+e*hw+Z*z*hh, .1*max(.6,k), .1, w5)
                tube(V(cx,cy,zt+.2), V(cx,cy,zt+H*.07), rad*1.25, rad*.55, [teald,teal], 8, turn=pi/8); tube(V(cx,cy,zt+H*.07), V(cx,cy,zt+H*.13), rad*.55, .05, [teal,teald], 8, turn=pi/8); blob(V(cx,cy,zt+H*.135), V(.4,.4,.5)*max(.6,k), gold, 10, 'Live')
        m = 16; ch = H*crest; P = [V(top.x*(1-2*i/m), y-.1, top.z+ch*(.25+.75*sin(pi*i/m)**1.6)+(ch*.16 if i in (0,m) else 0)) for i in range(m+1)]
        for a,b in zip(P,P[1:]): face(r.choice(body), V(a.x,y-.1,top.z-.2), V(b.x,y-.1,top.z-.2), b, a); face(w4, V(b.x,y+.5,top.z-.2), V(a.x,y+.5,top.z-.2), a+N*.6, b+N*.6)
        path_tube([p+N*.25 for p in P], .55*max(.55,k), [trim,goldd], 6); bar(V(-top.x-.4,y-.3,top.z), V(top.x+.4,y-.3,top.z), .8, .5*max(.7,k), trim)
        c = V(0,y-.35,top.z+ch*.5); cr = ch*.34
        path_tube([c+V(cos(a)*cr,0,sin(a)*cr) for a in around(16)]+[c+V(cr,0,0)], cr*.12, gold, 5, caps=False)
        for i,a in enumerate(around(8)): d = V(cos(a),0,sin(a)); e = V(-sin(a),0,cos(a)); t = c+d*cr*(1.45 if i%2 == 0 else .95); face(gold, c-N*.1, c+d*cr*.3-e*cr*.17, t, k='Live'); face(goldd, c-N*.1, t, c+d*cr*.3+e*cr*.17, k='Live')
        for i in range(lanterns):
            t = (i+.5)/lanterns if lanterns > 1 else .5; p = P[round(t*m)]; ls = 1.1+1.2*k; cyl(p, .12+.1*k, .6+k, goldd, n=6); lantern(p+Z*(.6+k), ls, True, False, 10+9*k, 6)

# ---- the kelp forest's own ----
def ribbon(p, d, l, w, c, sw, up=1.0, k='Sway'):   # one long broad blade, folded along its middle, winding as it goes up and out
    n = 7; e = Z.cross(d); prev = None; t0 = U(0,tau); wind = U(.10,.17)*pick([-1,1]); curl = U(-.5,.5)
    for i in range(n+1):
        t = i/n; q = p+d*l*(.62*t+.07*sin(t*6.5+t0)*t)+e*l*wind*(sin(t*5.2+t0)-sin(t0))+Z*l*up*(.95*t-.62*t**2.6)
        a = curl+.75*sin(t*4.6+t0); ww = w*(.30+.70*sin(pi*min(1,.10+t*.80)))*(1 if t < .8 else 1-(t-.8)/.2*.97); x = (e*cos(a)+(Z*.85-d*.45)*sin(a))*ww*.5; m = q-(d*.5+Z*.5)*ww*.16; s = sw(t); now = (q-x, m, q+x, s)
        if prev: face(c[0], prev[0], prev[1], now[1], now[0], k=k, sway=[prev[3],prev[3],s,s]); face(c[1], prev[1], prev[2], now[2], now[1], k=k, sway=[prev[3],prev[3],s,s])
        prev = now
def giant_kelp(p, h=20.0, s=1.0, stems=4):   # towering, broad gold and green ribbons all the way up
    for j in range(stems):
        a0 = j*tau/stems+U(-.5,.5); q = p+D(a0)*(.5+.5*s)*(j > 0); ph = U(0,tau); hh = h*U(.65,1.05); lean = D(U(0,tau))*U(.02,.09)*hh; tw = U(0,tau); n = max(5, int(hh/2.1))
        def mid(t): return q+lean*t*t+D(tw+t*5)*.5*s*sin(t*pi)+Z*(hh*t-.4)
        def sw(t): return (.05*hh*t**1.4, ph+t*3)
        for i in range(n):
            t, T = i/n, (i+1)/n; A, B = mid(t), mid(T); d = D(tw+i*2.4); e = Z.cross(d); w = .16*s*(1.15-.6*t); f = d*w
            face(gk5, A-e*w, A+f, B+f, B-e*w, k='Sway', sway=[sw(t),sw(t),sw(T),sw(T)]); face(gk1, A+f, A+e*w, B+e*w, B+f, k='Sway', sway=[sw(t),sw(t),sw(T),sw(T)]); face(gk5, A+e*w, A-e*w, B-e*w, B+e*w, k='Sway', sway=[sw(t),sw(t),sw(T),sw(T)])
            m, r = sw(t); l = s*(8.2-3.4*t)*U(.75,1.15); c = pick([(gk3,gk4),(gk3,gk4),(gk1,gk2),(gk5,gk1),(gk1,gk2)])
            ribbon(A, d, l, s*U(1.0,1.5)*(1.1-.3*t), c, lambda u: (m+.07*l*u*u, r+u*1.8), U(.65,1.15))
def fan(p, s=2.0, yaw=0.0, c=None):   # a sea fan: a pleated half disc on a short stem
    a, b, l = c or pick([(fan_,fand,fanl)]*5+[(purple,purpled,jt)])
    with at_frame(p, yaw, U(-8,8), U(-8,8)):
        n = 28; ph = U(0,tau); base = Z*.42*s; tube(V(0,0,-.2), base, .10*s, .13*s, b, 6, k='Live')
        def P(i, r):   # the ribs fold it a little; its edge goes in and out in lobes
            t = -1.8+3.6*i/n; lobe = abs(sin(t*2.6+ph)); w = (.86+.17*lobe**.6+.03*(i%2))*(1-.12*abs(t/1.8)**3); return base+V(sin(t)*r*w, (.035 if i%2 else -.035)*r+.20*r*r*cos(ph+t*.8), cos(t)*r*w)*s
        def S(r): return (.05*s*r*r, ph+r)
        for i in range(n):
            for (r0,r1),cc in zip(((.0,.30),(.30,.58),(.58,.82),(.82,1.0)), ((b,b),(a,b),(a,a),(l,a))):
                q = [P(i,r0),P(i+1,r0),P(i+1,r1),P(i,r1)] if r0 else [base,P(i+1,r1),P(i,r1)]; face(cc[(i//2)%2], *q, k='Sway', sway=[S(r0)]*(2 if r0 else 1)+[S(r1)]*2)
        for i in range(2,n,4): path_tube([base,P(i,.35)-N*.04*s,P(i,.7)-N*.04*s,P(i,.93)-N*.04*s], [.05*s,.04*s,.03*s,.015*s], b, 4, 'Live', caps=False)
fan_ = C['fan']   # the colour; the shape has its name now
def great_brain(p, s=3.0, c=None):   # a boulder of brain coral, winding ridges deep enough to see from above
    a, b = c or (C['bra'],C['brad']); rows, n = int(12+s*5.5), int(30+s*17); o = V(U(0,50),U(0,50),U(0,50))
    def f(v): q = v*s+o; w = q.x+.62*sin(q.y*1.25+.7*sin(q.z*1.1))+.42*sin(q.z*1.9+q.x*.6)+.8*sin(q.y*.45+q.z*.5); return sin(w*4.3+1.6*sin(q.y*1.7+q.z*.8))
    def P(j, i): t = j/rows*1.72; v = V(sin(t)*cos(i*tau/n), sin(t)*sin(i*tau/n), cos(t)); g = smooth(-.55,.25,f(v)); return p+V(v.x*s,v.y*s,v.z*s*.86+.10*s)+v*(.30*g-.15)*min(1.7,s**.5), g
    g = [[P(j,i) for i in range(n)] for j in range(rows+1)]
    for j in range(rows):
        for i in range(n):
            q = [g[j][i-1],g[j+1][i-1],g[j+1][i],g[j][i]]; m = sum(v[1] for v in q)/4; q = q[1:] if j == 0 else q
            if m > .75 or m < .25: face(a if m > .5 else b, *[v[0] for v in q], k='Live')
            else:
                for tri in ((q[0],q[1],q[2]),(q[0],q[2],q[3])) if len(q) == 4 else (q,): face(a if sum(v[1] for v in tri)/3 > .5 else b, *[v[0] for v in tri], k='Live')
    barrier(p, s*.95, s*.8, 10)
def pearl_clam(p, yaw=0, s=1.0):   # as wide as a house, open round its pearl; faces -Y of its yaw
    with at_frame(p, yaw, scale=s):
        n = 44; ribs = 7
        def lid(inner, up):
            def P(i, r):
                t = -1.42+2.84*i/n; rib = cos(t/1.42*pi*ribs); w = 1+.055*rib-.10*(1-cos(t))+.03; e = 3.35*w*r; dish = .95*(1-(r-.12)**2)+.16*rib*r+(-.13 if inner else .05)
                return V(sin(t)*e*1.12, -cos(t)*e, -dish if up < 0 else dish)   # the hinge at the origin, the fan toward -Y
            return P
        for sg,pit,h in ((-1,4,1.05),(1,-68,1.25)):
            with at_frame(V(0,1.7,h), 0, pit):
                I, O = lid(True, sg), lid(False, sg); rs = [.06,.3,.55,.78,1.0]
                for i in range(n):
                    for q,(a,b) in enumerate(zip(rs,rs[1:])):
                        band = [cinl,cin,cin,cind][q]; face(band if i%2 or q < 1 else [cinl,cinl,cin,cin][q], I(i,a), I(i+1,a), I(i+1,b), I(i,b), k='Live')
                        face([cout,coutd][(i//3)%2] if q < 3 else cout, O(i,a), O(i+1,a), O(i+1,b), O(i,b), k='Live')
                    face(barn, I(i,1), I(i+1,1), O(i+1,1), O(i,1), k='Live')
                for i in (0,n): face(coutd, I(i,.06), I(i,1), O(i,1), O(i,.06), k='Live')
        blob(V(0,2.0,.9), V(1.5,.9,.95), [r1,r2,r3], 20)
        for f in icosphere(V(0,-.35,1.55), 1.02): face(pearl, *f, k='Live')
        barrier(V(0,-.6,0), 3.5, 3, 10); light(V(0,-1.9,2.5), 'warm', 9*s, 7); light(V(0,1.0,3.2), 'warm', 5*s, 3)
def icosphere(p, r, sub=2):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r); o = [[p+v.co for v in f.verts] for f in bm.faces]; bm.free(); return o
def jelly(k, s=1.0, seed=0):   # at its own origin, its bell up; the arms trail below
    r = random.Random(seed); n = 14; prof = [(0,1.02),(.42,.90),(.78,.62),(1.0,.22),(1.08,-.14),(.98,-.30)]
    rg = [[V(cos(a)*q*s*(1+.05*(i%2)*(z < .1)), sin(a)*q*s*(1+.05*(i%2)*(z < .1)), (z-.10*(i%2)*(z < -.2))*s) for i,a in enumerate(around(n))] for q,z in prof if q]
    for i in range(n): face(jl, V(0,0,prof[0][1]*s), rg[0][i-1], rg[0][i], k=k)
    for j,(a,b) in enumerate(zip(rg,rg[1:])):
        for i in range(n): face([jl,jb,jb,jd][j] if i%2 else [jb,jb,jd,jb][j], a[i-1], b[i-1], b[i], a[i], k=k)
    face(lamp, *[v*.86+Z*.04*s for v in reversed(rg[-1])], k=k)
    def arm(a, d, l, w, c):
        m = 7; e = D(a+pi/2); ph = r.uniform(0,tau); prev = None
        for i in range(m+1):
            t = i/m; q = D(a)*d*s*(1-.25*t)+Z*(-.2-l*t)*s; x = (e*cos(t*3+ph)+D(a)*sin(t*3+ph))*w*s*(1-.75*t); now = (q-x, q+x, (.24*s*l*.5*t*t+.02, ph+t*4))
            if prev: face(c[i%2], prev[0], prev[1], now[1], now[0], k=k, sway=[prev[2],prev[2],now[2],now[2]])
            prev = now
    for i in range(10): arm(i*tau/10, .8, r.uniform(1.7,2.7), .055, (jt,jb))
    for i in range(5): arm(i*tau/5+.3, .32, r.uniform(1.5,2.2), .17, (jl,jt))
def arch(p, yaw, rx, rz, w=2.4, grow=1.0):   # a bridge of rock one walks under, thick with coral
    with at_frame(p, yaw):
        pts = [V(cos(a)*rx, .8*sin(a*2.3), sin(a)*rz) for a in [pi*i/19 for i in range(20)]]
        for i,q in enumerate(pts):
            f = 1.25-.38*sin(pi*i/19); blob(q+V(0,U(-.4,.4),0), V(w*f*U(.95,1.2),w*f*U(.95,1.25),w*f*U(.9,1.1)), [r4,r4,r1,r2,r3], 20)
            if random.random() < grow and 1 < i < 18:
                top = q+Z*w*f*.82
                for _ in range(1+i%2): pick([coral,coral,pipes,table,tuft])(top+V(U(-.9,.9),U(-1,1),-.15), U(.8,1.4))
                if i%4 == 1: barnacles(q-N*w*f*.95, (-N+Z*.1).normalized(), 9, 1.1, 1.5); barnacles(q+N*w*f*.95, (N+Z*.1).normalized(), 9, 1.1, 1.5)
        for sg in (-1,1): barrier(V(sg*rx,0,0), w*1.35, 4); blob(V(sg*(rx+w*.8),U(-1,1),.2), V(w*1.3,w*1.5,w*1.2), [r4,r1,r2,r3], 20); barrier(V(sg*(rx+w*.8),0,0), w*1.4, 3)
        c = pts[10]-Z*(w*.78); tube(c, c-Z*1.1, .06, .06, rope, 4); lantern(c-Z*2.5, 1.35, True, True, 14, 6)
def vent(p, s=1.0, on_=True):   # a chimney of rock the bubbles come out of, blue at the bottom of it
    n = 9; pr = [(0,1.15),(.5,.8),(1.0,.55),(1.35,.62),(1.38,.40),(1.0,.30)]; rg = [[p+D(a)*r*s*(1+.12*sin(i*2.3+z*4))+Z*(z*s-.1) for i,a in enumerate(around(n))] for z,r in pr]
    for j,(a,b) in enumerate(zip(rg,rg[1:])): join(a, b, [r1,r2,r1,r4,r3] if j < 3 else r4)
    face(aqua, *rg[-1], k='Live'); barrier(p, .95*s, 1.4)
    for _ in range(3): a = U(0,tau); pick([pipes,tuft,coral])(p+D(a)*1.25*s, U(.5,.8))
    light(p+Z*1.9*s, 'cold', 7, 3.5); record('bubbles', p+Z*1.3*s)
def whelk(p, yaw=0, s=5.0):   # a giant sea snail's shell lying on its side, its mouth toward -Y and lit inside; s: the mouth's radius
    with at_frame(p, yaw, scale=s):
        ax = V(.93,0,.36).normalized(); v = -N; u = ax.cross(v).normalized(); u = u if u.z < 0 else -u; R, H, turns, per, n = .92, 2.5, 5, 20, 16; prev = None; m = turns*per
        def ring_at(i, grow=1.0, back=0.0):
            t = i*tau/per; k_ = .575**(turns-i/per); o = u*cos(t)+v*sin(t); c = ax*(H*(1-k_)-1.0)+o*R*k_+Z*(R+1.0)
            return c-v*back, o, k_, [c-v*back+(o*cos(a)*(1.0+.05*cos(a*5))+ax*sin(a)*1.18)*k_*grow for a in around(n)]
        for i in range(m+1):
            c, o, k_, now = ring_at(i)
            if prev:
                for j in range(n):
                    band = [cout,cout,orange if i%5 < 3 else coutd,cout,shell,cout,coutd,cout,cout,orange if i%7 < 4 else coutd,cout,shell,cout,coutd,cout,cout][j]; face(band, prev[j-1], prev[j], now[j], now[j-1], k='Live')
            if i%3 == 0 and i > per: d = (o*.80+ax*.66).normalized(); q = c+d*k_*1.02; tube(q-d*.08*k_, q+d*.34*k_, .17*k_, .015, shell, 6, k='Live')
            prev = now
        c, o, k_, last = ring_at(m); lip = [c+(q-c)*1.26+v*.16 for q in last]; prev = last
        join(last, lip, [cout,shell], 'Live'); prev = lip
        for f,back,cc in ((.95,.06,[cin,rose]),(.86,.42,[cind,rose]),(.74,.85,[purpled,cind]),(.60,1.3,[dark,purpled]),(.50,1.6,dark)): now = [c+(q-c)*f-v*back+E*0 for q in last]; join(prev, now, cc, 'Live'); prev = now
        face(hole, *prev, k='Live'); w = world(c+v*.25-Z*.15); q = c-o*0+Z*.86; tube(q, q-Z*.16, .012, .012, rope, 4); lantern(q-Z*.47, .30, False, False)
    records.append('warm|%.3f|%.3f|%.3f|16|9'%(w.x,w.z,w.y)); return world
# ---- the port's own ----
def arched(P, x0, x1, z0, z1, cx, hw, zs, c, trim=None, depth=.35, n=8):   # a wall from x0 to x1 with an arch cut in it; P(x, z, in) is a point on it
    arc = [(cx-hw,z0),(cx-hw,zs)]+[(cx-hw*cos(pi*i/n),zs+hw*sin(pi*i/n)) for i in range(1,n)]+[(cx+hw,zs),(cx+hw,z0)]
    for a,b in ((x0,cx-hw),(cx+hw,x1)):
        if b-a > .01: face(pick(c), P(a,z0,0), P(b,z0,0), P(b,z1,0), P(a,z1,0))
    for (a,h),(b,g) in zip(arc[1:-1],arc[2:-1]): face(pick(c), P(a,h,0), P(b,g,0), P(b,z1,0), P(a,z1,0))
    for (a,h),(b,g) in zip(arc,arc[1:]): face(tr2 if trim else c[-1], P(a,h,0), P(a,h,depth), P(b,g,depth), P(b,g,0))
    if trim:
        o = [(cx+(a-cx)*(1+.20/hw*1.2), h if h <= zs else zs+(h-zs)*(1+.24/hw)) for a,h in arc]
        for i,((a,h),(b,g),(e,f),(u,v)) in enumerate(zip(arc,arc[1:],o,o[1:])): face(trim[i%2], P(a,h,-.09), P(b,g,-.09), P(u,v,-.09), P(e,f,-.09)); face(trim[1], P(e,f,-.09), P(u,v,-.09), P(u,v,0), P(e,f,0)); face(trim[1], P(a,h,-.09), P(a,h,0), P(b,g,0), P(b,g,-.09))
    return arc
def window_at(P, x, z, w, h, lit=True, shutters=(sh1,sh2), arch_=False, sill=True):
    top = [(x+w/2*cos(a),z+h/2-(w/2 if arch_ else 0)+(w/2*sin(a) if arch_ else 0)) for a in [pi*i/6 for i in range(7)]] if arch_ else [(x+w/2,z+h/2),(x-w/2,z+h/2)]
    face(window if lit else r4, *[P(a,b,-.03) for a,b in [(x-w/2,z-h/2),(x+w/2,z-h/2)]+top], k='Live')
    def b_(x0,z0,x1,z1,o0,o1,c): q = [P(x0,z0,o0),P(x1,z0,o0),P(x1,z1,o0),P(x0,z1,o0)]; r = [P(x0,z0,o1),P(x1,z0,o1),P(x1,z1,o1),P(x0,z1,o1)]; join(r, q, c); face(c, *q)
    t = .13
    for a in (x-w/2-t/2,x+w/2+t/2): b_(a-t/2,z-h/2-t,a+t/2,z+h/2-(w/2 if arch_ else 0)+t,-.12,0,tr1)
    if arch_:
        for (a,b),(c,d) in zip(top,top[1:]): u = [(q[0]+(q[0]-x)*2*t/w,q[1]+(q[1]-(z+h/2-w/2))*2*t/w) for q in ((a,b),(c,d))]; face(tr1, P(a,b,-.12), P(c,d,-.12), P(*u[1],-.12), P(*u[0],-.12)); face(tr2, P(*u[0],-.12), P(*u[1],-.12), P(*u[1],0), P(*u[0],0))
    else: b_(x-w/2-t,z+h/2,x+w/2+t,z+h/2+t*1.3,-.14,0,tr1)
    if sill: b_(x-w/2-t*1.6,z-h/2-t*1.5,x+w/2+t*1.6,z-h/2,-.24,0,tr1)
    b_(x-.04,z-h/2,x+.04,z+h/2,-.08,-.03,w4); b_(x-w/2,z-.04+h*.08,x+w/2,z+.04+h*.08,-.08,-.03,w4)
    if shutters:
        for s in (-1,1):
            a0, a1 = x+s*(w/2+t), x+s*(w/2+t+w*.50); o1 = -.08-U(0,.22); q = [(a0,z-h/2,-.05),(a1,z-h/2,o1),(a1,z+h/2-(w*.2 if arch_ else 0),o1),(a0,z+h/2-(w*.2 if arch_ else 0),-.05)]; f = [P(*v) for v in q]; bb = [P(v[0],v[1],v[2]-.07) for v in q]; join(f, bb, shutters[1]); face(shutters[0], *bb)
            for j in range(5): zz = z-h/2+h*(j+.6)/5.6; face(shutters[1], P(a0+(a1-a0)*.14,zz,-.05+(o1+.05)*.14-.085), P(a0+(a1-a0)*.86,zz,-.05+(o1+.05)*.86-.085), P(a0+(a1-a0)*.86,zz+h*.07,-.05+(o1+.05)*.86-.085), P(a0+(a1-a0)*.14,zz+h*.07,-.05+(o1+.05)*.14-.085))
def tiles(a, b, c, d, rows=6, w=.55, cs=(te1,te1,te2,te3)):   # a tiled slope: eave a-b, ridge d-c
    n = max(3, round((b-a).length/w)); up = (b-a).cross(d-a).normalized(); up = up if up.z > 0 else -up
    for j in range(rows):
        t0, t1 = j/rows, (j+1)/rows
        for i in range(n):
            u, v = i/n, (i+1)/n; m = (u+v)/2; f = lambda x,t,h: (a.lerp(b,x)).lerp(d.lerp(c,x),t)+up*h; cc = pick(cs)
            face(cc, f(u,t0,.05), f(m,t0,.19), f(m,t1,.12), f(u,t1,0)); face(cc, f(m,t0,.19), f(v,t0,.05), f(v,t1,0), f(m,t1,.12)); face(te2, f(u,t0,.05), f(v,t0,.05), f(m,t0,.19))
    face(w5, a-up*.06, d-up*.06, c-up*.06, b-up*.06); tube(d+up*.05, c+up*.05, .16, .16, [te1,te2], 6)
def drape(p, d, l, n=5, w=.9, c=((k1,k2),(gk1,gk2),(k2,k4))):   # weed hanging from an edge
    e = Z.cross(d)
    for i in range(n):
        q = p+e*w*(i/(max(1,n-1))-.5); m = 5; ph = U(0,tau); prev = None; L = l*U(.55,1.1); cc = pick(c); b = U(.10,.2)
        for j in range(m+1):
            t = j/m; r = q+d*(.10+.12*sin(t*5+ph))-Z*L*t; ww = b*(1-.7*t); s = (.10*L*t*t, ph+t*2); now = (r-e*ww, r+e*ww, s)
            if prev: face(cc[j%2], prev[0], prev[1], now[1], now[0], k='Sway', sway=[prev[2],prev[2],s,s])
            prev = now
def wall_lamp(p, d, s=1.0, lit=True):   # an iron arm on a wall with a lantern on it
    q = p+d*.95*s; path_tube([p,p+d*.45*s+Z*.28*s,q+Z*.12*s], .05*s, i3, 5, caps=False); bar(p-Z*.3*s, p+Z*.35*s, .16, .08, i3, up=d); lantern(q-Z*1.05*s, .85*s, lit, True, 12, 5)
def house(p, yaw, w, d, c, floors=1, ground='arcade', top='gable', bays=3, balcony=False, wear=1.0, lit=.6, lamp=True):
    # a painted town house; its front looks toward -Y of its yaw; ground: arcade, door, shop; top: gable, curved, eaves
    with at_frame(p, yaw, U(-1.0,1.0), U(-1.6,1.6)):
        G, F = 3.7, 3.2; H = G+F*floors; hw, hd = w/2, d/2; b = w/bays
        def side(o, u):   # points on a wall whose middle is o, going along u, inward -normal
            nrm = V(u.y,-u.x); return lambda x, z, i=0.0: o+u*x+Z*z-nrm*i
        front = side(V(0,-hd),E)
        dark_ = {c[0]:c[1]}.get(c[0], c[1])
        # the ground floor
        for i in range(bays):
            x0 = -hw+b*i; cx = x0+b/2; is_door = ground != 'arcade' and i == (bays//2)
            if ground == 'arcade':
                arched(front, x0, x0+b, -.6, G, cx, b*.34, G*.52, c, (tr1,tr2), 1.0)
                arched(lambda x,z,o=0: front(x,z,2.6+o), x0, x0+b, -.6, G, cx, .52, 1.75, (c[1],c[1]), (tr1,tr2), .2) if i%2 else [face(c[1], front(x0,-.6,2.6), front(x0+b,-.6,2.6), front(x0+b,G,2.6), front(x0,G,2.6)), window_at(lambda x,z,o=0: front(x,z,2.6+o), cx, 1.75, .85, 1.1, True, None)]
                if i%2: face(w4, front(cx-.52,-.6,2.75), front(cx+.52,-.6,2.75), front(cx+.52,2.3,2.75), front(cx-.52,2.3,2.75)); [bar(front(cx-.52+.26*j,-.3,2.72), front(cx-.52+.26*j,2.1,2.72), .04, .04, w5, up=N) for j in range(1,4)]
            elif is_door:
                arched(front, x0, x0+b, -.6, G, cx, .72, 1.95, c, (tr1,tr2), .3); face(sh2 if ground == 'shop' else w4, front(cx-.72,-.6,.3), front(cx+.72,-.6,.3), front(cx+.72,2.2,.3), front(cx-.72,2.2,.3)); face(window, *[front(cx-.72*cos(pi*j/6),2.2+.46*sin(pi*j/6),.28) for j in range(7)], k='Live')
                for j in range(1,5): bar(front(cx-.72+.288*j,-.3,.27), front(cx-.72+.288*j,2.15,.27), .035, .05, w5, up=N)
                blob(front(cx+.48,1.05,.2), V(.07,.07,.07), gold, 8); box(front(cx,-.62,-.55), 2.0, .9, .72, tr2)
            else: face(pick(c), front(x0,-.6), front(x0+b,-.6), front(x0+b,G), front(x0,G)); window_at(front, cx, 1.75, min(1.5,b*.5), 1.5, random.random() < lit+.2, None if ground == 'shop' else (sh1,sh2), ground != 'shop')
        if ground == 'arcade':
            for x in (-hw,hw): face(c[1], V(x,-hd,-.6), V(x,-hd+2.6,-.6), V(x,-hd+2.6,G), V(x,-hd,G))
            face(w5, front(-hw,G-.05,0), front(hw,G-.05,0), front(hw,G-.05,2.6), front(-hw,G-.05,2.6)); face(pv2, front(-hw,.06,-.35), front(hw,.06,-.35), front(hw,.06,2.6), front(-hw,.06,2.6)); face(tr2, front(-hw,-.9,-.35), front(hw,-.9,-.35), front(hw,.06,-.35), front(-hw,.06,-.35)); [face(tr2, front(x,-.9,-.35), front(x,-.9,.3), front(x,.06,.3), front(x,.06,-.35)) for x in (-hw,hw)]; [barrel(front(-hw+b*(k+.5)+U(-.4,.4),.06,2.0), U(0,90)) for k in range(bays) if k%2 == 0 and random.random() < .6]; light(front(0,2.3,1.4), 'warm', 9, 4)
        # the floors over it
        for f in range(floors):
            z0 = G+F*f
            for i in range(bays):
                x0 = -hw+b*i; face(pick(c), front(x0,z0), front(x0+b,z0), front(x0+b,z0+F), front(x0,z0+F))
                window_at(front, x0+b/2, z0+F*(.50 if not (balcony and f == 0) else .42), min(1.15,b*.42), 1.75 if not (balcony and f == 0) else 2.15, random.random() < lit, None if balcony and f == 0 else (sh1,sh2), balcony and f == 0)
            bar(front(-hw-.12,z0,-.08), front(hw+.12,z0,-.08), .34, .26, tr1)
        if balcony:
            z0 = G+.05; bw = hw*.92; box(front(0,z0,-.75), bw*2, 1.5, .22, tr1)
            for s in (-1,0,1): bar(front(s*bw*.8,z0-.7,-.05), front(s*bw*.8,z0,-1.1), .22, .24, tr2)
            for i in range(int(bw*2/.34)+1): x = -bw+.1+i*(2*bw-.2)/int(bw*2/.34); tube(front(x,z0+.2,-1.38), front(x,z0+1.0,-1.38), .075, .06, tr1, 5, caps=False)
            for s in (-1,1):
                for j in range(4): tube(front(s*(bw-.1),z0+.2,-.2-j*.33), front(s*(bw-.1),z0+1.0,-.2-j*.33), .07, .06, tr1, 5, caps=False)
                bar(front(s*(bw-.1),z0+1.05,0), front(s*(bw-.1),z0+1.05,-1.5), .2, .14, tr1); bar(front(s*(bw-.1),z0+.1,-1.38), front(s*(bw-.1),z0+1.3,-1.38), .26, .26, tr1, up=N)
            bar(front(-bw,z0+1.05,-1.38), front(bw,z0+1.05,-1.38), .22, .14, tr1); drape(front(U(-bw*.6,bw*.6),z0,-1.5), -N, 2.4, 5, 1.2)
        # corners, sides and back
        for x in (-hw,hw):
            for j in range(int((H+.4)/.62)): zz = -.4+j*.62; o = .30 if j%2 else .2; box(V(x,-hd,zz), o*2, o*2, .54, [tr1,tr2][j%2])
        for x,s in ((-hw,-1),(hw,1)):
            y0 = -hd+(2.6 if ground == 'arcade' else 0); sd = side(V(x,0),N*s)
            face(c[0], V(x,y0,-.6), V(x,hd,-.6), V(x,hd,G), V(x,y0,G)); face(c[1], V(x,-hd,G), V(x,hd,G), V(x,hd,H), V(x,-hd,H))
            for f in range(floors): window_at(sd, U(-.2,.2)*d, G+F*(f+.5), .9, 1.3, random.random() < lit, (sh1,sh2))
        face(c[1], V(-hw,hd,-.6), V(hw,hd,-.6), V(hw,hd,H), V(-hw,hd,H))
        # the top
        rh = w*.34; e = .55
        if top == 'eaves':
            tiles(V(-hw-e,-hd-e,H-.2), V(hw+e,-hd-e,H-.2), V(hw+e,0,H+d*.30), V(-hw-e,0,H+d*.30), 5); tiles(V(hw+e,hd+e,H-.2), V(-hw-e,hd+e,H-.2), V(-hw-e,0,H+d*.30), V(hw+e,0,H+d*.30), 4, .8)
            for x in (-hw,hw): face(c[0], V(x,-hd,H), V(x,hd,H), V(x,0,H+d*.29))
            for i in range(int(w/.9)): x = -hw+.4+i*.9; bar(V(x,-hd-.45,H-.28), V(x,-hd+.3,H-.05), .16, .2, w4)
        else:
            for s in (-1,1): tiles(V(s*(hw+e),-hd-(.35 if top == 'gable' else -.25),H-.25), V(s*(hw+e),hd+.3,H-.25), V(0,hd+.3,H+rh), V(0,-hd-(.35 if top == 'gable' else -.25),H+rh), 5, .7)
            face(c[1], V(-hw,hd,H), V(hw,hd,H), V(0,hd,H+rh-.1))
            if top == 'gable':
                face(c[0], V(-hw,-hd,H), V(hw,-hd,H), V(0,-hd,H+rh-.1)); window_at(front, 0, H+rh*.36, .8, .95, random.random() < lit, (sh1,sh2) if w > 7 else None)
                for s in (-1,1): bar(V(s*(hw+e),-hd-.3,H-.32), V(0,-hd-.3,H+rh-.05), .2, .34, w4)
            else:   # a scalloped parapet with a shell on it
                hh = rh+1.3; pr = [(-1,0),(-1.03,.18),(-.92,.30),(-.80,.33),(-.72,.52),(-.60,.66),(-.46,.70),(-.40,.84),(-.22,.97),(0,1.02)]; pr = pr+[(-x,z) for x,z in reversed(pr[:-1])]
                pts = [(x*hw,H+z*hh) for x,z in pr]; face(c[0], *[front(x,z,-.02) for x,z in reversed(pts)]); face(c[1], *[front(x,z,.5) for x,z in pts])
                for (a,h),(b2,g) in zip(pts,pts[1:]): bar(front(a,h,.22), front(b2,g,.22), .72, .26, tr1)
                bar(front(-hw-.1,H,-.1), front(hw+.1,H,-.1), .36, .3, tr1); m = front(0,H+hh*.40,-.1)
                for i in range(9):
                    a0, a1 = pi*(-.06+1.12*i/9), pi*(-.06+1.12*(i+1)/9); q = lambda a,r,o: m+V(cos(a)*r,-o,sin(a)*r); r = hh*.36; am = (a0+a1)/2; face(tr1, q(0,0,.12)-Z*r*.35, q(a0,r*.94,.05), q(am,r*1.04,.30)); face(tr2, q(0,0,.12)-Z*r*.35, q(am,r*1.04,.30), q(a1,r*.94,.05))
        # what a hundred years on the bottom of the sea did to it
        for _ in range(int(3*wear)): x = pick([-hw,hw])*U(.86,1.0); z = U(.4,H*.8); barnacles(front(x,z,-.12), (-N+E*U(-.2,.2)).normalized(), pick([5,7,9]), .75, 1.1)
        if wear > .5: drape(front(pick([-1,1])*hw*U(.5,.95),H-.1,-.25), -N, U(2.2,4.4), 7, 1.6); pick([coral,coral,pipes])(V(U(-.5,.5)*hw,U(-.3,.3)*d,H+(rh*.75 if top != 'eaves' else d*.18)), U(1.0,1.7))
        if lamp: wall_lamp(front(pick([-1,1])*hw*.98,3.0,-.2), -N, 1.05)
        with of_kind('Barrier'): box(V(0,(2.7/2 if ground == 'arcade' else 0),-1), w+.3, d+.3-(2.7 if ground == 'arcade' else 0), 6, dark)
        if ground == 'arcade':
            for i in range(bays+1): box(V(-hw+b*i,-hd+.5,-1), .9 if 0 < i < bays else .7, 1.3, 5, dark, 'Barrier')
def stall(p, yaw=0, w=4.2, c=(red,sail), goods='none', roof='cloth'):   # a market table under a striped cloth or a small tiled roof
    with at_frame(p, yaw):
        for x in (-w/2,w/2):
            for y,h in ((-1.1,2.5),(1.1,3.2)): bar(V(x,y,-.5), V(x,y,h), .2, .2, w4, up=N)
        if roof == 'cloth':
            n = int(w/.55)
            for i in range(n):
                x0, x1 = -w/2-.3+(w+.6)*i/n, -w/2-.3+(w+.6)*(i+1)/n; q = [(1.4,3.3),(.2,2.95),(-1.5,2.45),(-1.62,2.05)]
                for (a,h),(b,g) in zip(q,q[1:]): face(c[i%2], V(x0,a,h), V(x1,a,h), V(x1,b,g), V(x0,b,g), k='Sway', sway=[(.0,0),(.0,0),(.05 if g < 2.2 else .02,x1),(.05 if g < 2.2 else .02,x0)])
        else: tiles(V(-w/2-.4,-1.7,2.35), V(w/2+.4,-1.7,2.35), V(w/2+.4,1.5,3.45), V(-w/2-.4,1.5,3.45), 4, .6)
        box(V(0,-.5,.82), w, 1.3, .12, [w3,w6]); box(V(0,-.5,0), w-.3, 1.0, .82, [w2,w1,w7]); barrier(V(-w/4,-.3,0), 1.1, 2); barrier(V(w/4,-.3,0), 1.1, 2)
        for x in [-w/2+.6+i*1.05 for i in range(int((w-.6)/1.05)+0)]:
            with at_frame(V(x,-.55,.94), U(-6,6), 14):
                box(V(0,0,0), .9, .8, .22, [w4,w5]); face(fw if goods == 'ice' else roped, V(-.4,-.35,.24), V(.4,-.35,.24), V(.4,.35,.24), V(-.4,.35,.24))
                if goods == 'shells': [scallop(V(U(-.25,.25),U(-.2,.2),.26), .16, U(0,360), 10) for _ in range(4)]
def crane_(p, yaw=0, h=12.0, reach=9.0, load='net'):   # a harbor crane of timbers, rope and a wheel somebody used to walk in
    with at_frame(p, yaw, U(-1.5,1.5), U(-2.5,2.5)):
        for x in (-1.6,1.6):
            for y in (-1.6,1.6): bar(V(x*1.25,y*1.25,-1), V(x*.6,y*.6,h*.72), .55, .55, w4, up=N)
            bar(V(x*1.1,-1.9,h*.2), V(x*.8,1.4,h*.5), .28, .28, w5); bar(V(-1.7,x*1.05,h*.22), V(1.3,x*.8,h*.52), .28, .28, w5)
        for z,s in ((h*.36,1.55),(h*.72,1.15)): [bar(V(-s,y,z), V(s,y,z), .34, .34, w1) for y in (-s,s)]; [bar(V(x,-s,z), V(x,s,z), .34, .34, w1) for x in (-s,s)]
        bar(V(0,3.2,h*.70), V(0,-reach,h*1.02), .7, .75, [w1,w2]); bar(V(0,.2,h*.74), V(0,-reach*.6,h*.93), .4, .4, w4); bar(V(0,0,h*.7), V(0,0,h*1.08), .5, .5, w4, up=N)
        for a in (V(0,3.0,h*.72),V(0,-reach*.9,h*1.0)): tube(V(0,0,h*1.07), a, .07, .07, rope, 5, caps=False)
        t = V(0,-reach+.2,h*1.0); L = h*.52; tube(t, t-Z*L, .07, .07, rope, 5, caps=False); tube(t+E*.25, t-E*.25, .42, .42, i3, 9)
        with at_frame(V(1.9,.4,h*.36)): [bar(V(.2,cos(a)*1.5,sin(a)*1.5), V(.2,cos(a+tau/12)*1.5,sin(a+tau/12)*1.5), .7, .14, w3, up=E) for a in around(12)]; [bar(V(.2,cos(a)*1.5,sin(a)*1.5), V(.2,-cos(a)*1.5,-sin(a)*1.5), .14, .14, w5) for a in (0,pi/3,2*pi/3)]
        q = t-Z*L
        if load == 'crate':
            with at_frame(q-Z*2.0, 20): box(V(0,0,0), 1.5, 1.5, 1.4, [w2,w3,w7]); [tube(V(x*.7,y*.7,1.4), V(0,0,2.0), .04, .04, rope, 4, caps=False) for x in (-1,1) for y in (-1,1)]; [bar(V(x*.72,y*.72,0), V(x*.72,y*.72,1.4), .16, .16, w4, up=N) for x in (-1,1) for y in (-1,1)]
        else: lantern(q-Z*1.7, 1.4, True, True, 16, 7)
        lantern(V(0,-reach*.55,h*.92-1.9), 1.1, True, True, 13, 5); drape(V(0,-reach*.35,h*.84), E, 3.2, 6, 1.4); barrier(V(0,0,0), 2.5, 5)
def net(a, b, drop, sag=.5):   # a fishing net hung between two points
    n, m = 9, 5; P = lambda i,j: a.lerp(b,i/n)-Z*(drop*(j/m)*(1-.25*sin(i*1.3))+sag*sin(pi*i/n)*(1-j/m*.4))+(b-a).normalized().cross(Z)*.15*sin(i*.9+j)
    for i in range(n):
        for j in range(m): tube(P(i,j), P(i+1,j+1), .025, .025, rope, 3, caps=False, k='Sway'); tube(P(i+1,j), P(i,j+1), .025, .025, rope, 3, caps=False, k='Sway')
    path_tube([P(i,0) for i in range(n+1)], .05, rope, 4, caps=False)
def dolphins(p, s=1.0):   # two of them, up on their tails
    def one(q, yaw, s_):
        with at_frame(q, yaw, scale=s_):
            sp = [V(0,.50,.16),V(0,.74,.42),V(0,.82,.82),V(0,.70,1.26),V(0,.40,1.64),V(0,.0,1.84),V(0,-.40,1.80),V(0,-.70,1.62),V(0,-.86,1.50),V(0,-1.16,1.34),V(0,-1.30,1.27)]
            path_tube(sp, [.07,.12,.21,.30,.36,.37,.33,.26,.13,.09,.04], [tr1,tr2,tr1,tr1,tr2,tr1], 10)
            f = sp[4]+V(0,.26,.24); g = sp[4]+V(0,.62,.60)   # the fin on its back
            for x in (-1,1): tri = (f+V(x*.06,-.24,.10), f+V(x*.06,.12,-.18), g); face(tr2, *(tri if x > 0 else tri[::-1]))
            for x in (-1,1):
                a, b = sp[5]+V(x*.28,-.05,-.16), sp[4]+V(x*.28,-.02,-.14); c = sp[4]+V(x*.80,.06,-.62); face(tr1, a, b, c); face(tr2, b, a, c)   # flippers
                a, b, c = sp[0]+V(x*.04,.06,.06), sp[0]+V(x*.10,-.16,-.02), sp[0]+V(x*.58,-.34,.10); face(tr1, a, b, c); face(tr2, b, a, c)   # flukes
                blob(sp[7]+V(x*.235,-.02,.06), V(.045,.045,.045), st4, 6)
            bar(V(0,.52,-.1), V(0,.50,.3), .3, .3, tr2, up=N)
    one(p+V(.35,.1,0)*s, 24, s); one(p+V(-.62,-.35,0)*s, -30, s*.62)
def fountain(p, s=1.0):
    with at_frame(p, scale=s):
        n = 16
        for (r0,z0),(r1,z1),c in (((4.0,-.3),(3.9,.95),(st1,st2,st3)),((3.9,.95),(4.15,1.0),(tr2,)),((4.15,1.0),(4.15,1.22),(tr1,)),((4.15,1.22),(3.35,1.22),(tr1,tr2)),((3.35,1.22),(3.3,.25),(st2,st4))): join([D(a)*r0+Z*z0 for a in around(n)], [D(a)*r1+Z*z1 for a in around(n)], list(c))
        face(sand, *[D(a)*3.34+Z*.50 for a in around(n)])   # no water in it, of course: sand, and the coins of people who wished to be dry
        for _ in range(34): a = U(0,tau); q = D(a)*U(1.05,3.1)+Z*(.52+U(0,.05)); t = V(U(-.3,.3),U(-.3,.3),1).normalized(); e = t.cross(E).normalized(); f = t.cross(e); face(pick([gold,yellow,gold,goldd]), *[q+(e*cos(b)+f*sin(b))*.13 for b in around(8)], k='Live')
        for (r0,z0),(r1,z1) in (((.95,.2),(.75,.7)),((.75,.7),(.42,1.2)),((.42,1.2),(.55,2.1)),((.55,2.1),(1.9,2.75)),((1.9,2.75),(1.95,3.0)),((1.95,3.0),(1.5,2.9)),((1.5,2.9),(.3,2.8))): join([D(a)*r0+Z*z0 for a in around(12)], [D(a)*r1+Z*z1 for a in around(12)], [tr1,tr1,tr2])
        dolphins(V(0,0,3.05), 1.15); barrier(V(0,0,0), 4.3, 3, 14); light(V(0,-2.4,2.4), 'cold', 11, 5)
        for a in (.6,2.4,4.4): drape(D(a)*4.2+Z*1.1, D(a), 1.0, 5, 1.0); barnacles(D(a+.5)*4.02+Z*.5, D(a+.5), 7, .5, 1.1)
def paving(p, r0, r1, gap=.12, w=1.5, miss=.06, cs=(pv1,pv2,pv3,pv1)):   # rings of flat stones round a point
    r = r0
    while r < r1:
        n = max(6, int(tau*r/w)); t = U(0,1); rr = min(r+w*.62, r1)
        for i in range(n):
            if random.random() < miss+(.25 if r > r1-w else 0): continue
            a, b = tau*(i+t)/n+gap/r, tau*(i+1+t)/n-gap/r; q = [on(p.x+cos(x)*y,p.y+sin(x)*y,.05) for x,y in ((a,r+.06),(b,r+.06),(b,rr-.06),((a+b)/2,rr-.03),(a,rr-.06))]; c = pick(cs); face(c, *q); join([v-Z*.2 for v in q], q, pv2)
        r = rr
# ---- whole things the places share (height, land and on are the place's own) ----
def seg(x, y, a, b):
    dx, dy = b[0]-a[0], b[1]-a[1]; l = dx*dx+dy*dy; t = clamp(((x-a[0])*dx+(y-a[1])*dy)/l) if l else 0
    return math.hypot(x-a[0]-dx*t, y-a[1]-dy*t)
def solid_hull(s, t0, t1, top, n=8, extra=.4):
    with of_kind('Barrier'):
        for i in range(n):
            a, b = t0+(t1-t0)*i/n, t0+(t1-t0)*(i+1)/n; w = 2*max(s.half(a),s.half(b))+extra
            bar(V(0,(a-.5)*s.L,top/2-2), V(0,(b-.5)*s.L,top/2-2), w, top+4, dark)
def castle(s, t0, t1, h, body=(w2,w3,w7), windows=4, trim=gold):
    # a house on the deck at the stern: boards on its sides, a lit front, a railed roof with lanterns
    n = max(2, round((t1-t0)*s.L/2.2)); rr = s.r
    def P(t, side, z): q = s.p(t,1,side,.25); return V(q.x*(1-.03*z/h), q.y, q.z+z)
    for side in (-1,1):
        for i in range(n):
            a, b = t0+(t1-t0)*i/n, t0+(t1-t0)*(i+1)/n
            for j in range(4):
                za, zb = h*j/4+.04, h*(j+1)/4-.04; pts = [P(a,side,za),P(b,side,za),P(b,side,zb),P(a,side,zb)]; face(rr.choice(body), *pts)
            bar(P(a,side,0), P(a,side,h), .4, .4, w4, up=N)
            bar(P(a,side,h+.1), P(b,side,h+.1), .6, .32, trim if i%1 == 0 else w4); bar(P(a,side,h+1.35), P(b,side,h+1.35), .36, .24, w4); bar(P(a,side,h), P(a,side,h+1.4), .22, .22, w5, up=N)
            if i%2 == 1:
                q = (P(a,side,h*.55)+P(b,side,h*.55))/2+E*side*.1; d = (P(b,side,0)-P(a,side,0)).normalized()
                face(window, *[q+d*x+Z*z for x,z in ((-.55,-.6),(.55,-.6),(.55,.4),(0,.8),(-.55,.4))], k='Live')
                for x in (-.6,0,.6): bar(q+d*x-Z*.75, q+d*x+Z*.8, .14, .16, w5, up=N)
        bar(P(t1,side,0), P(t1,side,h+1.5), .5, .5, trim, up=N)
    a, b = P(t1,-1,0), P(t1,1,0); y = a.y; W = b.x-a.x; z0 = a.z-1.5
    for j in range(6): z = z0+(h+1.5)*j/6; face(rr.choice(body), V(a.x,y,z+.03), V(b.x,y,z+.03), V(b.x,y,z+(h+1.5)/6-.03), V(a.x,y,z+(h+1.5)/6-.03))
    for i in range(windows):
        x = a.x+W*(i+.5)/windows; z = a.z+h*.42
        face(window, *[V(x+u,y+.1,z+v) for u,v in ((-.6,-.7),(.6,-.7),(.6,.5),(0,.95),(-.6,.5))], k='Live')
        for u in (-.68,0,.68): bar(V(x+u,y+.16,z-.85), V(x+u,y+.16,z+.9), .16, .16, w5, up=N)
        bar(V(x-.7,y+.16,z-.05), V(x+.7,y+.16,z-.05), .14, .14, w5)
    light(V(0,y+3,a.z+2), 'warm', 14, 6)
    for z,c in ((a.z+h+.1,trim),(a.z+h+1.35,w4)): bar(V(a.x,y,z), V(b.x,y,z), .4, .3, c)
    for i in range(9): bar(V(a.x+W*i/8,y,a.z+h), V(a.x+W*i/8,y,a.z+h+1.4), .2, .2, w5, up=N)
    roof = [P(t0+(t1-t0)*i/n,1,h) for i in range(n+1)]
    for p,q in zip(roof,roof[1:]):
        k = 12
        for i in range(k): u, v = -1+2*i/k+.01, -1+2*(i+1)/k-.01; face(rr.choice([w3,w6,w2,w7]), V(p.x*u,p.y,p.z), V(p.x*v,p.y,p.z), V(q.x*v,q.y,q.z), V(q.x*u,q.y,q.z))
def curve(ps, n=10):
    o = []
    for i in range(len(ps)-1):
        a, b, c, d = ps[max(0,i-1)], ps[i], ps[i+1], ps[min(len(ps)-1,i+2)]
        for j in range(n): t = j/n; o.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return o+[ps[-1]]
def deck_bridge(x, y0, y1, w, z0, rise):
    n = int((y1-y0)/.62)
    def P(y, dx=0, z=0): t = (y-y0)/(y1-y0); return V(x+dx, y, z0+rise*sin(t*pi)+z)
    for sx in (-w*.34,w*.34):
        path_tube([P(y0-6,sx*1.25,-.9),P(y0,sx,-.55),P((y0+y1)/2,sx,-.6),P(y1,sx,-.55),P(y1+(9 if sx > 0 else 4),sx*1.4,-.6)], [.62,.66,.6,.5,.32], [w1,w2,w4,w2], 8)
        for t in (.1,.3,.5,.7,.9): y = y0+(y1-y0)*t; tube(P(y,sx,-.56)-N*.35, P(y,sx,-.56)+N*.35, .8, .8, rope, 8)
    for i in range(n):
        y = y0+(i+.5)*(y1-y0)/n; a = U(-.03,.03); ww = w/2+U(-.25,.3); bar(P(y+a,-ww,-.09), P(y-a,ww,-.09+U(-.02,.03)), .56, .16, pick([w3,w6,w2,w7,w3]))
    m = 8
    for i in range(m): a, b = y0-.6+(y1-y0+1.2)*i/m, y0-.6+(y1-y0+1.2)*(i+1)/m; walk(P(a,-w/2+.3), P(a,w/2-.3), P(b,w/2-.3), P(b,-w/2+.3))
    for s in (-1,1):
        posts = [y0+.4+(y1-y0-.8)*i/6 for i in range(7)]
        for i,y in enumerate(posts):
            q = P(y,s*(w/2+.05)); bar(q-Z*.6, q+Z*1.7+E*s*U(-.05,.15), .26, .26, w4, up=N); cyl(q+Z*1.35, .24, .22, rope, n=6)
            if i in (0,3,6): lantern(q+Z*1.75, .85, True, False, 10, 4.5)
        for a,b in zip(posts,posts[1:]):
            for h in (1.45,.8): pts = [P(a,s*(w/2+.05),h).lerp(P(b,s*(w/2+.05),h),t)-Z*.28*sin(t*pi) for t in (0,.25,.5,.75,1)]; path_tube(pts, .07, rope, 4, caps=False)
            fence(P(a,s*(w/2+.05)), P(b,s*(w/2+.05)))
def ramp(p, q, w):
    d = (q-p).normalized(); f = V(d.x,d.y).normalized(); s = f.cross(Z); n = int((q-p).length/.6)
    walk(p-s*w/2-f*.8-Z*.25, p+s*w/2-f*.8-Z*.25, p+s*w/2, p-s*w/2); walk(p-s*w/2, p+s*w/2, q+s*w/2+f*1.0, q-s*w/2+f*1.0)
    for o in (-w*.36,0,w*.36): bar(p+s*o-Z*.5, q+s*o-Z*.42, .5, .5, w4)
    for i in range(n): c = p.lerp(q,(i+.5)/n)-Z*.08; ww = w/2+U(-.2,.25); bar(c-s*ww, c+s*ww+Z*U(-.03,.03), .54, .16, pick([w3,w6,w2,w7,w3]))
    for o in (-1,1):
        for t in (.02,.35,.68,.98):
            c = p.lerp(q,t)+s*o*(w/2+.1); g = height(c.x,c.y); bar(V(c.x,c.y,min(g,c.z)-1), c+Z*1.5, .3, .3, w5, up=N); cyl(c-Z*.35, .34, .34, rope, n=6)
        path_tube([p.lerp(q,t)+s*o*(w/2+.1)+Z*(1.35-.3*abs(sin(t*pi*3))) for t in [i/18 for i in range(19)]], .075, rope, 4, caps=False)
        fence(p+s*o*(w/2+.25), q+s*o*(w/2+.25), .5, 2)
        for t in (.25,.5,.75,1): c = p.lerp(q,t); fence(V(c.x,c.y,-.5)+s*o*(w/2+.1)-f*.8, V(c.x,c.y,-.5)+s*o*(w/2+.1)+f*.8, .6, max(.6,c.z-.6)) if c.z > 2.6 else None
def rowboat(p, yaw, roll):   # someone rowed down here once
    r = Hull(7.5, 3, 1.7, keel=-.4, strakes=5, seed=33)
    with at_frame(p, yaw, 4, roll):
        r.skin(0,1, miss=.02, seglen=2.4, thick=.08); r.ribs(.08,.9, step=1.1, w=.12, inset=.08); r.rails(0,1,w5,cap=.18)
        for t in (.3,.55,.75): bar(V(-r.half(t)*.95,(t-.5)*7.5,.72), V(r.half(t)*.95,(t-.5)*7.5,.72), .5, .1, w3)
        face(w2, *[r.p(0,u,s) for s,u in ((-1,1),(-1,.6),(-1,.2),(1,.2),(1,.6),(1,1))]); lantern(V(0,3.0,1.35), .9, True, False, 11, 5)
        bar(V(-1.7,-1.5,1.35), V(2.4,1.0,1.2), .1, .1, w6); barrier(V(0,-1.6,0), 1.5, 2); barrier(V(0,1.6,0), 1.4, 2)
def far_wreck(p, yaw, pitch, roll, L, seed, t0=0, t1=1):
    s = Hull(L, L*.24, L*.17, keel=-L*.04, strakes=10, seed=seed)
    with at_frame(p, yaw, pitch, roll):
        s.skin(t0,t1, miss=.13, seglen=4.5, lo=True, ragged=.09); s.ribs(max(0,t0-.05),min(1,t1+.05), step=5, w=.55); s.deck(t0+.03,t1-.03,w=1.6); s.rails(t0+.03,t1-.03)
        for t,h in ((.3,.55),(.62,.5)):
            if t0 < t < t1: mast(V(0,(t-.5)*L,s.deck_z(t)), V(U(-.1,.1)*L,(t-.5)*L+U(-.06,.06)*L,s.deck_z(t)+h*L), .6, yaw=U(-15,15), yards=((.55,.24*L,.13*L),(.82,.16*L,.09*L)))
        if t0 == 0: s.transom(rows=((.78,4),), lanterns=0)
def tower_wall():   # the tower the sea stands in; call it with the kind Far
    R, bays, top_ = 156, 36, 46
    for i in range(bays):
        group('Wall%d'%(i//9)); a = i*tau/bays; d = D(a); s = Z.cross(d); c = d*R; W = 2*R*sin(pi/bays)
        def P(x, z, o=0): return c+s*x-d*o+Z*z
        for x in (-W/2,):   # a pier with its buttress
            for w,z0,z1,o,cc in ((4.6,-6,6,2.6,s3),(3.6,6,30,2.0,s1),(4.2,30,32,2.5,s4),(3.0,32,top_+1,1.7,s2)): bar(P(x,z0,o), P(x,z1,o), w, w, [cc,cc,s3,cc], up=d)
        for z0,z1,w in ((3,27,7.6),(33.5,43.5,5.6)):   # tall windows with the sea's light behind them
            arc = [(-w,z0),(w,z0),(w,z1-6*(w/7.6)),(w*.8,z1-3*(w/7.6)),(w*.42,z1-1),(0,z1),(-w*.42,z1-1),(-w*.8,z1-3*(w/7.6)),(-w,z1-6*(w/7.6))]
            face(glass, *[P(x,z,.1) for x,z in arc]); ot = [(x*1.17,z+(.9 if z > z0 else -.9)) for x,z in arc]
            for (p,q),(e,f) in zip(zip(arc,arc[1:]+arc[:1]),zip(ot,ot[1:]+ot[:1])): face(s4, P(*p,1.3), P(*q,1.3), P(*f,1.3), P(*e,1.3)); face(s3, P(*p,.1), P(*q,.1), P(*q,1.3), P(*p,1.3)); face(s2, P(*e,1.3), P(*f,1.3), P(*f,0), P(*e,0))
            for x in (-w/3,w/3): bar(P(x,z0,.4), P(x,z1-2.2*(w/7.6),.4), .7, .7, s3, up=d)
            bar(P(-w,(z0+z1)/2,.4), P(w,(z0+z1)/2,.4), .6, .6, s3)
        face(s1, P(-W/2,-8), P(W/2,-8), P(W/2,top_+2), P(-W/2,top_+2)); bar(P(-W/2,30.4,2.4), P(W/2,30.4,2.4), 4.6, 1.1, s4); bar(P(-W/2,32.8,4.2), P(W/2,32.8,4.2), .7, .5, s4)
        for j in range(8): x = -W/2+(j+.5)*W/8; bar(P(x,30.9,4.2), P(x,32.8,4.2), .55, .55, s2, up=d)
        if i%2 == 0: lantern(P(-W/2,20,4.4), 3.4, False, True)

# ---- the whirlpool's own ----
def whirlpool(mid, R0, R1, h=50, waves=9, pitch=15.0, n=84):   # walls of water going round and up in long slanting waves, standing still; Far
    prof = [(0,.0,wt4),(.16,.5,wt2),(.36,.6,wt1),(.56,.1,wt3),(.74,-1.4,wt1),(.87,-3.6,foaml),(.95,-5.4,foam),(1.0,-4.9,foam),(1.03,-2.4,foaml),(1.0,.0,wt4)]
    def P(i, q, v, o): 
        a = tau*i/n; z = -9+(q+v+waves*i/n)*pitch+1.1*sin(a*7+q*2); t = clamp((z+9)/(h+9)); k_ = .55+.6*t+.25*sin(a*5+q*1.7)
        return mid+D(a)*(R0+(R1-R0)*t**.85+o*k_)+Z*z
    for q in range(-waves,6):
        for i in range(n):
            if not -9 < P(i+.5,q,.5,0).z < h+4: continue
            group('Water%d'%(i*6//n))
            for (v0,o0,c0),(v1,o1,c1) in zip(prof,prof[1:]):
                A, B, C2, D2 = P(i,q,v0,o0), P(i,q,v1,o1), P(i+1,q,v1,o1), P(i+1,q,v0,o0); c = c1 if v1 > .8 else pick([c0,c1,c1]); face(c, A, B, C2); face(c if v1 > .8 else pick([c0,c1,c1]), A, C2, D2)
            if random.random() < .55:   # spray torn off the crest
                e = P(i+random.random(),q,1.0,-5.6)
                for _ in range(random.randint(1,4)): blob(e+V(U(-1.6,1.6),U(-1.6,1.6),U(-.6,2.4)), V(1,1,.8)*U(.18,.75), foam, 8)
def tentacle(p, yaw, L=20.0, r=1.9, curl=1.0, n=22, up=100, cs=(tn1,tn2,tn3,tn1,tn2,tn4,tn4,tn2)):   # an arm of the kraken, out of the sand at p, curling over toward -Y of its yaw
    with at_frame(p, yaw):
        q = V(0,0,-2.5); th = math.radians(up); pts = []; dirs = []; ph = U(0,tau); ds = (L+2.5)/n
        for i in range(n+1):
            s = i/n; pts.append(q.copy()); d = V(0,-cos(th),sin(th)); dirs.append(d); q = q+d*ds*(1 if s < .6 else 1-.55*(s-.6)/.4); th -= curl*(.02+.10*smooth(.15,.5,s)+.50*smooth(.55,.92,s))
        rad = [max(.10, r*(1-.9*(i/n)**.85)) for i in range(n+1)]; k_ = 8
        sw = lambda i: (.55*(i/n)**2, ph-i*.16)
        ringp = [[pts[i]+(E*cos(a)+dirs[i].cross(E)*sin(a))*rad[i] for a in around(k_)] for i in range(n+1)]
        for i in range(n):
            for j in range(k_): a, b = ringp[i], ringp[i+1]; face(cs[(j+(i//3))%len(cs)], a[j-1], a[j], b[j], b[j-1], k='Sway', sway=[sw(i),sw(i),sw(i+1),sw(i+1)])
        face(tn3, *ringp[-1], k='Sway', sway=[sw(n)]*k_)
        i = 2.6
        while i < n-1:   # two rows of suckers on the side it curls toward
            a = int(i); f = i-a; c = pts[a].lerp(pts[a+1],f); d = dirs[a]; o = -(E.cross(d)).normalized(); o = o if o.y*-1 > 0 or o.z < 0 else o; o = -dirs[a].cross(E) if dirs[a].cross(E).dot(V(0,1,0)*dirs[a].z-Z*dirs[a].y) > 0 else dirs[a].cross(E); rr = rad[a]*(1-f)+rad[a+1]*f; s = rr*.40
            for x in (-1,1):
                nrm = (o*.88+E*x*.48).normalized(); c2 = c+nrm*rr*.93; e1 = d; e2 = nrm.cross(d).normalized(); mk = lambda q_,h_: [c2+nrm*h_+(e1*cos(b)+e2*sin(b))*q_ for b in around(8)]; A, B, C2, D2 = mk(s*1.05,0), mk(s,s*.30), mk(s*.55,s*.30), mk(s*.45,s*.05); w = sw(i)
                for u,v,cc in ((A,B,sk2),(B,C2,sk1),(C2,D2,sk2)): [face(cc, u[j-1], u[j], v[j], v[j-1], k='Sway', sway=[w]*4) for j in range(8)]
                face(tn4, *D2, k='Sway', sway=[w]*8)
            i += max(.55, s*2.3/ds)
        for j in range(7): a = tau*j/7; g = D(a)*(r+U(.4,1.0)); blob(V(g.x,g.y,.1), V(U(.5,1),U(.5,1),U(.3,.7)), [r1,r2,r3], 10)
        barrier(V(0,0,0), r*1.25, 4)
def ruin(p, yaw=0, w=4.2, h=9.0, whole=True):   # two pillars of something older, an arch between them if it is still there
    with at_frame(p, yaw, U(-1.5,1.5), U(-2,2)):
        for x,hh in ((-w/2,h),(w/2,h*(1 if whole else U(.4,.7)))):
            box(V(x,0,-1), 1.9, 1.9, 1.8, [st1,st2,st3]); box(V(x,0,.8), 1.35, 1.35, hh-1.6, [st1,st1,st2,st3]); [bar(V(x-.7,0,z), V(x+.7,0,z), 1.42, .10, st4) for z in [2.3+1.5*i for i in range(int((hh-2.5)/1.5))]]
            if whole or hh == h: box(V(x,0,hh-.8), 1.9, 1.9, .5, tr2); box(V(x,0,hh-.3), 2.2, 2.2, .45, tr1)
            barrier(V(x,0,0), 1.1, 3, 6); barnacles(V(x,-.7,hh*.4), -N, 5, .5, 1.1)
        if whole:
            for i in range(7):
                a0, a1 = pi*i/7, pi*(i+1)/7; q = lambda a,rr,y: V(-cos(a)*rr,y,h+.1+sin(a)*rr*.72); ra, rb = w/2-.55, w/2+.75; A = [q(a0,ra,-.7),q(a1,ra,-.7),q(a1,rb,-.7),q(a0,rb,-.7)]; B = [v+N*1.4 for v in A]; join(B, A, [tr2,st1,st1,st2]); face(pick([st1,st3]), *A); face(st2, *reversed(B))
            drape(V(0,-.75,h+w*.30), -N, 4.5, 6, 2.2)
def tricorn(s=1.0, c=(nv2,dark), trim_=gold):   # a captain's hat at the origin, its front toward -Y
    n = 18; rim = lambda a,rr,hh: V(cos(a)*rr*1.25, sin(a)*rr, hh)*s
    up = lambda a: .22+.62*abs(sin(1.5*(a+pi/2)))**1.4
    A = [rim(a,.62,0) for a in around(n)]; B = [rim(a,1.0+.12*cos(3*(a+pi/2)),up(a)) for a in around(n)]; T = [rim(a,.52,.62) for a in around(n)]
    join(A, B, list(c)[0]); join([v*.985 for v in B], [v*.95+Z*.02*s for v in A], c[1]); path_tube(B+B[:1], .055*s, trim_, 5, caps=False); join([v+Z*.05*s for v in A], T, c[1]); face(c[0], *T)
def skull(p, yaw=0, s=1.0, hat=True, c=(bone,boned,barn)):   # its face toward -Y
    with at_frame(p, yaw, scale=s):
        blob(V(0,0,.55), V(.82,.86,.78), list(c), 24, seed=3); box(V(0,-.42,-.42), .92, .6, .62, [c[0],c[1]])
        for x in (-1,1): blob(V(x*.34,-.74,.50), V(.25,.17,.27), dark, 12, seed=4); blob(V(x*.34,-.82,.50), V(.07,.06,.07), aqua, 8, 'Live'); blob(V(x*.62,-.52,.18), V(.2,.2,.16), c[0], 10, seed=5)
        face(dark, V(-.12,-.89,.08), V(.12,-.89,.08), V(0,-.90,.32)); [box(V(-.33+.165*i,-.74,-.46), .13, .10, .30, c[2]) for i in range(5)]; [bar(V(-.25+.165*i,-.80,-.46), V(-.25+.165*i,-.80,-.18), .03, .03, dark, up=N) for i in range(4)]
        if hat:
            with at_frame(V(0,.05,.92), 0, -6): tricorn(1.15)

# ---- rooms: the doors between them, and what smugglers and sailors leave lying about ----
def disc(p, n_, r, c, sides=8, k=None):   # a flat round, its face along n_
    e = n_.cross(E if abs(n_.x) < .8 else N).normalized(); f = n_.cross(e); face(c, *[p+(e*cos(b)+f*sin(b))*r for b in around(sides)], k=k)
def leaves(half=1.8, h=4.0, wood=(w2,w1,w7), iron=i3, stud=gold):   # one gate's two leaves, each at its own hinge; the builder hangs them in every gate
    global kind
    for side,s in (('L',1),('R',-1)):
        n = 4; w = half/n
        with of_kind('Leaf%sSolid'%side):
            for i in range(n): x = s*(i+.5)*w; bar(V(x,0,.08), V(x,0,h*(.90+.10*(i+1)/n)), w-.03, .16, pick(wood), up=N)
            for z in (.7,h*.5,h-.75): bar(V(s*.03,-.11,z), V(s*(half-.06),-.11,z), .06, .26, iron); bar(V(s*.03,.11,z), V(s*(half-.06),.11,z), .06, .26, iron)
            bar(V(s*.05,-.1,.8), V(s*(half-.1),-.1,h*.5-.1), .07, .18, w4)
        with of_kind('Leaf%sLive'%side):
            for z in (.7,h*.5,h-.75): [blob(V(s*half*q,-.15,z), V(.06,.05,.06), stud, 6) for q in (.2,.5,.8)]
            path_tube([V(s*(half-.25),-.18,h*.42)+V(cos(b)*.16,-.03,sin(b)*.16) for b in [tau*q/8 for q in range(9)]], .035, stud, 5, caps=False)
def gateway(p, yaw, half=1.8, h=4.0, fill=4.2, c=(w1,w4,w2), top=5.2):   # its frame; what is left of the opening beside it is boarded up. Records the gate; yaw looks toward the next room
    record('gate', p, yaw, half, h)
    with at_frame(p, yaw):
        for s in (-1,1):
            bar(V(s*(half+.28),0,-.6), V(s*(half+.28),0,h+.35), .56, .7, w4, up=N); bar(V(s*(half+.28),-.05,h-1.2), V(s*(half-.75),-.05,h+.3), .26, .3, w5)
            x = half+.56; i = 0
            while x < fill: w = U(.42,.6); bar(V(s*(x+w/2),U(-.05,.05),-.6), V(s*(x+w/2),U(-.05,.05),top-U(0,.7)), w-.04, .2, c[i%3], up=N); x += w; i += 1
            for z in (1.0,3.2): bar(V(s*(half+.5),-.16,z), V(s*(fill+.1),-.16,z+U(-.2,.2)), .12, .3, w5)
            with of_kind('Barrier'): box(V(s*(half+.1+(fill-half)/2+.3),0,-1), fill-half+.6, 1.0, 5, dark)
            lantern(V(s*(half+1.0),-.75,h-1.0), .95, True, True, 10, 5); bar(V(s*(half+1.0),.1,h+.25), V(s*(half+1.0),-.85,h+.25), .16, .16, i3)
        bar(V(-half-.9,0,h+.62), V(half+.9,0,h+.62), .8, .6, w4); face(pv2, V(-half,-.35,.03), V(half,-.35,.03), V(half,.35,.03), V(-half,.35,.03))
def coins(p, r=1.6, h=.8, spill=30):   # a heap of gold with the odd jewel in it
    n = 14; rs = [(1,0),(.80,.30),(.52,.66),(.24,.92),(.0,1.0)]; ring_ = [[p+V(cos(a)*r*q*(1+.10*sin(a*3+r)),sin(a)*r*q*(1+.10*cos(a*2)),h*z-.03) for a in around(n)] for q,z in rs[:-1]]
    with of_kind('Live'):
        for A,B in zip(ring_,ring_[1:]):
            for i in range(n): face(pick([coin,gold,goldd,coin]), A[i-1], A[i], B[i], B[i-1])
        for i in range(n): face(pick([coin,gold]), ring_[-1][i-1], ring_[-1][i], p+Z*h)
        for i in range(spill):
            a = U(0,tau); q = r*U(.25,1.5); z = h*max(0,1-q/r)*.95+.05; t = (V(cos(a),sin(a),0)*(.7 if q < r else .1)+V(U(-.4,.4),U(-.4,.4),1)).normalized(); disc(p+V(cos(a)*q,sin(a)*q,z+.03), t, U(.12,.19), pick([coin,coin,gold]), 7)
        for i in range(2 if r > 1 else 0): a = U(0,tau); blob(p+V(cos(a)*r*.4,sin(a)*r*.4,h*.72), V(.16,.16,.2), pick([aqua,pink,blue]), 8)
def sack(p, s=1.0, c=(sail,saild)): blob(p+Z*.42*s, V(.46,.42,.52)*s, list(c), 16, flat=0); tube(p+Z*.86*s, p+Z*1.12*s, .13*s, .24*s, c[1], 7); tube(p+Z*.86*s, p+Z*.92*s, .16*s, .16*s, rope, 7)
def rope_coil(p, r=.8, turns=4, c=(rope,roped)): path_tube([p+V(cos(a)*(r-.03*a/tau),sin(a)*(r-.03*a/tau),.10+.14*a/tau) for a in [i*tau/12 for i in range(12*turns+1)]], .09, list(c), 5)
def candle(p, h=.45, lit=True):
    tube(p, p+Z*h, .07, .06, bone, 6)
    if lit: blob(p+Z*(h+.13), V(.05,.05,.13), flame, 8, 'Live')
def chandelier(p, r=1.7, drop=2.2, n=8, v=6):   # p: what it hangs from; its lit candles under the water are nobody's business
    c = p-Z*drop; path_tube([c+D(a)*r for a in around(18)]+[c+V(r,0,0)], .16, [goldd,gold], 6, caps=False)
    for a in around(4): chain([p+D(a)*.12, p.lerp(c+D(a)*r,.5), c+D(a)*r], .22, (goldd,gold)); bar(c+D(a)*r, c-D(a)*r, .12, .12, goldd)
    for a in around(n): tube(c+D(a)*r+Z*.1, c+D(a)*r+Z*.24, .16, .2, gold, 6); candle(c+D(a)*r+Z*.22, U(.35,.5))
    light(c-Z*.6, 'warm', 15, v)
def massif(size=112, step=2.7, high=(8,13), start=.8, sheer=3.2, where=None):   # the rock the rooms are cut out of: rises steeply wherever `land` ends
    n = int(size/step); H = {}; r_ = random.Random(5)
    def v(i, j):
        if (i,j) not in H:
            x, y = (i+r_.uniform(-.28,.28))*step, (j+r_.uniform(-.28,.28))*step; o = -(where or land)(x,y)
            t = .40*smooth(start, start+sheer*.5, o)+.60*smooth(start+sheer*1.05, start+sheer*1.8, o); lump = .5+.5*sin(x*.17+1.3)*cos(y*.15-.7)+.25*sin(x*.37-y*.29); top = high[0]+(high[1]-high[0])*clamp(lump)+r_.uniform(-.8,.8)+3.5*smooth(9,22,o)
            H[i,j] = V(x, y, (-1.2 if o < start else 0)+top*t**.9+(r_.uniform(-.3,.5) if .2 < t < .9 else 0))
        return H[i,j]
    for i in range(-n,n):
        for j in range(-n,n):
            q = [v(i,j),v(i+1,j),v(i+1,j+1),v(i,j+1)]; m = sum(q,V(0,0))/4
            if m.xy.length > size or max(p.z for p in q) < 0: continue
            group('Rock_%d_%d'%(i//14,j//14)); cs = [r1,r2,r1,r3,r4]
            if r_.random() < .5: face(r_.choice(cs), q[0], q[1], q[2]); face(r_.choice(cs), q[0], q[2], q[3])
            else: face(r_.choice(cs), q[0], q[1], q[3]); face(r_.choice(cs), q[1], q[2], q[3])
    def top(x, y):   # how high the rock stands there
        i, j = int(math.floor(x/step)), int(math.floor(y/step)); f, g = x/step-i, y/step-j; return (v(i,j).z*(1-f)+v(i+1,j).z*f)*(1-g)+(v(i,j+1).z*(1-f)+v(i+1,j+1).z*f)*g
    return top
def spike(p, h=5.0, r=1.0):   # a tooth of purple rock
    m = V(U(-.12,.12)*h,U(-.12,.12)*h,h); n = 6; q = [[p+m*t+D(a+t)*r*w-Z*(.4 if t == 0 else 0) for a in around(n)] for t,w in ((0,1.15),(.35,.78),(.7,.40))]
    for A,B in zip(q,q[1:]): join(A, B, [spk,spkd,spk,spkl]);
    for i in range(n): face([spk,spkd,spkl][i%3], q[-1][i-1], q[-1][i], p+m)
    barrier(p, r*1.1, 3, 6)
def planks(a, b, w, sag=0.0, rails=True, lamps=(0,), posts=5, legs=0.0, deck=True):   # a walk of boards from a to b, hanging if it sags, ropes along both sides; it can be walked on
    d = b-a; L = d.xy.length; f = V(d.x,d.y).normalized(); s = V(f.y,-f.x); n = max(2,int(L/.58)); P = lambda t, o=0.0, z=0.0: a.lerp(b,t)+s*o+Z*(z-sag*4*t*(1-t))
    for i in range(n): t = (i+.5)/n; e = U(-.012,.012); ww = w/2+U(-.05,.22); bar(P(t+e,-ww,-.09), P(t-e,ww,-.09+U(-.03,.03)), .53, .15, pick([w3,w6,w2,w7,w3]))
    for o in (-w*.34,w*.34): path_tube([P(i/8,o,-.26) for i in range(9)], .15, [w4,w5], 5)
    m = max(2,int(L/2.2)); [walk(P(i/m,-w/2+.25), P(i/m,w/2-.25), P((i+1)/m,w/2-.25), P((i+1)/m,-w/2+.25)) for i in range(m)]
    for o in (-w/2-.02,w/2+.02):
        if not rails: break
        for i in range(posts):
            t = i/(posts-1); q = P(t,o); bar(q-Z*(legs+.5), q+Z*1.5+s*U(-.05,.05), .26, .26, w4, up=N); cyl(q+Z*1.15, .22, .2, rope, n=6)
            if i in lamps: lantern(q+Z*1.5, .85, True, False, 10, 4.5)
        for i in range(posts-1):
            for h in (1.25,.7): path_tube([P(i/(posts-1),o,h).lerp(P((i+1)/(posts-1),o,h),u)-Z*.25*sin(u*pi) for u in (0,.25,.5,.75,1)], .06, rope, 4, caps=False)
            fence(P(i/(posts-1),o), P((i+1)/(posts-1),o))
def cove_dressing(p, yaw, r, what):   # what is kept in a hollow of the rock; -Y of its yaw is the way out
    with at_frame(p, yaw):
        if what == 'gold': coins(V(0,.6,0), r*.62, r*.42, 46); chest(V(-r*.30,-.2,r*.12), 25, 1.25); chest(V(r*.42,.3,.0), -30, 1.0); [barrel(V(s*r*.62,.9,0), 10) for s in (-1,1)]
        elif what == 'stores': [crate(V(x*r,y*r,z), yaw_, 1.35) for x,y,z,yaw_ in ((-.45,.35,0,8),(-.12,.45,0,-6),(-.32,.42,1.36,20),(.34,.4,0,14))]; [barrel(V(x*r,y*r,0), 0) for x,y in ((.62,.05),(.52,.62))]; [sack(V(x*r,y*r,0)) for x,y in ((-.66,-.1),(-.42,-.12))]
        else: wheel_ = V(0,.75,1.9); path_tube([wheel_+V(cos(a)*1.5,0,sin(a)*1.5) for a in around(14)]+[wheel_+V(1.5,0,0)], .15, [w2,w3], 5, caps=False); [bar(wheel_, wheel_+V(cos(a)*2.0,0,sin(a)*2.0), .16, .16, w6, up=N) for a in around(8)]; crate(V(r*.5,.4,0), 12, 1.2); rope_coil(V(-r*.5,0,0)); barrel(V(-r*.45,.9,0), 0)

taken = []
def free(x, y, r): return all(math.hypot(x-a,y-b) > r+c for a,b,c in taken)
def take(x, y, r): taken.append((x,y,r))
hues2 = [(pink,rose),(orange,yellow),(purple,rose),(mint,barn),(yellow,oranged),(purple,purpled)]
def ledges(x, y, R, h, blocked, fine=True, zone_=None, grows=(coral,coral,pipes,table,brain), tops=True):
    # ledges of rock leaning on each other, tall in the middle and stepping down, one or two kinds of coral grown over them
    group(zone_ or 'Reef_%s%s'%('S' if y < -40 else 'M' if y < 30 else 'N', 'W' if x < 0 else 'E')); g = height(x,y); kinds = random.sample(list(grows), 2); hues = random.sample(hues2, 2)
    for a,b,r,t in [(x,y,R*.62,h)]+[(x+cos(a)*R*.62,y+sin(a)*R*.62,R*U(.36,.5),h*U(.3,.72)) for a in [U(0,.6)+i*tau/6 for i in range(6)]]:
        z = min(g,height(a,b)); blob(V(a,b,z+t*.18), V(r*U(1.05,1.25),r*U(1.0,1.2),t*1.35), [r4,r4,r1,r2,r3], 22, flat=.60); barrier(V(a,b,z), r*1.02, t); tz = z+t*.18+t*1.35*.61
        if not fine: continue
        for _ in range(2 if r > 1.6 else 1): q = random.randrange(2); kinds[q](V(a+U(-.45,.45)*r,b+U(-.45,.45)*r,tz-.1), U(.8,1.35), hues[q])
        if random.random() < .5: q = U(0,tau); barnacles(V(a,b,z+t*.62)+D(q)*r*.98, (D(q)+Z*.35).normalized(), 9, 1.0, 1.4)
    if fine:
        for i in range(int(R*3.2)):   # its foot, thick with it
            a = U(0,tau); d = R*U(.98,1.32); p = on(x+cos(a)*d,y+sin(a)*d); q = random.randrange(2)
            if blocked(p.x,p.y,1): continue
            if random.random() < .22: tuft(p, U(1,1.6))
            elif random.random() < .2: rock(p, U(.5,1.1), .7, False, False)
            else: kinds[q](p-Z*.05, U(.6,1.25), hues[q])
    take(x,y,R*1.05)
def reef_edge(blocked, extent=(-88,88,-124,116), low=(1.6,3.6), extra=None, back=(8,19)):
    # low ledges side by side along the edge of the walked sand, higher ones in the dark behind; extra(x,y,R,h,front) grows more there
    pts = []; x0,x1,y0,y1 = extent
    for front,tries in ((True,24000),(False,6000)):
        for _ in range(tries):
            x, y = U(x0-(0 if front else 12),x1+(0 if front else 12)), U(y0-(0 if front else 12),y1+(0 if front else 12)); o = -land(x,y); R = U(3.0,5.2) if front else U(5.5,9)
            if front and not R*1.02 < o < R*1.02+1.6 or not front and not 12 < o < 30 or blocked(x,y,R*1.15) or any(math.hypot(x-a,y-b) < (R+r)*(.70 if front else .92 if r < 5.4 else 1.25) for a,b,r in pts): continue
            h = U(*low) if front else U(*back); rr = R if front else R*.8; ledges(x, y, rr, h, blocked, front or o < 18); pts.append((x,y,rr))
            if extra: extra(x, y, rr, h, front)
    return pts
def scatter(count, box, clear, spots=()):   # small things on the open sand, nothing to trip on
    group('Seabed')
    for i in range(count):
        x, y = U(*box[:2]), U(*box[2:])
        if land(x,y) < .6 or not free(x,y,.7) or not clear(x,y): continue
        r = random.random(); p = on(x,y); edge = land(x,y) < 4.5
        if r < .22 or edge and r < .5: tuft(p, U(.6,1.1))
        elif r < .55: blob(p-Z*.08, V(U(.18,.5),U(.18,.45),U(.14,.3)), [r1,r2,r3], 9)
        elif r < .66: starfish(p+Z*.02, Z, U(.4,.75), pick([star,star,pink,purple]))
        elif r < .80: scallop(p+Z*.02, U(.3,.6), U(0,360), 24, pick([(shell,shelld),(barn,rose),(yellow,barn)]))
        elif r < .86 and edge: coral(p, U(.5,.8))

# ---- swimmers, at their own origins, heading +Y ----
def swim(name, middle, radii, seconds, start, bob, drifts=False):   # how a swimmer goes round (TowerSea.Swimmer)
    records.append('swim|%.3f|%.3f|%.3f|%s|%s|%s|%s|%s|%s|%d'%(middle.x,middle.z,middle.y,name,radii[0],radii[1],seconds,start,bob,drifts))
def whale():
    prof = [(-9,.12,.10,.2),(-7.4,.42,.55,.25),(-5.2,.9,1.05,.18),(-2.6,1.65,1.7,.05),(0,2.25,2.15,0),(2.6,2.5,2.3,0),(5,2.25,2.0,.02),(7,1.7,1.45,.12),(8.4,.95,.8,.2),(9.2,.2,.2,.25)]
    def sw(y): t = clamp((3-y)/12); return (1.15*t*t, y*.28)
    n = 14; rings = [[V(cos(a)*rx, y, z0+sin(a)*rz) for a in around(n)] for y,rx,rz,z0 in prof]
    for (a,b),(pa,pb) in zip(zip(rings,rings[1:]), zip(prof,prof[1:])):
        for i in range(n):
            m = (sin(tau*(i-.5)/n)); c = wh3 if m < -.35 else wh2 if m > .75 else wh1
            face(c, a[i-1], b[i-1], b[i], a[i], k='Whale', sway=[sw(pa[0]),sw(pb[0]),sw(pb[0]),sw(pa[0])])
    def fin(pts, c): face(c, *pts, k='Whale', sway=[sw(p.y) for p in pts])
    for s in (-1,1):
        fin([V(s*2.1,3.6,-.9),V(s*2.2,1.9,-1.0),V(s*6.2,-1.2,-1.9),V(s*5.4,.7,-1.6)], wh1); fin([V(0,-8.2,.2),V(0,-9.3,.2),V(s*3.6,-11.2,.35),V(s*2.6,-9.2,.3)], wh1)
        blob(V(s*1.95,6.1,.35), V(.17,.22,.2), eye, 10, 'Whale')
    fin([V(0,-2.2,1.6),V(0,-4.4,1.2),V(0,-4.6,2.2)], wh1)
def school(k, count, c, size=.5, spread=(5,8,1.6)):
    for i in range(count):
        o = V(random.gauss(0,.4)*spread[0], random.gauss(0,.4)*spread[1], random.gauss(0,.4)*spread[2]); s = size*U(.75,1.2); ph = U(0,tau); a, b = pick(c)
        def P(x, y, z): return o+V(x,y,z)*s
        def S(y): return ((.28*(.5-y))*s if y < .5 else 0, ph-y*2)
        nose, up, lo, l, r, t = (0,1,0),(0,.1,.42),(0,.1,-.4),(.17,.2,0),(-.17,.2,0),(0,-.75,0)
        for f,cc in (((nose,up,l),a),((nose,r,up),a),((nose,l,lo),b),((nose,lo,r),b),((up,t,l),a),((up,r,t),a),((lo,l,t),b),((lo,t,r),b),(((0,-.65,0),(0,-1.25,.4),(0,-1.05,0)),b),(((0,-.65,0),(0,-1.05,0),(0,-1.25,-.38)),b)):
            face(cc, *[P(*v) for v in f], k=k, sway=[S(v[1]) for v in f])

# ---- the ground: one smooth sheet from a height, cut into tiles; Walk where the place says ----
def seabed(height, inside, size=165, step=1.5, tile=22, silt=lambda x,y: 0.0):
    n = int(size/step)
    H = {}
    def h(i, j):
        if (i,j) not in H: H[i,j] = height(i*step, j*step)
        return H[i,j]
    tiles = {}
    for i in range(-n,n):
        for j in range(-n,n):
            x, y = (i+.5)*step, (j+.5)*step
            if x*x+y*y > size*size: continue
            q = [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]
            tiles.setdefault((i//tile,j//tile),[]).append((q, sand))
            if all(inside(a*step,b*step) > 0 for a,b in q): walk(*[V(a*step,b*step,h(a,b)) for a,b in q])
    for (a,b),qs in tiles.items():
        ids = {}; vs = []; fs = []
        for q,_ in qs:
            for v in q:
                if v not in ids: ids[v] = len(vs); vs.append((v[0]*step, v[1]*step, h(*v)))
            fs.append(tuple(ids[v] for v in q))
        me = bpy.data.meshes.new('Sand_%d_%d'%(a+9,b+9)); me.from_pydata(vs,[],fs); uv = me.uv_layers.new(name='Swatch'); u2 = me.uv_layers.new(name='Sway'); dirt = [clamp(silt(i*step,j*step)) for (i,j) in ids]
        for p,(_,c) in zip(me.polygons,qs):
            p.use_smooth = True
            for l in p.loop_indices: uv.data[l].uv = ((c+.5)/len(cells),.5); u2.data[l].uv = (dirt[me.loops[l].vertex_index],0)
        nor = []
        for (i,j) in ids: nor.append(V(h(i-1,j)-h(i+1,j), h(i,j-1)-h(i,j+1), 2*step).normalized()[:])
        me.normals_split_custom_set_from_vertices(nor)
        bpy.context.collection.objects.link(bpy.data.objects.new(me.name, me))
def surface(h=46, r=230, n=26):
    for i in range(-n,n):
        for j in range(-n,n):
            q = [V(a*r/n,b*r/n,h) for a,b in ((i,j),(i,j+1),(i+1,j+1),(i+1,j))]
            if q[0].xy.length < r: face(aqua, *q, k='Surface')
def build():
    total = 0
    for key,bins in groups.items():
        for i,(vs,fs,cs,sw) in enumerate(bins):
            name = '%s_%02d'%(key,i) if len(bins) > 1 or key in ('Walk','Barrier') else key
            me = bpy.data.meshes.new(name); me.from_pydata(vs,[],fs)
            if key not in ('Walk','Barrier'):
                uv = me.uv_layers.new(name='Swatch'); u2 = me.uv_layers.new(name='Sway')
                co = [0.0]*(2*len(me.loops))
                for p,c in zip(me.polygons,cs):
                    for l in p.loop_indices: co[2*l] = (c+.5)/len(cells); co[2*l+1] = .5
                uv.data.foreach_set('uv', co); u2.data.foreach_set('uv', [x for l in me.loops for x in sw[l.vertex_index]])
            bpy.context.collection.objects.link(bpy.data.objects.new(name, me)); t = sum(len(f)-2 for f in fs); total += t
            print('%-34s %7d tris'%(name, t))
    print('total', total, 'and the sand')
    bpy.ops.export_scene.fbx(filepath=str(out/(place+'.fbx')), apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, object_types={'MESH'})
    (here/(place+'.txt')).write_text('\n'.join(records)+'\n', encoding='utf-8')
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
exec(compile((here/(place+'.py')).read_text(encoding='utf-8'), place+'.py', 'exec'))
lost = [n for n in C if globals().get(n) != C[n] and not callable(globals().get(n))]
if lost: raise SystemExit('Error: %s uses the names of colors for something else: %s'%(place, ' '.join(lost)))
build()
