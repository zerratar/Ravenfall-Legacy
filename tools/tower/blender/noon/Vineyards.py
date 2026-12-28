# The Vineyards (parts 9-2 and 9-7), concept docs/mockups/tower/band9/concept-vineyards.jpg.
# A farm on an island of the clouds where it has been harvest for a thousand years. The road comes in from the south between
# two fields of wheat, climbs a few steps to the round yard with the vines on both sides, and ends at the press before the
# villa, where the Vintner tastes. Warm stone underfoot, everything green, gold and purple.
H1, H2 = 1.6, 4.0
rnd = random.Random(92)
# the island's own shape: a egg, y -102 to 90
def rim(a): return V(cos(a)*(57+4*sin(a)), -6+sin(a)*96)   # kept convex: the grass is cut to it
R = [rim(a) for a in around(56)]
def outside(x, y): a = math.atan2((y+6)/94, x/56); p = rim(a); return math.hypot(x,y+6)-math.hypot(p.x,p.y+6)
grs = [grs1,grs1,grs2,grs3,grs1]

# ---- the island: grass, and the rock under it ----
group('Island'); paving(R, 0, 4.2, grs, .4, seed=6)
for i in range(56):
    a, b = R[i-1], R[i]; o = V(b.y-a.y, a.x-b.x).normalized(); face(pick([dirt1,dirt2]), a-Z*1.6+o*.5, b-Z*1.6+o*.5, b, a); prev = (a-Z*1.6+o*.5, b-Z*1.6+o*.5)
    for r,(z,k) in enumerate(((-9,1.0),(-20,.86),(-34,.6))):
        c = V(0,-6); u, v = [c+(p-c)*(k+.03*sin(j*2.1+r)) + Z*(z+1.6*sin(j*1.7+r*2)) for p,j in ((a,i-1),(b,i))]; u.z = z+1.6*sin((i-1)%56*1.7+r*2); v.z = z+1.6*sin(i%56*1.7+r*2); face(pick([m2,m3,m4,sd3]), u, v, prev[1], prev[0]); prev = (u, v)
walk(*R)
for i in range(0,56,2): fence(R[i-2]*.985, R[i]*.985, 1.0, 2)
def nearroad(x, y): return abs(x-roadx(y)) < 5.6 and y < -36 or math.hypot(x,y+8) < 26 or math.hypot(x,y-52) < 26 or abs(x) < 6 and -40 < y < 60
def roadx(y): return 4.5*sin((y+100)*.055)
beds = [(-36,-76,24,40),(33,-74,24,38)]
for i in range(420):
    a = U(0,tau); q = sqrt(U(0,1))*.96; p = V(0,-6)+(rim(a)-V(0,-6))*q
    if nearroad(p.x,p.y) or any(abs(p.x-x) < w/2+1 and abs(p.y-y) < h/2+1 for x,y,w,h in beds): continue
    grass_tuft(p, U(.5,.9))
    if i%9 == 0: [rose(p+V(U(-.4,.4),U(-.4,.4),.12), .1, pick([(wh,cl1),(pink1,pink2),(g3,g1)])) for _ in range(3)]

# ---- the road ----
group('Road'); step = 4.0; y = -98.0
while y < -36:
    y1 = min(y+step,-36); a, b = V(roadx(y),y), V(roadx(y1),y1); q = [a-E*4.2, a+E*4.2, b+E*4.2, b-E*4.2]; paving(q, .05, 1.7, [sd4,sd1,sd2,sd4,sd1], seed=int(y)); 
    for s in (-1,1): bar(a+E*s*4.4+Z*.02, b+E*s*4.4+Z*.02, .5, .28, [m2,m3,m1])
    y = y1
floor(disc(roadx(-98),-97,7.5,20), .06, 1.9, [sd4,sd1,sd2,sd4], seed=11)
arch0 = V(roadx(-86),-86)   # the farm's gate
for s in (-1,1): pillar(arch0+E*s*6.0, 1.6, 6.6); urn(arch0+E*s*6.0+Z*6.6, .9, block=False); wall(arch0+E*min(s*7.0,s*16), arch0+E*max(s*7.0,s*16), 1.7, .9); creeper(arch0+V(s*6.0,-.95,5.8), -N, 3.2, 1.0)
bar(arch0+V(-6,0,6.3), arch0+V(6,0,6.3), .5, .6, [b2,b1]); swag(arch0+V(-5,-.1,6.0), arch0+V(0,-.1,6.0), 1.0); swag(arch0+V(0,-.1,6.0), arch0+V(5,-.1,6.0), 1.0)
with gold(): star_up(arch0+V(0,-.42,6.4), -N, .7); star_up(arch0+V(0,.42,6.4), N, .7)

# ---- the wheat, in two walled beds ----
def wheat(x, y, w, h):
    group('Wheat'); face(dirt3, V(x-w/2,y-h/2,.10), V(x+w/2,y-h/2,.10), V(x+w/2,y+h/2,.10), V(x-w/2,y+h/2,.10)); c = [V(x-w/2,y-h/2),V(x+w/2,y-h/2),V(x+w/2,y+h/2),V(x-w/2,y+h/2)]
    for i in range(4):
        wall(c[i-1], c[i], .95, .7, [sd4,m1,m2,sd1], base=False, caps=False, row=.5); [slab(c[i-1].lerp(c[i],t)+Z*.95, .95, .95, .14, m1, m1) for t in (0,)]
    group('Stalks'); nx, ny = int(w/.74), int(h/.74)
    for i in range(nx):
        for j in range(ny):
            p = V(x-w/2+(i+.5+U(-.3,.3))*w/nx, y-h/2+(j+.5+U(-.3,.3))*h/ny, .1); H = U(1.15,1.6); a = U(0,pi); ph = p.x*.28+p.y*.17; d = D(a); lean = V(U(-.12,.12),U(-.12,.12)); t = p+lean+Z*H
            for e in (d*.17,):
                f = [p-e,p+e,t+e*.8,t-e*.8]; face(pick([wht3,wht1,g2]), *f, k='Sway', sway=[(0,ph),(0,ph),(.10,ph),(.10,ph)])
            f = [t-Z*.12,t+d*.17+Z*.16,t+Z*.52,t-d*.17+Z*.16]; face(pick([wht1,wht2,wht2]), *f, k='Sway', sway=[(.10,ph),(.12,ph),(.15,ph),(.12,ph)]); e = V(-d.y,d.x); f = [t-Z*.12,t+e*.17+Z*.16,t+Z*.52,t-e*.17+Z*.16]; face(pick([wht1,wht2,wht3]), *f, k='Sway', sway=[(.10,ph),(.12,ph),(.15,ph),(.12,ph)])
    with of_kind('Barrier'): box(V(x,y,-1), w, h, 4, 0)
for b in beds: wheat(*b)
def sheaf(p, s=1.0, block=True):
    for i in range(16): a = i*2.4; d = D(a); r = .34*s*sqrt(i/16); bar(p+d*r, p+d*r*1.9+Z*1.35*s, .13*s, .13*s, [wht1,wht3,wht2], 'Live', up=N)
    cyl(p+Z*.55*s, .40*s, .14*s, [b1,b3], n=9)
    if block: barrier(p, .6*s, 2)
# the scarecrow: a legionary's spare armor on a stick. It has been promoted twice
group('Scarecrow'); q = V(33,-74,.1); cyl(q, .09, 2.6, b1, n=6); bar(q+V(-.95,0,1.95), q+V(.95,0,1.95), .12, .12, b2); lathe(q+Z*1.15, [(.30,0,r1),(.42,.5,(g1,g2)),(.40,.85,(g1,g2)),(.16,1.0,g1)], 8); ball(q+Z*2.5, .30, [scr1,scr2], 8, 5); [blob(q+V(x*.11,-.28,2.56), V(.05,.04,.05), dark, 6, 'Live') for x in (-1,1)]
with gold(): lathe(q+Z*2.55, [(.34,0,g1),(.34,.12,g2),(.24,.3,g1),(.05,.4,g1)], 8)
for i in range(7): bar(q+V(0,-.28+.1*i,2.95+.06*sin(i)), q+V(0,-.28+.1*i,3.35-.02*abs(i-3)), .10, .10, [r1,r3], 'Live', up=N)
[bar(q+V(x*.95,0,1.95), q+V(x*1.1+U(-.1,.1),U(-.1,.1),1.55), .05, .05, wht1, 'Live') for x in (-1,1) for _ in range(4)]
for x,y0 in ((-21.4,-58),(-21.0,-92),(18.6,-57),(18.2,-90),(20,-55)): sheaf(V(x,y0), U(.9,1.2))
cart = V(16.5,-49)
with at_frame(cart, 28): box(V(0,0,.7), 2.2, 3.4, .16, [b2,b4]); [bar(V(s*1.05,-1.7,1.15), V(s*1.05,1.7,1.15), .1, .6, b2) for s in (-1,1)]; [tube(V(s*1.2,.2,.7), V(s*1.38,.2,.7), .72, .72, b1, 12) for s in (-1,1)]; [bar(V(s*.6,-1.6,.75), V(s*.5,-4.0,.35), .1, .1, b1) for s in (-1,1)]; [sheaf(V(U(-.6,.6),-1.1+.75*i,.85), .8, False) for i in range(4)]
barrier(cart, 2.0)

# ---- the yard, two steps up ----
Y = disc(0,-8,22,40); group('Yard'); floor(Y, H1, 1.9, [sd4,sd1,sd4,sd2,pv3,pv1], seed=21); cliff(Y, H1, 2.2, arches=False, c=(sd1,m2,sd2))
sun_mosaic(V(0,-8,H1), 9.0); [annulus(V(0,-8,H1), r, r+.16, (g2,g1), 48, .035, 'Gold') for r in (13.4,20.4)]
stair(V(roadx(-36),-37.4,0), V(0,-29.6,H1), 10, 6, c=(sd4,sd1)); stair(V(0,14-.2,H1), V(0,23.2,H2), 12, 10, c=(sd4,sd1), carpet=3.0)
for s in (-1,1): stair(V(s*28.8,-8,0), V(s*21.6,-8,H1), 7, 6, c=(sd4,sd1))
for a0,a1 in ((-160+360,-101+360),(-79,-20)): 
    ps = [V(0,-8,H1)+D(math.radians(a0+(a1-a0)*i/6))*21.6 for i in range(7)]; [balustrade(u, v, every=8) for u,v in zip(ps,ps[1:])]
for a0,a1 in ((21,71),(109,159)):
    ps = [V(0,-8,H1)+D(math.radians(a0+(a1-a0)*i/6))*21.6 for i in range(7)]; [balustrade(u, v, every=8) for u,v in zip(ps,ps[1:])]
for a in (-24,-156,24,156,-75,-105): urn(V(0,-8,H1)+D(math.radians(a))*19.6, 1.05, pick([(rose1,rose2),(pink1,pink2)]), 1.0)
for x,y0 in ((-15,3),(15.5,2.5)): olive(V(x,y0,H1), 5.2, 1.2, pot=True)

# ---- the vines ----
def leafy(p, s, ph): 
    a = U(0,tau); t = U(-.6,.6); d = D(a)*cos(t)+Z*sin(t); x = V(-d.y,d.x).normalized(); f = [p,p+d*s*.45-x*s*.42,p+d*s+Z*s*.05,p+d*s*.45+x*s*.42]; sw = [(.01,ph),(.03,ph),(.04,ph),(.03,ph)]; face(pick([lf2,lf1,o2,lf2,lf1]), *f, k='Sway', sway=sw)
def vinerow(a, b, h=2.3, block=True, z=0.0):   # posts, two wires, and what hangs on them
    d = b-a; L = d.length; d = d/L; n = max(2, round(L/3.6)); ph = U(0,tau)
    for i in range(n+1): p = a.lerp(b,i/n); bar(p, p+Z*h, .2, .2, [b2,b1], up=d); 
    for zz in (h*.55,h*.95): bar(a+Z*zz, b+Z*zz, .07, .07, b1)
    for i in range(n): p = a.lerp(b,(i+.5)/n); path_tube([p,p+d*.15+Z*h*.4,p-d*.1+Z*h*.9], [.11,.09,.05], b3, 5)
    e = V(-d.y,d.x)
    for i in range(int(L*14)): p = a.lerp(b,U(0,1))+Z*(h*U(.55,1.18))+e*random.gauss(0,.28); leafy(p, U(.45,.78), ph+p.x*.3)
    m = round(L/1.15)
    for i in range(m): s = 1 if i%2 else -1; grapes(a.lerp(b,(i+.5)/m)+e*s*.34+Z*h*U(.55,.85), U(1.25,1.7), pick([(gp1,gp2,gp3),(gp1,gp2,gp3),(gr1,o4,o2)]), True)
    if block: fence(a, b, .8, 2.4)
group('Vines_W')
for i in range(5): vinerow(V(-30.5-4.4*i,-32+3*i), V(-30.5-4.4*i,24-5*i)) if i < 4 else None
group('Vines_E')
for i in range(4): vinerow(V(30.5+4.4*i,-32+3*i), V(30.5+4.4*i,24-5*i))
group('Pergola')   # over the way on both sides of the yard's stair, a roof of grapes nobody gets to the end of
for s in (-1,1):
    x0, x1 = s*9.0, s*20.0
    for y0 in (24,29.5,35):
        for x in (x0,x1): column(V(x,y0,H2), 3.9, .34, n=8); 
        bar(V(min(x0,x1)-.8,y0,H2+4.0), V(max(x0,x1)+.8,y0,H2+4.0), .3, .34, b2)
    for i in range(6): x = x0+(x1-x0)*i/5; bar(V(x,23,H2+4.25), V(x,36,H2+4.25), .2, .2, b1)
    for i in range(520): p = V(U(min(x0,x1)-.8,max(x0,x1)+.8), U(22.8,36.2), H2+4.35+U(-.15,.35)); leafy(p, U(.55,.9), p.x*.3)
    for i in range(26): grapes(V(U(min(x0,x1),max(x0,x1)),U(23.4,35.6),H2+4.05), U(1.4,2.0), pick([(gp1,gp2,gp3),(gp1,gp2,gp3),(gr1,o4,o2)]), True)
    feast(V(s*14.5,29.6,H2), 90, 6.0, 1.5)

# ---- the press court and the villa ----
P = [V(-30,22.6),V(30,22.6),V(35,34),V(35,70),V(27,80),V(-27,80),V(-35,70),V(-35,34)]
group('Court'); floor(P, H2, 2.1, [sd4,sd1,pv3,sd2,pv1,sd4], seed=31); cliff(P, H2, 7, arches=False, c=(sd1,m2,sd2,m3)); sun_mosaic(V(0,54,H2), 11)
rails = [(V(-7.2,23,H2),V(-29.6,23,H2)),(V(-29.6,23,H2),V(-34.6,34.2,H2)),(V(-34.6,34.2,H2),V(-34.6,69.8,H2)),(V(7.2,23,H2),V(29.6,23,H2)),(V(29.6,23,H2),V(34.6,34.2,H2)),(V(34.6,34.2,H2),V(34.6,69.8,H2))]
[balustrade(a, b) for a,b in rails]
def press(p, s=1.0, yaw=0):   # the big screw over a tub of grapes, and the red that runs out of it
    with at_frame(p, yaw, 0, 0, s):
        slab(V(0,0,0), 5.4, 4.6, .7, m2, m1); lathe(V(0,0,.7), [(1.5,0,b2),(1.6,.2,(b2,b4)),(1.6,1.7,(b4,b2)),(1.45,1.7,b1),(1.45,1.45,b1)], 14, cap=False); [lathe(V(0,0,.7+z), [(1.64,0,iron),(1.64,.12,iron)], 14, cap=False) for z in (.3,1.25)]
        for i in range(60): a = i*2.4; r = 1.35*sqrt((i+.5)/60); ball(V(cos(a)*r,sin(a)*r,2.2+U(0,.12)), .17, [gp3,gp1,gp2], 6, 3, 'Live')
        for x in (-2.2,2.2): bar(V(x,0,.7), V(x,0,5.0), .6, .7, [b2,b1], up=N); slab(V(x,0,.7), .9, 1.0, .35, iron, ironl)
        bar(V(-2.8,0,4.7), V(2.8,0,4.7), .8, .75, [b2,b4]); [bar(V(x,-.46,4.7), V(x,.46,4.7), .5, .9, g1, 'Gold') for x in (-2.2,2.2)]; cyl(V(0,0,2.7), .26, 3.2, [b1,b3,b1], n=8); [lathe(V(0,0,2.9+.3*i), [(.27,0,b4),(.36,.08,b4),(.27,.16,b4)], 8, cap=False) for i in range(9)]; bar(V(-1.6,0,5.75), V(1.6,0,5.75), .16, .16, b1); cyl(V(0,0,2.45), 1.3, .3, [b2,b4], n=12)
        with live(): bar(V(0,-1.55,1.0), V(0,-2.35,.95), .3, .1, b1); bar(V(0,-2.3,.95), V(0,-2.42,.05), .2, .10, wine, up=N)
    with at_frame(p, yaw, 0, 0, s): basin([V(-1.1,-4.3),V(1.1,-4.3),V(1.1,-2.5),V(-1.1,-2.5)], 0, .4, .12, .3, False); face(wine, V(-1.1,-4.3,.31), V(1.1,-4.3,.31), V(1.1,-2.5,.31), V(-1.1,-2.5,.31), k='Live')
    barrier(p, 3.0*s, 5, 10)
press(V(24.5,46,H2), 1.25, -62); press(V(-25,60,H2), 1.0, 70)
def bigjar(p, s=1.0): lathe(p, [(.6*s,0,t2),(1.5*s,1.1*s,(t1,t2,t1,t3)),(1.55*s,1.9*s,(t1,t3,t1,t2)),(.95*s,2.7*s,(t1,t2)),(1.05*s,3.0*s,t3),(.8*s,2.95*s,dark)], 12); lathe(p+Z*1.55*s, [(1.56*s,0,g1),(1.57*s,.14*s,(g1,g2))], 12, 'Gold', cap=False); barrier(p, 1.6*s, 3)
for x,y0,s in ((30.4,55,1.1),(31.0,59.6,.95),(29.6,63.4,.8),(-31.4,51,1.0),(-31.2,47,.8)): bigjar(V(x,y0,H2), s)
for x,y0,l in ((27.6,38,None),(29.4,39.4,None),(28.8,36.4,20),(-29.0,38.6,None),(-30.2,40.4,-30),(-27.6,66.6,None),(-29,67.8,None)): barrel(V(x,y0,H2), 1.25, l); barrier(V(x,y0,H2), .8)
barrel(V(28.6,38.6,H2+1.4), 1.1, 80)
for x,y0 in ((19.6,40.4),(18.2,42),(-20.4,55.4),(-19.6,63.4),(6.2,36.2)): basket(V(x,y0,H2), 'grapes', 1.7); barrier(V(x,y0,H2), .8)
cups = [(14+cos(i*1.1)*1.2, 66+sin(i*1.1)*1.2) for i in range(9)]   # nine of them, all empty
slab(V(14,66,H2), 1.6, 1.6, .75, b2, b4); [goblet(V(14-.5+.5*(i%3),66-.5+.5*(i//3),H2+.75), .9) for i in range(9)]; barrier(V(14,66,H2), 1.1)
group('Villa'); v = V(0,87,H2)
slab(V(0,88,-10), 66, 18, 10+H2, [m2,sd1,m3,sd2], sd1)
house(V(0,88,H2), 0, 15, 12, 2, (m1,sd4), shutters=(teal1,teal2), door=False, block=False, step=4.2, vines=False); hip_roof(V(0,88,H2+8.4), .1, .1, .1) if False else None
house(V(-18,89,H2), 0, 20, 10, 1, (sd4,m1), door=False, block=False, step=4.4); house(V(18.5,89,H2), 0, 20, 10, 1, (m1,sd4), door=False, block=False, step=4.4)
house(V(27.5,90,H2), 0, 7.5, 7.5, 3, (m1,sd4), door=False, block=False, step=4.0, vines=False)
q = V(0,81.9,H2); arch_ring(q+Z*2.9, E, 1.7, .6, .7); face(dark, *[q+V(cos(a)*1.7,-.02,2.9+sin(a)*1.7) for a in [pi*i/8 for i in range(9)]], q+V(-1.7,-.02,0), q+V(1.7,-.02,0)); [bar(q+V(s*2.0,-.05,0), q+V(s*2.0,-.05,2.9), .7, .6, m1, up=N) for s in (-1,1)]
with gold(): arch_ring(q+Z*2.9+V(0,-.32,0), E, 2.32, .14, .2, (g1,g3), 'Gold')
[banner(V(s*4.6,81.75,H2+7.0), 1.8, 4.6) for s in (-1,1)]; [bougainvillea(V(s*7.0,81.8,H2), -N, 7.5, 2.4) for s in (-1,1)]
for s in (-1,1):   # the porch
    for i in range(5): column(V(s*(9.4+4.4*i),80.6,H2), 3.7, .32, n=8)
    a, b = V(s*8.4,80.6,H2+3.75), V(s*28,80.6,H2+3.75); bar(a, b, .6, .5, m1); f = [V(min(a.x,b.x)-.4,80.1,H2+4.0),V(max(a.x,b.x)+.4,80.1,H2+4.0),V(max(a.x,b.x)+.4,84.2,H2+5.2),V(min(a.x,b.x)-.4,84.2,H2+5.2)]; tiles(*f)
    for i in range(70): p = V(U(min(a.x,b.x),max(a.x,b.x)),80.2+U(-.2,.2),H2+3.7+U(-.5,.4)); leafy(p, U(.4,.7), p.x*.4)
    for i in range(12): grapes(V(U(min(a.x,b.x),max(a.x,b.x)),80.0,H2+3.45), 1.2, hang=True)
fence(V(-29,80.2,H2), V(29,80.2,H2), 1.2, 4)

# ---- trees, water, the lazy corner ----
group('Trees')
for x,y0,h in ((-44,-46,10),(-47,-40,8.5),(45,-44,9.5),(-48,30,11),(-45,36,9),(46,28,10.5),(43,35,9),(-18,-98,9),(19,-97,8.4),(-38,84,12),(38,84,12),(-42,76,10),(42,77,10)):
    if outside(x,y0) < -1.5: cypress(V(x,y0), h)
for x,y0 in ((-25,-42),(23,-40),(-49,4),(49,2),(-13,-93),(14,-92)):
    if outside(x,y0) < -2: olive(V(x,y0), 5.4, 1.25)
basin(disc(-38,44,4.6,22), 0, .6); lilypads(V(-38,44,.33), 3.8, 9); slab(V(-44.5,44,0), 3, 5, 4.2, [sd1,m2], grs1); lion_mask(V(-42.9,44,3.0), E, .9, 2.4); barrier(V(-44.5,44), 3, 4)
with at_frame(V(-24.5,-47), 20):   # the picker who sat down for a minute
    couch(V(0,0), 0, (cl1,cl2)); person(V(.2,.1,.35), 0, .95, 'sit', (sk1,sk1), (o3,o1), b1, 'beard', 'cup'); basket(V(1.9,-.4), 'grapes', 1.1); parasol(V(-1.4,.9), 1.7, 2.8, (o3,cl1))
barrier(V(-24.5,-47), 2.2)

# ---- out in the clouds, and what the game needs to know ----
group('Far'); far_town(V(-86,72,2), 40, 11, 20, 16, 1); far_town(V(94,60,4), -45, 11, 20, 18, 2); far_town(V(-14,150,8), 0, 13, 26, 22, 3)
for x,y0,yaw in ((-76,-40,70),(80,-46,-72),(70,122,-30),(-78,122,35)): far_arches(V(x,y0,-4), yaw, 6, 26, 10)
group('Sky'); clouds(outside, -11, 7, count=170, bounds=175)
the_sun(6); the_chain(70)
for w,ps in {'road':((roadx(-96),-96,0),(roadx(-80),-80,0),(roadx(-60),-60,0),(roadx(-40),-39,0),(0,-28,H1),(0,-8,H1),(0,12,H1),(0,25,H2),(0,52,H2)), 'west':((0,-8,H1),(-20,-8,H1),(-27.6,-14,0),(-28,-34,0),(-14,-40,0),(0,-39,0)), 'east':((0,-8,H1),(20,-8,H1),(27.6,-14,0),(28,-34,0),(14,-39,0),(0,-39,0)), 'court':((0,40,H2),(-16,48,H2),(-12,68,H2),(12,71,H2),(17,54,H2),(8,40,H2))}.items():
    for x,y0,z in ps: record('way', V(x,y0,z), w)
record('spawn', V(roadx(-96),-97,.09)); record('boss', V(0,56,H2+.05)); record('sun', V(0,20,58), 6.0)
for x,y0 in ((-60,62),(60,62),(-60,-22),(60,-22)): record('chain', V(x,y0,34))
for x,y0,z in ((roadx(-80)-2,-80,0),(roadx(-74)+2,-74,0),(roadx(-64)-2,-64,0),(roadx(-56)+2,-56,0),(roadx(-47),-47,0),(-12,-38,0),(12,-38,0),(-12,-16,H1),(12,-15,H1),(-9,0,H1),(9,1,H1),(-17,-9,H1),(17,-9,H1),(0,-19,H1),(-27,-22,0),(27.6,-22,0),(-27,6,0),(27.4,8,0),(-32.7,-10,0),(32.7,-12,0),(-37,-2,0),(37.2,0,0),(0,31,H2),(-15,40,H2),(12,42,H2),(-13,64,H2),(10,70,H2),(20,58,H2),(-6,43,H2),(-40,34,0),(40,30,0)): record('spot', V(x,y0,z+.04))
