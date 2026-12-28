# The Senate (part 9-5): five rooms of a house where the same bill has been debated for a thousand years.
# The Steps of Procedure -> The Library -> The Archive (forms, in triplicate) -> The Emperor's Gallery -> The Chamber,
# a half circle of benches round the floor, where Senator Verbosus has not finished yet. Straight, then west, north, back east.
H = 6.0
ROOMS = [('The Steps of Procedure',(-15,-100,15,-72)), ('The Library',(-18,-68,18,-34)), ('The Archive of Forms',(-60,-64,-22,-30)), ("The Emperor's Gallery",(-58,-26,-24,16)), ('The Chamber',(-20,-18,38,42))]
GATES = [(0,-70,0), (-20,-48,90), (-41,-28,0), (-22,8,-90)]
def boxout(x, y, b): return max(b[0]-x, x-b[2], b[1]-y, y-b[3])
def outside(x, y): return min(boxout(x,y,b) for _,b in ROOMS)
leaves(1.8, 4.2)
def cloth(p, w, h, o, c=(r1,r2)):   # a flat hanging on a wall, facing o
    banner(p+o*.62, w, h, math.degrees(math.atan2(o.x,-o.y)), (c[0],c[0],c[1]))
def walls(b, hang=True):
    x0,y0,x1,y1 = b
    for a,c in [(V(x0,y0),V(x1,y0)),(V(x1,y0),V(x1,y1)),(V(x1,y1),V(x0,y1)),(V(x0,y1),V(x0,y0))]:
        d = (c-a).normalized(); L = (c-a).length; o = V(-d.y,d.x); pts = [0.0]; cuts = []
        for gx,gy,yaw in GATES:
            for off in (-2.0,2.0):
                w = V(gx+(off if yaw else 0), gy+(0 if yaw else off))-a; s = w.dot(d)
                if (w-d*s).length < .6 and 0 < s < L: cuts.append(s)
        for q in sorted(cuts): pts += [q-4.6, q+4.6]
        pts.append(L)
        for i in range(0,len(pts),2):
            u, v = a+d*pts[i], a+d*pts[i+1]; l = (v-u).length
            if l < .5: continue
            wall(u, v, H, 1.0); n = max(1, round(l/6)); bar(u+o*.56+Z*1.5, v+o*.56+Z*1.5, .2, 1.5, [r2,r4], 'Live')
            [ (bar(u+d*(l*j/n)+o*.6, u+d*(l*j/n)+o*.6+Z*(H-.2), .9, .7, [m1,m2], up=o), slab(u+d*(l*j/n)+o*.6+Z*(H-.75), 1.05, 1.05, .16, g1, g3, 'Gold')) for j in range(n+1)]
            if hang: [cloth(u+d*(l*(j+.5)/n)+Z*(H-.5), 1.5, 3.6, o) for j in range(n) if (j+i)%2 == 0]
for i,(name,b) in enumerate(ROOMS):
    group('Room%d'%i); floor(rect(*b), 0, 2.1, pave if i%2 == 0 else [pv5,m2,m1,pv1,m3], seed=70+i); walls(b, i != 1); cliff(rect(b[0]-.4,b[1]-.4,b[2]+.4,b[3]+.4), -.02, 20, c=(m2,m3,m2,m4))
for i,(x,y,yaw) in enumerate(GATES):
    group('Gate%d'%i); gateway(V(x,y), yaw, 1.8, 4.2, 4.0, 6.6)
    with at_frame(V(x,y), yaw): floor(rect(-4.4,-2.4,4.4,2.4), 0, 1.5); [wall(V(s*4.1,-2.2),V(s*4.1,2.2),H,.9) for s in (-1,1)]
def scroll(p, a=0, L=.5, r=.07): d = D(a)*L/2; tube(p-d+Z*r, p+d+Z*r, r, r, pick([scr1,scr2,scr1]), 6, k='Live'); bar(p+Z*r-D(a)*.05, p+Z*r+D(a)*.05, r*2.3, r*2.3, r1, 'Live')
def pile(p, n=12, r=.7): [scroll(p+V(U(-r,r),U(-r,r),.13*int(i/4)), U(0,pi), U(.4,.7)) for i in range(n)]
def rack(p, yaw=0, w=5.0, h=4.4, d=1.0, block=True):   # a wall of pigeonholes, a scroll or three in each
    with at_frame(p, yaw):
        box(V(0,d*.36,0), w, d*.28, h, b1); [bar(V(-w/2+w*i/5,0,0), V(-w/2+w*i/5,0,h), .14, d, b2, up=N) for i in range(6)]; [bar(V(-w/2,0,h*j/4+.06), V(w/2,0,h*j/4+.06), d, .13, [b2,b4]) for j in range(5)]; bar(V(-w/2-.15,0,h+.18), V(w/2+.15,0,h+.18), d+.3, .24, b4)
        with gold(): bar(V(-w/2-.15,-d/2-.1,h+.18), V(w/2+.15,-d/2-.1,h+.18), .06, .1, g1)
        for i in range(5):
            for j in range(4):
                for k in range(pick([1,2,3,3,4])): q = V(-w/2+w*(i+.5)/5+(k%3-1)*w*.05, -d*.1, h*j/4+.20+(.17 if k == 3 else 0)); tube(q-N*.42, q+N*.3, .085, .085, [scr1,scr2], 6, k='Live')
        if block:
            with of_kind('Barrier'): box(V(0,0,-1), w+.2, d+.2, 5, 0)
def desk(p, yaw=0, paper=True):
    with at_frame(p, yaw):
        box(V(0,0,.85), 2.6, 1.3, .14, [b2,b4]); [box(V(x,0,0), .2, 1.1, .86, b1) for x in (-1.1,1.1)]; stool(V(0,.95))
        if paper: n = pick([8,12,16]); [box(V(-.8+.05*sin(i),0,.99+.07*i), .5, .65, .06, [scr1,scr2] if i%2 else [cl1,scr1], 'Live') for i in range(n)]; scroll(V(.4,-.2,.99), .4); cyl(V(.9,.3,.99), .08, .16, dark, n=6); bar(V(.9,.3,1.1), V(1.05,.36,1.6), .03, .05, wh, 'Live')
        with of_kind('Barrier'): box(V(0,.2,-1), 2.8, 1.8, 3, 0)

# ---- the steps of procedure ----
group('Room0'); sun_mosaic(V(0,-87), 6.4); carpet(V(0,-79.6), V(0,-72.2), 3.4)
for s in (-1,1):
    lion(V(s*9.6,-76.6), 0, .8, plinth=1.6); [column(V(s*12,y), 8.0, .66) for y in (-96,-88.5,-81)]; bar(V(s*12,-97,8.4), V(s*12,-80,8.4), 1.2, .9, [m1,m2]); bar(V(s*12,-97,7.9), V(s*12,-80,7.9), 1.26, .14, g1, 'Gold'); [swag(V(s*12,a,7.8), V(s*12,a+7,7.8), 1.6) for a in (-95.8,-88.2)]
    urn(V(s*8.6,-98), 1.05, stand=1.1); brazier(V(s*4.6,-74.6), 1.7)
desk(V(-9.0,-92), -60); box(V(9.4,-92,0), .16, .16, 2.4, b1); box(V(9.4,-92.1,1.4), 2.0, .12, 1.3, scr1); [bar(V(8.6,-92.2,1.65+.17*i), V(10.2-.3*(i%2),-92.2,1.65+.17*i), .03, .06, dark, 'Live') for i in range(5)]; barrier(V(9.4,-92), .6)   # the rules, abridged

# ---- the library ----
group('Room1'); sun_mosaic(V(0,-51), 7.6)
for x in (-14.6,-8.4,8.4,14.6): rack(V(x,-35.6), 0)
for x in (-14.6,-8.4,8.4,14.6): rack(V(x,-66.4), 180)
for y in (-60,-53.6,-47.2,-40.8): rack(V(16.4,y), -90)
for y in (-60,-40.4): rack(V(-16.4,y), 90)
for x,y,a in ((10,-57,90),(10,-45,90),(-9.4,-57.6,20)): desk(V(x,y), a)
for x,y in ((-10,-42),(5,-61.5),(12.6,-51),(-12.6,-62)): pile(V(x,y), 14, .8); barrier(V(x,y), .8, 1)
with at_frame(V(3.4,-37.4), 12): [bar(V(s*.42,0,0), V(s*.32,1.0,4.6), .12, .12, b2, up=E) for s in (-1,1)]; [bar(V(-.4,.12+.13*i*1.0,.55+.6*i), V(.4,.12+.13*i,.55+.6*i), .08, .1, b4) for i in range(7)]
barrier(V(3.4,-36.9), .7); brazier(V(-5.4,-36.6), 1.7); brazier(V(-15.4,-53), 1.7)

# ---- the archive of forms: it goes higher than anybody has been ----
group('Room2')
def stack(p, n=26, w=1.1, block=True):
    for i in range(n): a = .06*sin(i*.9)+.02*i*sin(p.x); box(p+V(.07*sin(i*1.3),.07*cos(i*1.7),.16*i), w, w*.8, .15, pick([[scr1,scr2],[cl1,scr1],[scr2,cl2]]), 'Live')
    bar(p+Z*(.16*n*.5)-E*(w*.55), p+Z*(.16*n*.5)+E*(w*.55), w*.9, .07, r1, 'Live')
    if block: barrier(p, w*.62, 4)
for x,y,n in ((-56,-60,34),(-54.4,-58.4,22),(-57,-56.4,14),(-26,-61,30),(-28,-60.4,18),(-56.4,-33.6,28),(-54.6,-33.0,16),(-26,-33.6,36),(-27.8,-34.6,20),(-34.8,-60.6,26),(-48.6,-32.8,24),(-46.8,-61,12)): stack(V(x,y), n)
for i,(x,y) in enumerate(((-50,-54),(-41,-54),(-32,-54),(-50,-41),(-32,-41))): desk(V(x,y), 0 if y < -50 else 180); stack(V(x+1.9,y+.2), 7+5*(i%3), .8)
annulus(V(-41,-47), 4.4, 4.7, (g1,g2), 36, .04, 'Gold'); star(V(-41,-47), .4, 4.0, 8, 1.0, (g1,g3)); star(V(-41,-47), .4, 3.0, 8, .8, (g2,g1), .045, pi/8)
q = V(-41,-37.6); box(q+V(-2.6,0,0), .14, .14, 2.2, b1); box(q+V(-2.6,-.1,1.2), 1.5, .1, 1.0, scr1); [bar(q+V(-3.1,-.18,1.4+.2*i), q+V(-2.1,-.18,1.4+.2*i), .03, .07, r2, 'Live') for i in range(3)]; barrier(q+V(-2.6,0), .5)   # "window closed for lunch"
for i in range(60): p = V(U(-58,-24),U(-62,-32),.03+.002*i); a = U(0,tau); d, e = D(a)*.22, D(a+pi/2)*.3; face(pick([scr1,cl1,scr2]), p-d-e, p+d-e, p+d+e, p-d+e, k='Live')

# ---- the emperor's gallery: himself, by himself, in every size ----
group('Room3'); carpet(V(-41,-25), V(-41,8), 3.6); carpet(V(-39.2,8), V(-24.6,8), 3.6)
poses = [('point',None),('raise','cup'),('stand','scroll'),('sit','cup'),('point',None),('raise','cup'),('stand',None),('raise','spear')]
for i,(x,y,f) in enumerate(((-54,-20,1),(-54,-10,1),(-54,0,1),(-54,10,1),(-28.4,-20,-1),(-28.4,-10,-1),(-28.4,-.6,-1))):
    s = (1.0,1.5,2.0,2.6,1.2,1.7,2.2)[i]; slab(V(x,y), 2.6, 2.6, 1.2, m2, m1); slab(V(x,y,.9), 2.7, 2.7, .16, g1, g1, 'Gold'); person(V(x,y,1.2), 90 if f > 0 else -90, s, poses[i][0], (m2,m1,m1,m6), (r1,r2) if i%2 == 0 else (teal1,teal2) if i == 1 else (mag1,mag2), hold=poses[i][1], crown=True); barrier(V(x,y), 1.7, 4)
q = V(-41,13.6); slab(q, 3.2, 2.2, 1.2, m2, m1); slab(q+Z*.9, 3.3, 2.3, .16, g1, g1, 'Gold'); [box(q+V(x,0,1.2), .32, .5, .16, m2) for x in (-.4,.4)]; barrier(q, 2.0); [blob(q+V(U(-2,2),U(-2.6,-1.4),.12), V(.3,.25,.18), [m3,m2,m1], 9) for _ in range(6)]   # the modest one: only its feet were ever approved
for x,y in ((-50,13.4),(-32,13.4)): urn(V(x,y), 1.1, stand=1.1)
for x,y in ((-46.4,-5),(-35.8,-5),(-46.4,-17),(-35.8,-17)): brazier(V(x,y), 1.6)

# ---- the chamber ----
group('Room4'); c = V(9,6); sun_mosaic(c, 10.5); annulus(c, 13.6, 13.9, (g1,g2), 60, .04, 'Gold')
def arcs(r0, r1, z, a0, a1, n, col_=(m1,m2)):
    for i in range(n):
        a, b = math.radians(a0+(a1-a0)*i/n), math.radians(a0+(a1-a0)*(i+1)/n); p = [c+D(a)*r0,c+D(a)*r1,c+D(b)*r1,c+D(b)*r0]; face(col_[i%2], *[q+Z*z for q in p]); face(m3 if i%2 else m2, p[3], p[0], p[0]+Z*z, p[3]+Z*z)
        if i == 0: face(m2, p[0], p[1], p[1]+Z*z, p[0]+Z*z)
        if i == n-1: face(m2, p[2], p[3], p[3]+Z*z, p[2]+Z*z)
for k in range(4):   # rows of seats to the north and the east, one above the other
    r0 = 16.4+3.0*k
    for a0,a1 in ((-24,40),(50,130)): 
        arcs(r0, r0+3.0, .7*(k+1), a0, a1, 9)
        for i in range(int((a1-a0)/8.5)):
            a = math.radians(a0+4+8.5*i+(2 if k%2 else 0)); p = c+D(a)*(r0+1.6)
            if not(-19 < p.x < 37 and -17 < p.y < 41): continue
            y = math.degrees(math.atan2((c-p).x,-(c-p).y)); s = i*7+k*3
            if s%5 < 3: person(p+Z*.7*(k+1), y, 1.05, 'sit', (m3,m2,m2,m1), (cl1,cl2), None, pick(['short','beard','beard']), seat=.42, detail=1 if k < 2 else 0)
            else: box(p+Z*.7*(k+1), .8, .6, .12, r1, 'Live')
for i in range(20): a0, a1 = [math.radians(-24+154*j/20) for j in (i,i+1)]; fence(c+D(a0)*16.6, c+D(a1)*16.6, .5, 4)
for i in range(6): a = math.radians(-20+30*i); p = c+D(a)*28.4; (column(p, 9.0, .7), brazier(p+(c-p).normalized()*0+Z*0, 1)) if False else None
q = V(-10.5,24); slab(q, 6.0, 4.4, .8, m2, m1); slab(q+Z*.8, 2.6, 1.6, 1.3, [m1,m2], m1); slab(q+Z*1.86, 2.7, 1.7, .14, g1, g1, 'Gold'); pile(q+Z*2.1, 18, .5); pile(q+V(-1.8,-1.2,.8), 24, .8); pile(q+V(2.0,1.0,.8), 20, .7)   # the speaker's place, and page one to page four thousand
tube(q+V(.9,-.9,2.0), q+V(3.4,-4.4,.05), .02, .02, scr1, 4, k='Live'); f = [q+V(.5,-.86,2.1), q+V(1.2,-.86,2.1), q+V(1.4,-2.2,.95), q+V(.6,-2.2,.95)]; face(scr1, *f, k='Live'); f = [q+V(.6,-2.24,.95), q+V(1.4,-2.24,.95), q+V(4.4,-9.0,.05), q+V(3.5,-9.4,.05)]; face(scr2, *f, k='Live'); face(scr1, V(-7.0,14.6,.05), V(-6.1,15.0,.05), V(-1.4,9.0,.05), V(-2.1,8.4,.05), k='Live')
with of_kind('Barrier'): box(q-Z, 6.2, 4.6, 5, 0)
for x,y in ((-16.5,-14.6),(-16.5,38.6),(34.4,-14.6)): column(V(x,y), 9.4, .8)
for x,y in ((-17.6,-4),(-17.6,14.6),(4,-15.6),(22,-15.6)): brazier(V(x,y), 1.8)
for x,yaw in ((-8,0),(13,0),(29,0)): urn(V(x,-15.8), 1.1, stand=1.1)
couch(V(-15.6,33), 70, (gp1,gp3)); barrier(V(-15.6,33), 1.0)   # for the ones who have heard it before

# ---- out in the clouds ----
group('Front'); temple(V(9,46,.0), 180, 26, 12, 10, 8, 2, block=False) if False else None
group('Far'); far_town(V(-96,60,2), 40, 11, 20, 16, 1); far_town(V(96,30,4), -65, 11, 20, 18, 2); far_town(V(-6,140,6), 0, 13, 26, 22, 3)
slab(V(9,56,-22), 44, 18, 21.9, [m2,m3], m1); temple(V(9,50,-.1), 0, 30, 14, 11, 8, 2, block=False); dome(V(9,58,16), 9, 8, (g1,g2,g3,g1)); far_arches(V(74,-60,-4), -65, 7, 26, 10); far_arches(V(-92,-20,-4), 75, 7, 26, 10)
for x,y,h in ((-21,-90,9),(21,-92,10),(22,-60,9.5),(24,-26,10),(-63,-12,10)): slab(V(x,y,-16), 4.4, 4.4, 15.6, [m2,m3], grs1); cypress(V(x,y,-.4), h, block=False)
group('Sky'); clouds(lambda x,y: min(outside(x,y), boxout(x,y,(-16,46,34,68))), -9, 8, count=170, bounds=175)
the_sun(6); the_chain(70)
record('sun', V(-10,-20,54), 6.0); [record('chain', V(-10+sx*56,-20+sy*46,30)) for sx in (-1,1) for sy in (-1,1)]
record('spawn', V(0,-97,.05)); record('boss', V(9,6,.05))
Zs = [((0,-94),[(-5,-86),(5,-86),(-7,-81),(7,-82),(0,-80),(0,-88),(5,-76)]),
      ((0,-66),[(-5,-62),(6,-57),(-10,-51),(-5,-44),(5,-42),(11,-39),(0,-51),(6,-49)]),
      ((-25,-48),[(-28,-48),(-36,-48),(-46,-48),(-54,-48),(-41,-57.6),(-54,-41),(-36,-37),(-28,-41),(-46,-37)]),
      ((-41,-24),[(-46,-22),(-36,-20),(-49,-13),(-33,-12),(-41,-10),(-49,-4),(-34,2),(-47,5),(-41,9)])]
for (name,b),((x,y),spots),g in zip(ROOMS,Zs,GATES):
    record('zone', V(x,y,.05), name); [record('spot', V(a,k,.05)) for a,k in spots]; record('gate', V(g[0],g[1]), g[2], 1.8, 4.2)
record('zone', V(-17,8,.05), ROOMS[4][0])
for w,ps in {'library':((0,-66),(-5,-60),(5,-44),(-6,-46),(-17,-48)), 'archive':((-23,-48),(-41,-48),(-54,-48),(-41,-44),(-41,-31)), 'gallery':((-41,-25),(-41,8),(-26,8)), 'chamber':((-19,8),(-6,8),(9,-6),(20,-2),(21,8),(9,18),(-3,12))}.items():
    for x,y in ps: record('way', V(x,y,.03), w)
