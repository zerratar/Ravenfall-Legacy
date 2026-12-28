# Longnoon, the town before floor 9, concept docs/mockups/tower/band9/concept-town.jpg.
# A sleepy square round a giant sundial that has said the same thing for a thousand years. The Drawn Curtain (darkness by the
# hour) in the west, the lamp shop nobody needs, a forge and a bakery under the terrace; up the stair a temple, fields and olives.
T = 4.2; SQ = [V(-46,-32),V(-32,-46),V(32,-46),V(46,-32),V(46,30),V(-46,30)]; UP = [V(-46,30),V(46,30),V(46,54),V(34,66),V(-34,66),V(-46,54)]
def boxout(x, y, b): return max(b[0]-x, x-b[2], b[1]-y, y-b[3])
def outside(x, y): return min(boxout(x,y,(-46,-46,46,66)), boxout(x,y,(-70,-32,-44,-6)))
group('Square'); floor(SQ, 0, 2.3, seed=61); cliff(SQ, 0, 28, skip=(4,))
group('Terrace'); floor(UP, T, 2.3, seed=62); cliff(UP, T, 32, skip=(0,)); 
for a,b in ((-46,7.4),(14.6,46)): wall(V(a,30.2), V(b,30.2), T, .8, caps=False); balustrade(V(a+.4,30.4,T), V(b-.4,30.4,T), every=8)
stair(V(11,20.4,0), V(11,30,T), 7.0, 15); floor(rect(7.4,29.4,14.6,31.4), T, 1.6)
for a,b in (((-46,-31.4),(-46,-20)),((-46,-13.4),(-46,29.4)),((-45.6,-32.4),(-32.4,-45.6)),((-31.6,-46),(-6.2,-46)),((6.2,-46),(31.6,-46)),((32.4,-45.6),(45.6,-32.4)),((46,-31.4),(46,29.4))): balustrade(V(*a)*.992, V(*b)*.992, every=8)
for a,b in (((-45.7,31),(-45.7,53.8)),((45.7,31),(45.7,53.8)),((-45.4,54.4),(-34,65.7)),((45.4,54.4),(34,65.7))): balustrade(V(*a,T), V(*b,T), every=8)
group('Gate'); gateway(V(0,-45), 0, 1.8, 4.2, 6.0, 6.4); [cypress(V(s*9,-41.5), 7.2, pot=True) for s in (-1,1)]
with of_kind('Barrier'): box(V(0,-45.6,-1), 4, .6, 6, 0)

# ---- the sundial: every hour on it is twelve ----
group('Dial'); c = V(0,-4)
for r,z,h in ((10.6,0,.35),(9.7,.35,.35),(8.8,.7,.9)): cyl(c+Z*z, r, h, [m2,m1,m3,m1], n=40)
barrier(c, 10.4, 3, 24); top = c+Z*1.6; paving([v+Z*0 for v in disc(c.x,c.y,8.7,40)], 1.62, 1.8, (pv3,pv1,pv5,m1), seed=9)
annulus(c, 8.0, 8.3, (g1,g2), 60, 1.67, 'Gold'); annulus(c, 5.2, 5.4, (g1,g2), 48, 1.67, 'Gold'); star(c, 1.0, 5.0, 12, .9, (g1,g3), 1.66)
def stroke(p, a, x0, y0, x1, y1): d, e = D(a), D(a-pi/2); inlay([p+e*x0+d*y0, p+e*x1+d*y1], .14, 1.67, b1, k='Live')
for i in range(12):
    a = i*tau/12+pi/2; p = c+D(a)*6.2; stroke(p,a,-.75,0,-.2,1.2); stroke(p,a,-.2,0,-.75,1.2); stroke(p,a,.15,0,.15,1.2); stroke(p,a,.6,0,.6,1.2)
with gold(): g0, g_, g2_ = c+V(0,-3.4,1.6), c+V(0,3.0,1.6), c+V(0,3.6,7.4); e = E*.32; face(g1, g0-e, g_-e, g2_-e); face(g1, g0+e, g2_+e, g_+e); face(g3, g0+e, g0-e, g2_-e, g2_+e); face(g2, g_-e, g_+e, g2_+e, g2_-e); cyl(c+V(0,3.0,1.6), .9, .12, g2, n=12)
for i in range(16): a = i*tau/16; a1 = a+tau/16; swag(c+D(a)*9.0+Z*1.45, c+D(a1)*9.0+Z*1.45, .5, c=(lf1,lf3,lf2), depth=.25)
for i in range(4): a = pi/4+i*pi/2; urn(c+D(a)*9.6+Z*.35, .9, (bou1,bou2), 1.0, block=False); banner(c+D(a+pi/4)*9.05+Z*1.5, 1.5, 1.5, math.degrees(a+pi/4)+90, (cl1,cl2,cl1), rod=False) if i != 1 else None
annulus(c, 13.0, 13.3, (g1,g2), 60, .04, 'Gold')

# ---- the Drawn Curtain ----
group('Inn'); IN = V(-38,8)
def hang(x0, x1, y, z, h, cc, tie=0):   # a heavy curtain, gathered at its tie
    n = 8
    for i in range(n):
        u, v = [x0+(x1-x0)*j/n for j in (i,i+1)]; w = lambda x: x0+(x-x0)*.42 if tie < 0 else x1+(x-x1)*.42; d = .16*(i%2); d1 = .16*((i+1)%2)
        a, b = V(u,y-d,z+h), V(v,y-d1,z+h); m0, m1_ = V(w(u),y-d*.5,z+h*.42), V(w(v),y-d1*.5,z+h*.42); e0, e1 = V(w(u)+(u-w(u))*.4,y-d,z+.05), V(w(v)+(v-w(v))*.4,y-d1,z+.05)
        for q in ([m0,m1_,b,a],[e0,e1,m1_,m0]): face(cc[i%2], *q, k='Live'); face(cc[i%2], *q[::-1], k='Live')
    x = x0+(x1-x0)*.21 if tie < 0 else x1-(x1-x0)*.21; bar(V(x-abs(x1-x0)*.22,y-.14,z+h*.42), V(x+abs(x1-x0)*.22,y-.14,z+h*.42), .3, .16, g1, 'Gold')
def moon(p, r, k='Gold'):   # on a sign facing -Y
    n = 12; out = [p+V(cos(b)*r,0,sin(b)*r) for b in [math.radians(50+260*i/n) for i in range(n+1)]]; i_ = [p+V(r*.42+cos(b)*r*.78,0,sin(b)*r*.78) for b in [math.radians(78+204*i/n) for i in range(n+1)]]
    for i in range(n): face((g1,g3)[i%2], out[i], out[i+1], i_[i+1], i_[i], k=k)
house(IN, 90, 17, 9, 2, (m1,m6), None, (blu1,blu2), door=False, vines=False, step=3.7)
with at_frame(IN, 90):
    f = -4.5; face(dark, V(-2.6,f-.1), V(2.6,f-.1), V(2.6,f-.1,3.5), V(-2.6,f-.1,3.5)); [bar(V(s*2.9,f-.25,0), V(s*2.9,f-.25,3.5), .6, .7, [m1,m2], up=N) for s in (-1,1)]; bar(V(-3.3,f-.3,3.75), V(3.3,f-.3,3.75), .9, .55, m1); bar(V(-3.0,f-.5,3.5), V(3.0,f-.5,3.5), .12, .12, g1, 'Gold')
    hang(-2.6, .1, f-.45, 0, 3.4, (mag1,mag2), -1); hang(-.1, 2.6, f-.45, 0, 3.4, (mag1,mag2), 1); lantern(V(0,f-.35,2.6), .8)
    bar(V(4.6,f,5.6), V(4.6,f-2.2,5.6), .14, .14, iron); [tube(V(4.6,f-q,5.6), V(4.6,f-q,5.2), .03, .03, iron, 4) for q in (.7,1.9)]
    for s in (-1,1):
        with at_frame(V(4.6+s*.1,f-1.3,4.2), 90*s): box(V(0,0,-1.0), 1.7, .1, 2.0, blu2); moon(V(0,-.08,0), .62)
    [bougainvillea(V(x,f-.15), -N, h, 2.2) for x,h in ((-7.6,6.6),(7.7,5.4),(-3.9,4.4))]
    for x in (-6,6): awning(V(x,f-.05,3.3), 3.4, 1.6, (mag1,cl1)); urn(V(x,f-1.0), .8, (bou1,bou2), .5)
for x,y in ((-28.4,1.4),(-28.6,15.6)): cyl(V(x,y), .95, .1, b4, n=10); V_ = V(x,y); cyl(V_, .1, .85, b1, n=6); cyl(V_+Z*.85, 1.0, .1, [b4,b5], n=10); [stool(V_+D(a+.4)*1.6) for a in around(3)]; barrier(V_, 1.0, 2); goblet(V_+V(.3,.2,.95)); goblet(V_+V(-.4,.1,.95)); parasol(V(x,y), 2.4, 3.1, (r1,cl1), block=False)

# ---- the lamp shop (it is noon; it has always been noon) ----
group('Lamps'); LS = V(-23,25.4)
house(LS, 0, 13, 7.4, 1, (m1,sd4), (r1,cl1), door=False, step=4.0, vines=True)
with at_frame(LS, 0):
    f = -3.7; face(dark, V(-5.2,f-.05,.3), V(5.2,f-.05,.3), V(5.2,f-.05,2.7), V(-5.2,f-.05,2.7))
    for i in range(3): box(V(-3.6+3.6*i,f-1.0,0), 3.0, .9, .5+.35*(i%2), [b2,b4])
    for i in range(16): lantern(V(-4.9+.65*i,f-.9-.5*(i%3)/2,2.2-.32*(i%3)), .6+.12*(i%2))
    for i in range(9): x = -4.7+1.17*i; lantern(V(x,f-1.0,.84+(.35 if 2 < i < 6 else 0)), .8, hang=False)
    for x in (-5.6,5.6): lantern(V(x,f-1.6,.4), 1.1, hang=False)
    with of_kind('Barrier'): box(V(0,f-.8,-1), 11, 1.8, 3, 0)
    box(V(6.3,f-2.2,0), .12, .12, 1.5, b1); box(V(6.3,f-2.28,.8), 1.4, .08, .75, scr1); [bar(V(5.8,f-2.36,z), V(6.8,f-2.36,z), .03, .06, r2, 'Live') for z in (1.05,1.25)]
light(V(-23,19.6,2.6), 'warm', 9, 4)

# ---- the forge, and the bakery ----
group('Forge'); FO = V(-6,25.6)
house(FO, 0, 11, 7, 1, (sd4,sd1), None, door=False, step=4.0, vines=False); slab(V(-3.4,28.2,3), 2.4, 2.2, 5.4, [m4,m5], m4); slab(V(-3.4,28.2,8.3), 2.8, 2.6, .4, m3, m2)
with at_frame(FO, 0):
    f = -3.5; face(dark, V(-3.4,f-.05), V(1.2,f-.05), V(1.2,f-.05,2.8), V(-3.4,f-.05,2.8)); [bar(V(x,f-.15,0), V(x,f-.15,2.9), .6, .5, [m3,m4], up=N) for x in (-3.6,1.4)]; bar(V(-3.9,f-.2,3.1), V(1.7,f-.2,3.1), .7, .5, m2)
    with live(): blob(V(-1.1,f-.5,.5), V(1.3,.4,.45), [or1,flame,r3], 16)
    slab(V(-1.1,f-.5), 3.2, 1.0, .45, [m4,m5]); [bar(V(2.6+.5*i,f-.1,1.4), V(2.6+.5*i,f-.1,2.4), .07, .07, b2, up=N) for i in range(5)]; [box(V(2.6+.5*i,f-.12,2.3), .34, .14, .2, iron) for i in range(5)]; bar(V(2.3,f-.1,2.62), V(5.0,f-.1,2.62), .08, .1, b1)
    cyl(V(-.8,f-3.0), .42, .6, b1, n=8); box(V(-.8,f-3.0,.6), 1.0, .42, .34, [iron,ironl]); tube(V(-.3,f-3.0,.8), V(.25,f-3.0,.84), .15, .04, iron, 6)
    tube(V(3.4,f-2.2,.75), V(3.75,f-2.2,.75), .6, .6, [m4,m3], 12); [bar(V(x,f-2.2,0), V(x,f-2.2,.8), .1, .5, b2, up=N) for x in (3.2,3.95)]; barrel(V(5.0,f-1.0)); barrier(V(-.8,f-3.0), .6, 2); barrier(V(3.6,f-2.2), .7, 2); barrier(V(5.0,f-1.0), .5, 2); barrier(V(-1.1,f-.6), 1.7, 2)
light(V(-7,21.2,1.6), 'warm', 9, 5)
group('Bakery'); BA = V(28,25.4)
house(BA, 0, 13, 7.4, 1, (m1,m6), None, door=False, step=4.0, vines=True)
with at_frame(BA, 0):
    f = -3.7; awning(V(-3.0,f,3.0), 5.4, 2.0, (g1,cl1)); [box(V(-3.0,f-.5-.45*i,.0), 5.0, .5, 1.5-.5*i, [b2,b4]) for i in range(3)]; [bread(V(-5.1+.7*j,f-.5-.45*i,1.52-.5*i), 1.0, U(-20,20)) for i in range(3) for j in range(7)]
    lathe(V(3.4,f-.2), [(2.0,0,m3),(2.0,1.0,(m2,m3)),(1.8,2.2,(m2,m1)),(1.0,3.0,m1),(.1,3.2,m1)], 14); face(dark, V(2.7,f-2.22,1.0), V(4.1,f-2.22,1.0), V(3.95,f-2.1,2.0), V(2.85,f-2.1,2.0)); arch_ring(V(3.4,f-2.1,1.35), E, .75, .25, .4, n=8)
    with live(): blob(V(3.4,f-2.2,1.2), V(.5,.12,.2), [or1,flame], 10)
    [bread(V(3.0+.4*i,f-2.35,1.02), .8) for i in range(3)]
    [basket(V(x,f-2.1), 'bread', 1.1) for x in (-5.4,-.4)]
    with of_kind('Barrier'): box(V(-3.0,f-.9,-1), 5.4, 2.0, 3, 0)
    barrier(V(3.4,f-.2), 2.2)
light(V(31.4,19.2,1.8), 'warm', 8, 4)

# ---- Titus' workshop: sundials of every size, all of them right ----
group('Workshop'); WS = V(39.4,10)
house(WS, -90, 13, 8, 2, (sd4,m1), (teal1,cl1), (teal1,teal2), balcony=False, vines=True)
def dial(p, s): cyl(p, .5*s, .1*s, [m1,m2], n=12); annulus(p, .36*s, .44*s, (g1,g2), 12, .105*s, 'Gold'); q = p+Z*.1*s; face(g1, q-N*.3*s, q+N*.25*s, q+N*.28*s+Z*.5*s, k='Gold'); face(g1, q-N*.3*s, q+N*.28*s+Z*.5*s, q+N*.25*s, k='Gold')
with at_frame(WS, -90):
    for x,s in ((-4.6,1.0),(-2.6,.8),(2.6,.8),(4.6,1.0)): slab(V(x,-5.2), 1.2, 1.1, .8, [m2,m3], m1); dial(V(x,-5.2,.8), s); barrier(V(x,-5.2), .7, 2)
    for x,s in ((-6.2,2.0),(6.3,2.4)): slab(V(x,-7.0), 2.0, 2.0, .5, m2, m1); dial(V(x,-7.0,.5), s); barrier(V(x,-7.0), 1.2, 2)

# ---- the fountain, the koi canal, somewhere to lie down ----
group('Water'); FN = V(21,-17); basin(disc(FN.x,FN.y,4.6,16), 0, .7, .3, .6); lathe(FN, [(.9,0,m2),(.7,1.6,(m1,m2)),(2.2,2.2,m1),(2.35,2.5,m1),(1.9,2.4,m2),(.5,2.4,m2),(.4,3.6,m1),(1.1,4.0,m1),(1.2,4.2,m1),(.9,4.1,m2)], 14); cyl(FN+Z*2.4, 1.95, .04, [w4,w2], n=14, k='Water'); cyl(FN+Z*4.08, .95, .04, w4, n=12, k='Water')
for i in range(8): a = i*tau/8; p, e = FN+D(a)*2.36+Z*2.46, D(a+pi/2)*.32; waterfall(p-e, p+e, 2.0, D(a), .7); 
for i in range(6): a = i*tau/6; p, e = FN+D(a)*1.2+Z*4.16, D(a+pi/2)*.2; waterfall(p-e, p+e, 1.6, D(a), .5, foam_=False)
annulus(FN, 7.0, 7.25, (g1,g2), 40, .04, 'Gold'); basin(rect(37.6,-27,43.4,-7), 0, .55, .28, .5); lilypads(V(40.5,-11,.32), 2.2, 6); lilypads(V(40.5,-22,.32), 2.4, 6)
for i in range(7): p = V(U(38.4,42.6),U(-25,-9),.33); a = U(0,tau); d, e = D(a)*.42, D(a+pi/2)*.13; face(pick([or1,wh,r3]), p-d, p+e, p+d, p-e, k='Live')
group('Rest'); RX, RY = -25, -22; rests = []
poles = [V(RX-7.5,RY-6),V(RX+7.5,RY-6),V(RX+7.5,RY+6),V(RX-7.5,RY+6)]; hs = (4.6,3.6,4.8,3.8)
for p,h in zip(poles,hs): slab(p, .9, .9, .5, m2, m1); bar(p, p+Z*h, .26, .26, b2, up=N); barrier(p, .5); ball(p+Z*(h+.1), .2, [g1,g3], 8, 4, 'Gold')
A = [p+Z*h for p,h in zip(poles,hs)]; sc = lambda u,v: A[0].lerp(A[1],u).lerp(A[3].lerp(A[2],u),v)-Z*.9*sin(u*pi)*sin(v*pi)
for i in range(8):
    for j in range(8): ij = ((i,j),(i+1,j),(i+1,j+1),(i,j+1)); q = [sc(a/8,b/8) for a,b in ij]; sw = [(.05*sin(a*pi/8)*sin(b*pi/8),1) for a,b in ij]; cc = (mag1,cl1)[i%2]; face(cc, *q, k='Sway', sway=sw); face(cc, *[v-Z*.02 for v in q[::-1]], k='Sway', sway=sw[::-1])
def rug(x, y, yaw, w_, l_, cs):
    with at_frame(V(x,y,.05), yaw): [face(cs[i%len(cs)], V(-w_/2,-l_/2+l_*i/7,0), V(w_/2,-l_/2+l_*i/7,0), V(w_/2,-l_/2+l_*(i+1)/7,0), V(-w_/2,-l_/2+l_*(i+1)/7,0), k='Live') for i in range(7)]
rug(RX,RY,0,8.4,6.4,(mag2,mag1,g1,mag1,mag2,mag1,g1))
for i in range(8): a = .35+i*tau/8; x, y = RX+cos(a)*2.8, RY+sin(a)*2.4; blob(V(x,y,.13), V(.55,.55,.17), pick([(blu1,blu2),(mag1,mag2),(g1,g3),(teal1,teal2)]), 16, 'Live', flat=.5, seed=4); rests.append((x,y,'Sit'))
cyl(V(RX,RY), .9, .4, [b2,b4], n=10); fruitbowl(V(RX,RY,.4)); barrier(V(RX,RY), .7, 2)
for x,y in ((RX-6.0,RY+3.2),(RX-6.0,RY-.6),(RX+6.0,RY-2.0)): rug(x,y,0,1.4,2.6,(blu2,blu1,blu1)); blob(V(x,y+.95,.12), V(.45,.35,.14), cl1, 12, 'Live'); rests.append((x,y,'Sleep'))
def hammock(a, b, cs=(r1,cl1), w=.75):
    d = (b-a).normalized(); e = V(-d.y,d.x); n = 10; f = lambda u,s: a.lerp(b,.1+.8*u)+e*(s*w*sin(pi*(.12+.76*u)))-Z*(1.15*sin(pi*u)-.12*abs(s))
    for i in range(n):
        for s0,s1 in ((-1,0),(0,1)): q = [f(i/n,s0),f((i+1)/n,s0),f((i+1)/n,s1),f(i/n,s1)]; sw = [(.03,2)]*4; face(cs[i%2], *q, k='Sway', sway=sw); face(cs[i%2], *q[::-1], k='Sway', sway=sw[::-1])
    for p,u in ((a,0),(b,1)): [tube(p, f(u,s), .025, .025, br3, 4, k='Live') for s in (-1,0,1)]
    m = f(.35,0); blob(m+Z*.2, V(.4,.35,.16), cl1, 12, 'Live')
for a,b in ((V(-36,-12),V(-36,-5.4)),(V(10,-34),V(16.4,-31))): [olive(p, 4.2, 1.0) for p in (a,b)]; hammock(a+Z*2.0, b+Z*2.0); barrier(a.lerp(b,.5), 1.1, 2)

# ---- where one works, or used to ----
group('Yard'); marks_ = []
def work(k, pts, at, z=0): [record('work', V(x,y,z+.03), V(at[0],at[1],z), k) for x,y in pts]
for x,y,s in ((-39.6,-32.6,2.4),(-37.6,-36.2,2.8),(-34.2,-38.6,2.2),(-41.4,-28.6,2.0)): slab(V(x,y), s*1.5, s*1.3, s*1.1, [m1,m2,m4,m2], m6); slab(V(x+.4,y-.3,s*1.1), s*.8, s*.8, s*.6, [m2,m1], m6); barrier(V(x,y), s*1.0); [face(m5, V(x-s*.5+q,y+s*.66,.3), V(x-s*.42+q,y+s*.66,.3), V(x-s*.3+q,y+s*.66,s)) for q in (.4,1.4)]
for i in range(14): blob(V(U(-37,-31),U(-33,-29),.08), V(.18,.16,.12)*U(.7,1.5), [m2,m3,m1], 8)
work('Mining', [(-38.2,-29.2),(-36.2,-31.6),(-34.4,-34.4),(-32.2,-36.0)], (-39.6,-36))
with at_frame(V(-19,-37.5), 0):
    [tube(V(-2.4+.9*i,0,.42), V(-2.4+.9*i,2.6,.42), .4, .4, [b2,b4], 8) for i in range(4)]; [tube(V(-1.95+.9*i,0,1.12), V(-1.95+.9*i,2.6,1.12), .4, .4, [b4,b2], 8) for i in range(3)]; cyl(V(3.4,.8), .6, .7, [b2,b1], n=10); bar(V(3.4,.8,.8), V(3.9,.8,1.7), .08, .08, b4); box(V(3.35,.8,.66), .16, .1, .3, ironl); [crate(V(-4.4,.4+1.1*i), 10*i) for i in range(2)]
    with of_kind('Barrier'): box(V(-.6,1.2,-1), 5.4, 3.0, 3, 0); 
    barrier(V(3.4,.8), .7, 2)
work('Woodcutting', [(-21,-33.6),(-19,-33.6),(-17,-33.7)], (-19,-36.5))
def dummy(p, yaw):   # straw in the emperor's armour
    with at_frame(p, yaw): cyl(V(0,0), .09, 1.1, b1, n=6); lathe(V(0,0,.85), [(.24,0,wht3),(.36,.5,(wht1,wht2)),(.28,.85,(wht2,wht1)),(.1,.95,wht3)], 8); bar(V(-.8,0,1.55), V(.8,0,1.55), .14, .14, b2); lathe(V(0,0,.95), [(.30,0,r1),(.42,.42,(g1,g2)),(.36,.68,g1)], 8, 'Gold', cap=False); ball(V(0,0,2.05), .25, [wht1,wht2], 8, 5); lathe(V(0,0,2.05), [(.30,0,g1),(.27,.2,g2),(.05,.33,g1)], 8, 'Gold'); bar(V(0,-.3,2.42), V(0,.3,2.42), .09, .26, r1, 'Live')
    barrier(p, .5, 3, 6)
for x,y in ((22.5,-40),(25.4,-40.6),(28.4,-40)): dummy(V(x,y), 180)
work('Melee', [(22.5,-38.0),(25.4,-38.6),(28.4,-38.0)], (25.4,-41))
for i,(x,y) in enumerate(((42.4,-33),(41.0,-35.4),(39.0,-37.6))):
    with at_frame(V(x,y), -52): [bar(V(s*.7,.3,0), V(s*.2,0,2.4), .12, .12, b2, up=N) for s in (-1,1)]; [tube(V(0,-.12-.03*j,1.6), V(0,-.05-.03*j,1.6), r, r, cc, 14, k='Live') for j,(r,cc) in enumerate(((.85,cl1),(.62,r1),(.38,cl1),(.18,g1)))]
    barrier(V(x,y), .7, 3, 6)
work('Ranged', [(34.6,-27.4),(32.8,-29.8),(30.8,-32.2)], (41,-35.4))
work('Fishing', [(36.4,-24),(36.4,-19.6),(36.4,-15),(36.4,-10.6)], (41,-17))
q = V(-42.8,-6)   # potions, all of them for staying awake
box(q, 1.4, 4.6, .95, [b2,b4]); [lathe(q+V(U(-.3,.3),-1.9+.62*i,.95), [(.2,0,cc),(.24,.2,cc),(.08,.42,cc),(.09,.56,m1)], 8, 'Live') for i,cc in enumerate((teal1,gp2,r3,gr1,blu3,bou2,or1))]
with of_kind('Barrier'): box(q-Z, 1.6, 4.8, 3, 0)
lathe(V(-41,-10.8), [(.5,0,iron),(.8,.3,(iron,ironl)),(.85,.75,(iron,ironl)),(.7,1.0,iron),(.78,1.08,iron)], 12); cyl(V(-41,-10.8,.98), .66, .03, gr1, n=12, k='Live'); barrier(V(-41,-10.8), .9, 2)
work('Alchemy', [(-41.2,-4.6),(-41.2,-7.0),(-39.3,-10.6)], (-43,-8)); work('Crafting', [(-6.9,17.8),(-8.2,19.2),(-2.4,18.6),(-5.2,19.2)], (-5.4,22)); work('Cooking', [(30.2,18.6),(32.6,18.6),(27.0,19.2)], (31.2,22))
# the pier: boats float in cloud as well as in water, if nobody looks down
group('Pier'); floor(rect(-60,-18.8,-45,-14.6), 0, 40, (b4,)); [bar(V(-60+.75*i+.37,-18.9,.06), V(-60+.75*i+.37,-14.5,.06), .7, .1, [b2,b4,b5][i%3]) for i in range(20)]; [bar(V(x,y,-9), V(x,y,1.1), .34, .34, b1, up=N) for x in (-59.6,-53,-47) for y in (-19.0,-14.4)]; [barrier(V(x,y), .3) for x in (-59.6,-53,-47) for y in (-19.0,-14.4)]
with of_kind('Barrier'): [box(V(*a), *s, 0) for a,s in (((-52.5,-19.2,-1),(16,.3,4)),((-52.5,-14.2,-1),(16,.3,4)),((-60.3,-16.7,-1),(.3,5,4)))]
with at_frame(V(-53,-24.5,-.9), 4):
    sec = [(-5.2,.1,1.5),(-4,1.0,1.0),(-1.5,1.55,.75),(1.5,1.55,.75),(4,1.05,1.0),(5.4,.05,1.8)]
    for (x0,q0,h0),(x1,q1,h1) in zip(sec,sec[1:]):
        for s in (-1,1): f = [V(x0,s*q0*.35,-.5), V(x1,s*q1*.35,-.5), V(x1,s*q1,h1), V(x0,s*q0,h0)]; face((b2,b4)[int(x0)%2], *(f if s < 0 else f[::-1])); face(b5, *(f[::-1] if s < 0 else f)); bar(V(x0,s*q0,h0), V(x1,s*q1,h1), .14, .14, g1, 'Gold')
        face(b4, V(x0,-q0*.6,.1), V(x1,-q1*.6,.1), V(x1,q1*.6,.1), V(x0,q0*.6,.1))
    bar(V(.3,0,0), V(.3,0,7), .18, .18, b1, up=N); bar(V(.3,-2.4,6.4), V(.3,2.4,6.4), .12, .12, b2); n = 6
    for i in range(n):
        y0, y1 = [-2.3+4.6*j/n for j in (i,i+1)]; f = [V(.4+.5*cos(y0*.6),y0*.85,1.9), V(.4+.5*cos(y1*.6),y1*.85,1.9), V(.35,y1,6.35), V(.35,y0,6.35)]; sw = [(.12,y0),(.12,y1),(0,0),(0,0)]; face((cl1,r1)[i%2], *f, k='Sway', sway=sw); face((cl1,r1)[i%2], *f[::-1], k='Sway', sway=sw[::-1])
work('Sailing', [(-57.4,-17.6),(-54.4,-17.6),(-50.6,-17.6)], (-53,-24.5))

# ---- up on the terrace ----
group('Temple'); temple(V(28,45,T), 0, 20, 16, 8.4, 6, 4); [swag(V(18.8+3.68*i,45.2,T+9.2), V(22.48+3.68*i,45.2,T+9.2), 1.5) for i in range(5)]
group('Up'); 
with at_frame(V(16,36,T), 0): cyl(V(0,0), .5, .8, [m1,m2], n=8); lathe(V(0,0,.8), [(.5,0,g1),(1.1,.4,(g1,g2)),(1.15,.5,g3),(.95,.42,g2)], 12, 'Gold'); cyl(V(0,0,1.2), .9, .03, w4, n=12, k='Water'); [box(V(1.9,-.3,.16*i), .9, .6, .15, [cl1,cl2] if i%2 else [teal1,teal2], 'Live') for i in range(5)]
barrier(V(16,36,T), 1.2, 2); barrier(V(17.9,35.7,T), .7, 2); work('Healing', [(14.3,35),(14.4,37.2),(16.2,38.2)], (16,36), T)
GZ = V(1,45,T); gazebo(GZ, 3.8, 5.0); lathe(GZ+Z*.65, [(.7,0,m2),(.45,.9,m1),(.6,1.1,m1)], 8); blob(GZ+Z*2.7, V(.75,.75,.75), [g1,g3,g2], 16, 'Gold'); star_up(GZ+V(0,0,2.7), -N, 1.2, rays=12); barrier(GZ, 4.6, 3, 16); light(GZ+Z*3, 'warm', 9, 4)
work('Magic', [(1,39.4),(-1.8,40.0),(3.8,40.0)], (1,45), T)
def plot(x0, y0, x1, y1, crop):
    slab(V((x0+x1)/2,(y0+y1)/2,T), x1-x0, y1-y0, .35, m1, dirt2); [bar(V(x0+.3,y,T+.38), V(x1-.3,y,T+.38), .7, .16, [dirt1,dirt3]) for y in [y0+.8+1.3*i for i in range(int((y1-y0-.6)/1.3))]]
    for i in range(int((y1-y0-.6)/1.3)):
        for j in range(int((x1-x0)/.8)): crop(V(x0+.6+.8*j+U(-.1,.1),y0+.8+1.3*i,T+.45))
    with of_kind('Barrier'): box(V((x0+x1)/2,(y0+y1)/2,T-1), x1-x0, y1-y0, 2.4, 0)
def cabbage(p): blob(p+Z*.12, V(.28,.28,.22), [lf2,lf1,o4], 10, 'Live')
def corn(p): [bar(p+V(U(-.15,.15),U(-.15,.15)), p+V(U(-.3,.3),U(-.2,.2),U(.8,1.1)), .04, .05, pick([wht1,wht2,wht3]), 'Sway') for _ in range(3)]
def tomato(p): blob(p+Z*.3, V(.25,.25,.4), [lf1,lf3], 9, 'Live'); [ball(p+V(U(-.25,.25),-.2,U(.15,.55)), .09, [r3,rose2], 6, 3, 'Live') for _ in range(3)]
plot(-43.6,33.6,-34.6,38.6,corn); plot(-43.6,41.4,-34.6,46.4,cabbage); plot(-32.6,33.6,-25.6,38.6,tomato)
work('Farming', [(-41,40.0),(-38.4,40.0),(-35.8,40.0),(-29.0,40.0)], (-38.4,43), T)
for x,y in ((-20,36.4),(-14.6,38.6),(-8.6,36.2)): olive(V(x,y,T), 4.4, 1.0, fruit=True); basket(V(x+1.3,y-.9,T), 'grapes', .8)
work('Gathering', [(-18.2,37.0),(-16.6,37.4),(-10.4,37.2),(-14.0,36.4)], (-14.6,38.6), T)
def lamb(p, yaw, s=1.0, c=(wh,cl1,cl2)):
    with at_frame(p, yaw, 0, 0, s): [bar(V(x,y,0), V(x,y,.45), .1, .1, dark, up=N) for x in (-.2,.2) for y in (-.35,.35)]; blob(V(0,.02,.7), V(.42,.62,.4), list(c), 24, 'Live', flat=.3); blob(V(0,-.68,.88), V(.19,.26,.22), [b3,b1], 10, 'Live'); [bar(V(e*.15,-.6,.95), V(e*.36,-.6,.88), .1, .06, b3, 'Live') for e in (-1,1)]
for a,b in (((40,31.6),(40,37.4)),((40,37.4),(45.2,37.4))): 
    [bar(V(*a,T+z), V(*b,T+z), .1, .14, b2) for z in (.45,.95)]; [bar(V(*a,T).lerp(V(*b,T),i/3), V(*a,T).lerp(V(*b,T),i/3)+Z*1.15, .18, .18, b1, up=N) for i in range(4)]
    with of_kind('Barrier'): bar(V(*a,T+.5), V(*b,T+.5), .4, 3, 0)
lamb(V(42,33.4,T), 40); lamb(V(43.6,35.6,T), -110, .9); lamb(V(42.2,36.0,T), 200, .6); slab(V(44.4,32.2,T), 1.4, .7, .5, b2, wht1)   # they gave up on sleep and count people instead
work('Taming', [(38.7,32.8),(38.7,34.6),(38.7,36.4)], (43,34.6), T)
# ---- the hill behind: houses on houses, parasols on every roof ----
group('Hill')
house(V(-38,57,T), 25, 9, 7.5, 2); house(V(-26,60,T), 0, 10, 8, 2, balcony=True); house(V(-13.5,60.6,T), 0, 9, 7.5, 2, None, (r1,cl1)); house(V(11,61,T), 0, 8, 7, 1, None, (g1,cl1))
slab(V(-22,78,-24), 58, 20, 24+T+5, [m2,m3,m2], pv3); slab(V(-26,86,-24), 40, 20, 24+T+11, [m3,m2], pv3); slab(V(28,76,-24), 42, 14, 24+T+3, [m2,m3], pv3)
for x,y,z,f,w_ in ((-44,72,5,2,9),(-32,72,5,1,9),(-8,72,5,2,10),(2,75,5,1,8),(-38,82,11,2,9),(-24,83,11,3,10),(-12,83,11,1,8),(16,75,3,2,9),(40,75,3,2,9)): house(V(x,y,T+z), 0, w_, 7, f, block=False, vines=True, balcony=f == 2)
for x,y,z in ((-20,70.5,5),(-14.5,71,5),(-17,79.5,11),(-31,79,11),(28,73,3)): parasol(V(x,y,T+z), 2.0, 2.8, pick([(r1,cl1),(g1,cl1),(mag1,cl1)]), block=False)
for x,y,z,h in ((-50,70,5,8),(-20,75,5,9),(8,71,5,8),(-45,79,11,8),(-6,79,11,9),(22,72,3,9),(34,72,3,9)): cypress(V(x,y,T+z), h, block=False)
waterfall(V(-28,68.2,T+5), V(-24,68.2,T+5), 5, -N, .8)
group('Trees')
for x,y,s in ((-13,-26,1.1),(-31,-3.4,1.0),(31,-2,1.1),(8,-26,1.0),(17.5,13.6,1.0)): olive(V(x,y), 4.6*s, s, pot=True, fruit=True)
for x,y in ((-14.4,22.4),(19.6,24.6),(-44,26),(43.6,26),(43.6,-3)): cypress(V(x,y), 7.6, pot=True)
for x,y in ((-43,20),(43.4,20.4),(5.6,34),(-4,33),(38.6,40.2),(18.6,40.2)): urn(V(x,y,0 if y < 30 else T), 1.0, pick([(rose1,rose2),(bou1,bou2),(pink1,pink2)]), 1.0)
for x,y in ((-14,-14),(14,-14),(-16,9),(17,5),(-7.4,-24),(3.6,-24),(-30,-9.4),(33,-12)):   # lamps, never lit: for whom?
    p = V(x,y); lathe(p, [(.4,0,m2),(.3,.3,m1),(.1,.45,iron),(.07,3.3,iron)], 8); lantern(p+Z*3.65, 1.15, hang=False); barrier(p, .4, 3, 6); light(p+Z*3.7, 'warm', 9, 4)
for s in (-1,1):   # beds of flowers along the way in
    slab(V(s*7.4,-33), 2.0, 9.0, .55, m1, dirt2); [bush(V(s*7.4,-36.8+1.52*i,.35), .62, pick([(rose1,rose2),(bou1,bou2),(wh,cl1),(pink1,pink2)]), 9, .9) for i in range(6)]
    with of_kind('Barrier'): box(V(s*7.4,-33,-1), 2.0, 9.0, 3, 0)
with at_frame(V(12.6,-37.6), 160):   # sunscreen, by the barrel. The only trade that does well here
    box(V(0,0,.7), 3.2, 1.5, .16, [b2,b4]); [tube(V(s*1.65,0,.55)-E*.06, V(s*1.65,0,.55)+E*.06, .55, .55, [b2,b1], 10) for s in (-1,1)]; [bar(V(x,.6,.8), V(x,.6,3.0), .12, .12, b1, up=N) for x in (-1.45,1.45)]; awning(V(0,.75,3.1), 3.6, 2.2, (g1,cl1), 0, .5)
    [lathe(V(-1.1+.55*i,-.3,.86), [(.17,0,cl1),(.19,.35,cl1),(.12,.42,or1),(.12,.5,or1)], 8, 'Live') for i in range(5)]; box(V(0,-.82,1.0), 1.7, .06, .6, scr1); star_up(V(0,-.87,1.3), -N, .26); [barrel(V(2.6+.3*(i%2),-.2+1.0*i)) for i in range(2)]
    with of_kind('Barrier'): box(V(.5,.2,-1), 5.4, 2.4, 3, 0)
for x,y,yaw in ((-13.5,.5,60),(12.8,4.2,-50),(-11,-33.5,-90),(24,-26.2,0),(-2.5,20.8,0)):   # marble benches
    with at_frame(V(x,y), yaw): box(V(0,0,.42), 2.6, .8, .18, m1); [box(V(q,0,0), .3, .7, .42, m2) for q in (-.95,.95)]; barrier(V(0,0), .8, 2)
[creeper(V(x,29.75,T-.1), -N, U(1.4,3.4)) for x in (-44,-38,-33,-14.8,1.5,4.4,18,37,42)]
group('Far'); far_town(V(-104,30,2), 60, 11, 20, 18, 1); far_town(V(104,40,4), -60, 11, 20, 18, 2); far_town(V(70,-96,-6), -140, 8, 16, 12, 4); far_arches(V(-84,84,-4), 40, 7, 28, 10); far_arches(V(86,84,-4), -40, 7, 28, 10)
group('Sky'); clouds(lambda x,y: min(outside(x,y), boxout(x,y,(-52,60,50,96))), -9, 8, count=170, bounds=175)
the_sun(6); the_chain(76); record('sun', V(0,14,58), 6.0); [record('chain', V(sx*60,14+sy*52,32)) for sx in (-1,1) for sy in (-1,1)]
for x,y,k in rests: record('rest', V(x,y,.05), V(RX,RY) if k == 'Sit' else V(x,y+3), k)
record('mark', V(28.6,2.6,.03), V(10,-8), 'titus'); record('mark', V(-30.4,8,.03), V(-14,0), 'nona'); record('mark', V(-16.0,18.0,.03), V(-12,0), 'lucilla'); record('mark', V(16.4,16.6,.03), V(8,0), 'vesper'); record('mark', V(0,-39,.03), V(0,-20), 'spawn')
for (x,y),(u,v) in (((-4,-31),(0,-4)),((5,-20),(0,-4)),((-13.6,-7),(0,-4)),((13.6,-3),(0,-4)),((-24,4),(-34,8)),((-21,13),(-23,20)),((-2,14),(-6,22)),((25,13.6),(28,22)),((14,-20),(21,-17)),((27,-12),(21,-17)),((24,8),(36,10)),((-14,-20),(-25,-22)),((-26,-12),(-36,-9)),((4,8),(0,-4)),((-8,-16),(0,-4)),((22,-30),(21,-17))): record('stroll', V(x,y,.03), V(u,v))
for (x,y),(u,v) in (((9,37),(1,45)),((24,35),(28,49)),((-6,42),(1,45)),((-22,46),(-26,60)),((32,33.6),(20,10))): record('stroll', V(x,y,T+.03), V(u,v,T))
for p,q in ((V(-12,-78,26),V(2,6,6)),(V(5,-42,8),V(0,0,6)),(V(-9,-10,5.5),V(-38,9,4)),(V(12,2,6.5),V(-22,25,3)),(V(-16,-26,15),V(4,24,20))): record('shot', p, q)
