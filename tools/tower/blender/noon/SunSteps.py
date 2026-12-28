# The Sun Steps (parts 9-1 and 9-6), concept docs/mockups/tower/band9/concept-steps.jpg.
# South to north, always up: the landing in the clouds, the first flight to the feast terrace, two flights round a wall of water
# to the aqueduct terrace (the arches of the emperor's aqueduct walk straight across it), and the last flight, under the eyes
# of two lions, to the sun court where the guardian stands before the empire's gate.
H1, H2, H3 = 3.6, 8.4, 14.0
A = disc(0,-92,16.5,36); T1 = rect(-35,-66,35,-24); T2 = rect(-46,-12,46,30); T3 = disc(0,64,21.5,44)
def boxout(x, y, b): return max(b[0]-x, x-b[2], b[1]-y, y-b[3])
def outside(x, y): return min(math.hypot(x,y+92)-17, boxout(x,y,(-35,-66,35,-24)), boxout(x,y,(-46,-24,46,30)), boxout(x,y,(-14,-78,14,46)), math.hypot(x,y-70)-30)

# ---- the ground ----
group('Landing'); floor(A, 0, 2.3, seed=1); cliff(A, 0, 24); sun_mosaic(V(0,-93), 7.5)
group('Feast'); floor(T1, H1, 2.5, seed=2); cliff(T1, H1, 30, skip=()); sun_mosaic(V(0,-45,H1), 9)
group('Aqueduct'); floor(T2, H2, 2.6, seed=4); cliff(T2, H2, 34); annulus(V(0,5,H2), 7.4, 7.8, (g1,g2), 40, .04, 'Gold')
group('Court'); floor(T3, H3, 2.5, seed=5); cliff(T3, H3, 40); sun_mosaic(V(0,64,H3), 14)
for z,x0,x1,y in ((H1,-32,32,-63.6),(H2,-43,43,26.4)): inlay([V(x0,y,z),V(x1,y,z)], .3)
for s in (-1,1):   # gold lines, leading on
    inlay([V(s*4,-84,0),V(s*4,-76.4,0)], .3); inlay([V(s*4,-65,H1),V(s*4,-56,H1),V(s*12,-52,H1),V(s*12,-38,H1),V(s*20,-31,H1),V(s*20,-25,H1)], .34); inlay([V(s*18,-11,H2),V(s*18,-5,H2),V(s*10,0,H2),V(s*10,10,H2),V(s*5,15,H2),V(s*5,29,H2)], .34)
    inlay([V(s*31,-62,H1),V(s*31,-29,H1)], .3); inlay([V(s*42,-9,H2),V(s*42,26.4,H2)], .3)

# ---- the flights ----
group('Stairs')
stair(V(0,-76.2,0), V(0,-66,H1), 17, 14, carpet=4.4); [stair(V(s*21,-24,H1), V(s*21,-12,H2), 10, 18, carpet=3.0) for s in (-1,1)]; stair(V(0,30,H2), V(0,43.2,H3), 20, 21, carpet=5.0)
def rail(ps, **kw): [balustrade(a, b, **kw) for a,b in zip(ps,ps[1:])]
def arc(c, r, a0, a1, n, z): return [V(c[0]+cos(math.radians(a0+(a1-a0)*i/n))*r, c[1]+sin(math.radians(a0+(a1-a0)*i/n))*r, z) for i in range(n+1)]
group('Rails')
rail(arc((0,-92),16.1,123,417,22,0), every=5); rail([V(-9.6,-65.6,H1),V(-34.6,-65.6,H1),V(-34.6,-24.4,H1),V(-27.2,-24.4,H1)]); rail([V(9.6,-65.6,H1),V(34.6,-65.6,H1),V(34.6,-24.4,H1),V(27.2,-24.4,H1)])
rail([V(-27.2,-11.6,H2),V(-45.6,-11.6,H2),V(-45.6,29.6,H2),V(-11.2,29.6,H2)]); rail([V(27.2,-11.6,H2),V(45.6,-11.6,H2),V(45.6,29.6,H2),V(11.2,29.6,H2)]); rail([V(-14.8,-11.6,H2),V(-5.4,-11.6,H2)]); rail([V(5.4,-11.6,H2),V(14.8,-11.6,H2)])
rail(arc((0,64),21.1,-61,241,24,H3), every=6)

# ---- the landing: whoever is new here is met by two lions, and by a very long wait ----
group('Landing')
for s in (-1,1):
    lion(V(s*12.6,-78.4,0), s*-8, .82); cypress(V(s*14,-88), 7.5, pot=True); urn(V(s*13.4,-97), 1.15, stand=1.1); brazier(V(s*7.6,-79.8), 1.7); banner_at = V(s*9.9,-65.0,H1)
column(V(-9,-104.5), 6.5, .5); column(V(9,-104.5), 6.5, .5); bar(V(-10.4,-104.5,6.9), V(10.4,-104.5,6.9), 1.1, .8, [m1,m2])
with gold(): bar(V(-10.4,-104.5,6.55), V(10.4,-104.5,6.55), 1.16, .14, g1); [star_up(V(0,-104.5+s*.62,6.95), N*s, .55) for s in (-1,1)]
swag(V(-8.4,-104.5,6.2), V(0,-104.5,6.2), 1.1); swag(V(0,-104.5,6.2), V(8.4,-104.5,6.2), 1.1)
for x,y in ((-3.4,-105.6),(-1.9,-105.9),(3.2,-105.7)): amphora(V(x,y), U(.9,1.15), yaw=U(0,360)); barrier(V(x,y), .4)

# ---- the feast terrace ----
group('Feast')
with at_frame(V(0,0,H1)):
    arcade(V(-33.2,-61), V(-33.2,-29), 0, 7.2, 5, 1.2, sun=True)   # the shade it does not give: it is noon
    for i in range(5):
        y0 = -61+6.4*i; swag(V(-32.4,y0+.9,6.4), V(-32.4,y0+5.5,6.4), 1.2, out_=E)
        if i%2 == 0: creeper(V(-32.5,y0+.6,7.0), E, 3.8, 1.1)
    for y in (-55.5,-46.0,-36.2): feast(V(-26.4,y), 90, 6.4, 1.6); couch(V(-29.6,y-1.7), 90); couch(V(-29.6,y+1.9), 90)
    for y in (-60.5,-50.8,-41.0,-31.0): urn(V(-30.6,y), .95, pick([(rose1,rose2),(pink1,pink2)]), .9)
    p = disc(23.5,-45,7.2,30); basin(p); lilypads(V(23.5,-45,.27), 6.2, 15); slab(V(23.5,-45,0), 1.8, 1.8, 1.1, m2, m1); person(V(23.5,-45,1.1), -90, 1.7, 'raise', hold='cup', head='long', crown=True); barrier(V(23.5,-45), 7.4, 2, 14)
    for a in (30,150,210,330): d = D(math.radians(a)); lathe(V(23.5,-45,0)+d*5.2, [(.32,0,m2),(.28,.5,m1),(.5,.6,m1)], 8); lion_mask(V(23.5,-45,.95)+d*5.0, -d, .45, .55)
    for x,y in ((31.6,-60.4),(31.6,-30.2),(14.5,-60.8)): olive(V(x,y), 4.6, pot=True)
    for x,y in ((31.8,-52),(31.8,-38)): cypress(V(x,y), 7.8, pot=True)
    feast(V(24,-59.4), 0, 5.2, 1.5); parasol(V(19.8,-61.6), 1.9, 3.0); parasol(V(27.8,-61.6), 1.9, 3.0, (blu3,cl1))
    for s in (-1,1): lion(V(s*12.2,-28.2), 0, 1.0); brazier(V(s*8.2,-27.0), 1.8)
    # the wall of water between the flights
    basin(rect(-7.6,-23.4,7.6,-19.4), 0, .7, .22)
group('Cascade')
wall(V(-15.2,-14.2,H1-1), V(15.2,-14.2,H1-1), H2-H1+1.0, 1.2, base=False); face(m1, V(-15.2,-14,H2), V(15.2,-14,H2), V(15.2,-11.9,H2), V(-15.2,-11.9,H2))
for s in (-1,1):
    face(m2, V(s*15.2,-24,H1), V(s*15.2,-12,H1), V(s*15.2,-12,H2), V(s*15.2,-24,H1+.4)); slab(V(s*11.6,-17.4,H1), 6.6, 5.6, 1.5, m2, m1); [bush(V(s*(9.4+1.5*i),-17.0-.9*(i%2),H1+1.55), .85, pick([(rose1,rose2),(pink1,pink2),(wh,cl1)]), 13) for i in range(4)]; cypress(V(s*13.2,-15.9,H1+1.4), 5.5, block=False)
    lion_mask(V(s*8.9,-14.9,H1+3.2), -N, .9, 2.6)
bar(V(-6.4,-14.9,H2+.1), V(6.4,-14.9,H2+.1), 1.9, .5, m1); wet(rect(-5.0,-15.6,5.0,-11.0), H2+.38, (w1,w2), 1.6); waterfall(V(-4.6,-15.8,H2+.4), V(4.6,-15.8,H2+.4), H2-H1-.1, -N, 1.7)
for a,b in ((V(-5.3,-15.6),V(-5.3,-10.8)),(V(5.3,-15.6),V(5.3,-10.8)),(V(-5.3,-10.8),V(5.3,-10.8))): bar(a+Z*(H2+.3), b+Z*(H2+.3), .5, .6, m1); fence(a+Z*H2, b+Z*H2, .5, 2)
fence(V(-15,-13.6,H1), V(15,-13.6,H1), 1.6, 5); fence(V(-15,-23.6,H1), V(-7,-23.6,H1), .4, 2); fence(V(7,-23.6,H1), V(15,-23.6,H1), .4, 2)

# ---- the aqueduct ----
group('Arches')
aq = V(0,12,H2)
arcade(V(-42,12,H2), V(42,12,H2), 0, 14.5, 6, 2.6, .28, sun=True) if False else None
with at_frame(aq):
    arcade(V(-45.5,0), V(45.5,0), 0, 13.6, 7, 2.6, .27, sun=True); arcade(V(-45.5,0,14.1), V(45.5,0,14.1), 14.1, 19.2, 21, 1.7, .3, block=False) if False else None
    for s in (-1,1): bar(V(-46,s*1.35,14.9), V(46,s*1.35,14.9), .45, .9, m1)
    with of_kind('Water'): paving(rect(-46,-1.1,46,1.1), 14.9, 2.0, (w1,w2,w1), .2)
    for s in (-1,1): arcade(V(s*46,0) if s > 0 else V(-150,0), V(150,0) if s > 0 else V(-46,0), -26, 13.6, 8, 2.6, .30, block=False, k='Far'); bar(V(s*46,0,14.4), V(s*150,0,14.4), 3.0, .9, m1, 'Far')
    for x in (-32.5,32.5):   # where it leaks, on purpose
        bar(V(x-1.7,-2.0,14.4), V(x+1.7,-2.0,14.4), 1.2, .4, m1); waterfall(V(x-1.4,-2.6,14.7), V(x+1.4,-2.6,14.7), 14.2, -N, 1.0); basin(rect(x-3.2,-7.2,x+3.2,-1.6), 0, .6, .24); lilypads(V(x,-5.6,.38), 1.5, 4)
    for i in range(8): x = -45.5+13*i; s = 1; [banner(V(x,q*1.55,8.0), 1.7, 4.6, 0 if q < 0 else 180) for q in (-1,1) if 0 < i < 7]; creeper(V(x+1.0,-1.5,13.2), -N, U(3,5.5), 1.5) if i%2 else None
group('Aqueduct')
with at_frame(V(0,0,H2)):
    slab(V(0,5,0), 4.2, 4.2, .5, m2, m1); slab(V(0,5,.5), 3.2, 3.2, 1.7, [m1,m2,m1,m2], m1)
    with gold(): slab(V(0,5,1.95), 3.3, 3.3, .22, g1, g1); star_up(V(0,3.38,1.15), -N, .42)
    person(V(0,5,2.2), 0, 2.7, 'point', (m2,m1,m1,m6), (r1,r2), None, 'short', crown=True); barrier(V(0,5), 2.4, 4)
    for s in (-1,1):
        gazebo(V(s*37.5,-4.5), 3.3, 4.6); couch(V(s*37.5,-4.5,.65), s*50, (blu1,blu2)); barrier(V(s*37.5,-4.5), 1.6, 2)
        for x,y in ((s*26,24),(s*14.5,24.5)): cypress(V(x,y), 8.6, pot=True)
        for x,y in ((s*20,25.4),(s*32,25.4),(s*12.6,2),(s*9.2,-8.6)): urn(V(x,y), 1.0, pick([(rose1,rose2),(pink1,pink2)]), 1.0)
        olive(V(s*41.4,20.5), 5.0, 1.1, pot=True, fruit=s > 0); feast(V(s*33.5,20.6), 0, 5.0, 1.5); brazier(V(s*12.8,28), 1.8)
    crate(V(-44,6), 12); crate(V(-43.9,7.5), -20, .9); amphora(V(-43.6,3.9), 1.1); [barrier(V(-44,y), .7) for y in (4,6,7.5)]   # what the hares deliver
    basket(V(43.8,4.4), 'oranges', 1.1); basket(V(43.6,5.8), 'grapes', 1.1); [barrier(V(43.7,y), .6) for y in (4.4,5.8)]

# ---- the sun court ----
group('Court')
with at_frame(V(0,0,H3)):
    for s in (-1,1): lion(V(s*13.4,46.6), s*-6, 1.15)
    for a in (22,50,130,158,-22,202):
        d = D(math.radians(a)); p = V(0,64)+d*18.4; column(p, 9.4, .72); banner(p+V(0,0,8.2)-d*.95, 1.6, 4.4, a+90 if False else a-90); brazier(V(0,64)+D(math.radians(a+(9 if a < 90 else -9)))*18.2, 1.7)
    for a0,a1 in ((22,50),(130,158)):
        n = 5; q = [V(0,64)+D(math.radians(a0+(a1-a0)*i/n))*18.4+Z*9.8 for i in range(n+1)]; [bar(u, v, 1.3, .9, [m1,m2]) for u,v in zip(q,q[1:])]; [bar(u-Z*.5, v-Z*.5, 1.4, .14, g1, 'Gold') for u,v in zip(q,q[1:])]; swag(q[1]-Z*.4-D(math.radians(a0))*.8, q[-2]-Z*.4-D(math.radians(a1))*.8, 1.3)
    for a in (4,68,112,176): d = D(math.radians(a)); (cypress if a in (4,176) else urn)(V(0,64)+d*18.6, 8.5 if a in (4,176) else 1.2, **({'pot':True} if a in (4,176) else {'stand':1.2}))
group('Gate')   # the empire's front door; it is open, and nobody is in
slab(V(0,92,H3-14), 30, 16, 14, [m2,m3,m2,m3], m1); temple(V(0,86.4,H3-.02), 0, 22, 12, 9.5, 8, 1, deep=1, block=False); fence(V(-16,86,H3), V(16,86,H3), 1, 4)
for s in (-1,1): slab(V(s*19,93,H3-14), 9, 12, 14+4, [m2,m3,m1,m3], m1); gazebo(V(s*19,93,H3+4), 3.0, 4.2, block=False); wall(V(s*15 if s > 0 else -23.6,87.0,H3), V(23.6 if s > 0 else -15,87.0,H3), 4, 1.0, block=False); banner(V(s*19,86.3,H3+3.8), 1.7, 3.6)

# ---- out in the clouds ----
group('Far')
far_town(V(-78,96,6), 25, 11, 20, 16, 1); far_town(V(82,104,10), -25, 12, 22, 20, 2); far_town(V(0,150,14), 0, 13, 26, 24, 3); far_town(V(-104,-40,-4), 80, 8, 15, 12, 4); far_town(V(106,-54,-2), -80, 8, 15, 12, 5)
for x,y,yaw in ((-70,-104,35),(72,-106,-35)): far_arches(V(x,y,-4), yaw, 6, 24, 10)
group('Sky'); clouds(outside, -8, 7, count=170, bounds=175)

# ---- what the game needs to know ----
for w,ps in {'west':((-6,-60,H1),(-21,-52,H1),(-21,-30,H1),(-21,-24.6,H1),(-21,-11,H2),(-14,0,H2),(-8,22,H2),(0,28,H2)), 'east':((6,-60,H1),(12,-48,H1),(16,-33,H1),(21,-24.6,H1),(21,-11,H2),(14,0,H2),(8,22,H2),(0,28,H2)), 'stairs':((0,-80,0),(0,-64,H1),(0,-52,H1),(0,-33,H1)), 'last':((0,27,H2),(0,46,H3),(0,64,H3),(0,78,H3))}.items():
    for x,y,z in ps: record('way', V(x,y,z), w)
record('spawn', V(0,-99,.03)); record('boss', V(0,66,H3+.05)); record('sun', V(0,18,64), 6.0)
for x,y,z in ((-60,60,40),(60,60,40),(-60,-30,34),(60,-30,34)): record('chain', V(x,y,z))
for x,y,z in ((-7,-86,0),(7,-87,0),(-20,-60,H1),(-10,-57,H1),(9,-58,H1),(-20,-48,H1),(-8,-47,H1),(8,-44,H1),(13,-55,H1),(-18,-38,H1),(-10,-36,H1),(5,-34,H1),(14,-36,H1),(-19,-28,H1),(20,-28,H1),(-30,-6,H2),(-18,-4,H2),(18,-5,H2),(29,-7,H2),(-10,8,H2),(10,8,H2),(-24,18,H2),(24,18,H2),(-7,19,H2),(7,20,H2),(-20,22,H2),(19,22,H2),(-9,55,H3),(9,56,H3),(-13,70,H3),(13,70,H3)): record('spot', V(x,y,z+.03))
the_sun(6); the_chain(76)
