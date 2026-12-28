# blender --background --python tools/tower/blender/noon/noon.py -- <project> SunSteps [look <folder> [x,y,z>x,y,z ...]]
# Floor 9, the Everlasting Noon: marble, gold and terracotta on top of the clouds, modelled from scratch (nothing from a pack
# in here). Metres. X east, Y north, Z up; a place's layout is <Place>.py, run at the end of this file. Out come
#   Assets/World/Tower/Noon/Own/<Place>.fbx   meshes named <Kind>_<zone>_<nn>; the kind picks the material (tower-noon-build.cs)
#   Assets/World/Tower/Noon/Own/Swatches.png  the colours, one cell each; alpha is how much a colour glows by itself
#   tools/tower/blender/noon/<Place>.txt      lights, spots, arrival, boss, the sun and its chains (x|height|y in Unity's axes)
# Kinds: Solid (marble, stone, roofs), Gold, Live (cloth that hangs still, food, flowers), Sway (leaves, wheat, banners, awnings),
# Water, Fall, Cloud, Far (no shadow), Sun and Chain (at their own origins, hung by TowerNoon), Walk and Barrier (colliders only).
# "look" also renders pictures of it with Blender, to judge a shape before Unity sees it.
import sys, pathlib
sys.path.insert(0, str(pathlib.Path(__file__).parent.parent))
from solids import *
import solids
args = sys.argv[sys.argv.index('--')+1:]; root, place = args[:2]
out = pathlib.Path(root)/'Assets/World/Tower/Noon/Own'; out.mkdir(parents=True, exist_ok=True)
here = pathlib.Path(__file__).parent
random.seed(909)
C = swatches('''m1 f4ece1 0|m2 eadfd3 0|m3 ded1c5 0|m4 cbbcb0 0|m5 b7a79d 0|m6 fbf6ee 0|pv1 efddc8 0|pv2 e6cfb8 0|pv3 f6e8d6 0|pv4 dbc1a8 0|pv5 ead6c4 0|sd1 e8d2b0 0|sd2 dcc29b 0|sd3 cfb188 0|sd4 f0dfc3 0
g1 eeb440 0|g2 cf8f27 0|g3 f9d672 0|g4 a86c1c 0|sun1 ffc93a 150|sun2 ffb01f 120|sun3 ffe27a 190|sun4 f79a12 90
r1 b52a30 0|r2 8f1c28 0|r3 cf4038 0|r4 6f1522 0|t1 d3683f 0|t2 bd5633 0|t3 e27f4f 0|t4 a5482b 0
c1 3f6030 0|c2 527a37 0|c3 2f4a27 0|c4 668f43 0|o1 8c9b4d 0|o2 a7b163 0|o3 717f3d 0|o4 bcc47a 0|lf1 5d9440 0|lf2 79b04c 0|lf3 45742f 0
b1 6f4d35 0|b2 86613f 0|b3 59402c 0|b4 9d7650 0|b5 b48c62 0|dark 2a2426 0|iron 4a4650 0|ironl 6b6674 0
rose1 d22c3e 0|rose2 f04e5c 0|pink1 ee6f9c 0|pink2 f7a3c0 0|bou1 c93a8e 0|bou2 e25fae 0|wh fdfaf4 0|lil ffd9e6 0
gp1 6b3b8f 0|gp2 8450aa 0|gp3 4f2a70 0|gr1 a9c455 0|or1 f28a2c 0|or2 ffa845 0|brd1 c98744 0|brd2 e0a55f 0|chs f5d271 0|ham b0573c 0|wine 7a1836 0
w1 2ba7b5 20|w2 45c3cb 30|w3 1f8fa2 15|w4 8be6e6 60|foam e8fdfb 70|clw ffffff 60|clw2 edf3ff 50|clw3 dbe7fb 40|clw4 c4d6f2 30
sky1 5b9be8 60|grs1 7fae48 0|grs2 94bf55 0|grs3 6b983e 0|wht1 e7bd58 0|wht2 f3d27a 0|wht3 cf9f3f 0|dirt1 b98d62 0|dirt2 a67b53 0|dirt3 cda57a 0
cl1 f6efe2 0|cl2 e5dac8 0|blu1 3b5fa8 0|blu2 2c4a87 0|blu3 6c8fd0 0|teal1 2f8f8d 0|teal2 226f70 0|vio1 5a3a78 0|vio2 442a5e 0|mag1 a83274 0|mag2 86255c 0
br1 b98a4a 0|br2 956a35 0|br3 d6ab66 0|flame ffd86a 255|lamp ffe3a0 230|win 6a5a62 6|win2 4f434c 6|sk1 e8b48c 0|scr1 f0e2bd 0|scr2 d9c594 0|snk1 6fa04a 0|snk2 87ba5a 0|stl 9aa0b0 0|hay 0e0e10 0''', out/'Swatches.png')
globals().update(C)
marble = [m1,m1,m2,m1,m6,m2,m3]; pave = [pv1,pv1,pv2,pv3,pv5,pv5,pv4,pv3]; roof = [t1,t1,t2,t3,t1,t4]
kinds = 'Solid Gold Live Sway Water Fall Cloud Far Sun Chain'.split()
State.whole = ('Walk','Barrier','Sun','Chain'); State.kind = 'Solid'
def gold(): return of_kind('Gold')
def live(): return of_kind('Live')
def swaying(): return of_kind('Sway')

# ---- floors: flat convex pieces, paved with big uneven stones; everything one walks on is one of these, a stair or a ramp ----
def rect(x0, y0, x1, y1): return [V(x0,y0),V(x1,y0),V(x1,y1),V(x0,y1)]
def disc(x, y, r, n=40, turn=None): return [V(x,y)+D(a+(pi/n if turn is None else turn))*r for a in around(n)]
def clip(q, poly):   # q cut to the convex poly (both counterclockwise, flat)
    for i in range(len(poly)):
        a, b = poly[i-1], poly[i]; nx, ny = -(b.y-a.y), b.x-a.x; r = []
        for j in range(len(q)):
            p, s = q[j-1], q[j]; dp, ds = (p.x-a.x)*nx+(p.y-a.y)*ny, (s.x-a.x)*nx+(s.y-a.y)*ny
            if (dp < 0) != (ds < 0): r.append(p.lerp(s, dp/(dp-ds)))
            if ds >= 0: r.append(s)
        q = r
        if len(q) < 3: return []
    return q
def area(q): return .5*abs(sum(q[i-1].x*q[i].y-q[i].x*q[i-1].y for i in range(len(q))))
def paving(poly, z=0.0, size=2.2, cs=pave, turn=0.0, jitter=.22, seed=3, lift=0.0):
    rnd = random.Random(seed); c, s = cos(turn), sin(turn); lo = min(min(p.x,p.y) for p in poly); hi = max(max(p.x,p.y) for p in poly); mx = sum(p.x for p in poly)/len(poly); my = sum(p.y for p in poly)/len(poly)
    R = max((p-V(mx,my)).length for p in poly); n = int(R/size)+2; pt = {}
    def at(i, j):
        if (i,j) not in pt: x, y = (i+rnd.uniform(-jitter,jitter)+(.5 if j%2 else 0))*size, (j+rnd.uniform(-jitter,jitter)*.6)*size; pt[i,j] = V(mx+x*c-y*s, my+x*s+y*c)
        return pt[i,j]
    for j in range(-n,n+1):
        for i in range(-n,n+1):
            a, b = (0,1) if j%2 else (0,0)
            for q in ([at(i,j),at(i+1,j),at(i+1+(1 if j%2 else 0),j+1),at(i+(1 if j%2 else 0),j+1)],):
                k = clip(q, poly)
                if len(k) >= 3 and area(k) > .02: face(rnd.choice(cs), *[V(p.x,p.y,z+lift) for p in k])
def floor(poly, z=0.0, size=2.2, cs=pave, seed=3, turn=0.0): paving(poly, z, size, cs, turn, seed=seed); walk(*[V(p.x,p.y,z) for p in poly])
def cliff(poly, z, deep=26, skip=(), trim_=True, c=(m2,m3,m2,m4), arches=True):   # the wall under a floor's edge, down into the clouds; skip: edges left out
    for i in range(len(poly)):
        if i in skip: continue
        a, b = poly[i-1], poly[i]; d = b-a; L = d.length; d = d/L; o = V(d.y,-d.x); a, b = V(a.x,a.y,z), V(b.x,b.y,z); n = max(1, round(L/5)); rows = 3
        for k in range(n):
            u, v = a+d*(L*k/n), a+d*(L*(k+1)/n)
            for r in range(rows): z0, z1 = -deep*(r+1)/rows, -deep*r/rows; bt = r*.35; face(pick(c), u+Z*z0-o*0+o*(bt+.35), v+Z*z0+o*(bt+.35), v+Z*z1+o*bt, u+Z*z1+o*bt)
        if arches and L > 7:   # blind arches, a pilaster between them, something green over the edge now and then
            m = max(1, round(L/6.5)); w = L/m
            for k in range(m):
                q = a+d*(w*(k+.5))+o*.16; r = w*.30; s0 = -deep*.30; pts = [q-d*r+Z*(s0-7), q+d*r+Z*(s0-7)]+[q+d*(cos(pi*i/8)*r)+Z*(s0+sin(pi*i/8)*r) for i in range(9)]; face(m5, *[p+o*.1 for p in pts])
                arch_ring(q+Z*s0+o*.12, d, r, .5, .5, n=8); [bar(q+d*(x*(r+.25))+Z*(s0-7)+o*.12, q+d*(x*(r+.25))+Z*s0+o*.12, .5, .5, m1, up=d) for x in (-1,1)]
                if random.random() < .45: creeper(q+d*U(-w*.4,w*.4)-Z*.3+o*.35, o, U(3,6.5), 1.7)
            for k in range(m+1): q = a+d*(w*k)+o*.3; bar(q-Z*.4, q-Z*(deep*.85), .9, 1.1, marble[:4], up=d)
        elif arches and i%3 == 0: q = a+o*.25; bar(q-Z*.4, q-Z*(deep*.85), .8, .9, marble[:4], up=d)
        if trim_:
            bar(a+o*.12-Z*.22, b+o*.12-Z*.22, .5, .42, m1)
            with gold(): bar(a+o*.10-Z*.62, b+o*.10-Z*.62, .3, .18, g1)
def fan_edges(poly, i): return poly[i-1], poly[i]
def inlay(pts, w=.35, z=.04, c=None, closed=False, k='Gold'):   # a line of gold let into the floor
    pts = [V(p.x,p.y,p.z) for p in pts]; n = len(pts); L, R = [], []
    for i,p in enumerate(pts):
        a = pts[i-1] if i or closed else p; b = pts[(i+1)%n] if i < n-1 or closed else p; d1 = (p-a).normalized() if (p-a).length > 1e-6 else (b-p).normalized(); d2 = (b-p).normalized() if (b-p).length > 1e-6 else d1
        o1, o2 = V(-d1.y,d1.x), V(-d2.y,d2.x); m = (o1+o2); m = m.normalized() if m.length > 1e-4 else o1; m = m*(w/2/max(.35,m.dot(o1))); L.append(p+m+Z*z); R.append(p-m+Z*z)
    for i in range(0 if closed else 1, n): face(pick([g1,g1,g2]) if c is None else c, R[i-1], R[i], L[i], L[i-1], k=k)
def star(p, r0, r1, n, w, c, z=.05, turn=0.0, wavy=False, k='Gold'):   # rays round a point, flat on the floor
    for i in range(n):
        a = turn+i*tau/n; d, e = D(a), D(a+pi/2)
        if not wavy:
            face(col(c,0), p+d*r0-e*w/2+Z*z, p+d*r1+Z*z, p+d*r0+Z*z, k=k); face(col(c,1), p+d*r0+Z*z, p+d*r1+Z*z, p+d*r0+e*w/2+Z*z, k=k)
        else:
            m = 6; q = [(r0+(r1-r0)*t/m, w*.45*(1-t/m)**.8*(1 if t < m else 0), .28*w*sin(t/m*tau*.9)*1.6) for t in range(m+1)]
            for (ra,wa,oa),(rb,wb,ob) in zip(q,q[1:]): face(col(c,0), p+d*ra+e*(oa-wa)+Z*z, p+d*rb+e*(ob-wb)+Z*z, p+d*rb+e*(ob+wb)+Z*z, p+d*ra+e*(oa+wa)+Z*z, k=k)
def annulus(p, r0, r1, c, n=48, z=.03, k=None, gap=0.0):
    for i in range(n):
        a, b = i*tau/n+gap/r1, (i+1)*tau/n-gap/r1; face(col(c,i), p+D(a)*r0+Z*z, p+D(a)*r1+Z*z, p+D(b)*r1+Z*z, p+D(b)*r0+Z*z, k=k)
def round_(p, r, c, n=32, z=.03, k=None): face(c, *[p+D(a)*r+Z*z for a in around(n)], k=k)
def leaf_flat(p, a, s, c, z=.05, k='Gold'): d, e = D(a), D(a+pi/2); face(c, p+Z*z, p+d*s*.5-e*s*.2+Z*z, p+d*s+Z*z, p+d*s*.5+e*s*.2+Z*z, k=k)
def sun_mosaic(p, R=9.0):   # the empire's sun in the floor: a disc, straight and wavy rays, a ring of laurel
    round_(p, R*.27, sd4, z=.03); annulus(p, R*.25, R*.29, (g1,g2), 32, .06, 'Gold')
    for r0,r1,cs,n in ((0,.09,(g3,g3),16),(.09,.17,(g1,g3),16),(.17,.25,(g2,g1),24)): annulus(p, R*r0, R*r1, cs, n, .05, 'Gold', gap=.0)
    star(p, R*.31, R*.78, 4, R*.16, (g1,g2), .055); star(p, R*.31, R*.66, 4, R*.13, (g3,g1), .055, pi/4); star(p, R*.31, R*.62, 8, R*.10, (g1,g1), .05, pi/8, True)
    annulus(p, R*.82, R*.835, (g1,), 48, .05, 'Gold'); annulus(p, R*.965, R, (g1,g2), 48, .05, 'Gold'); annulus(p, R*.835, R*.965, (sd4,sd1), 48, .025)
    n = int(R*3.6)
    for i in range(n):
        a = i*tau/n
        for s in (-1,1): leaf_flat(p+D(a)*R*.9, a+pi/2+s*.75, R*.075, pick([g1,g2,g1]), .055)
def meander(a, b, w=1.0, z=.045):   # a border of gold keys from a to b
    d = b-a; L = d.length; d = d/L; e = V(-d.y,d.x); n = max(1, round(L/(w*1.5))); u = L/n; t = w*.16
    for s in (0,w): inlay([a+e*s, b+e*s], t*.7, z)
    for i in range(n): o = a+d*(u*i); q = [(0,.18),(0,.82),(.72,.82),(.72,.38),(.36,.38),(.36,.6)]; inlay([o+d*(x*u+.1*u)+e*(y*w) for x,y in q], t, z)

# ---- walls, columns, arches ----
def column(p, h=7.0, r=.62, c=(m1,m2), base=True, block=True, band=True, k=None, n=12):
    prof = [(r*1.02,.0,m2),(r,.35*r,m2),(r*.86,h,c)] if k != 'Far' else [(r,0,m2),(r*.86,h,c)]
    b = r*.9 if base else 0
    if base: slab(p, r*2.9, r*2.9, r*.42, m2, m1, k); cyl(p+Z*r*.42, r*1.28, r*.48, [m1,m2], r*1.1, n, k)
    lathe(p+Z*b, [(q,z*(h-b-r*1.25)/h if z > r else z,cc) for q,z,cc in prof], n, k, cap=False); t = p+Z*(h-r*1.25)
    if band and k != 'Far':
        with gold(): cyl(t-Z*r*.12, r*1.0, r*.3, [g1,g2,g1,g3], r*1.05, n)
    lathe(t+Z*r*.15, [(r*.9,0,m1),(r*1.35,r*.6,m1)], n, k); slab(t+Z*r*.72, r*2.9, r*2.9, r*.53, m1, m2, k)
    if block: barrier(p, r*1.35, h, 8)
def pillar(p, w=1.6, h=9.0, k=None, block=True, bands=(.12,.88)):   # a square one
    slab(p, w*1.35, w*1.35, w*.35, m2, m1, k); bar(p+Z*w*.3, p+Z*(h-w*.3), w, w, marble[:4], k, up=N); slab(p+Z*(h-w*.45), w*1.4, w*1.4, w*.45, m1, m1, k)
    if k != 'Far':
        with gold(): [slab(p+Z*(h*q), w*1.1, w*1.1, w*.16, g1, g3) for q in bands]
    if block: barrier(p, w*.78, h, 4 if False else 8)
def arch_ring(p, d, r, t, depth, c=(m1,m2,m1,m3), k=None, n=10, flat=1.0, trim_=True):   # half a ring of stones over an opening; d: along the wall
    o = V(d.y,-d.x); q = [(cos(pi*i/n), sin(pi*i/n)*flat) for i in range(n+1)]
    for i in range(n):
        (a0,b0),(a1,b1) = q[i], q[i+1]; P = lambda a,b,rr,s: p+d*(a*rr)+Z*(b*rr)+o*(s*depth/2)
        cc = c[i%len(c)]
        for s in (1,-1): f = [P(a0,b0,r,s),P(a0,b0,r+t,s),P(a1,b1,r+t,s),P(a1,b1,r,s)]; face(cc, *(f if s < 0 else f[::-1]), k=k)
        face(m3, P(a0,b0,r,1), P(a0,b0,r,-1), P(a1,b1,r,-1), P(a1,b1,r,1), k=k)
def arcade(a, b, z0, z1, n, t=1.4, pier=.32, c=marble, k=None, block=True, top=True, sun=False, open_=True):
    # a wall from a to b with n arches in it: piers, rings, the stones between and above; the ground under it at z0
    d = b-a; L = d.length; d = d/L; o = V(d.y,-d.x); w = L/n; pw = w*pier; r = (w-pw)/2; spring = z1-r-max(.7,(z1-z0)*.12)
    if spring < z0+.4: r = (z1-z0)*.45; spring = z1-r-.5; pw = w-2*r
    for i in range(n+1):
        q = a+d*(w*i); half = i in (0,n); m = q+d*(pw/4 if i == 0 else -pw/4 if i == n else 0); ww = pw/2 if half else pw
        for j in range(4 if k != 'Far' else 2):
            nn = 4 if k != 'Far' else 2; za, zb = z0+(spring-z0)*j/nn, z0+(spring-z0)*(j+1)/nn; bar(V(m.x,m.y,za), V(m.x,m.y,zb), t, ww, pick(c), k, up=d)
        bar(V(m.x,m.y,spring-.16), V(m.x,m.y,spring+.16), t+.3, ww+.3, m1, k, up=d)
        if k != 'Far':
            with gold(): bar(V(m.x,m.y,spring-.42), V(m.x,m.y,spring-.22), t+.14, ww+.14, g1, up=d)
        if block: barrier(V(m.x,m.y,z0), max(ww,t)*.62, spring-z0, 8) if abs(ww-t) < 1.2 else fence(V(m.x,m.y,z0)-d*ww/2, V(m.x,m.y,z0)+d*ww/2, t+.2, 3)
    for i in range(n):
        q = a+d*(w*(i+.5)); p = V(q.x,q.y,spring); N_ = 10 if k != 'Far' else 6; arch_ring(p, d, r, min(.55,r*.25), t+.12, k=k, n=N_)
        for s in (1,-1):   # the spandrels
            f = []
            for j in range(N_):
                x0, x1 = -cos(pi*j/N_)*r, -cos(pi*(j+1)/N_)*r; h0, h1 = sin(pi*j/N_)*r, sin(pi*(j+1)/N_)*r
                P = lambda x,h: p+d*x+Z*h+o*(s*t/2); g = [P(x0,h0),P(x1,h1),P(x1,z1-spring),P(x0,z1-spring)]; face(c[(j//3)%3], *(g if s > 0 else g[::-1]), k=k)
            for x0,x1 in ((-w/2,-r),(r,w/2)): g = [p+d*x0+o*(s*t/2),p+d*x1+o*(s*t/2),p+d*x1+Z*(z1-spring)+o*(s*t/2),p+d*x0+Z*(z1-spring)+o*(s*t/2)]; face(c[1], *(g if s > 0 else g[::-1]), k=k)
        if sun and k != 'Far':
            with gold(): [star_up(p+Z*(r+.45)+o*(s*(t/2+.12)), o*s, .55) for s in (1,-1)]
    if top: cornice(V(a.x,a.y,z1), V(b.x,b.y,z1), t+.5, k)
def cornice(a, b, t=1.2, k=None, h=.5, gild=True):
    bar(a+Z*h*.5, b+Z*h*.5, t, h, m1, k); bar(a+Z*h*1.2, b+Z*h*1.2, t+.35, h*.4, m2, k)
    if gild and k != 'Far':
        with gold(): bar(a-Z*.02, b-Z*.02, t+.12, .16, g1)
def star_up(p, n_, r, c=(g3,g1), rays=8):   # a small sun on a wall, facing n_
    x, y = axes(n_); face(g3, *[p+(x*cos(a)+y*sin(a))*r*.42+n_*.05 for a in around(10)][::1]); face(g3, *[p+(x*cos(a)+y*sin(a))*r*.42+n_*.05 for a in around(10)][::-1])
    for i in range(rays):
        a = i*tau/rays; u, v = x*cos(a)+y*sin(a), y*cos(a)-x*sin(a); L = r*(1.0 if i%2 else 1.35)
        for s,cc in ((1,c[0]),(-1,c[1])): face(cc, p+u*r*.48+v*s*r*.14, p+u*L, p+u*r*.48+n_*.09); face(cc, p+u*r*.48+n_*.09, p+u*L, p+u*r*.48+v*s*r*.14)
def wall(a, b, h, t=1.0, c=marble, base=True, block=True, k=None, caps=True, row=1.5):   # cut stones, a plinth and a cornice
    d = b-a; L = d.length; d = d/L; o = V(d.y,-d.x); nz = max(1, round(h/row)); n = max(1, round(L/2.6))
    for j in range(nz):
        z0, z1 = h*j/nz, h*(j+1)/nz; off = .5 if j%2 else 0
        for s in (1,-1):
            for i in range(n+(1 if off else 0)):
                x0, x1 = max(0,(i-off)*L/n), min(L,(i+1-off)*L/n); f = [a+d*x0+Z*z0+o*s*t/2, a+d*x1+Z*z0+o*s*t/2, a+d*x1+Z*z1+o*s*t/2, a+d*x0+Z*z1+o*s*t/2]; face(pick(c), *(f if s > 0 else f[::-1]), k=k)
    for p,s in ((a,-1),(b,1)): f = [p-o*t/2,p+o*t/2,p+o*t/2+Z*h,p-o*t/2+Z*h]; face(m2, *(f if s < 0 else f[::-1]), k=k)
    if caps: cornice(a+Z*h, b+Z*h, t+.2, k)
    else: face(m1, a-o*t/2+Z*h, a+o*t/2+Z*h, b+o*t/2+Z*h, b-o*t/2+Z*h, k=k)
    if base and k != 'Far':
        bar(a+Z*.3, b+Z*.3, t+.3, .6, m3)
        with gold(): bar(a+Z*.66, b+Z*.66, t+.2, .12, g2)
    if block: fence(a, b, t+.3, max(2.5,h))
def post(p, h=1.35, w=.62): slab(p, w, w, h, m2, m1); slab(p+Z*h, w*1.3, w*1.3, .16, m1, m1)
def balustrade(a, b, h=1.05, posts=True, block=True, every=6.0, gild=False, step=.62):
    d = b-a; L = d.length
    if L < .4: return
    d = d/L; e = (b-a).normalized(); f = V(d.x,d.y).normalized(); n = max(1, round(L/every)); m = max(1, round(L/n/step))
    bar(a+Z*.12, b+Z*.12, .5, .24, m2, up=Z); bar(a+Z*h, b+Z*h, .52, .2, m1, up=Z)
    if gild:
        with gold(): bar(a+Z*(h-.14), b+Z*(h-.14), .4, .08, g1, up=Z)
    for i in range(n):
        for j in range(1,m): p = a.lerp(b,(i+j/m)/n); lathe(p+Z*.22, [(.10,0,m1),(.17,.26,m1),(.08,.58,m2),(.13,h-.3,m1)], 6, cap=False)
    if posts: [post(a.lerp(b,i/n), h+.18) for i in range(n+1)]
    if block: fence(a, b, .5, 2.4)
def stair(a, b, w, steps=None, c=(m1,m2), rails=True, carpet=0.0, sides=True, walk_=True):   # from a (low) to b (high), w wide; a, b on the middle line
    d = V(b.x-a.x,b.y-a.y); L = d.length; d = d/L; e = V(d.y,-d.x); H = b.z-a.z; n = steps or max(1, round(H/.24)); run, up = L/n, H/n
    for i in range(n):
        p, q = a+d*(run*i), a+d*(run*(i+1)); z = up*(i+1); A = V(p.x,p.y,a.z); B = V(q.x,q.y,a.z); parts = max(2,round(w/3.2)); off = (i%2)*.5
        xs = [-w/2]+[-w/2+w*(j+off)/parts for j in range(0 if off else 1,parts) if 0 < (j+off)/parts < 1]+[w/2]
        for x0,x1 in zip(xs,xs[1:]): face(pick([c[0],c[0],c[1],m6]), A+e*x0+Z*z, A+e*x1+Z*z, B+e*x1+Z*z, B+e*x0+Z*z)
        face(m3, A+e*(-w/2)+Z*(z-up), A+e*(w/2)+Z*(z-up), A+e*(w/2)+Z*z, A+e*(-w/2)+Z*z)
        if carpet:
            for x0,x1,cc in ((-carpet/2,-carpet/2+.22,g1),(-carpet/2+.22,carpet/2-.22,r1 if i%2 else r3),(carpet/2-.22,carpet/2,g1)):
                face(cc, A+e*x0+Z*(z+.03)-d*.03, A+e*x1+Z*(z+.03)-d*.03, B+e*x1+Z*(z+.03), B+e*x0+Z*(z+.03), k='Live'); face(r2 if cc == r1 or cc == r3 else g2, A+e*x0+Z*(z-up)-d*.03, A+e*x1+Z*(z-up)-d*.03, A+e*x1+Z*(z+.03)-d*.03, A+e*x0+Z*(z+.03)-d*.03, k='Live')
    if walk_: walk(a-e*w/2-d*.4, a+e*w/2-d*.4, a+e*w/2, a-e*w/2); walk(a-e*w/2, a+e*w/2, b+e*w/2, b-e*w/2)
    if sides:
        for s in (-1,1):
            f = [a+e*(s*w/2)-Z*.8, b+e*(s*w/2)-Z*(H+.8), b+e*(s*w/2), a+e*(s*w/2)]; face(m3, *f); face(m3, *f[::-1])
            f = [v+e*s*.9 for v in f]; face(m2, *f); face(m2, *f[::-1])
            g = [a+e*(s*(w/2))+Z*.12-d*.3, b+e*(s*(w/2))+Z*.12, b+e*(s*(w/2+.9))+Z*.12, a+e*(s*(w/2+.9))+Z*.12-d*.3]; face(m1, *(g if s < 0 else g[::-1]))
    if rails:
        for s in (-1,1): x = s*(w/2+.45); balustrade(a+e*x+Z*.1, b+e*x+Z*.1)
def ramp(a, b, w): d = V(b.x-a.x,b.y-a.y).normalized(); e = V(d.y,-d.x); walk(a-e*w/2, a+e*w/2, b+e*w/2, b-e*w/2)

# ---- roofs and whole buildings ----
def tiles(a, b, c, d, w=.62, cs=roof, k=None, rows=None):   # a slope of roof tiles: eave a-b, ridge d-c
    L = max((b-a).length,(c-d).length); n = max(2, round(L/w)); H = ((d+c)/2-(a+b)/2).length; m = rows or max(2, round(H/1.0)); nrm = (b-a).cross(d-a).normalized(); nrm = nrm if nrm.z > 0 else -nrm
    for j in range(m):
        t0, t1 = j/m, (j+1)/m
        for i in range(n):
            P = lambda u,t,h: (a.lerp(b,u)).lerp(d.lerp(c,u),t)+nrm*h
            if k == 'Far': face(cs[(i+j)%len(cs)], P(i/n,t0,0), P((i+1)/n,t0,0), P((i+1)/n,t1,0), P(i/n,t1,0), k=k); continue
            cc = pick(cs); u0, u1 = i/n, (i+1)/n; um = (u0+u1)/2; hh = .16
            face(cc, P(u0,t0,.05), P(um,t0,hh), P(um,t1,hh-.05), P(u0,t1,0), k=k); face(t2 if cc != t2 else t4, P(um,t0,hh), P(u1,t0,.05), P(u1,t1,0), P(um,t1,hh-.05), k=k)
def hip_roof(p, w, d, h, over=.6, k=None, cs=roof, block=False):   # on its walls' top; p its middle
    x, y = w/2+over, d/2+over; r = max(0, abs(x-y)); A = [p+V(-x,-y),p+V(x,-y),p+V(x,y),p+V(-x,y)]
    if x >= y: R0, R1 = p+V(-r,0,h), p+V(r,0,h)
    else: R0, R1 = p+V(0,-r,h), p+V(0,r,h)
    if x >= y: tiles(A[0],A[1],R1,R0,k=k,cs=cs); tiles(A[2],A[3],R0,R1,k=k,cs=cs); tiles(A[1],A[2],R1,R1,k=k,cs=cs); tiles(A[3],A[0],R0,R0,k=k,cs=cs)
    else: tiles(A[0],A[1],R0,R0,k=k,cs=cs); tiles(A[2],A[3],R1,R1,k=k,cs=cs); tiles(A[1],A[2],R1,R0,k=k,cs=cs); tiles(A[3],A[0],R0,R1,k=k,cs=cs)
    if k != 'Far':
        for a,b in ((A[0],A[1]),(A[1],A[2]),(A[2],A[3]),(A[3],A[0])): bar(a-Z*.1, b-Z*.1, .3, .3, m1)
        if (R1-R0).length > .1: bar(R0+Z*.1, R1+Z*.1, .4, .3, t4)
        for a,b in ((A[0],R0),(A[1],R1 if x >= y else R0),(A[2],R1),(A[3],R0 if x >= y else R1)): bar(a+Z*.08, b+Z*.1, .34, .26, t2)
    else: face(m3, *A[::-1], k=k)
def pediment(p, w, h, t=1.0, k=None, sun=True, d=0.0, roof_=True):   # over columns, facing -Y; p: the middle of its bottom edge, front face; d: how far back the roof goes
    a, b, c = p+V(-w/2,0), p+V(w/2,0), p+Z*h; face(m2, a+V(.5,.18,.3), b+V(-.5,.18,.3), c+V(0,.18,-.45), k=k); bar(a+V(0,.2,.14), b+V(0,.2,.14), .8, .3, m1, k)
    for q in (a,b): bar(q+V(0,.2,.2), c+V(0,.2,.05), .9, .36, m1, k, up=N)
    if k != 'Far':
        with gold():
            bar(a+V(0,-.18,.36), b+V(0,-.18,.36), .14, .12, g1); [bar(q+V(0,-.22,.42), c+V(0,-.22,.3), .12, .12, g1, up=N) for q in (a,b)]
            if sun: star_up(p+V(0,.05,h*.42), -N, h*.24)
            for q in (a,b,c): lathe(q+V(0,.2,.3), [(.16,0,g1),(.34,.35,g1),(.12,.75,g3),(.02,1.0,g3)], 6)
    if d and roof_:
        for s in (-1,1): e = p+V(s*(w/2+.35),0,-.02); tiles(*( [e, e+V(0,d), c+V(0,d,.12), c+V(0,0,.12)] if s > 0 else [e+V(0,d), e, c+V(0,0,.12), c+V(0,d,.12)] ), k=k)
        face(m2, a+V(0,d), b+V(0,d), c+V(0,d), k=k); face(m2, c+V(0,d), b+V(0,d), a+V(0,d), k=k)
def temple(p, yaw=0, w=15.0, d=16.0, h=8.0, cols=6, steps=4, k=None, door=True, deep=1, banners=True, block=True):   # its front toward -Y
    with at_frame(p, yaw):
        for i in range(steps): g = (steps-i)*.55; slab(V(0,d/2-.0,i*.38), w+2*g, d+2*g, .38, [m2,m1,m2,m3], m1, k)
        z = steps*.38; r = min(.62, w/cols*.24)
        if block:
            with of_kind('Barrier'): box(V(0,d/2,-1), w+1.4, d+1.0, 5, 0)
        for i in range(cols): column(V(-w/2+.8+(w-1.6)*i/(cols-1),.9,z), h, r, k=k, block=False, n=12 if k != 'Far' else 6)
        side = max(2, int(d/3.4))
        for s in (-1,1): [column(V(s*(w/2-.8),.9+(d-1.8)*j/side,z), h, r, k=k, block=False, n=10 if k != 'Far' else 6) for j in range(1,side+1)]
        a, b = V(-w/2+2.4,3.6,z), V(w/2-2.4,3.6,z)
        for q in ((a,b),(b,b+V(0,d-5.4)),(b+V(0,d-5.4),a+V(0,d-5.4)),(a+V(0,d-5.4),a)): wall(*q, h, .7, base=k != 'Far', block=False, k=k, caps=False)
        if door:
            q = V(0,3.18,z); dw, dh = w*.13, h*.62; face(dark, q+V(-dw,0), q+V(dw,0), q+V(dw,0,dh), q+V(-dw,0,dh), k=k)
            if k != 'Far':
                with gold(): bar(q+V(-dw-.2,-.05,0), q+V(-dw-.2,-.05,dh+.2), .4, .3, g1, up=N); bar(q+V(dw+.2,-.05,0), q+V(dw+.2,-.05,dh+.2), .4, .3, g1, up=N); bar(q+V(-dw-.4,-.05,dh+.2), q+V(dw+.4,-.05,dh+.2), .3, .4, g1)
        top = z+h; bar(V(0,-.05,top+.55)+V(0,0,0), V(0,d,top+.55), w+.5, 1.1, [m1,m2,m2,m2], k)
        if k != 'Far':
            with gold(): [bar(V(-w/2-.3,y,top+.25), V(w/2+.3,y,top+.25), .1, .18, g1) for y in (-.1,)]; [bar(V(s*(w/2+.28),-.1,top+.25), V(s*(w/2+.28),d,top+.25), .1, .18, g1) for s in (-1,1)]
        pediment(V(0,-.1,top+1.1), w+.8, w*.24, k=k, d=d+.2)
        if banners and k != 'Far': [banner(V(s*(w/2-.8),-.2+.05,top-.4), 1.5, h*.62, 0) for s in (-1,1)]
def dome(p, r, h, c=(t1,t2,t3,t1), n=14, k=None, rib=True):
    prof = [(r*cos(pi/2*i/5), h*sin(pi/2*i/5)) for i in range(5)]+[(r*.05,h)]
    rs = [[p+D(a)*q+Z*z for a in around(n)] for q,z in prof]
    for a,b in zip(rs,rs[1:]):
        for i in range(n): face(c[(i)%len(c)], a[i-1], a[i], b[i], b[i-1], k=k)
    if k != 'Far':
        with gold():
            if rib: [path_tube([p+D(a)*(q*1.01)+Z*(z+.04) for q,z in prof[:-1]], .09, g1, 4, caps=False) for a in around(n//2)]
            lathe(p+Z*(h-.05), [(.35,0,g1),(.5,.3,g1),(.15,.7,g3),(.3,1.0,g3),(.03,1.6,g3)], 8)
def gazebo(p, r=3.6, h=5.0, n=8, k=None, block=True, vines=True):   # a ring of columns under a dome
    cyl(p, r+.9, .35, [m2,m1], n=20, k=k); cyl(p+Z*.35, r+.5, .3, [m1,m2], n=20, k=k)
    for a in around(n): column(p+D(a)*r+Z*.65, h, .34, k=k, n=8 if k != 'Far' else 6, block=False)
    lathe(p+Z*(h+.65), [(r+.35,0,m1),(r+.45,.55,(m1,m2)),(r+.75,.7,m1),(r+.75,.95,m2),(r*.9,1.0,m2)], 24 if k != 'Far' else 12, k)
    if k != 'Far':
        with gold(): lathe(p+Z*(h+.75), [(r+.42,0,g1),(r+.48,.22,(g1,g2))], 24, cap=False)
    dome(p+Z*(h+1.6), r+.35, r*.72, k=k)
    if block: [barrier(p+D(a)*r, .55, 4) for a in around(n)]
    if vines and k != 'Far': [creeper(p+D(a)*(r+.5)+Z*(h+1.2), D(a), U(1.4,3.0)) for a in around(n) if random.random() < .7]
def window(P, w, h, arch_=True, shutters=None, sill=True, lit=False):   # P(x, z, out) on a wall
    n = 6; q = [(-w/2,0),(w/2,0),(w/2,h-(w/2 if arch_ else 0))]+([(cos(pi*i/n)*w/2, h-w/2+sin(pi*i/n)*w/2) for i in range(1,n)] if arch_ else [])+[(-w/2,h-(w/2 if arch_ else 0))]
    face(win2, *[P(x,z,.04) for x,z in q])
    for (x0,z0),(x1,z1) in zip(q[1:],q[2:]): bar(P(x0,z0,.06), P(x1,z1,.06), .16, .16, m1)
    bar(P(q[-1][0],q[-1][1],.06), P(-w/2,0,.06), .16, .16, m1); bar(P(w/2,0,.06), P(w/2,h*.5,.06), .16, .16, m1)
    if sill: bar(P(-w/2-.2,-.08,.14), P(w/2+.2,-.08,.14), .3, .16, m1)
    if shutters:
        for s in (-1,1): a = s*(w/2+.12); b = s*(w/2+w*.52); f = [P(a,0,.08),P(b,0,.14),P(b,h*.92,.14),P(a,h*.92,.08)]; face(shutters[0], *f); face(shutters[0], *f[::-1]); [bar(P(a,z*h,.12), P(b,z*h,.17), .05, .08, shutters[1]) for z in (.2,.45,.7)]
def house(p, yaw=0, w=9.0, d=7.5, floors=2, c=None, awn=None, shutters=None, block=True, k=None, door=True, roof_='hip', step=3.4, vines=True, sign=None, balcony=False):   # its front toward -Y
    c = c or pick([(m1,m2),(sd4,m1),(m2,m1),(m6,m1)]); H = floors*step; sh = shutters or pick([(teal1,teal2),(blu1,blu2),(o3,c1),(t2,t4)])
    with at_frame(p, yaw):
        if block:
            with of_kind('Barrier'): box(V(0,0,-1), w+.3, d+.3, 6, 0)
        a = [V(-w/2,-d/2),V(w/2,-d/2),V(w/2,d/2),V(-w/2,d/2)]
        for i in range(4):
            q, r = a[i], a[(i+1)%4]; L = (r-q).length; e = (r-q)/L; o = V(e.y,-e.x); P = lambda x,z,s,q=q,e=e,o=o,L=L: q+e*(L/2+x)+Z*z+o*s
            for f in range(floors): face(c[(f+i)%2], P(-L/2,f*step,0), P(L/2,f*step,0), P(L/2,(f+1)*step,0), P(-L/2,(f+1)*step,0), k=k)
            if k == 'Far':
                for f in range(floors): [face(win, P(x-.5,f*step+1.1,.06), P(x+.5,f*step+1.1,.06), P(x+.5,f*step+2.4,.06), P(x-.5,f*step+2.4,.06), k=k) for x in ([-L/4,L/4] if L > 5 else [0])]
                continue
            bar(P(-L/2,.3,.06), P(L/2,.3,.06), .3, .6, m3); [bar(P(-L/2,f*step,.04), P(L/2,f*step,.04), .22, .2, m1) for f in range(1,floors)]
            n = max(1, int(L/3.0))
            for f in range(floors):
                for j in range(n):
                    x = (j-(n-1)/2)*L/n
                    if i == 0 and f == 0 and door and abs(x) < 1.2 and n%2: continue
                    if i == 0 and f == 0 and (awn is not None or not door): continue
                    if i == 2 and random.random() < .4: continue
                    window(lambda x_,z_,s_,x=x,f=f: P(x+x_,f*step+1.05+z_,s_), 1.05, 1.6, True, sh if f or random.random() < .6 else None)
                    if f and i in (0,1,3) and random.random() < .5: flowerbox(P(x,f*step+.88,.3), e, 1.3)
        for q in a:
            if k != 'Far': bar(q, q+Z*H, .5, .5, m1, up=N)
        if k == 'Far': pass
        elif door:
            q = V(0,-d/2); face(b3, q+V(-.7,-.05), q+V(.7,-.05), q+V(.7,-.05,2.3), q+V(-.7,-.05,2.3)); [bar(q+V(x,-.09,.05), q+V(x,-.09,2.25), .05, .06, b1, up=N) for x in (-.35,0,.35)]; [bar(q+V(s*.85,-.08,0), q+V(s*.85,-.08,2.4), .3, .3, m1, up=N) for s in (-1,1)]; bar(q+V(-1.05,-.1,2.5), q+V(1.05,-.1,2.5), .4, .3, m1)
            with gold(): blob(q+V(.45,-.12,1.1), V(.07,.07,.07), g1, 6)
        if awn is not None: awning(V(0,-d/2-.05,2.75), w*.86, 1.9, awn, 0); [bar(V(s*w*.36,-d/2,0), V(s*w*.36,-d/2,.0)+Z*2.6, .2, .2, m1, up=N) for s in (-1,1)]
        if balcony:
            q = V(0,-d/2,step); slab(q+V(0,-.8,-.22), w*.5, 1.6, .24, m2, m1); [bar(q+V(x,-.1,-.9), q+V(x,-1.3,-.2), .2, .24, m2) for x in (-w*.2,w*.2)]
            for u,v in ((V(-w*.25,-1.5),V(w*.25,-1.5)),(V(-w*.25,0),V(-w*.25,-1.5)),(V(w*.25,0),V(w*.25,-1.5))): balustrade(q+u, q+v, .8, False, False)
        if roof_ == 'hip': hip_roof(V(0,0,H), w, d, min(w,d)*.24, k=k)
        else:
            face(m1, *[q+Z*H for q in a], k=k); [cornice(a[i]+Z*H, a[(i+1)%4]+Z*H, .5, k, .3) for i in range(4)]
        if vines and k != 'Far' and random.random() < .7: s = pick([-1,1]); bougainvillea(V(s*(w/2-.3),-d/2-.15,0), -N, H*.9, 1.6)

# ---- cloth ----
def banner(p, w=1.6, h=4.2, yaw=0, c=(r1,r3,r2), emblem=True, rod=True):   # hangs from p, facing -Y of its yaw, two tails
    with at_frame(p, yaw):
        n = 6; ph = U(0,tau)
        def S(z): return (.10*(-z/h)**1.5*h*.35, ph-z*.7)
        for s in (1,-1):
            for i in range(n):
                z0, z1 = -h*.82*i/n, -h*.82*(i+1)/n
                for x0,x1,cc in ((-w/2,-w/2+.12*w,g1),(-w/2+.12*w,0,c[0]),(0,w/2-.12*w,c[1] if i%2 else c[0]),(w/2-.12*w,w/2,g1)):
                    q = [V(x0,-.02*s,z0),V(x0,-.02*s,z1),V(x1,-.02*s,z1),V(x1,-.02*s,z0)]; q = q if s > 0 else q[::-1]; face(cc, *q, k='Sway', sway=[S(v.z) for v in q])
            z = -h*.82
            for a,b,t,cc in ((-w/2,0,-w/2,c[0]),(0,w/2,w/2,c[0])): q = [V(a,-.02*s,z),V(t,-.02*s,-h),V(b,-.02*s,z)]; q = q if s > 0 else q[::-1]; face(cc, *q, k='Sway', sway=[S(v.z) for v in q])
        if emblem:
            zc = -h*.40; r = w*.26; sw = [S(zc)]
            for s in (1,-1):
                o = -.05*s
                q = [V(cos(a)*r*.5,o,zc+sin(a)*r*.5) for a in around(8)]; face(g3, *(q if s > 0 else q[::-1]), k='Sway', sway=[S(zc)]*8)
                for i in range(8): a = i*tau/8; L = r*(1.5 if i%2 == 0 else 1.15); q = [V(cos(a-.3)*r*.58,o,zc+sin(a-.3)*r*.58),V(cos(a)*L,o,zc+sin(a)*L),V(cos(a+.3)*r*.58,o,zc+sin(a+.3)*r*.58)]; face(g1, *(q[::-1] if s > 0 else q), k='Sway', sway=[S(zc)]*3); face(g1, *(q if s > 0 else q[::-1]), k='Sway', sway=[S(zc)]*3)
        if rod:
            with gold(): tube(V(-w/2-.2,0,.03), V(w/2+.2,0,.03), .07, .07, g1, 6); [blob(V(s*(w/2+.25),0,.03), V(.13,.13,.13), g3, 8) for s in (-1,1)]
def swag(a, b, drop=.9, c=(r1,r3,r2), depth=.7, out_=None):   # cloth hung in a bow between two points
    d = b-a; n = 8; o = out_ or V(d.y,-d.x).normalized()
    top = [a.lerp(b,i/n)-Z*(drop*.45*sin(pi*i/n)) for i in range(n+1)]; bot = [a.lerp(b,i/n)-Z*(drop*(.25+sin(pi*i/n)))+o*(.12*sin(pi*i/n)) for i in range(n+1)]
    for i in range(n):
        f = [top[i],bot[i],bot[i+1],top[i+1]]; face(c[i%3], *f, k='Live'); face(c[i%3], *f[::-1], k='Live')
        with gold(): bar(bot[i], bot[i+1], .07, .1, g1)
    for p in (a,b): q = [p+Z*.05-o*0, p+V(0,0,-drop*1.7)+o*.1]; tube(q[0], q[1], .10, .24, [c[0],c[2],c[1]], 6, k='Live')
def awning(p, w=4.0, d=2.0, c=(r1,cl1), yaw=0, drop=.75, posts=False):   # striped, sloping out from p toward -Y
    with at_frame(p, yaw):
        n = max(4, round(w/.55)); ph = U(0,tau)
        for i in range(n):
            x0, x1 = -w/2+w*i/n, -w/2+w*(i+1)/n; cc = c[i%2]; q = [V(x0,0,0),V(x0,-d,-drop),V(x1,-d,-drop),V(x1,0,0)]; sw = [(0,ph),(.03,ph+x0),(.03,ph+x1),(0,ph)]; face(cc, *q, k='Sway', sway=sw); face(cc, *q[::-1], k='Sway', sway=sw[::-1])
            f = [V(x0,-d,-drop),V(x0,-d,-drop-.3),V((x0+x1)/2,-d,-drop-.45),V(x1,-d,-drop-.3),V(x1,-d,-drop)]; sw = [(.03,ph+x0),(.05,ph+x0),(.05,ph+x0),(.05,ph+x1),(.03,ph+x1)]; face(cc, *f, k='Sway', sway=sw); face(cc, *f[::-1], k='Sway', sway=sw[::-1])
        for s in (-1,1): bar(V(s*w/2,0,0), V(s*w/2,-d,-drop), .08, .08, b2)
        if posts: [bar(V(s*(w/2-.05),-d+.05,-p.z), V(s*(w/2-.05),-d+.05,-drop), .12, .12, b2, up=N) for s in (-1,1)]
def parasol(p, r=1.8, h=2.9, c=(r1,cl1), block=True):
    cyl(p, .07, h, b2, n=6); n = 12; ph = U(0,tau); t = p+Z*(h+.55); q = [p+D(a)*r+Z*h for a in around(n)]; m = [p+D(a)*r*.98+Z*(h-.28) for a in around(n)]
    for i in range(n): f = [q[i-1],q[i],t]; face(c[i%2], *f, k='Live'); face(c[i%2], *f[::-1], k='Live'); f = [m[i-1],m[i],q[i],q[i-1]]; sw = [(.04,ph+i),(.04,ph+i+1),(0,0),(0,0)]; face(c[i%2], *f, k='Sway', sway=sw); face(c[i%2], *f[::-1], k='Sway', sway=sw[::-1])
    if block: barrier(p, .3, 3, 6)
def carpet(a, b, w=3.0, z=.045):   # laid on a floor
    d = (b-a).normalized(); e = V(d.y,-d.x); L = (b-a).length; n = max(1, round(L/3))
    for i in range(n):
        p, q = a+d*(L*i/n), a+d*(L*(i+1)/n)
        for x0,x1,cc in ((-w/2,-w/2+.25,g1),(-w/2+.25,-w/2+.45,r2),(-w/2+.45,w/2-.45,r1 if i%2 else r3),(w/2-.45,w/2-.25,r2),(w/2-.25,w/2,g1)): face(cc, p+e*x0+Z*z, p+e*x1+Z*z, q+e*x1+Z*z, q+e*x0+Z*z, k='Live')

# ---- what grows ----
def cypress(p, h=8.0, r=None, pot=False, block=True):
    r = r or h*.145
    if pot: planter(p, r*1.25, .8); p = p+Z*.7
    cyl(p-Z*.2, r*.22, h*.12+.2, [b1,b3], n=6); n = 8; ph = U(0,tau); t = U(0,tau); prof = [(.25,.07),(.92,.17),(1.0,.32),(.80,.55),(.48,.78),(.18,.93)]
    rs = [[p+D(a+t+j*.38)*(r*q*U(.88,1.12))+Z*(h*(z+U(-.015,.015))) for a in around(n)] for j,(q,z) in enumerate(prof)]
    def S(v): return (.012*max(0,v.z-p.z)**1.3*.35, ph)
    for a,b in zip(rs,rs[1:]):
        for i in range(n):
            for f in ([a[i-1],a[i],b[i-1]],[a[i],b[i],b[i-1]]): cc = pick([c1,c1,c2,c3,c1]); face(cc, *f, k='Sway', sway=[S(v) for v in f])
    top = p+Z*h
    for i in range(n): f = [rs[-1][i-1],rs[-1][i],top]; face(pick([c2,c1,c4]), *f, k='Sway', sway=[S(v) for v in f])
    face(c3, *rs[0][::-1], k='Sway')
    if block: barrier(p, max(.5,r*.7), 3)
def planter(p, r=1.2, h=.8, n=8, c=(m1,m2), soil=True):
    lathe(p, [(r*.86,0,m2),(r*.92,h*.7,c),(r*1.08,h*.75,m1),(r*1.08,h,m1),(r*.88,h,m2),(r*.86,h*.86,m3)], n, cap=False, turn=pi/n)
    with gold(): lathe(p+Z*h*.55, [(r*.93,0,g1),(r*.95,h*.12,(g1,g2))], n, cap=False, turn=pi/n)
    if soil: face(dirt2, *[p+D(a+pi/n)*r*.87+Z*h*.86 for a in around(n)])
def leafcloud(p, r, c, n=26, s=.5, ph=None, k='Sway'):   # leaves on the skin of a round crown
    ph = U(0,tau) if ph is None else ph
    for i in range(n):
        z = 1-2*(i+.5)/n; a = i*2.39996+U(-.3,.3); q = sqrt(max(0,1-z*z)); d = V(cos(a)*q,sin(a)*q,z*.8+.1); o = p+V(d.x*r.x,d.y*r.y,d.z*r.z); u = (d+V(U(-.5,.5),U(-.5,.5),U(-.2,.5))).normalized(); x, _ = axes(u); L = s*U(.8,1.3); w = L*.32
        f = [o, o+u*L*.5+x*w, o+u*L, o+u*L*.5-x*w]; cc = pick(c); face(cc, *f, k=k, sway=[(.02,ph),(.05,ph+1),(.07,ph+1),(.05,ph+1)])
def olive(p, h=4.4, s=1.0, pot=False, block=True, fruit=False):
    if pot: planter(p, 1.5*s, .95); p = p+Z*.8
    a = U(0,tau); d = D(a); e = D(a+pi/2); L = h*.52; m = [p-Z*.2, p+d*.18*s+Z*L*.35, p-d*.22*s+e*.12*s+Z*L*.7, p+d*.1*s+Z*L]; path_tube(m, [.36*s,.27*s,.24*s,.2*s], [b1,b2,b3,b1,b4], 7); ph = U(0,tau)
    for i in range(4):
        t = a+i*tau/4+U(-.3,.3); q = m[-1]+D(t)*(1.15*s)*U(.8,1.1)+Z*(U(.35,1.0)*s+h*.10); path_tube([m[-1]-Z*.15,(m[-1]+q)/2+Z*.12*s,q], [.15*s,.11*s,.07*s], [b1,b2], 5); r = V(1.05*s,1.05*s,.72*s)*U(.85,1.12)
        blob(q+Z*.25*s, r*.86, [o3,o3,o1,o1], 14, 'Sway', sway=lambda v: (.03,ph)); leafcloud(q+Z*.25*s, r, [o1,o2,o1,o3,o4], 34, .55*s, ph)
        if fruit: [blob(q+V(U(-.8,.8),U(-.8,.8),U(-.4,.3))*s, V(.12,.12,.12), pick([or1,or2]), 7, 'Live') for _ in range(5)]
    q = m[-1]+Z*(h*.36); r = V(1.2*s,1.2*s,.8*s); blob(q, r*.86, [o3,o1,o1,o2], 16, 'Sway', sway=lambda v: (.04,ph)); leafcloud(q, r, [o1,o2,o2,o4], 40, .55*s, ph)
    if block: barrier(p, .55*s if not pot else 1.5*s, 3)
def rose(p, r=.16, c=None): c = c or (rose1,rose2); ball(p, r, [c[0],c[0],c[1],c[1]], 6, 3, 'Live')
def bush(p, r=.6, c=(rose1,rose2), n=12, h=.8, leaves=(c1,lf3,lf1)): blob(p+Z*r*h*.5, V(r,r,r*h), list(leaves), 18, 'Live'); [rose(p+V(cos(i*2.4)*r*.95*sqrt((i+.5)/n),sin(i*2.4)*r*.95*sqrt((i+.5)/n),r*h*.5+r*h*1.0*sqrt(max(0,1-(i+.5)/n*.85))), r*.24, c) for i in range(n)]
def urn(p, s=1.0, c=(rose1,rose2), stand=0.0, block=True, flowers=True, trail=True):   # a marble urn full of flowers, on a plinth if asked
    if stand:
        slab(p, 1.5*s, 1.5*s, .25, m2, m1); slab(p+Z*.25, 1.15*s, 1.15*s, stand-.45, [m1,m2,m1,m3], m1); slab(p+Z*(stand-.2), 1.45*s, 1.45*s, .2, m1, m1)
        with gold(): slab(p+Z*(stand-.36), 1.22*s, 1.22*s, .1, g1, g1)
    q = p+Z*stand; lathe(q, [(.30*s,0,m2),(.34*s,.1*s,m2),(.14*s,.26*s,m1),(.16*s,.36*s,m1),(.52*s,.66*s,(m1,m2)),(.60*s,.98*s,(m1,m2)),(.72*s,1.04*s,m1),(.72*s,1.14*s,m1),(.5*s,1.12*s,m3)], 12)
    with gold(): lathe(q+Z*.84*s, [(.575*s,0,g1),(.605*s,.1*s,(g1,g2))], 12, cap=False); lathe(q+Z*.27*s, [(.17*s,0,g1),(.17*s,.08*s,g1)], 8, cap=False)
    if flowers: bush(q+Z*1.05*s, .72*s, c, 14)
    if trail: [creeper(q+D(a)*.66*s+Z*1.12*s, D(a), U(.5,1.1)*s, .5*s, flowers=None) for a in [U(0,tau) for _ in range(4)]]
    if block: barrier(p, .7*s, 3)
def creeper(p, o, L=2.0, w=.5, flowers=(pink1,wh), c=(lf1,lf2,lf3)):   # leaves hanging down a wall from p; o: out of the wall
    e = V(-o.y,o.x); n = max(4, int(L*7)); ph = U(0,tau)
    for i in range(n):
        t = i/n; q = p-Z*(L*t)+e*(sin(t*9+ph)*w*.35*(1-t*.5)+U(-.5,.5)*w*(1-t*.7))+o*U(.03,.14); s = U(.18,.30)*(1.15-.4*t); f = [q+Z*s*.5, q-e*s*.55+o*.05, q-Z*s*.8, q+e*s*.55+o*.05]; cc = pick(c); face(cc, *f, k='Live'); face(cc, *f[::-1], k='Live')
        if flowers and random.random() < .22: rose(q+o*.08, .11, flowers)
def bougainvillea(p, o, h=5.0, w=2.0, c=(bou1,bou2)):   # climbs a wall from the ground and spreads
    e = V(-o.y,o.x); path_tube([p+o*.05,p+e*.2+Z*h*.3+o*.08,p-e*.15+Z*h*.6+o*.05,p+e*.1+Z*h*.8+o*.05], [.10,.08,.06,.04], b1, 5)
    for i in range(int(h*w*4.2)):
        t = U(0,1)**.7; q = p+Z*(h*t)+e*(random.gauss(0,.34)*w*(.35+.9*t))+o*U(.05,.28); s = U(.2,.36); f = [q+Z*s*.6, q-e*s*.55, q-Z*s*.6+o*.12, q+e*s*.55]; cc = pick(c) if random.random() < .62 else pick([lf1,lf3,lf2]); face(cc, *f, k='Live'); face(cc, *f[::-1], k='Live')
def flowerbox(p, e, w=1.3): o = V(e.y,-e.x); bar(p-e*w/2, p+e*w/2, .36, .28, t2); [rose(p+e*(w*(i/5-.5))+Z*.24+o*U(-.08,.08), .14, pick([(rose1,rose2),(pink1,pink2),(wh,cl1)])) for i in range(6)]; [blob(p+e*(w*(i/3-.5))+Z*.14, V(.24,.2,.14), [lf3,lf1], 8, 'Live') for i in range(4)]
def hedge(a, b, h=1.0, w=.9, block=True): 
    n = max(1, round((b-a).length/1.3)); [blob(a.lerp(b,(i+.5)/n)+Z*h*.42, V(w*.62+.12,w*.62+.12,h*.62), [c3,c1,c1,c2], 16, 'Live', flat=.75) for i in range(n)]
    if block: fence(a, b, w, 2)
def grass_tuft(p, s=.5, c=(grs1,grs2,grs3)):
    ph = p.x*.4+p.y*.3
    for i in range(6): a = i*2.4+p.x; d = D(a); b = p+d*.08*s; w = Z.cross(d)*.06*s; h = s*U(.6,1.1); t = b+d*.3*s+Z*h; f = [b-w,b+w,t]; face(pick(c), *f, k='Sway', sway=[(0,ph),(0,ph),(.12*s,ph)])
def lilypads(p, r, n=8):
    for i in range(n):
        q = p+V(cos(i*2.4)*r*sqrt((i+.5)/n), sin(i*2.4)*r*sqrt((i+.5)/n), .05); s = U(.3,.55); a0 = U(0,tau); face(pick([lf1,lf2,lf3]), *[q+D(a0+a*.92+.25)*s for a in around(9)], k='Live')
        if i%2 == 0:
            for j in range(2):
                for a in around(7): d = D(a+j*.45); e = V(-d.y,d.x); h = .10+.16*j; f = [q+Z*.03, q+d*.17+e*.08+Z*h, q+d*(.30-.08*j)+Z*(h+.05), q+d*.17-e*.08+Z*h]; face(wh if j else lil, *f, k='Live')
            blob(q+Z*.14, V(.07,.07,.07), g3, 7, 'Live')

# ---- water ----
def water(poly, z, c=(w1,w1,w2,w3), size=2.4): paving(poly, z, size, c, .3, .3, seed=8) if State.kind == 'Water' else wet(poly, z, c, size)
def wet(poly, z, c, size):
    with of_kind('Water'): paving(poly, z, size, c, .3, .3, seed=8)
def basin(poly, z=0.0, h=.55, deep=.28, t=.55, block=True, gild=True):   # a pool with a rim round it, standing on a floor; poly counterclockwise, the water's edge
    n = len(poly); c = sum(poly, V(0,0))/n; O = [c+(p-c)*(1+t/max(.1,(p-c).length)) for p in poly]
    for i in range(n):
        a, b, u, v = poly[i-1], poly[i], O[i-1], O[i]; zz = Z*(z+h); face(m1 if i%2 else m2, u+zz, v+zz, b+zz, a+zz); face(m2, u+Z*z, v+Z*z, v+zz, u+zz); face(m3, b+Z*z, a+Z*z, a+zz, b+zz)
        if gild:
            with gold(): f = [u+(u-c).normalized()*.04, v+(v-c).normalized()*.04]; face(g1, f[0]+Z*(z+h*.62), f[1]+Z*(z+h*.62), f[1]+Z*(z+h*.84), f[0]+Z*(z+h*.84))
    wet(poly, z+h-deep, (w1,w1,w2,w3), 1.8)
    if block:
        for i in range(n): fence(V(*O[i-1][:2],z), V(*O[i][:2],z), .3, 2)
def waterfall(a, b, h, out_=None, curve=1.2, foam_=True):   # a sheet of water over the edge a-b, h down
    d = (b-a); w = d.length; d = d/w; o = out_ or V(d.y,-d.x); n = max(2, round(w/.5)); m = 8
    P = lambda i,j: a+d*(w*i/n)+o*(curve*(j/m)**.5+.05)-Z*(h*(j/m)**1.3)
    for i in range(n):
        cc = pick([w2,w4,w4,foam,w2])
        for j in range(m): face(cc if random.random() < .8 else foam, P(i,j+1), P(i+1,j+1), P(i+1,j), P(i,j), k='Fall', sway=[((i)/n*w,h*(j+1)/m),((i+1)/n*w,h*(j+1)/m),((i+1)/n*w,h*j/m),(i/n*w,h*j/m)])
    if foam_: [blob(P(U(0,n),m)+V(U(-.3,.3),U(-.3,.3),.05), V(.45,.45,.25)*U(.7,1.3), [foam,clw], 9, 'Live') for _ in range(int(w*2))]
def lion_mask(p, n_, s=1.0, spout=2.0):   # a lion's face on a wall, water out of its mouth
    yaw = math.degrees(math.atan2(n_.x,-n_.y))
    with at_frame(p, yaw, 0, 0, s):
        with gold():
            for i in range(14): a = i*tau/14; blob(V(cos(a)*.62,-.05,sin(a)*.62), V(.24,.18,.24), [g2,g1,g1], 8)
            blob(V(0,-.12,0), V(.55,.35,.55), [g2,g1,g3], 18); blob(V(0,-.42,-.12), V(.27,.25,.2), [g1,g3], 12); [blob(V(x*.22,-.42,.16), V(.08,.06,.07), dark, 7, 'Live') for x in (-1,1)]; blob(V(0,-.64,.0), V(.09,.06,.06), g4, 7)
            face(dark, *[V(cos(a)*.16,-.62,-.30+sin(a)*.12) for a in around(8)], k='Live')
    if spout: x = V(-n_.y,n_.x)*(.16*s); waterfall(p+n_*.6*s-Z*.32*s-x, p+n_*.6*s-Z*.32*s+x, spout, n_, .55*s, True)

# ---- figures ----
def laurel(p, r=.3, c=(g1,g3,g2), up=Z, tilt=0): 
    x, y = axes(up)
    with gold():
        for i in range(16):
            a = -pi/2+.25+(i+.5)/16*(tau-.5); d = x*cos(a)+y*sin(a); e = y*cos(a)-x*sin(a); s = 1 if a < pi/2 else -1; q = p+d*r
            for h in (-1,1): f = [q, q+e*s*r*.28+d*r*.22+up*h*r*.16, q+e*s*r*.55+d*r*.18+up*h*r*.22, q+e*s*r*.24-d*r*.02+up*h*r*.10]; face(col(c,i), *f); face(col(c,i), *f[::-1])
def person(p, yaw=0, s=1.0, pose='stand', c=(m2,m1,m1,m6), toga=None, trim=None, head='short', hold=None, crown=False, k=None, seat=.55, seed=None, detail=1):
    # a statue about 1.9 m tall at size 1, looking toward -Y: robes to the ankles, one arm doing something
    rnd = random.Random(seed if seed is not None else random.random()); body = list(c); robe = [toga[0],toga[1],toga[0],toga[1]] if toga else [c[0],c[1],c[1],c[0]]; n = 8 if detail else 6
    with at_frame(p, yaw, 0, 0, s):
        with of_kind(k or State.kind):
            if pose == 'sit':
                h0 = seat; blob(V(0,.05,h0+.14), V(.30,.30,.20), robe, 12); torso = V(0,.08,h0+.12)
                for x in (-1,1): path_tube([V(x*.13,.02,h0+.16),V(x*.17,-.48,h0+.16),V(x*.17,-.52,.06)], [.15,.13,.10], robe, 5); blob(V(x*.17,-.62,.05), V(.08,.15,.06), body, 7)
                if detail: f = [V(-.26,-.5,h0+.24),V(.26,-.5,h0+.24),V(.24,-.62,.12),V(-.24,-.62,.12)]; face(robe[1], *f[::-1]); face(robe[1], *f)
            else:
                lathe(V(0,0,0), [(.30,0,robe),(.27,.3,robe),(.24,.8,robe),(.21,1.05,robe)], n); torso = V(0,0,.95); [blob(V(x*.12,-.24,.04), V(.08,.14,.06), body, 7) for x in (-1,1)]
            lathe(torso, [(.21,0,robe),(.24,.22,body if toga else robe),(.29,.46,body),(.20,.58,body),(.08,.62,body)], n); hd = torso+Z*.80; tube(torso+Z*.55, hd-Z*.05, .075, .07, body, 6)
            blob(hd+V(0,-.01,.02), V(.135,.155,.17), body, 16 if detail else 10, rough=(.94,1.06), seed=5)
            if detail: blob(hd+V(0,-.165,-.005), V(.03,.05,.04), body, 6, seed=2); bar(hd+V(-.08,-.135,.055), hd+V(.08,-.135,.055), .05, .035, body[0]); bar(hd+V(-.04,-.145,-.075), hd+V(.04,-.145,-.075), .03, .02, body[0])
            hc = body if not trim else trim
            if head == 'short': blob(hd+V(0,.03,.09), V(.16,.17,.13), hc, 14, seed=7)
            elif head == 'long': blob(hd+V(0,.04,.08), V(.17,.18,.14), hc, 14, seed=7); blob(hd+V(0,.13,-.10), V(.13,.10,.22), hc, 12, seed=8)
            elif head == 'beard': blob(hd+V(0,.03,.09), V(.16,.17,.12), hc, 14, seed=7); blob(hd+V(0,-.10,-.14), V(.10,.09,.13), hc, 12, seed=9)
            sh = torso+Z*.45
            def arm(x, e, h_): path_tube([sh+V(x*.25,0,0), e, h_], [.085,.07,.055], body, 5); blob(h_, V(.065,.065,.065), body, 7)
            if pose == 'point': arm(1, sh+V(.42,-.18,.16), sh+V(.58,-.38,.52)); path_tube([sh+V(.58,-.38,.52),sh+V(.64,-.46,.68)], [.03,.02], body, 4); arm(-1, sh+V(-.40,-.02,-.26), sh+V(-.22,-.26,-.36)); hand = sh+V(-.22,-.28,-.36)
            elif pose == 'raise': arm(1, sh+V(.40,-.10,.10), sh+V(.40,-.18,.42)); arm(-1, sh+V(-.38,-.06,-.24), sh+V(-.26,-.28,-.30)); hand = sh+V(.40,-.18,.50)
            elif pose == 'sit' and rnd.random() < .45: arm(1, sh+V(.36,-.14,-.10), sh+V(.30,-.34,.16)); arm(-1, sh+V(-.34,-.04,-.24), sh+V(-.18,-.34,-.30)); hand = sh+V(.30,-.36,.24)
            elif pose == 'sit': [arm(x, sh+V(x*.36,-.06,-.24), sh+V(x*.18,-.36,-.30)) for x in (-1,1)]; hand = None
            else: arm(1, sh+V(.36,-.02,-.28), sh+V(.34,-.18,-.50)); arm(-1, sh+V(-.36,-.04,-.24), sh+V(-.10,-.26,-.18)); hand = sh+V(-.10,-.28,-.14)
            if toga and detail:   # over the shoulder and across
                path_tube([torso+V(.24,-.10,.02),torso+V(.05,-.26,.22),torso+V(-.20,-.16,.48),torso+V(-.24,.08,.50),torso+V(-.05,.24,.25),torso+V(.22,.12,.02)], [.09,.10,.10,.09,.10,.09], [toga[0],toga[1]], 5); lathe(torso+Z*.0, [(.225,-.02,toga[1]),(.225,.05,g1)], 8, cap=False)
            if hold == 'cup' and hand:
                with gold(): lathe(hand+Z*.03, [(.05,0,g1),(.02,.05,g1),(.02,.10,g1),(.09,.2,g3)], 7)
            if hold == 'scroll' and hand: tube(hand-V(.14,0,0), hand+V(.14,0,0), .045, .045, scr1, 6, k='Live')
            if hold == 'spear' and hand: tube(hand-Z*1.4*(1 if pose != 'sit' else .8), hand+Z*1.0, .025, .025, body[0], 5); tube(hand+Z*1.0, hand+Z*1.3, .07, .005, body[1], 4)
        if crown: laurel(hd+Z*.09, .175)
    return
def lion(p, yaw=0, s=1.0, c=(m3,m2,m1,m6), crown=True, block=True, plinth=2.2):   # sits up straight, wreath on, about 4.6 m at size 1, looking toward -Y
    with at_frame(p, yaw):
        if plinth:
            slab(V(0,.3,0), 4.0*s, 5.6*s, .45, m2, m1); slab(V(0,.3,.45), 3.5*s, 5.1*s, plinth-.9, [m1,m2,m1,m2], m1); slab(V(0,.3,plinth-.45), 3.9*s, 5.5*s, .45, m1, m2)
            with gold(): slab(V(0,.3,plinth-.62), 3.62*s, 5.22*s, .2, g1, g1); [leaf_wall(V(x*(.12+.26*j)*s,.3-2.58*s,plinth*.5+.06*j*j), -N, x, .34*s) for x in (-1,1) for j in range(5)]
            if block:
                with of_kind('Barrier'): box(V(0,.3,-1), 3.9*s, 5.5*s, 5, 0)
        with at_frame(V(0,0,plinth), 0, 0, 0, s):
            B = list(c); blob(V(0,1.15,1.0), V(1.12,1.35,1.12), B, 26, seed=3); blob(V(0,.35,1.85), V(1.0,1.05,1.35), B, 26, seed=4); blob(V(0,-.35,2.1), V(.92,.75,1.15), B, 24, seed=5)   # rump, body, chest
            for x in (-1,1):
                blob(V(x*1.0,1.0,.72), V(.52,1.0,.78), B, 18, seed=6); blob(V(x*1.12,-.05,.22), V(.42,.75,.26), B, 14, seed=7)   # haunch, hind paw
                path_tube([V(x*.55,-.75,2.0),V(x*.60,-1.05,1.1),V(x*.60,-1.15,.25)], [.42,.33,.34], B, 7); blob(V(x*.60,-1.45,.2), V(.38,.55,.24), B, 14, seed=8); [blob(V(x*.60+j*.2,-1.88,.16), V(.13,.16,.14), B, 8, seed=9) for j in (-1,0,1)]
            path_tube([V(0,2.3,.45),V(.9,2.55,.25),V(1.5,1.9,.2),V(1.62,1.2,.22)], [.16,.14,.14,.12], B, 6); blob(V(1.62,1.0,.24), V(.24,.34,.22), B, 10)
            h = V(0,-.75,3.55); blob(h+V(0,.38,-.10), V(1.12,.85,1.18), B, 34, seed=11, rough=(.78,1.16)); blob(h+V(0,.0,-.62), V(.82,.62,.75), B, 24, seed=12, rough=(.8,1.15))   # mane
            blob(h+V(0,-.42,.10), V(.62,.62,.62), B, 26, seed=13, rough=(.95,1.05)); blob(h+V(0,-.98,-.12), V(.36,.42,.27), B, 18, seed=14); blob(h+V(0,-.88,-.42), V(.27,.32,.16), B, 12, seed=15); blob(h+V(0,-1.36,.02), V(.15,.09,.10), m4, 8, seed=16)
            for x in (-1,1): blob(h+V(x*.62,.05,.72), V(.22,.12,.26), B, 10, seed=17); blob(h+V(x*.27,-.90,.24), V(.09,.06,.06), m5, 7, seed=18); bar(h+V(x*.10,-.96,.36), h+V(x*.46,-.78,.42), .12, .10, B[1])
            if crown: laurel(h+V(0,-.12,.62), .74, up=V(0,-.30,1).normalized())
            with gold():   # collar with the sun on it
                path_tube([V(cos(a)*1.0,-.18-sin(a)*.82 if sin(a) > 0 else .3-sin(a)*.75,2.55-.55*max(0,sin(a))) for a in [tau*i/16 for i in range(17)]], .11, [g1,g2], 5, caps=False); star_up(V(0,-1.16,1.92), -N, .34); cyl(V(0,-1.02,1.92)-V(0,0,0), .02, .02, g1, n=4)
def leaf_wall(p, n_, s, L, c=(g1,g3)):   # one leaf of a laurel on a wall
    e = V(-n_.y,n_.x)*s; a, b = p, p+e*L*.7+Z*L*.6
    for h,cc in ((1,c[0]),(-1,c[1])): m = (a+b)/2+(Z*h*.7-e*h*.6)*L*.28; f = [a+n_*.02,m+n_*.02,b+n_*.02]; face(cc, *f); face(cc, *f[::-1])

# ---- the feast nobody has finished, and other things people left ----
def amphora(p, s=1.0, c=(t1,t2,t1,t3), lean=0, yaw=0, band=True):
    with at_frame(p, yaw, 0, lean, s):
        lathe(V(0,0,0), [(.10,0,c),(.16,.08,c),(.34,.45,c),(.36,.72,c),(.22,.98,c),(.10,1.10,c),(.10,1.26,c),(.17,1.34,c),(.10,1.32,dark)], 10); [path_tube([V(x*.10,0,1.22),V(x*.30,0,1.18),V(x*.30,0,.92)], .035, c[1], 5) for x in (-1,1)]
        if band: lathe(V(0,0,.52), [(.352,0,m1),(.365,.12,m1)], 10, cap=False)
def goblet(p, s=1.0):
    with gold(): lathe(p, [(.10*s,0,g1),(.03*s,.05*s,g1),(.03*s,.16*s,g1),(.11*s,.24*s,g3),(.12*s,.38*s,(g1,g3))], 8, cap=False); face(wine, *[p+D(a)*.10*s+Z*.34*s for a in around(8)], k='Live')
def grapes(p, s=1.0, c=(gp1,gp2,gp3), hang=False):
    n = 12
    for i in range(n): t = i/n; r = .20*s*(1-t*.75) if hang else .22*s*(1-t*.5); a = i*2.4; ball(p+D(a)*r*sqrt(U(.3,1))+Z*((-.55*t if hang else .20*t)*s), .088*s, [c[2],c[0],c[1]], 5, 3 if not hang else 2, 'Live')
def fruitbowl(p, s=1.0):
    with gold(): lathe(p, [(.22*s,0,g1),(.08*s,.08*s,g1),(.10*s,.18*s,g1),(.52*s,.36*s,(g1,g2)),(.56*s,.44*s,g3)], 12)
    grapes(p+V(-.18*s,0,.46*s), s); [ball(p+V(.20*s+.16*s*cos(a),.16*s*sin(a),.52*s), .11*s, [or1,or1,or2], 7, 4, 'Live') for a in around(4)]; ball(p+V(.2*s,0,.66*s), .11*s, [or1,or2], 7, 4, 'Live')
def roast(p, s=1.0):
    with gold(): cyl(p, .55*s, .05*s, g1, .62*s, 12)
    with live(): blob(p+Z*.24*s, V(.42,.30,.24)*s, [ham,brd1,brd2], 18); [(path_tube([p+V(x*.25*s,-.1*s,.2*s),p+V(x*.42*s,-.24*s,.34*s)], [.10*s,.05*s], brd1, 6), blob(p+V(x*.45*s,-.27*s,.38*s), V(.05,.05,.05)*s, wh, 6)) for x in (-1,1)]
def bread(p, s=1.0, yaw=0):
    with at_frame(p, yaw, 0, 0, s):
        with live(): blob(V(0,0,.10), V(.32,.16,.13), [brd1,brd1,brd2], 14); [bar(V(x,-.08,.21), V(x+.05,.08,.21), .03, .03, scr1) for x in (-.15,0,.15)]
def cheese(p, s=1.0):
    with live(): q = [D(a)*.3*s for a in [i*tau*.8/8 for i in range(9)]]; [face(chs, p+q[i], p+q[i+1], p+q[i+1]+Z*.2*s, p+q[i]+Z*.2*s) for i in range(8)]; [face(chs, p+Z*.2*s, p+q[i]+Z*.2*s, p+q[i+1]+Z*.2*s) for i in range(8)]; face(scr1, p, p+q[0], p+q[0]+Z*.2*s, p+Z*.2*s); face(scr1, p+q[8], p, p+Z*.2*s, p+q[8]+Z*.2*s)
def stool(p, c=(b2,b4)): [bar(p+V(x*.2,y*.2,0), p+V(x*.15,y*.15,.42), .08, .08, b1, up=N) for x in (-1,1) for y in (-1,1)]; box(p+Z*.42, .5, .5, .09, c)
def feast(p, yaw=0, w=5.0, d=1.5, c=(cl1,cl2), run=True, stools=True, block=True):   # a long table, laid; it has been lunch for a thousand years
    with at_frame(p, yaw):
        if block:
            with of_kind('Barrier'): box(V(0,0,-1), w+.2, d+.2, 3, 0)
        n = round(w/.6); h = .92; top = [V(-w/2,-d/2,h),V(w/2,-d/2,h),V(w/2,d/2,h),V(-w/2,d/2,h)]; face(c[0], *top, k='Live')
        for i in range(4):
            a, b = top[i], top[(i+1)%4]; m = max(2, round((b-a).length/.5)); o = V((b-a).y,-(b-a).x).normalized()
            for j in range(m): u, v = a.lerp(b,j/m), a.lerp(b,(j+1)/m); k0, k1 = [.05+.06*(q%2) for q in (j,j+1)]; face(c[j%2], u-Z*.72+o*k0, v-Z*.72+o*k1, v, u, k='Live')
        if run:
            for x0,x1,cc in ((-.62,-.5,g1),(-.5,.5,r1),(.5,.62,g1)): x0 *= w*.16; x1 *= w*.16; face(cc, V(x0,-d/2-.02,h+.012), V(x1,-d/2-.02,h+.012), V(x1,d/2+.02,h+.012), V(x0,d/2+.02,h+.012), k='Live'); [face(cc, *([V(x0,s*(d/2+.10),h-.55),V(x1,s*(d/2+.10),h-.55),V(x1,s*(d/2+.03),h+.012),V(x0,s*(d/2+.03),h+.012)][::1 if s < 0 else -1]), k='Live') for s in (-1,1)]
        items = [fruitbowl, roast, bread, cheese, fruitbowl, bread]; m = max(2, int(w/1.1))
        for i in range(m): x = -w/2+.6+(w-1.2)*i/(m-1); items[(i*5+int(abs(p.x)))%len(items)](V(x,U(-.2,.2),h+.02), U(.75,.95)); goblet(V(x+.35,-d*.34,h+.02)); 
        for i in range(m): goblet(V(-w/2+.5+(w-1)*i/(m-.5),d*.34,h+.02)) if i%2 else None
        if stools: [stool(V(-w/2+.8+(w-1.6)*i/(m-1),s*(d/2+.55))) for i in range(m) for s in (-1,1) if random.random() < .8]
def couch(p, yaw=0, c=(r1,r2)):   # one lies on it to eat
    with at_frame(p, yaw):
        box(V(0,0,.35), 2.4, .9, .18, b2); [cyl(V(x,y,0), .07, .4, g1, n=6, k='Gold') for x in (-1.05,1.05) for y in (-.35,.35)]
        with live(): blob(V(0,0,.62), V(1.2,.46,.16), [c[1],c[0]], 18, flat=.6); tube(V(-1.0,-.4,.82), V(-1.0,.4,.82), .19, .19, [g1,g3], 8)
        barrier(V(0,0), .9, 2)
def brazier(p, h=1.5, s=1.0, r=11, v=5, block=True):
    with gold(): lathe(p, [(.42*s,0,g2),(.38*s,.1,g1),(.09*s,.22,g1),(.08*s,h-.42,g1),(.42*s,h-.12,(g1,g2)),(.5*s,h,g3)], 10)
    with live(): blob(p+Z*(h+.28*s), V(.26,.26,.46)*s, [or1,flame,flame], 12); blob(p+Z*(h+.05), V(.38,.38,.12)*s, dark, 10)
    light(p+Z*(h+.6), 'warm', r, v)
    if block: barrier(p, .45, 3, 6)
def lantern(p, s=1.0, lit=True, hang=True):
    if hang: tube(p+Z*.32*s, p+Z*.7*s, .02, .02, iron, 4)
    with gold(): lathe(p-Z*.32*s, [(.16*s,0,g2),(.18*s,.06*s,g1)], 6); lathe(p+Z*.18*s, [(.21*s,0,g1),(.05*s,.18*s,g3)], 6); [bar(p+D(a)*.15*s-Z*.28*s, p+D(a)*.15*s+Z*.2*s, .025, .025, g2, up=N) for a in around(6)]
    lathe(p-Z*.26*s, [(.12*s,0,lamp),(.14*s,.2*s,lamp),(.11*s,.44*s,lamp)], 6, 'Live')
def crate(p, yaw=0, s=1.0):
    with at_frame(p, yaw): box(V(0,0,0), s, s, s*.9, [b2,b4,b2,b1]); [bar(V(x*s*.45,-s*.52,.05), V(x*s*.45,-s*.52,s*.86), .1, .05, b1, up=N) for x in (-1,1)]; [bar(V(-s*.5,-s*.52,z*s), V(s*.5,-s*.52,z*s), .05, .1, b1) for z in (.08,.82)]
def barrel(p, s=1.0, lying=None):
    with at_frame(p if lying is None else p+Z*.45*s, lying or 0, 0 if lying is None else 90, 0, s): z = 0 if lying is None else -.55; lathe(V(0,0,z), [(.36,0,b2),(.45,.35,(b2,b4)),(.45,.75,(b4,b2)),(.36,1.1,(b2,b4)),(.32,1.1,b1),(.32,1.04,b1)], 10); [lathe(V(0,0,z+q), [(rr,0,iron),(rr,.07,iron)], 10, cap=False) for q,rr in ((.14,.41),(.88,.42))]
def basket(p, what='grapes', s=1.0):
    lathe(p, [(.34*s,0,br1),(.44*s,.22*s,(br1,br2)),(.5*s,.42*s,(br2,br1)),(.52*s,.48*s,br3),(.44*s,.44*s,br2)], 10)
    if what == 'grapes': [grapes(p+V(cos(a)*.2*s,sin(a)*.2*s,.42*s), s*.95, pick([(gp1,gp2,gp3),(gr1,o4,o1)])) for a in around(3)]
    else: [ball(p+V(cos(i*2.4)*.3*s*sqrt(i/8),sin(i*2.4)*.3*s*sqrt(i/8),(.5+.1*(i < 3))*s), .12*s, [or1,or2] if what == 'oranges' else [rose1,rose2] if what == 'apples' else [brd1,brd2], 7, 3, 'Live') for i in range(9)]

# ---- the sun, its chains, and what is far away ----
def the_sun(r=5.0):   # at its own origin; TowerNoon hangs it
    with of_kind('Sun'):
        ball(V(0,0,0), r, (sun1,sun2,sun1,sun3), 14, 8, 'Sun')
        for i in range(12):
            for q in (0,):
                a = i*tau/12; d, e = D(a), D(a+pi/2); L = r*(2.15 if i%2 == 0 else 1.72); w = r*(.30 if i%2 == 0 else .22); tip = d*L; b0 = d*r*.92
                for s in (1,-1):
                    for h,cc in ((1,sun3 if s > 0 else sun1),(-1,sun2 if s > 0 else sun4)): f = [b0+e*s*w, tip, b0+Z*h*w*.62]; face(cc, *f); face(cc, *f[::-1])
        for i in range(8):   # and out of the ball up and down, so it is a sun from below too
            for up in (-1,1): a = (i+.5)*tau/8; d = (D(a)+Z*up*1.05).normalized(); x, y = axes(d); q = [d*r*.93+(x*cos(b)+y*sin(b))*r*.20 for b in around(5)]; [(face((sun1,sun3)[j%2], q[j-1], q[j], d*r*1.62), face((sun1,sun2)[j%2], d*r*1.62, q[j], q[j-1])) for j in range(5)]
        annulus(V(0,0,0), r*1.18, r*1.30, (sun2,sun1), 36, .12, 'Sun'); annulus(V(0,0,0), r*1.18, r*1.30, (sun4,sun2), 36, -.12, 'Sun')
        for s in (1,-1): d = Z*s; tip = d*r*1.9; q = [V(cos(a)*r*.26,sin(a)*r*.26,s*r*.93) for a in around(6)]; [ (face((sun1,sun3)[i%2], q[i-1], q[i], tip), face((sun1,sun3)[i%2], tip, q[i], q[i-1])) for i in range(6)]
def the_chain(L=40.0, w=1.0):   # straight along +Y from the origin; TowerNoon turns and stretches it from its anchor to the sun
    n = round(L/(w*1.1)); u = L/n
    for i in range(n):
        y = u*(i+.5); flat = i%2; m = 8; ov = [(cos(a)*w*.34, sin(a)*w*.68) for a in around(m)]; pts = [V(x,y+q,0) if flat else V(0,y+q,x) for x,q in ov]
        for j in range(m): tube(pts[j-1], pts[j], w*.10, w*.10, (g1,g2,g3,g1), 4, False, 'Chain')
def anchor(p, s=1.0): record('chain', world(p))
def cloudbank(p, s=1.0, c=(clw4,clw3,clw2,clw), n=None, flat=.62):
    for i in range(n or pick([4,5,6])): a = i*2.4+U(0,1); d = 3.4*s*sqrt(i); r = s*U(2.6,4.6)*(1-.05*i); blob(p+D(a)*d+Z*U(-.8,.6)*s, V(r*1.25,r*1.25,r*flat), list(c), 18, 'Cloud', rough=(.9,1.08))
def clouds(edge, z=-9, near=8, far=150, count=150, bounds=170):   # a sea of them round the place: edge(x, y) is how far outside its walls a point is
    m = 0; tries = 0
    while m < count and tries < count*30:
        tries += 1; a, d = U(0,tau), bounds*sqrt(U(0.0,1)); x, y = cos(a)*d, sin(a)*d; e = edge(x,y)
        if e < near: continue
        s = 1.0+1.5*smooth(near,70,e)*U(.6,1.2); cloudbank(V(x,y,z-U(0,2.5)+1.5*smooth(30,120,e)), s); m += 1
    face(clw3, *[V(cos(a)*bounds*1.6,sin(a)*bounds*1.6,z-3.5) for a in around(36)], k='Cloud')
def far_arches(p, yaw, n=6, h=26, w=9.0, tiers=2, k='Far'):   # aqueducts out in the clouds
    with at_frame(p, yaw):
        for t in range(tiers): arcade(V(-n*w/2,0), V(n*w/2,0), h*t/tiers-6*(t == 0), h*(t+1)/tiers, n*(1 if t == 0 else 2), 2.4, .34, k=k, block=False)
def far_town(p, yaw, n=9, spread=16, rise=12, seed=1):   # houses and a gold dome on a hill of terraces, out in the clouds
    rnd = random.Random(seed)
    with at_frame(p, yaw):
        for r,z in ((spread*1.15,0),(spread*.82,rise*.4),(spread*.5,rise*.75)): cyl(V(0,0,z-14), r*1.05, 14, [m2,m3,m2,m4], r, 16, 'Far')
        for i in range(n):
            t = i%3; r, z = ((spread*1.0,0),(spread*.68,rise*.4),(spread*.34,rise*.75))[t]; a = -pi/2+(rnd.random()-.5)*2.6; q = V(cos(a)*r*.86,sin(a)*r*.86,z); house(q, math.degrees(a)+90, rnd.uniform(5,8), rnd.uniform(4,6), rnd.choice([1,2]), k='Far', block=False, vines=False, awn=None)
        temple(V(0,-3,rise*.75), 0, 9, 8, 6, 4, 3, 'Far', False, 1, False, False); [cypress(V(cos(a)*spread*q,sin(a)*spread*q,z), rnd.uniform(4,7), block=False) for a,q,z in [(-pi/2+(rnd.random()-.5)*2.8,rnd.choice([.95,.72]),0) for _ in range(6)]]

# ---- rooms: the doors between them ----
def leaves(half=1.8, h=4.2, c=(br1,br2,br3)):   # bronze leaves of a gate, each at its own hinge; the builder hangs them in every gate
    for side,s in (('L',1),('R',-1)):
        with of_kind('Leaf%sGold'%side):
            bar(V(s*half/2,0,0), V(s*half/2,0,h), half-.03, .16, c[1], up=N)
            for i in range(2):
                for j in range(3): x, z = s*half*(.28+.44*i), h*(.17+.32*j); [face(c[0], *([V(x-half*.17,-.09*q,z-h*.12),V(x+half*.17,-.09*q,z-h*.12),V(x+half*.17,-.09*q,z+h*.12),V(x-half*.17,-.09*q,z+h*.12)][::q])) for q in (1,-1)]; blob(V(x,-.12,z), V(.10,.07,.10), g3, 8)
            for z in (.04,.34,.66,.97): bar(V(s*.03,0,h*z), V(s*(half-.03),0,h*z), .24, .10, g1)
            path_tube([V(s*(half-.3)+cos(b)*.15,-.17,h*.44+sin(b)*.15) for b in [tau*q/8 for q in range(9)]], .03, g3, 5, caps=False)
def gateway(p, yaw, half=1.8, h=4.2, wide=4.6, top=6.4, sun=True):   # a marble frame with its wall up to `wide` each side. The place records it after its room; yaw looks toward the next room
    with at_frame(p, yaw):
        for s in (-1,1):
            bar(V(s*(half+.35),0,0), V(s*(half+.35),0,h+.2), .7, 1.1, [m1,m2], up=N); a, b = V(s*(half+.7),0), V(s*wide,0); wall(*(sorted((a,b), key=lambda v: v.x)), top-.5, 1.0)
            brazier(V(s*(half+1.3),-1.3,0), 1.7, .8, 10, 4)
            with gold(): slab(V(s*(half+.35),0,h*.9), .82, 1.22, .2, g1, g3)
        bar(V(-half-.7,0,h+.75), V(half+.7,0,h+.75), 1.1, 1.1, [m1,m2]); pediment(V(0,-.6,h+1.3), half*2+2.4, 1.5, sun=sun)
def lost_colours():
    lost = [n for n in C if globals().get(n) != C[n]]
    if lost: raise SystemExit('Error: %s uses the names of colours for something else: %s'%(place, ' '.join(lost)))

# ---- pictures, to look at shapes without Unity ----
def look(folder, shots):
    import os
    s = bpy.context.scene; s.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items.keys() else 'BLENDER_EEVEE'
    img = bpy.data.images.load(str(out/'Swatches.png')); img.alpha_mode = 'CHANNEL_PACKED'
    mt = bpy.data.materials.new('look'); mt.use_nodes = True; nt = mt.node_tree; bs = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); tx = nt.nodes.new('ShaderNodeTexImage'); tx.image = img; tx.interpolation = 'Closest'; uv = nt.nodes.new('ShaderNodeUVMap'); uv.uv_map = 'Swatch'
    nt.links.new(uv.outputs[0], tx.inputs[0]); nt.links.new(tx.outputs[0], bs.inputs['Base Color']); nt.links.new(tx.outputs[0], bs.inputs['Emission Color']); nt.links.new(tx.outputs[1], bs.inputs['Emission Strength']); bs.inputs['Roughness'].default_value = .7
    for o in bpy.data.objects:
        if o.type != 'MESH': continue
        if o.name.startswith(('Walk','Barrier','Leaf')) or place != 'Kit' and o.name.startswith(('Chain','Sun')): o.hide_render = True; continue
        o.data.materials.append(mt)
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.25,.45,.85,1); w.node_tree.nodes['Background'].inputs[1].default_value = .55
    L = bpy.data.lights.new('s','SUN'); L.energy = 2.3; L.color = (1,.95,.86); lo = bpy.data.objects.new('s',L); lo.rotation_euler = (math.radians(35),math.radians(12),math.radians(25)); s.collection.objects.link(lo)
    cam = bpy.data.cameras.new('c'); cam.clip_end = 900; co = bpy.data.objects.new('c',cam); s.collection.objects.link(co); s.camera = co; s.render.resolution_x, s.render.resolution_y = 1500, 900; s.view_settings.view_transform = 'Standard'; s.render.image_settings.file_format = 'JPEG'
    for i,t in enumerate(shots):
        a, b = [Vector([float(v) for v in q.split(',')]) for q in t.split('>')]; co.location = a; co.rotation_euler = (b-a).to_track_quat('-Z','Y').to_euler(); cam.lens = 30; s.render.filepath = os.path.join(folder, '%s-%d.jpg'%(place,i+1)); bpy.ops.render.render(write_still=True)

bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
exec(compile((here/(place+'.py')).read_text(encoding='utf-8'), place+'.py', 'exec'))
lost_colours()
build(out, here, place)
if 'look' in args: i = args.index('look'); look(args[i+1], args[i+2:])
