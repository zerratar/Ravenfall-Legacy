# The Kelp Forest (parts 8-2 and 8-7), concept docs/mockups/tower/band8/concept-kelp.jpg.
# South to north: a glade, a fork round a grove of kelp as tall as houses (west under arches of rock, east past the bow of a
# small ship), a wide glade with a pearl clam as big as a cottage, a garden of vents that bubble, and the bowl where Old
# Pinchy lives: the whelk behind the ring is home, with a mat, a mailbox and a sign that says which way crabs go.
lands = [((0,-90),(0,-84),17), ((-4,-80),(-30,-56),11), ((4,-80),(32,-58),11), ((-34,-52),(-40,-22),11.5), ((-40,-30),(-41,-24),14), ((36,-54),(41,-22),12.5), ((42,-40),(43,-32),17),
         ((-38,-18),(-20,4),10.5), ((38,-18),(20,4),11), ((-8,14),(9,14),20), ((0,30),(0,46),13), ((0,70),(0,72),27)]
def land(x, y): return max(r-seg(x,y,a,b) for a,b,r in lands)+.9*sin(x*.31+y*.17)+.7*sin(y*.41-x*.13)
def inside(x, y): return land(x,y)
level = [(0,71,17,-.6), (0,-90,8,.2), (14,24,9,.2), (43,-36,9,.3), (-40,-27,8,.2)]
def height(x, y):
    h = .55*sin(x*.065+2)*cos(y*.057)+.32*sin(x*.13-y*.092)+.22*sin(x*.21+y*.19)
    for a,b,r,z in level: h += (z-h)*(1-smooth(r*.55, r, math.hypot(x-a,y-b)))
    o = -land(x,y)
    if o > 0: h += 11*smooth(3,60,o)+1.6*smooth(0,9,o)+1.4*smooth(6,30,o)*sin(x*.12+y*.05)*sin(y*.11-x*.03)
    return h
def on(x, y, up=0): return V(x, y, height(x,y)+up)
def silt(x, y): l = land(x,y); return max(.62*smooth(1.5,-9,l), .85*smooth(-9,-40,l))
seabed(height, inside, silt=silt)

# ---- the bow of a small ship, run into the reef; her lantern still hangs from it ----
sx, sy = 55, -40
def wreck(x, y, r=0): return seg(x,y,(sx+5,sy-4),(sx+17,sy-8)) < 9+r
lost = Hull(40, 11.5, 8.6, keel=-2.2, strakes=16, seed=17)
group('Little_ship')
with at_frame(on(sx+16,sy-7,-.2), 72, 9, -9):
    j = lambda t,u,side: t > .42+.10*u+.022*sin(u*21+side)
    lost.skin(.36,1, whole=j, stripe=(.78,teal), ports=[(t,.66) for t in (.60,.70,.80)], miss=.03, seglen=5); lost.ribs(.38,.96, step=2.4, w=.4, top=lambda t,side: 1.0); lost.deck(.52,.95, ragged=.03); lost.rails(.53,.985)
    b = lost.p(1,1,1); path_tube([V(0,b.y-4,b.z-.4),V(0,b.y+3,b.z+1.5),V(0,b.y+8.5,b.z+3.3)], [.5,.42,.22], [w1,w2,w4], 8)
    mast(V(0,2,2), V(-2.6,1,17), .55, yaw=80, yards=((.62,6.5,5),(.86,4,2.6))); q = V(0,b.y+6.2,b.z+2.5); chain([q,q-Z*2.2], .55); lantern(q-Z*4.0, 1.5, True, True, 15, 7)
    solid_hull(lost, .40, 1, 9)
    for t in (.6,.75,.88):
        for side in (-1,1): q = lost.p(t,.45,side); barnacles(q+E*side*.2, (E*side+Z*.2).normalized(), 9, 1.2, 1.5)
take(sx+3,sy-3,8); take(sx+12,sy-6,9)

# ---- the clam and its pearl, on the glade's east side ----
group('Clam'); pearl_clam(on(20,25,-.35), 142-180, 2.0); take(20,25,8.6)

# ---- arches over the western way ----
group('Arches'); arch(on(-36.5,-46,-.3), 8, 10.6, 9.4, 2.3); arch(on(-40.5,-9,-.3), -36, 11.2, 10.2, 2.5)
for x,y in ((-47,-47),(-26,-44.5),(-50,-2),(-31.5,-15.5)): take(x,y,4.5)

# ---- vents, in twos and threes between the glade and the bowl ----
group('Vents')
vents = [(-7.5,33,1.35),(-9.4,35.6,.95),(8.8,38,1.3),(6.6,46,1.0),(-8.2,46.5,1.2),(-20,18,1.3),(-22.5,15.6,.9),(-3,3,1.1),(-1,1.2,.75),(27,1,1.2),(-45,-27,1.2),(-47,-24.5,.9),(14,-80,1.0),(-13,-94,1.1),(22,82,1.3),(-23,78,1.2),(-21,81,.85)]
for x,y,s in vents: vent(on(x,y), s); take(x,y,1.6*s)

# ---- Old Pinchy's ----
group('Whelk')
whelk(on(-3,101,-.9), -6, 5.2); barrier(V(-3,104,0), 9.5, 8, 10); barrier(V(7,105,0), 7, 8, 10); take(0,101,12)
for a in range(9): q = D(pi+a*pi/8)*4.6; rock(on(-7.5+q.x,94.8+q.y*.35), U(.6,.9), .8, False, False)   # a front garden
with at_frame(on(-7.2,90.6,.06), 4):   # the mat
    box(V(0,0,0), 3.6, 1.9, .10, orange)
    for x in (-1.5,1.5): box(V(x,0,.02), .22, 1.92, .10, barn)
    for i in range(8): bar(V(-1.75+.5*i,-1.15,.05), V(-1.75+.5*i,-.95,.05), .18, .06, barn)
def sign(p, yaw, boards, h=3.0):
    with at_frame(p, yaw, U(-3,3), U(-4,4)):
        bar(V(0,0,-1), V(0,0,h), .3, .3, w4, up=N); barrier(V(0,0,0), .35, 3, 6)
        for z,sgn,c in boards:   # a board with a point on one end
            q = [V(-1.3*sgn,-.2,z-.3),V(1.1*sgn,-.2,z-.3),V(1.7*sgn,-.2,z),V(1.1*sgn,-.2,z+.3),V(-1.3*sgn,-.2,z+.3)]; b = [v+N*.14 for v in q]; join(q, b, w5); face(c, *q); face(c, *b)
            for x in (-.7,-.1,.5): bar(V(x*sgn-.18,-.23,z), V(x*sgn+.18,-.23,z+U(-.04,.04)), .03, .10, barn)
sign(on(11.5,52,0), 10, ((2.6,1,w6),(1.8,-1,w3)), 3.2); take(11.5,52,1)   # both ways are the right way, if one walks sideways
with at_frame(on(-1.2,90.2), -12):   # the mailbox
    bar(V(0,0,-1), V(0,0,1.7), .24, .24, w4, up=N); box(V(0,0,1.65), .8, 1.3, .55, red); tube(V(0,-.65,2.2), V(0,.65,2.2), .4, .4, red, 10); face(redd, *ring(V(0,-.67,2.2),E,Z,.4,10)); bar(V(.45,.2,2.1), V(.45,.2,2.85), .08, .08, gold, up=N); box(V(.45,.02,2.7), .08, .4, .25, gold); barrier(V(0,0,0), .6, 2)
for i in range(26):   # his tracks: two rows of dots that go straight across the bowl, sideways
    x = -24+i*1.9; y = 74+1.6*sin(x*.16)
    if land(x,y) > 1:
        for o in (-1.5,-.9,.9,1.5): blob(on(x+U(-.1,.1),y+o,-.02), V(.24,.16,.05), sandd, 8)

# ---- the kelp: the grove in the middle, stands along the ways, a wall of it round the bowl ----
def blocked(x, y, r): return land(x,y) > r*.4-1 or wreck(x,y,r) or math.hypot(x-20,y-25) < 7+r or (abs(x) < 17+r and 92 < y < 118)
grove = 0
def stand(x, y, h, s=1.0, stems=4, foot=True):
    group('Kelp_%s%s'%('S' if y < -40 else 'M' if y < 24 else 'N', 'W' if x < 0 else 'E')); giant_kelp(on(x,y), h, s, stems)
    if foot: barrier(on(x,y), 1.2*s+.4, 3, 7)
for x,y,R,h in ((-2,-58,6.0,4.6),(6,-46,6.4,6.4),(-9,-44,6.2,5.2),(2,-33,7,7.6),(-12,-28,6,4.8),(14,-29,6,4.4),(-3,-18,6.2,5.6),(10,-15,5.4,4.0),(-14,-13,5,3.6),(1,-7,4.6,3.0),(15,-44,5,3.4),(-17,-37,4.8,3.4)):
    ledges(x, y, R, h, lambda a,b,r: land(a,b) > 1.5, True, 'Grove', (coral,pipes,table,brain,lambda p,s,c=None: fan(p,s*1.6,U(-30,30))))
for i in range(4000):
    x, y = U(-22,24), U(-66,2)
    if land(x,y) > -1.6 or grove > 40 or any(math.hypot(x-a,y-b) < 4.4 for a,b,_ in taken[-grove:] if grove): continue
    stand(x, y, U(17,30), U(.95,1.35), pick([3,4]), False); take(x,y,.1); grove += 1
def more(x, y, R, h, front):
    if front and random.random() < .62: q = D(U(0,tau))*R*.5; group('Fans'); fan(on(x+q.x,y+q.y,h*.5), U(1.6,2.9), U(-40,40))
    n = (1 if random.random() < .5 else 0) if front else pick([1,2,2,3])
    for i in range(n):
        q = D(U(0,tau))*R*U(.6,1.1); a, b = x+q.x, y+q.y
        if land(a,b) < -3.4 and not wreck(a,b,2) and not (abs(a) < 15 and 90 < b < 112): stand(a, b, U(13,24) if front else U(18,34), U(.9,1.4), pick([3,4]), False)
reef_edge(blocked, extra=more)
for i in range(22):   # behind the whelk and round the bowl
    a = math.radians(-28+i*11); x, y = cos(a)*U(31,36), 72+sin(a)*U(33,39)
    if land(x,y) < -3.2 and not (abs(x) < 15 and y > 88 and y < 113): stand(x, y, U(20,33), U(1.1,1.5), 4, False)
for x,y,h in ((-15,31,21),(17,40,20),(-24,57,18),(24,60,19),(-26,-68,17),(25,-70,19),(-14,-96,16)):   # some in the open, to walk round
    stand(x, y, h, 1.0, 3); take(x,y,1.8)
    for k_ in range(3): a = U(0,tau); rock(on(x+cos(a)*1.5,y+sin(a)*1.5), U(.8,1.2), .7, False, True)

# ---- fans and great brain corals where one passes close by ----
group('Garden')
for x,y,s in ((13,-94,3.4),(-15.5,-71,2.4),(29.5,-38,3.0),(-30,-34,2.6),(-27,10,3.2),(29,15,2.4),(-13.5,42,2.6),(23.5,53,2.9),(-19,92,2.8),(26,87,2.3)): great_brain(on(x,y,-.35), s); take(x,y,s*1.15)
for x,y,s,w in ((-13.5,-78,3.4,20),(16,-71.5,3.0,-25),(-27,-59,2.8,30),(27,-49,3.2,-15),(-49,-34,3.4,70),(-29,-14,2.8,-40),(31,-10,3.2,25),(-28.5,24,3.4,40),(12,31.5,2.6,-20),(28.5,29,3.6,-50),(-15.5,50,3.0,30),(14.6,57,2.8,-30),(-27,70,3.4,60),(27.5,76,3.2,-60)):
    p = on(x,y); rock(p, 1.7, .8); fan(p+Z*.75, s, w); pick([coral,pipes])(p+D(U(0,tau))*1.9, U(.9,1.3)); take(x,y,2)
for x,y,r in ((-6,-68,160),(9,-67,200),(-24,-52,120),(28,-62,30),(-33,-34,90),(33,-22,-80),(-22,-3,140),(24,-8,-150),(-10,24,20),(-2,26,170),(9.5,46,-100),(-10,54,80),(-18,60,40),(20,68,-70)): lamp_post(on(x,y), r); take(x,y,1.2)
group('Corners')
clam(on(-52,-31), -60, 1.2); take(-52,-31,4); chest(on(49.5,-27), 200, 1.3); take(49.5,-27,1.7); chest(on(-26,20), 100, 1.1, False); take(-26,20,1.5)
for x,y,r,l in ((45,-46,30,False),(46.6,-44.6,80,True),(38,-44,10,False),(-10,-101,50,True),(49,-31,120,True)): barrel(on(x,y,.45 if l else -.08), r, l); take(x,y,1)
for x,y,r in ((47.5,-48,25),(51,-30,70),(9,-101,15)): crate(on(x,y,-.1), r, U(1.1,1.5), U(-7,7)); take(x,y,1.2)
for x,y,s in ((-3,-73,1.4),(37,-50,1.5),(-38,-55,1.6),(-36,-20,1.3),(4,6,1.5),(-9,17,1.4),(2,41,1.2),(-20,66,1.7),(19,84,1.6)):
    group('Seabed'); rock(on(x,y), s, .75); take(x,y,s*1.6)
    for _ in range(4): a = U(0,tau); pick([coral,pipes,tuft,coral])(on(x+cos(a)*s*1.05,y+sin(a)*s*1.05), U(.55,1.0))
scatter(460, (-62,62,-108,100), lambda x,y: math.hypot(x,y-71) > 12)

with of_kind('Far'):
    for i,(x,y,yaw,pi_,ro,L,t0,t1) in enumerate([(-100,-48,30,6,14,56,0,.8),(104,14,-70,-5,-12,58,0,1),(-96,52,150,9,-18,50,0,1)]): group('Wreck%d'%i); far_wreck(on(x,y,-.8), yaw, pi_, ro, L, 70+i, t0, t1)
    tower_wall()
surface()

# ---- swimmers ----
frames[:] = [Matrix()]
with of_kind('Whale'): whale()
swim('Whale', V(0,4,38), (34,58), 110, .30, 2.0)
school('Fish1', 50, [(fg,fw),(fo,fg)]); school('Fish2', 60, [(fb,fw),(fb,wh3)], .45, (5,9,1.6)); school('Fish3', 34, [(pink,fw),(purple,rose)], .5, (4,6,1.2))
swim('Fish1', V(0,-36,9), (31,34), 58, .1, 1.2); swim('Fish2', V(6,20,7), (22,15), -44, .4, 1.2); swim('Fish3', V(0,70,8), (24,22), 48, .7, 1.4)
for i,(x,y,z,rx,ry,sec,st,sc) in enumerate([(-9,-80,7,5,4,90,.1,1.25),(12,-88,9,4,5,-110,.5,.9),(-37,-38,8.5,5,8,120,.2,1.3),(-44,-20,6.5,3,5,-95,.7,.85),(38,-30,8,7,6,105,.4,1.2),(33,-60,6.5,4,4,-80,.9,.9),(-14,8,7,8,5,115,.6,1.15),(6,18,9.5,7,6,-130,.15,1.45),(-22,26,6,3,4,85,.35,.8),(4,44,7.5,6,5,100,.8,1.1),(-19,72,8.5,5,8,-120,.25,1.35),(20,74,7.5,4,9,125,.55,1.15)]):
    jelly('Jelly%d'%i, sc, i); swim('Jelly%d'%i, V(x,y,z), (rx,ry), sec, st, 1.0, True)

# ---- for the scene ----
for x,y in ((0,-90),(-20,-64),(-37,-46),(-41,-28),(-40,-9),(-24,2),(-8,14)): record('way', on(x,y), 'west')
for x,y in ((0,-90),(20,-66),(35,-50),(40,-26),(29,-6),(10,14),(0,40),(0,70)): record('way', on(x,y), 'east')
record('spawn', on(0,-91)); record('boss', on(0,71))
for x,y in ((-10,-74),(-20,-66),(-31,-55),(-35,-40),(-44,-35),(-43,-18),(-32,-11),(-22,1),(11,-75),(22,-66),(34,-57),(41,-46),(45,-35),(37,-29),(41,-19),(30,-10),(20,3),(-12,10),(-14,20),(1,14),(10,9),(-5,28),(4,34),(-4,42),(5,50),(-6,53),(-17,66),(17,64),(-15,80),(15,80)): record('spot', on(x,y))
for x,y,w in ((0,-84,10),(-30,-58,8),(-41,-28,9),(40,-34,10),(28,-62,8),(-10,12,9),(10,20,10),(0,42,7),(-12,66,10),(12,76,9),(2,-38,9),(-26,-4,7)): record('shaft', V(x,y,34), w)
