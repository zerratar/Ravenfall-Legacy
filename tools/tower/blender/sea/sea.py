# blender --background --python sea.py -- <project> ShipGraveyard
# Floor 8, the Sunken Fleet: everything on the sea floor, modelled from scratch (nothing from a pack in here).
# Metres. X east, Y north, Z up; a place's layout is <Place>.py, run at the end of this file. Out come
#   Assets/World/Tower/Sea/Own/<Place>.fbx   meshes named <Kind>_<zone>_<nn>; the kind picks the material (tower-sea-build.cs)
#   Assets/World/Tower/Sea/Own/Swatches.png  the colours, one cell each; alpha is how much a colour glows by itself
#   tools/tower/blender/sea/<Place>.txt      lights, spots, arrival, boss, shafts of light, bubbles (x|height|y in Unity's axes)
# Kinds: Sand, Solid (wood, stone, iron: grows green on top), Live (coral, shells, lamps), Sway (kelp, sails), Far (no shadow),
# Walk and Barrier (colliders only), Surface (the sea overhead), Whale, Fish<n> (at their own origin, swum by TowerSea).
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
lamp ffd98a 255|window ffc25e 190|window2 ee8a35 150|aqua 86f5e8 190|blue 5cc8ff 200|pearl fff0ea 70|star ff8b47 0|shell f1cbc2 0|shelld d79c9c 0
s1 6796a5 0|s2 7dabb7 0|s3 517b8b 0|s4 93bfc8 0|glass 86e6ea 110
wh1 2f5d77 0|wh2 3b6f8a 0|wh3 afcbd1 0|eye 101820 0|fg f8b740 0|fo f58446 0|fb 5bb6d8 0|fw f3efe2 0|red b8443c 0|redd 8d322f 0|teal 2f7f86 0|teald 235f69 0'''
cells = [c.split() for c in table.replace('\n','|').split('|')]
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
    name = k if k[0] in 'WBF' and (k in ('Walk','Barrier','Whale') or k.startswith('Fish')) else k+'_'+zone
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
def starfish(p, up=Z, s=.6, c=star):
    x, y = axes(up); t = U(0,tau); o = p+up*.17*s
    for i in range(5):
        a = t+i*tau/5; tip = p+(x*cos(a)+y*sin(a))*s; l, r = [p+(x*cos(b)+y*sin(b))*s*.36 for b in (a-.63,a+.63)]
        face(c, o, l, tip, k='Live'); face(oranged if c == star else c, o, tip, r, k='Live')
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

# ---- swimmers, at their own origins, heading +Y ----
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
build()
