# The Sunken Port (parts 8-4 and 8-9), concept docs/mockups/tower/band8/concept-port.jpg.
# South to north: the harbor bed with its cranes and boats that never got their mooring paid, two lanes round a block of
# houses, the square with the dolphins, the fish market without fish, and a wide stair up to the round fort. The guardian
# waits inside its walls, in the yard.
lands = [((0,-96),(0,-88),18), ((-6,-84),(-27,-66),9.5), ((6,-84),(27,-66),9.5), ((-27,-66),(-27,-34),8.0), ((27,-66),(27,-34),8.0), ((-27,-36),(-12,-20),9), ((27,-36),(12,-20),9), ((0,-9),(0,-7),26.5), ((0,10),(0,25),13)]
F, FC, RI, RO = 5.8, V(0,80), 20.0, 23.6   # the fort: how high its yard is, its middle, the wall's inside and outside
def land(x, y): return max(r-seg(x,y,a,b) for a,b,r in lands)+.35*sin(x*.31+y*.17)+.3*sin(y*.41-x*.13)
def inside(x, y): return land(x,y)
level = [(0,-8,34,.0), (0,22,16,.0), (0,-52,44,.12)]
def height(x, y):
    h = .55*sin(x*.065+3)*cos(y*.057)+.32*sin(x*.13-y*.092)+.22*sin(x*.21+y*.19)
    for a,b,r,z in level: h += (z-h)*(1-smooth(r*.72, r, math.hypot(x-a,y-b)))
    o = -land(x,y)
    if o > 0 and not (abs(x) < 15 and y > 20): h += 11*smooth(14,66,o)+.7*smooth(4,14,o)
    if abs(x) < 44 and y > 24: h = min(h, .2+5.0*smooth(26,44,abs(x)))   # the fort stands free, not up to its neck in sand
    return h
def on(x, y, up=0): return V(x, y, height(x,y)+up)
def silt(x, y): l = land(x,y); return max(.5*smooth(-2,-12,l), .85*smooth(-16,-44,l))
seabed(height, inside, silt=silt)
pink_, yel, blue_, green_, white_ = (pk1,pk2), (ye1,ye2), (bl1,bl2), (gr1,gr2), (tr1,tr2)

# ---- the houses ----
houses = []
def put_house(x, y, yaw, w, d, c, **kw):
    group('Houses_%s%s'%('S' if y < -32 else 'N', 'W' if x < 0 else 'E')); house(on(x,y,.0), yaw, w, d, c, **kw); houses.append((x,y,max(w,d)*.62)); take(x,y,max(w,d)*.55)
put_house(-34.5,-21,90,10,8.5,yel, floors=1, ground='door', top='gable', balcony=True)          # west side of the square, looking at the fountain
put_house(-35.5,-9.0,90,11.5,9,pink_, floors=1, ground='arcade', top='curved')
put_house(-34.5,3.5,90,10,8.5,blue_, floors=1, ground='shop', top='gable', bays=3)
put_house(-27.5,16,58,9.5,8,white_, floors=1, ground='arcade', top='eaves')
put_house(35.5,-9.0,-90,11.5,9,yel, floors=1, ground='arcade', top='curved')                     # east side
put_house(34.5,3.5,-90,10,8.5,pink_, floors=1, ground='door', top='gable', balcony=True)
put_house(27.5,16,-58,9.5,8,blue_, floors=1, ground='shop', top='eaves')
put_house(-7.5,-70.5,0,10.5,8.5,blue_, floors=1, ground='shop', top='curved')                   # the block between the lanes
put_house(6.0,-70.5,0,10,8.5,pink_, floors=2, ground='arcade', top='gable')
put_house(-10.5,-57.5,-90,11,8.5,green_, floors=1, ground='arcade', top='eaves')
put_house(10.5,-57.5,90,11,8.5,yel, floors=1, ground='shop', top='eaves')
put_house(-7.0,-44.0,180,11,8.5,pink_, floors=1, ground='door', top='gable', balcony=True)
put_house(7.0,-44.0,180,11,8.5,white_, floors=2, ground='arcade', top='curved')
put_house(-41.5,-64,90,10.5,8.5,pink_, floors=1, ground='shop', top='eaves')                    # out along the lanes
put_house(-41.5,-51,90,10.5,8.5,yel, floors=2, ground='arcade', top='gable')
put_house(-41.0,-38,84,10,8.5,blue_, floors=1, ground='door', top='gable')
put_house(41.5,-64,-90,10.5,8.5,green_, floors=2, ground='arcade', top='gable')
put_house(41.5,-51,-90,10.5,8.5,blue_, floors=1, ground='shop', top='curved')
put_house(41.0,-38,-84,10,8.5,pink_, floors=1, ground='door', top='gable', balcony=True)
for x,y,yaw,c,t in ((-53,-14,90,green_,'gable'),(-52,0,90,yel,'eaves'),(53,-16,-90,white_,'gable'),(52,0,-90,green_,'eaves'),(-58,-58,90,white_,'gable'),(58,-56,-90,yel,'gable'),(-47,17,60,pink_,'gable'),(47,17,-60,white_,'gable')):   # the ones behind, only their roofs and sides count
    group('Back_%s'%('W' if x < 0 else 'E')); house(on(x,y,-.5), yaw+U(-6,6), 10, 8.5, c, floors=pick([1,2]), ground='shop', top=t, lit=.35, wear=.4, lamp=False); houses.append((x,y,6.4)); take(x,y,5.6)

# ---- the square ----
group('Square'); fountain(on(0,-8), 1.25); take(0,-8,5.8); paving(on(0,-8), 6.0, 10.5); paving(on(0,-8), 14.5, 17.2, miss=.35)
for y in range(-104,-78,3): [face(pick([pv1,pv2,pv3]), *[on(x+a,y+b,.05) for a,b in ((-.8,-.6),(.7,-.7),(.8,.5),(-.6,.7))]) for x in (U(-2.6,-1.4),U(-.6,.6),U(1.4,2.6)) if random.random() < .8]
for s in (-1,1):
    for i in range(26): y = -80+i*2.1; x = s*(27 if y > -66 else 7+(-66-y)*-1.43+20); x = s*(27 if y > -64 else 27-(-64-y)*1.25) ; [face(pick([pv1,pv2,pv3]), *[on(x+o+a,y+b,.05) for a,b in ((-.8,-.6),(.7,-.7),(.8,.5),(-.6,.7))]) for o in (U(-2.4,-1.2),U(-.5,.5),U(1.2,2.4)) if random.random() < .72 and y < -34]
group('Market')   # FRESH FISH DAILY, once
for x,y,yaw,c,g,r in ((17.5,-24.5,-140,(red,sail),'ice','cloth'),(23.2,-18.6,-108,(teal,sail),'ice','tiles'),(-19,-23,140,(orange,sail),'shells','cloth'),(-23.5,-16.5,112,(nv1,sail),'ice','tiles'),(-33.6,-72.5,60,(yellow,sail),'ice','cloth'),(20.5,6.5,-62,(purple,sail),'shells','cloth')): stall(on(x,y), yaw, 4.4, c, g, r); take(x,y,3)
for x,y,r in ((14.6,-27,20),(20.8,-22.6,60),(-15.6,-25.6,10),(24.5,-13.6,35),(-24.4,-12.0,5)): barrel(on(x,y,-.05), r); take(x,y,.9)
for x,y,r in ((25.2,-22.6,10),(-22.4,-20.6,40),(26.4,-21.4,30)): crate(on(x,y,-.05), r, 1.2); take(x,y,1)
for a,b in ((V(-20.5,9.5,3.4),V(-15.0,13.0,3.4)),(V(-36.5,-79,3.6),V(-31,-82,3.6))):   # nets, hung to dry
    for q in (a,b): bar(on(q.x,q.y,-1), on(q.x,q.y,3.7), .26, .26, w4, up=N); barrier(on(q.x,q.y), .4, 3, 6); take(q.x,q.y,.8)
    net(on(a.x,a.y,3.5), on(b.x,b.y,3.5), 2.3)

# ---- the harbor: cranes, boats with a fine on every one of them ----
group('Harbor')
crane_(on(-22,-97), 40, 13, 9.5, 'crate'); take(-22,-97,3.6); crane_(on(24,-94), -62, 14, 10, 'lantern'); take(24,-94,3.6); crane_(on(-47,-77), 20, 15, 10, 'lantern'); take(-47,-77,4); crane_(on(49,-79), -35, 16, 11, 'crate'); take(49,-79,4)
crane_(on(-40,28,-.4), 60, 15, 10, 'lantern'); take(-40,28,4); crane_(on(41,29,-.4), -50, 14, 10, 'crate'); take(41,29,4)
def boat(x, y, yaw, roll, L=11, c=teal, mast_=True):
    b = Hull(L, L*.33, L*.17, keel=-.7, strakes=7, seed=int(x*7+y)+99)
    with at_frame(on(x,y,.25), yaw, U(-3,4), roll):
        b.skin(0,1, stripe=(.74,c), miss=.02, seglen=3, thick=.1); b.ribs(.1,.9, step=1.5, w=.16, inset=.1); b.rails(0,1,w4,cap=.24); b.deck(.12,.86,u=.55,w=.5)
        face(w2, *[b.p(0,u,s) for s,u in ((-1,1),(-1,.6),(-1,.2),(1,.2),(1,.6),(1,1))])
        if mast_: mast(V(0,.06*L,.3), V(.2,.05*L,L*.85), .22, yaw=8, yards=((.72,L*.22,L*.28),), nest=False, ropes=False)
        q = b.p(.8,.94,1); face(yellow, *[q+V(.10,u*.36,v*.46) for u,v in ((-1,-1),(1,-1),(1,1),(-1,1))], k='Live'); [bar(q+V(.13,-.2,z), q+V(.13,.22,z), .03, .05, w5) for z in (.2,.05,-.1)]; q = b.p(.8,.94,-1); face(yellow, *[q+V(-.10,u*.36,v*.46) for u,v in ((-1,-1),(1,-1),(1,1),(-1,1))], k='Live')
        lantern(V(0,L*.36,1.2), .8, True, False, 9, 4); solid_hull(b, .04, .96, 1.5, 4, 0)
    take(x,y,L*.42)
crane_(on(-46.5,-27), 113, 19, 13, 'lantern'); take(-46.5,-27,4); crane_(on(46.5,-27), -113, 18, 13, 'crate'); take(46.5,-27,4)
boat(-12.5,-100.5,28,14); boat(13,-103,-35,-12,12,red); boat(-34,-90,75,9,10,nv1); boat(37,-89,-80,-14,12,orange); boat(12.8,-81.0,64,-11,8,yellow,False)
def no_mooring(p, yaw):   # a round sign with a boat in it, crossed out
    with at_frame(p, yaw):
        bar(V(0,0,-1), V(0,0,2.4), .22, .22, w4, up=N); c = V(0,-.16,2.9); barrier(V(0,0,0), .35, 3, 6)
        for r,o,cc in ((.95,0,redd),(.92,.04,red),(.70,.07,sail)): face(cc, *[c+V(cos(a)*r,-o,sin(a)*r) for a in around(20)])
        face(nv2, *[c+V(x*.42,-.10,z*.42) for x,z in ((-1,-.1),(1,-.1),(.6,-.6),(-.6,-.6))]); face(nv2, *[c+V(x*.42,-.10,z*.42) for x,z in ((-.1,.05),(.7,.05),(-.1,1.0))]); bar(c+V(-.56,-.13,.56), c+V(.56,-.13,-.56), .06, .2, red, up=N)
for x,y,r in ((5.4,-86,8),(-16.5,-86.5,30),(20,-81.5,-30),(-11.5,-31,-15)): no_mooring(on(x,y), r); take(x,y,1)
for x,y in ((-8,-107),(-3,-108),(3,-108),(8.5,-107),(-20,-105),(20,-104)):   # mooring posts
    group('Harbor'); cyl(on(x,y,-1), .5, 3.4, [w4,w5,w1], .42, 8); cyl(on(x,y,1.6), .58, .3, rope, n=8); barrier(on(x,y), .6, 3, 6); take(x,y,1); barnacles(on(x,y,.9)-N*.5, -N, 7, .4, 1.1)

# ---- the stair and the fort ----
group('Stair')
SW, Y0, Y1, Y2 = 8.0, 25.0, 45.5, FC.y-RO+1.2; ns = 24
for i in range(ns):
    y0, z1 = Y0+(Y1-Y0)*i/ns, F*(i+1)/ns; yb = Y0+(Y1-Y0)*(i+1)/ns; c = [pv1,pv3][i%2]; n = 6
    for j in range(n): x0, x1 = -SW+2*SW*j/n, -SW+2*SW*(j+1)/n; cc = pick([pv1,pv3,pv1,st3]); face(cc, V(x0+.02,y0,z1), V(x1-.02,y0,z1), V(x1-.02,yb,z1), V(x0+.02,yb,z1)); face(pv2, V(x0,y0,z1-F/ns-.01), V(x1,y0,z1-F/ns-.01), V(x1,y0,z1), V(x0,y0,z1))
walk(V(-SW,Y0-1.2,.0), V(SW,Y0-1.2,.0), V(SW,Y0,.1), V(-SW,Y0,.1)); walk(V(-SW,Y0,.1), V(SW,Y0,.1), V(SW,Y1,F), V(-SW,Y1,F))
stones = [st1,st1,st2,st3,st2,st1]
def ashlar(a, b, z0, z1, out_, row=.95, w=1.9, proud=.05, cs=None):   # a wall of cut stones from a to b
    d = (b-a); L = d.length; d = d.normalized(); rows = max(1, round((z1-z0)/row)); n = max(1, round(L/w))
    face(st4, a+Z*z0, b+Z*z0, b+Z*z1, a+Z*z1)
    for j in range(rows):
        za, zb = z0+(z1-z0)*j/rows, z0+(z1-z0)*(j+1)/rows; x = 0 if j%2 else -L/n/2
        while x < L-.01:
            u, v = max(0,x)+.04, min(L,x+L/n)-.04; x += L/n
            if v-u > .15: o = out_*(proud+U(0,.05)); face(pick(cs or stones), a+d*u+Z*(za+.04)+o, a+d*v+Z*(za+.04)+o, a+d*v+Z*(zb-.04)+o, a+d*u+Z*(zb-.04)+o)
for s in (-1,1):
    x = s*(SW+.1); xo = s*(SW+1.3); m = 8
    for i in range(m):
        ya, yb = Y0+(Y1-Y0)*i/m, Y0+(Y1-Y0)*(i+1)/m; za, zb = F*i/m, F*(i+1)/m
        ashlar(V(xo,ya), V(xo,yb), -1, za+.2, E*s, 1.0, 1.4); face(st1, V(xo,ya,za+.2), V(xo,yb,za+.2), V(xo,yb,zb+.9), V(xo,ya,za+.9)); face(st2, V(x,ya,za), V(x,yb,zb), V(x,yb,zb+.9), V(x,ya,za+.9))
    bar(V((x+xo)/2,Y0-.3,.75), V((x+xo)/2,Y1+.2,F+1.0), 1.5, .34, tr1); fence(V((x+xo)/2,Y0,.6), V((x+xo)/2,Y1,F+.6), 1.4, 2.6)
    for y,z in ((Y0-.9,0),(Y0+(Y1-Y0)*.5,F*.5),(Y1+.6,F)):   # pedestals with a lamp each
        c = V((x+xo)/2,y,z); box(c-Z*2, 2.0, 2.0, 3.7, [st1,st3,st2]); box(c+Z*1.7, 2.4, 2.4, .35, tr1); lantern(c+Z*2.05, 1.5, True, False, 14, 6); barrier(c, 1.3, 2.5)
        if z < 4: pick([coral,pipes])(on(c.x+s*2.0,y-.4), U(1.0,1.5))
    drape(V(xo+s*.1,Y0+12,F*.6+.7), E*s, 3.0, 6, 2.0); barnacles(V(xo+s*.12,Y0+6,1.3), E*s, 9, .9, 1.4)
group('Terrace')
TX = 13.0
for s in (-1,1):
    ashlar(V(s*(SW+1.3),Y1), V(s*TX,Y1), -1.5, F+.1, -N); ashlar(V(s*TX,Y1), V(s*TX,Y2+6), -1.5, F+.1, E*s)
    for a,b in ((V(s*(SW+1.9),Y1+.35,F),V(s*(TX-.3),Y1+.35,F)),(V(s*(TX-.3),Y1+.35,F),V(s*(TX-.3),Y2+3,F))):
        n = max(2, int((b-a).length/.62)); bar(a+Z*1.15, b+Z*1.15, .5, .24, tr1); bar(a+Z*.12, b+Z*.12, .5, .24, tr2); fence(a, b, .7, 2.2)
        for i in range(n+1): q = a.lerp(b,i/n); tube(q+Z*.2, q+Z*1.05, .15, .11, tr1, 6, caps=False)
ny = 5; nx = 11
for i in range(nx):
    for j in range(ny): x0, x1 = -TX+2*TX*i/nx, -TX+2*TX*(i+1)/nx; ya, yb = Y1+(Y2+3-Y1)*j/ny, Y1+(Y2+3-Y1)*(j+1)/ny; face(pick([pv1,pv3,pv1,pv2]), V(x0+.05,ya+.05,F+.02), V(x1-.05,ya+.05,F+.02), V(x1-.05,yb-.05,F+.02), V(x0+.05,yb-.05,F+.02))
face(pv2, V(-TX,Y1,F-.02), V(TX,Y1,F-.02), V(TX,Y2+4,F-.02), V(-TX,Y2+4,F-.02)); walk(V(-TX+.4,Y1,F), V(TX-.4,Y1,F), V(TX-.4,Y2+1,F), V(-TX+.4,Y2+1,F)); walk(V(-3.8,Y2+1,F), V(3.8,Y2+1,F), V(3.8,FC.y-RI+2,F), V(-3.8,FC.y-RI+2,F))
group('Fort')
WH, SEG = 9.6, 44; gate = -pi/2
def rp(a, r, z): return FC+D(a)*r+Z*z
for i in range(SEG):
    a0, a1 = -pi/2+tau*(i-.5)/SEG, -pi/2+tau*(i+.5)/SEG; am = (a0+a1)/2; gap_ = i in (0,1,SEG-1); lo = 5.6 if gap_ else -2.0
    group('Fort_%s'%('S' if sin(am) < -.3 else 'N'))
    for r,sg,z0 in ((RO,1,lo if not gap_ else F+5.6),(RI,-1,F if not gap_ else F+5.6)):
        z1 = F+WH; rows = max(1, round((z1-z0)/1.0))
        for j in range(rows):
            za, zb = z0+(z1-z0)*j/rows, z0+(z1-z0)*(j+1)/rows; bt = (lambda z: r+.9*(z1-z)/(z1-z0)) if sg > 0 else (lambda z: r)
            for u,v in ((0,.5),(.5,1)) if j%2 else ((0,.25),(.25,.75),(.75,1)):
                p0, p1 = a0+(a1-a0)*u+.0018, a0+(a1-a0)*v-.0018; o = U(.0,.09)*sg; face(pick(stones), rp(p0,bt(za)+o,za+.035), rp(p1,bt(za)+o,za+.035), rp(p1,bt(zb)+o,zb-.035), rp(p0,bt(zb)+o,zb-.035))
        face(st4, rp(a0,(r+.9*(sg > 0))-.06*sg,z0), rp(a1,(r+.9*(sg > 0))-.06*sg,z0), rp(a1,r-.06*sg,z1), rp(a0,r-.06*sg,z1))
    if gap_: face(st2, rp(a0,RI,F+5.6), rp(a1,RI,F+5.6), rp(a1,RO,F+5.6), rp(a0,RO,F+5.6))
    face(pick([pv1,pv3]), rp(a0,RI,F+WH), rp(a1,RI,F+WH), rp(a1,RO,F+WH), rp(a0,RO,F+WH))
    join([rp(a0,RO+.02,F+WH-.75),rp(a1,RO+.02,F+WH-.75),rp(a1,RO+.02,F+WH-.25),rp(a0,RO+.02,F+WH-.25)], [rp(a0,RO+.45,F+WH-.65),rp(a1,RO+.45,F+WH-.65),rp(a1,RO+.45,F+WH-.3),rp(a0,RO+.45,F+WH-.3)], tr2); face(tr1, rp(a0,RO+.45,F+WH-.65), rp(a1,RO+.45,F+WH-.65), rp(a1,RO+.45,F+WH-.3), rp(a0,RO+.45,F+WH-.3))
    p, q = rp(a0,RO-.35,F+WH+.4), rp(a1,RO-.35,F+WH+.4); bar(p, q, .9, .8, [st1,st3,st2,st1])
    if i%2 == 0: bar(p.lerp(q,.1)+Z*.9, p.lerp(q,.9)+Z*.9, .95, 1.1, [st3,st1,st2,st1])
    if not gap_:
        with of_kind('Barrier'): bar(rp(a0,(RI+RO)/2,3+F/2), rp(a1,(RI+RO)/2,3+F/2), RO-RI+.4, 18, dark)
group('Gatehouse')
gy = FC.y-RO-1.0; P = lambda x,z,o=0: V(x,gy+o,z)
arched(P, -5.6, 5.6, F-.2, F+10.4, 0, 3.3, F+2.7, (st1,st1,st3), (tr1,tr2), 1.6, 12); arched(lambda x,z,o=0: V(x,FC.y-RI+.5-o,z), -5.6, 5.6, F-.2, F+9.4, 0, 3.3, F+2.7, (st1,st2,st3), (tr1,tr2), 1.0, 12)
for s in (-1,1):
    face(st2, V(s*5.6,gy,F-7), V(s*5.6,gy+3,F-7), V(s*5.6,gy+3,F+10.4), V(s*5.6,gy,F+10.4)); face(st2, V(s*3.3,gy+1.4,F), V(s*3.3,FC.y-RI-.4,F), V(s*3.3,FC.y-RI-.4,F+5.6), V(s*3.3,gy+1.4,F+5.6))
    for z in range(17): box(V(s*5.6,gy+.1,F-.2+z*.63), 1.3 if z%2 else .95, .9, .57, [tr1,tr2][z%2])
    with of_kind('Barrier'): box(V(s*4.7,gy+2.6,F-2), 2.6, 5.4, 8, dark)
    # the doors, folded back; blue banners with the port's star; a lamp each
    with at_frame(V(s*3.25,gy+1.6,F), s*14):
        for i in range(5): bar(V(-s*.12,.35+i*.62,0), V(-s*.12,.35+i*.62,4.9-abs(i-0)*.28), .56, .2, [w2,w1,w7], up=N)
        for z in (1.0,3.0): bar(V(-s*.26,.1,z), V(-s*.26,3.1,z), .12, .3, i3)
    b = V(s*8.6,FC.y-sqrt(RO*RO-8.6**2)-.35,F+7.6)
    with at_frame(b, s*21):
        bar(V(-1.3,-.15,.1), V(1.3,-.15,.1), .2, .2, w4); n = 6
        for i in range(n):
            za, zb = -4.4*i/n, -4.4*(i+1)/n; f = lambda z: V(0,-.24-.16*sin(z*1.3),0); face(nv1 if i%2 else nv2, V(-1.05,0,za)+f(za), V(1.05,0,za)+f(za), V(1.05,0,zb)+f(zb), V(-1.05,0,zb)+f(zb), k='Sway', sway=[(.04*-za/3,s),(.04*-za/3,s),(.04*-zb/3,s),(.04*-zb/3,s)])
        face(nv1, V(-1.05,-.35,-4.4), V(1.05,-.35,-4.4), V(0,-.38,-5.4))
        for x in (-1.05,1.05): bar(V(x,-.33,-.1), V(x,-.40,-4.4), .1, .06, gold, up=N)
        c = V(0,-.52,-2.3); [face(gold if j%2 else goldd, c, c+V(cos(a)*r0,0,sin(a)*r0), c+V(cos(a+pi/8)*r1,0,sin(a+pi/8)*r1), k='Live') for j,(a,r0,r1) in enumerate([(pi/2+j*pi/8,(1.0 if j%4 == 0 else .55 if j%2 == 0 else .24),(1.0 if (j+1)%4 == 0 else .55 if (j+1)%2 == 0 else .24)) for j in range(16)])]
    wall_lamp(V(s*4.6,gy-.1,F+4.0), -N, 1.7); drape(V(s*9.5,FC.y-RO+1.4,F+WH-.4), V(s*.3,-1).normalized(), 3.6, 7, 2.2); barnacles(V(s*6.9,FC.y-sqrt(RO*RO-6.9**2)-.7,2+F), -N, 9, .9, 1.5)
m = P(0,F+8.0,-.12)
for i in range(11):   # a great shell over the gate
    a0, a1 = pi*(-.08+1.16*i/11), pi*(-.08+1.16*(i+1)/11); am = (a0+a1)/2; r = 1.9; q = lambda a,r,o: m+V(cos(a)*r,-o,sin(a)*r); face(tr1, m-Z*.6-N*.2, q(a0,r*.94,.10), q(am,r*1.05,.42)); face(tr2, m-Z*.6-N*.2, q(am,r*1.05,.42), q(a1,r*.94,.10))
bar(P(-5.9,F+10.5,.6), P(5.9,F+10.5,.6), 1.9, .4, tr1)
for x in (-4.6,-2.3,0,2.3,4.6): box(V(x,gy+.5,F+10.7), 1.3, 1.0, 1.1, [st1,st3])
group('Yard')   # flagstones in rings, a compass rose in the middle
rr = 0.0; k_ = 0
for ra,rb,n in ((0,1.4,8),(1.4,3.6,12),(3.6,5.0,20),(5.0,7.4,20),(7.4,9.9,26),(9.9,12.4,32),(12.4,15.0,38),(15.0,17.6,44),(17.6,20.2,50)):
    t = U(0,1)
    for i in range(n):
        a, b = tau*(i+t)/n, tau*(i+1+t)/n; g_ = .035; c = pick([pv1,pv3,pv1,pv2]) if ra != 3.6 else [nv1,tr1][i%2]
        pts = [rp(a+g_/max(rb,1),rb-.03,F+.03),rp((a+b)/2,rb-.02,F+.03),rp(b-g_/max(rb,1),rb-.03,F+.03)]+([rp(b-g_/ra,ra+.03,F+.03),rp((a+b)/2,ra+.04,F+.03),rp(a+g_/ra,ra+.03,F+.03)] if ra else [FC+Z*(F+.03)]); face(c, *pts)
        walk(FC+D(a)*ra+Z*F, FC+D(a)*min(rb,RI-.5)+Z*F, FC+D(b)*min(rb,RI-.5)+Z*F, FC+D(b)*ra+Z*F) if ra else walk(FC+Z*F, FC+D(a)*rb+Z*F, FC+D(b)*rb+Z*F)
face(st4, *[rp(a,RI+.1,F-.02) for a in around(40)])
for j in range(16):
    a = pi/2+j*pi/8; r = 3.4 if j%4 == 0 else 2.3 if j%2 == 0 else 1.2; [face(cc, FC+Z*(F+.10), rp(a+s*pi/8,.75,F+.08), rp(a,r,F+.07)) for s,cc in ((-1,goldd),(1,gold))] if j%2 == 0 else None
for a,x in ((.35,0),(1.05,0),(pi-.35,0),(pi-1.05,0),(-.45,0),(pi+.45,0)):   # guns between the merlons, more on the ground
    q = rp(a,RO-1.6,F+WH+.05); cannon(q, math.degrees(a)-90, 0, 1.35); q = rp(a+.30,RI-3.0,F); cannon(q, math.degrees(a+.30)+90+U(-14,14), 0, 1.1)
    c = rp(a+.12,RI-2.0,F)
    for z,k2_ in ((0,3),(1,2),(2,1)): [blob(c+V((i-(k2_-1)/2)*.62,(j-(k2_-1)/2)*.62,.32+z*.5), V(.31,.31,.31), [i1,i3,i2], 14, seed=2) for i in range(k2_) for j in range(k2_)]
    barrier(c, 1.0, 1.5)
for a in (.02,.72,1.35,pi-1.35,pi-.72,pi-.02,-.95,pi+.95): wall_lamp(rp(a,RI-.1,F+4.2), -D(a), 1.5)
for a in (1.2,pi-1.25): barrel(rp(a,RI-1.4,F), 20); barrel(rp(a+.08,RI-1.5,F), 50); crate(rp(a-.09,RI-1.6,F), 15, 1.4)
q = rp(pi/2,RI+.15,F); PP = lambda x,z,o=0: V(-x,q.y-.35+o,z)   # the way into the barracks, barred
arched(PP, -3.2, 3.2, F, F+5.0, 0, 1.5, F+2.2, (st1,st3), (tr1,tr2), .4); face(w4, *[PP(x,z,.38) for x,z in ((-1.5,F),(1.5,F),(1.5,F+2.2),(1.0,F+3.3),(0,F+3.75),(-1.0,F+3.3),(-1.5,F+2.2))]); [bar(PP(-1.2+.6*i,F+.1,.34), PP(-1.2+.6*i,F+3.3,.34), .05, .06, w5, up=N) for i in range(5)]; bar(PP(-1.8,F+1.5,.2), PP(1.8,F+1.7,.2), .3, .4, w1)
group('Turret')
tc = rp(.95,RO-1.0,F+WH)   # the look-out, still lit
for (ra,z0),(rb,z1),c in (((2.2,-3.4),(2.7,-1.0),(st1,st2,st3)),((2.7,-1.0),(2.7,0.0),(tr1,tr2)),((2.4,0.0),(2.35,4.4),(st1,st3,st2,st1)),((2.8,4.4),(2.9,4.9),(tr1,)),((2.9,4.9),(2.2,6.1),(st3,st1)),((2.2,6.1),(1.1,6.9),(st3,st1)),((1.1,6.9),(.3,7.3),(st3,st1)),((.3,7.3),(.02,8.6),(tr1,))): join([tc+D(a)*ra+Z*z0 for a in around(12)], [tc+D(a)*rb+Z*z1 for a in around(12)], list(c))
for a in around(6): d = D(a+pi/6); s_ = Z.cross(d); c = tc+d*2.33+Z*2.3; face(window, *[c+s_*x+Z*z for x,z in ((-.5,-.9),(.5,-.9),(.5,.5),(0,1.0),(-.5,.5))], k='Live'); [bar(c+d*.05+s_*x-Z*1.1, c+d*.05+s_*x+Z*1.0, .16, .16, tr2, up=d) for x in (-.6,.6)]
light(tc+Z*2.4-N*4, 'warm', 16, 6)
bar(rp(pi/2+.5,RO-1,F+WH), rp(pi/2+.5,RO-1,F+WH+11), .3, .3, w4, up=N); fl = rp(pi/2+.5,RO-1,F+WH+10.8)
for i in range(7): a, b = i*.75, (i+1)*.75; fz = lambda x: V(x,.4*sin(x*1.4),-.16*x); face(nv1 if i%2 else nv2, fl+fz(a), fl+fz(b), fl+fz(b)-Z*(2.6-(.5 if i%2 else 0)), fl+fz(a)-Z*2.6, k='Sway', sway=[(.06*a,a),(.06*b,b),(.06*b,b),(.06*a,a)])

# ---- the sea's share of it all ----
def blocked(x, y, r): return land(x,y) > r*.4-1 or any(math.hypot(x-a,y-b) < c+r*.9 for a,b,c in houses) or (abs(x) < 16+r and 20 < y < 60) or math.hypot(x,y-FC.y) < RO+1.5+r*.8 or any(math.hypot(x-a,y-b) < c+r*.8 for a,b,c in taken if c > 3)
def more(x, y, R, h, front):
    if random.random() < (.35 if front else .85):
        q = D(U(0,tau))*R*U(.5,1.0); a, b = x+q.x, y+q.y
        if land(a,b) < -3 and not blocked(a,b,1): group('Kelp_%s%s'%('S' if y < 0 else 'N', 'W' if x < 0 else 'E')); giant_kelp(on(a,b), U(14,26), U(.9,1.3), 3)
    if front and random.random() < .3: group('Fans'); fan(on(x,y,h*.6), U(1.4,2.4), U(-40,40))
reef_edge(blocked, extent=(-92,92,-126,122), extra=more)
for i in range(300):   # the fort's foot, and the backs of the houses
    a = U(0,tau); r = RO+U(1.6,5); x, y = FC.x+cos(a)*r, FC.y+sin(a)*r
    if (abs(x) < 15 and y < 62) or not free(x,y,1.2) or i > 90: continue
    group('Fort_foot'); s = U(1.2,2.6); rock(on(x,y), s, U(.7,1.3), True, False); pick([coral,pipes,table,coral])(on(x+U(-1.5,1.5),y+U(-1.5,1.5)), U(1,1.8)); take(x,y,s)
for x,y,n in ((-40,-29.5,2),(41,-29,2),(-42.5,11,2),(43,11,2),(-24,27,3),(24.5,27.5,3),(-31,42,4),(31,41,4),(-35,60,4),(35,62,4),(-34,82,3),(34,84,3),(-24,102,4),(22,103,4),(-14.5,-49.5,1),(14.5,-65,1),(-46,-90,3),(47,-91,3)):   # kelp in the gaps between the houses and round the fort
    group('Kelp_%s%s'%('S' if y < 0 else 'N', 'W' if x < 0 else 'E'))
    for i in range(n):
        q = D(U(0,tau))*(0 if i == 0 else U(1.5,3.4)); a, b = x+q.x, y+q.y
        if math.hypot(a,b-FC.y) > RO+1.6 and not any(math.hypot(a-u,b-v) < w for u,v,w in houses): giant_kelp(on(a,b), U(13,24), U(.9,1.25), 3)
    if n > 1: rock(on(x+1.5,y-1.5), U(1.1,1.8), .8); pick([coral,pipes])(on(x-1.8,y-1.9), U(1.2,1.9)); take(x,y,3)
group('Nooks')
for x,y,s in ((-21.5,-29.5,1.5),(22.5,-29,1.3),(-17.5,16,1.7),(17.5,15.5,1.6),(-19.4,-55,1.3),(19.4,-62,1.2),(-34,-31,1.6),(34.5,-30,1.7),(-14.5,24.5,1.7),(14.5,24.5,1.8),(-34.6,-58,1.2),(34.6,-45,1.2),(-10,-90,1.4),(9,-95,1.3)):
    rock(on(x,y), s, .75); take(x,y,s*1.5); [pick([coral,pipes,tuft,coral,brain])(on(x+cos(a)*s*1.05,y+sin(a)*s*1.05), U(.6,1.1)) for a in (U(0,2),U(2,4),U(4,6))]
great_brain(on(-29.5,-81,-.3), 2.4); take(-29.5,-81,2.8); great_brain(on(23.5,-38.5,-.3), 1.9); take(23.5,-38.5,2.3); clam(on(-33.5,-33.5), 60, 1.0) if False else None
chest(on(31.5,-73), -120, 1.2); take(31.5,-73,1.6); chest(on(-20.5,-37.5), 30, 1.1, False); take(-20.5,-37.5,1.6)
for x,y,r in ((-12,-79,150),(17,-77,200),(-20,-66,90),(20,-50,-90),(-20,-44,90),(-13,1.5,60),(13.5,1.5,-60),(-8.5,-27,0),(9,-29,0),(-11,18,40),(11,18,-40)): lamp_post(on(x,y), r); take(x,y,1.2)
scatter(420, (-60,60,-112,30), lambda x,y: math.hypot(x,y+8) > 11 and not any(math.hypot(x-a,y-b) < c for a,b,c in houses))
with of_kind('Far'):
    for i,(x,y,yaw,pi_,ro,L,t0,t1) in enumerate([(-104,-40,30,6,14,58,0,.8),(106,-20,-70,-5,-12,62,0,1),(-70,-124,-30,-8,10,50,.2,1),(66,-122,70,7,-15,50,0,.75)]): group('Wreck%d'%i); far_wreck(on(x,y,-.8), yaw, pi_, ro, L, 90+i, t0, t1)
    tower_wall()
surface()

# ---- swimmers ----
frames[:] = [Matrix()]
with of_kind('Whale'): whale()
swim('Whale', V(6,6,40), (36,56), 112, .10, 2.0)
school('Fish1', 50, [(fg,fw),(fo,fg)]); school('Fish2', 60, [(fb,fw),(fb,wh3)], .45, (5,9,1.6)); school('Fish3', 34, [(pink,fw),(purple,rose)], .5, (4,6,1.2))
swim('Fish1', V(0,-10,11), (24,20), 50, .1, 1.2); swim('Fish2', V(0,-56,14), (30,26), -62, .4, 1.4); swim('Fish3', V(0,78,20), (27,24), 54, .7, 1.6)
jelly('Jelly0', 1.1, 3); swim('Jelly0', V(-10,8,10), (8,6), 110, .2, 1.0, True); jelly('Jelly1', .9, 4); swim('Jelly1', V(24,-52,12), (4,12), -120, .6, 1.0, True)

# ---- for the scene ----
for w,ps in (('west',((0,-90),(-20,-72),(-27,-58),(-27,-38),(-15,-20),(-9,4),(0,22))), ('east',((0,-90),(20,-72),(27,-58),(27,-38),(15,-20),(9,4),(0,22)))):
    for x,y in ps: record('way', on(x,y), w)
for x,y,z in ((0,24,0),(0,35,F*.5),(0,48,F),(0,58,F),(0,78,F)): record('way', V(x,y,z), 'stair')
record('spawn', on(0,-93)); record('boss', FC+V(0,0,F+.03))
for x,y in ((-14,-83),(-22,-73),(-29,-62),(-25,-54),(-28,-46),(-24,-36),(-15,-31),(13,-83),(22,-73),(25,-63),(29,-55),(25,-45),(29,-37),(16,-33),(0,-29),(-8,-20),(10,-19),(-17,-10),(17,-9),(-15,4),(14,8),(-5,7),(6,14),(-7,15),(0,20)): record('spot', on(x,y))
for x,y in ((-9,50),(9,50),(-5,38),(5,38)): record('spot', V(x,y,(F if y > Y1 else F*(y-Y0)/(Y1-Y0))+.03))
for x,y,w in ((0,-90,10),(-27,-52,7),(27,-60,7),(-10,-14,9),(12,2,9),(0,34,9),(-6,74,9),(8,86,9),(-34,-86,9),(34,-80,8)): record('shaft', V(x,y,34), w)
for x,y in ((-5,-13),(24,-86),(-36,-44),(37,-24),(-18,26),(18,30)): record('bubbles', on(x,y,.2))
