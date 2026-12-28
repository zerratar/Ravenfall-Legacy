# The Colosseum (part 9-10), concept docs/mockups/tower/band9/concept-colosseum.jpg.
# The emperor's own games. In through the tunnel in the south, over the bridge, onto a round floor of sand and marble with
# six pillars on it: their shade is what one runs for when he pulls the sun down. Statues fill the stands. They clap, he says.
H0 = 0.0; R = 27.0
def outside(x, y): return min(math.hypot(x,y)-60, max(abs(x)-9, -108-y, y+50))
def pt(a, r, z=0.0): return V(cos(math.radians(a))*r, sin(math.radians(a))*r, z)
# ---- the ring ----
group('Ring'); ringp = disc(0,0,R,56); floor(ringp, 0, 2.4, [sd4,pv3,sd1,pv1,sd4,pv5], seed=91); cliff(ringp, 0, 3.2, arches=False); sun_mosaic(V(0,0), 12.5)
annulus(V(0,0), 19.4, 19.7, (g1,g2), 64, .04, 'Gold'); annulus(V(0,0), 25.2, 25.9, (g1,g2), 72, .04, 'Gold'); annulus(V(0,0), 22.6, 25.2, (sd4,pv3), 72, .025)
for i in range(90): a = i*tau/90; [leaf_flat(D(a)*23.9, a+pi/2+s*.75, 1.1, pick([g1,g2,g1]), .05) for s in (-1,1)]
# ---- six pillars, for whoever knows what is good for them ----
group('Pillars')
for i in range(6):
    a = 30+60*i; p = pt(a, 16.2)
    slab(p, 3.2, 3.2, .5, m2, m1); slab(p+Z*.5, 2.5, 2.5, .5, m1, m1)
    if i%2 == 0:   # an obelisk
        lathe(p+Z*1.0, [(1.45,0,m1),(1.05,7.6,(m1,m2)),(.02,9.4,g1)], 4, turn=pi/4, cap=False); lathe(p+Z*8.62, [(1.09,0,g1),(.02,1.86,(g1,g3))], 4, 'Gold', turn=pi/4, cap=False); [lathe(p+Z*z, [(1.5-.053*z,0,g1),(1.49-.053*z,.22,(g1,g2))], 4, 'Gold', turn=pi/4, cap=False) for z in (1.3,4.5)]
    else: column(p+Z*1.0, 7.4, .95, block=False); star_up(p+V(0,-.0,9.0), -N, .8); blob(p+Z*9.2, V(.75,.75,.75), [g2,g1,g3], 16, 'Gold')
    barrier(p, 1.9, 5); record('shade', pt(a, 16.2+3.6))
# ---- the moat, and the lions that fill it ----
group('Moat')
for i in range(72): a, b = [math.radians(5*j) for j in (i,i+1)]; q = [D(a)*R,D(a)*33.2,D(b)*33.2,D(b)*R]; face([w1,w1,w2,w3][(i*7)%4], *[v-Z*1.5 for v in q], k='Water')
for i in range(56): a0, a1 = [360*j/56 for j in (i,i+1)]; m = (a0+a1)/2; (balustrade(pt(a0,R-.4), pt(a1,R-.4), posts=i%2 == 0, step=.7) if not(262 < m < 278) else None)
W = 5.2   # the wall behind it
def ringwall(r, z0, z1, c, n=72, k=None):
    for i in range(n): a, b = D(tau*i/n)*r, D(tau*(i+1)/n)*r; face(c[(i*5)%len(c)], b+Z*z0, a+Z*z0, a+Z*z1, b+Z*z1, k=k)
ringwall(33.2, -3.2, W, marble); [annulus(V(0,0,W), 32.8, 34.6, (m1,m2), 72, 0)]; ringwall(32.8, W-.4, W, [m1,m2]); ringwall(33.05, W-.95, W-.7, [g1,g2], k='Gold')
for i in range(12):
    a = 15+30*i
    if a in (255,285): continue
    d = pt(a,1); lion_mask(d*33.0+Z*2.6, -d, 1.0, 3.4)
for i in range(24):
    a = 7.5+15*i
    if 250 < a < 290: continue
    d = pt(a,1); banner(d*32.75+Z*(W-.9), 1.9, 3.4, math.degrees(math.atan2(-d.x,d.y)))
# ---- the stands: six rows of the emperor's most faithful ----
group('Stands')
def in_box(a, w=13): return abs((a-90+180)%360-180) < w
def in_gate(a): return abs((a-270+180)%360-180) < 9
for k in range(6):
    r0, z = 34.6+2.7*k, W-.9+1.05*k
    for i in range(60):
        a0, a1 = 6*i, 6*(i+1); m = a0+3
        if in_box(m) or in_gate(m) and k < 3: continue
        aisle = i%5 == 0; p = [pt(a0,r0),pt(a0,r0+2.7),pt(a1,r0+2.7),pt(a1,r0)]; cc = m3 if aisle else (m1,m2)[(i+k)%2]; face(cc, *[q+Z*z for q in p]); face(m4 if aisle else m3, p[3]+Z*(z-1.05), p[0]+Z*(z-1.05), p[0]+Z*z, p[3]+Z*z)
rnd = random.Random(10)
for k in range(6):
    group('Crowd%d'%(k//2)); r0, z = 34.6+2.7*k+1.5, W-.9+1.05*k; n = int(tau*r0/2.3)
    for i in range(n):
        a = 360*i/n
        if in_box(a, 15) or in_gate(a) and k < 3 or int(a/6)%5 == 0 or rnd.random() < .30: continue
        d = pt(a,1); robe = rnd.choice([None,None,None,(cl1,cl2),(r1,r2),(teal1,teal2)]); person(d*r0+Z*z, math.degrees(math.atan2(-d.x,d.y)), 1.1, rnd.choice(['sit','sit','sit','raise']), (m3,m2,m2,m1), robe, None, 'short', seat=.42, detail=0, seed=i*7+k)
# ---- the top: an arcade, awnings over the last rows, the pillars that hold the chains ----
group('Top'); rt = 34.6+2.7*6+.6; zt = W-.9+1.05*5
for i in range(36):
    a0, a1 = 10*i, 10*(i+1); a, b = pt(a0,rt), pt(a1,rt); m = a0+5
    if in_box(m, 12): continue
    arcade(b+Z*zt, a+Z*zt, zt, zt+7.6, 1, 1.3, .30, block=False, sun=i%3 == 0)
for i in range(18):
    a0, a1 = 20*i+1, 20*i+19; m = a0+9
    if in_box(m, 16) or i%2: continue
    n = 8; ph = U(0,tau)
    for j in range(n):
        u0, u1 = [a0+(a1-a0)*q/n for q in (j,j+1)]; f = [pt(u0,rt-.6,zt+6.6), pt(u0,rt-9.5,zt+4.6), pt(u1,rt-9.5,zt+4.6), pt(u1,rt-.6,zt+6.6)]; cc = (r1,cl1)[j%2]; sw = [(0,ph),(.12,ph+j),(.12,ph+j+1),(0,ph)]; face(cc, *f, k='Sway', sway=sw); face(cc, *f[::-1], k='Sway', sway=sw[::-1])
    for u in (a0,a1): tube(pt(u,rt-9.5,zt-6.6), pt(u,rt-9.5,zt+4.7), .10, .10, b2, 6)
group('Masts')
for i in range(8):
    a = 22.5+45*i; d = pt(a,1); p = d*(rt+4.6); pillar(p-Z*26, 4.4, 26+zt+19, block=False, bands=(.5,.7,.97)); pillar_top = p+Z*(zt+19); banner(p-d*2.6+Z*(zt+16.5), 3.2, 9.0, math.degrees(math.atan2(-d.x,d.y)))
    if i%2 == 0 or True: lathe(pillar_top-Z*0, [(1.6,0,g1),(2.0,.8,(g1,g2)),(.6,1.6,g1),(.9,2.6,g3),(.05,4.2,g3)], 8, 'Gold')
    if i%2 == 0: record('chain', p-d*1.0+Z*(zt+17.5))
    q = pt(a+45,1)*(rt+4.6); arcade(q+Z*zt, p+Z*zt, zt+4, zt+17.4, 3, 1.8, .2, block=False) if False else None
ringwall(rt+2.2, -30, zt, [m3,m2,m4,m3], 48) if False else None
for i in range(72): a, b = D(tau*i/72)*(rt+2.4), D(tau*(i+1)/72)*(rt+2.4); face([m2,m3,m2,m4][(i*5)%4], a-Z*30, b-Z*30, b+Z*zt, a+Z*zt); face((m1,m2)[i%2], a*(rt/(rt+2.4))+Z*zt, a+Z*zt, b+Z*zt, b*(rt/(rt+2.4))+Z*zt)
for z in (-4,2.4): 
    for i in range(24): a = 15*i; d = pt(a,1); e = V(-d.y,d.x); q = d*(rt+2.55)+Z*(z-4.4); face(m5, *[q+e*(cos(b)*2.1)*1+Z*(1.0+max(0,sin(b))*2.1+0) for b in [pi*j/8 for j in range(9)]], q-e*2.1-Z*1.6, q+e*2.1-Z*1.6)
# ---- the emperor's box ----
group('Box'); zb = W+1.2
slab(V(0,41,-3), 17, 15, zb+3, [m2,m1,m2,m3], pv3); stair(V(0,45,zb), V(0,47.6,zb+1.0), 7, 4, rails=False, sides=False, carpet=3.0, walk_=False); slab(V(0,49.4,zb), 8, 3.8, 1.0, m2, m1)
[balustrade(V(a,33.9,zb), V(b,33.9,zb), block=False, gild=True) for a,b in ((-8.2,0),(0,8.2))]
for s in (-1,1): [column(V(s*7.4,y,zb), 7.6, .55, block=False) for y in (35.4,42,48.6)]; bar(V(s*7.4,34.6,zb+7.9), V(s*7.4,49.6,zb+7.9), 1.1, .8, [m1,m2]); lion(V(s*5.0,37.2,zb), 0, .62, plinth=1.0, block=False); brazier(V(s*3.6,48.6,zb+1.0), 1.5, block=False)
awning(V(0,49.8,zb+9.6), 16.4, 15.6, (r1,g1), 0, 1.4); bar(V(-8.4,34.6,zb+7.9), V(8.4,34.6,zb+7.9), 1.0, .8, [m1,m2]); bar(V(-8.4,34.5,zb+7.45), V(8.4,34.5,zb+7.45), 1.0, .14, g1, 'Gold'); [swag(V(x,34.0,zb+7.4), V(x+5.0,34.0,zb+7.4), 1.5) for x in (-7.5,-2.5,2.5)]
with at_frame(V(0,49.6,zb+1.0), 0):   # the throne: a sun for a back
    with gold(): box(V(0,0,0), 2.4, 1.8, .9, [g1,g2]); bar(V(0,.8,.9), V(0,.8,4.0), 2.2, .3, [g1,g2], up=N); [bar(V(s*1.1,-.6,1.5), V(s*1.1,.7,1.5), .3, .3, g3) for s in (-1,1)]; star_up(V(0,.6,4.6), -N, 1.7, rays=12)
    with live(): blob(V(0,-.1,1.0), V(.95,.7,.22), [r2,r1,r3], 14)
    feast(V(4.6,-1.4,-1.0), 90, 3.0, 1.2, stools=False, block=False)
for s in (-1,1): banner(V(s*5.4,33.3,zb-.4), 2.4, 5.2)
# ---- the way in: a tunnel, a bridge over the moat, and a sign that says which way out is ----
group('Tunnel'); w = 4.6
floor(rect(-w,-104,w,-30), 0, 1.9, seed=95); floor(rect(-w,-31,w,-26), .0, 1.6, seed=96)
cliff(rect(-w,-104,w,-52), 0, 24); L0 = rect(-11,-108,11,-88); floor(disc(0,-98,10.6,26), .02, 2.0, seed=97); cliff(disc(0,-98,10.6,26), 0, 24, arches=False); sun_mosaic(V(0,-98,.02), 5.0)
rail_ = [pt(a,1) for a in range(0,1)]
for a0 in range(104,436,14): 
    a1 = min(a0+14,436); [balustrade(V(0,-98)+pt(a0,10.2), V(0,-98)+pt(a1,10.2), every=9)] if a1 > a0 else None
for s in (-1,1):
    balustrade(V(s*4.3,-87.6), V(s*4.3,-56), every=6); balustrade(V(s*4.3,-33.0), V(s*4.3,-27.2), every=6); wall(V(s*5.2,-55.5), V(s*5.2,-33.4), 7.0, 1.4, block=True, caps=False)
    for y in (-52,-46,-40): brazier(V(s*3.6,y), 1.7, .8, 10, 5, block=True)
face(m2, V(-5.9,-55.4,7.0), V(5.9,-55.4,7.0), V(5.9,-33.4,7.0), V(-5.9,-33.4,7.0))
with at_frame(V(0,-55.8), 0):
    for s in (-1,1): column(V(s*5.4,-.6), 7.4, .6); lion(V(s*8.0,-4.0), 0, .1, plinth=0) if False else None
    pediment(V(0,-1.2,7.4), 14, 3.2, sun=True); banner(V(-7.6,-.5,6.4), 1.8, 4.6); banner(V(7.6,-.5,6.4), 1.8, 4.6)
for i in range(5): arch_ring(V(0,-37-4*i,4.4), E, 4.2, .5, .5, n=8)
bar(V(-4.2,-25.6,0)+V(0,0,.0), V(-4.2,-25.6,2.6), .16, .16, b1, up=N); box(V(-4.2,-25.7,1.7), 1.7, .1, .8, scr1); bar(V(-4.75,-25.8,2.1), V(-3.7,-25.8,2.1), .03, .1, r2, 'Live'); barrier(V(-4.2,-25.6), .5)
# ---- out in the clouds ----
group('Far'); far_town(V(-104,70,0), 50, 12, 24, 20, 1); far_town(V(106,66,2), -50, 12, 24, 22, 2); far_town(V(0,136,8), 0, 13, 28, 26, 3)
for x,y,yaw in ((-74,-74,45),(76,-76,-45)): far_arches(V(x,y,-4), yaw, 7, 30, 10)
group('Sky'); clouds(outside, -10, 6, count=170, bounds=180)
the_sun(7.5); the_chain(62)
record('spawn', V(0,-101,.06)); record('boss', V(0,3,.06)); record('sun', V(0,0,52), 7.5)
for w_,ps in {'in':((0,-98),(0,-80),(0,-58),(0,-44),(0,-30),(0,-22),(0,-8)), 'round':((0,-21.5),(11,-18.6),(21.5,0),(11,18.6),(0,21.5),(-11,18.6),(-21.5,0),(-11,-18.6),(0,-21.5)), 'across':((-12,0),(0,8),(12,0),(0,-8),(-12,0))}.items():
    for x,y in ps: record('way', V(x,y,.03), w_)
for i in range(24): a = 15*i+7; r = (9.5,21.5,12.8)[i%3]; record('spot', pt(a,r,.06))
for y in (-90,-78,-68,-47,-37): record('spot', V(pick([-1.8,1.8]),y,.06))
