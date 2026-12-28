# The Baths (parts 9-3 and 9-8): five rooms without a roof (it is always noon, and nobody wants to miss it).
# The Changing Room -> The Warm Hall -> The Hot Pool -> The Cold Plunge -> The Quiet Pool, where Stheno just wants a bath.
# A path that bends: north, east, north, back west. Every room is a floor in a wall, with water one walks round.
H = 5.6
ROOMS = [('The Changing Room',(-14,-100,14,-72)), ('The Warm Hall',(-17,-68,17,-30)), ('The Hot Pool',(21,-62,59,-22)), ('The Cold Plunge',(23,-18,57,16)), ('The Quiet Pool',(-26,-10,19,44))]
GATES = [(0,-70,0), (19,-46,-90), (40,-20,0), (21,8,90)]   # x, y, which way the next room lies (0 north, -90 east, 90 west)
def boxout(x, y, b): return max(b[0]-x, x-b[2], b[1]-y, y-b[3])
def outside(x, y): return min(boxout(x,y,b) for _,b in ROOMS)
tealf = [pv1,pv3,cl2,pv5]; blue = [teal1,teal2,cl1,teal1]
leaves(1.8, 4.2)

def walls(name, b):   # the four walls, open where a gate stands
    x0,y0,x1,y1 = b; t = 1.0
    sides = [(V(x0,y0),V(x1,y0)),(V(x1,y0),V(x1,y1)),(V(x1,y1),V(x0,y1)),(V(x0,y1),V(x0,y0))]
    for a,c in sides:
        d = (c-a).normalized(); L = (c-a).length; cuts = []
        for gx,gy,yaw in GATES:
            for off in (-2.0,2.0) if yaw else (-2.0,2.0):
                q = V(gx+(off if yaw else 0), gy+(0 if yaw else off)); w = q-a; along = w.dot(d); across = (w-d*along).length
                if across < .6 and 0 < along < L: cuts.append(along)
        pts = [0.0]
        for q in sorted(cuts): pts += [q-4.6, q+4.6]
        pts.append(L)
        for i in range(0,len(pts),2):
            u, v = a+d*pts[i], a+d*pts[i+1]
            if (v-u).length > .5: wall(u, v, H, t); n = max(1, round((v-u).length/5.2)); o = V(-d.y,d.x); [bar(u+d*((v-u).length*j/n)+o*.55, u+d*((v-u).length*j/n)+o*.55+Z*(H-.2), .7, .5, [m1,m2], up=o) for j in range(n+1)]; group_panels(u, v, o)
def group_panels(u, v, o):   # a band of coloured tiles along the inside, with a wave of gold on it
    d = (v-u).normalized(); L = (v-u).length; n = max(1, round(L/.8)); q = u+o*.53
    for i in range(n): face(blue[i%2], *[q+d*(L*i/n)+Z*1.0, q+d*(L*i/n)+Z*2.1, q+d*(L*(i+1)/n)+Z*2.1, q+d*(L*(i+1)/n)+Z*1.0][::1], k='Live')
    with gold():
        for z in (.98,2.12): bar(q+Z*z+o*.02, q+d*L+Z*z+o*.02, .08, .1, g1)
        for i in range(n): p = q+d*(L*(i+.5)/n)+o*.03+Z*1.55; w = L/n*.36; face(g3, p-d*w, p-d*w*.2+Z*.24, p+d*w*.5+Z*.1, p+d*w*.1-Z*.06); face(g3, p+d*w*.1-Z*.06, p+d*w*.5+Z*.1, p-d*w*.2+Z*.24, p-d*w)
def passage(gx, gy, yaw):   # the piece of floor between two rooms, under the gate
    with at_frame(V(gx,gy), yaw): floor(rect(-4.4,-2.4,4.4,2.4), 0, 1.5, tealf); [wall(V(s*4.1,-2.2),V(s*4.1,2.2),H,.9) for s in (-1,1)]
def steam(p, n=5, r=2.0): record('steam', p, float(n), r)   # soft puffs, made by the builder
def pool(q, seed=0, lilies=0, mask=(), h=.5):
    basin(q, 0, h, .2, .6)
def tray(p, yaw=0):   # what a guest had by the water
    with at_frame(p, yaw): box(V(0,0,0), .9, .6, .06, b4); goblet(V(-.2,0,.06), .8); grapes(V(.2,0,.12), .7); bread(V(.05,.2,.06), .6)
def towels(p, n=4): [box(p+Z*(.16*i), .8-.03*i, .5, .15, [cl1,cl2] if i%2 else [r1,r3], 'Live') for i in range(n)]
def sandals(p, a, c=None): 
    for s in (-1,1): q = p+D(a+pi/2)*.14*s; d = D(a); bar(q-d*.2+Z*.03, q+d*.2+Z*.03, .17, .06, b4, 'Live'); bar(q+d*.06-D(a+pi/2)*.09+Z*.1, q+d*.06+D(a+pi/2)*.09+Z*.1, .06, .05, c or pick([r1,b1,teal1]), 'Live')

for i,(name,b) in enumerate(ROOMS):
    group('Room%d'%i); floor(rect(*b), 0, 2.0, tealf if i%2 == 0 else pave, seed=50+i); walls(name, b); cliff(rect(b[0]-.4,b[1]-.4,b[2]+.4,b[3]+.4), -.02, 20, c=(m2,m3,m2,m4))
for i,g in enumerate(GATES): group('Gate%d'%i); passage(*g); gateway(V(g[0],g[1]), g[2], 1.8, 4.2, 4.0, 6.2)

# ---- the changing room: everybody's sandals, and nobody's ----
group('Room0')
sun_mosaic(V(0,-87), 5.5)
for s in (-1,1):
    for i in range(3):
        y = -96+7.4*i; slab(V(s*12.2,y+1.6), 1.5, 5.6, .5, m2, m1); barrier(V(s*12.2,y+.4), 1.0, 2); barrier(V(s*12.2,y+2.8), 1.0, 2)   # benches, and over them the shelves
        for z in (2.5,3.6): bar(V(s*13.0,y-1.0,z), V(s*13.0,y+4.2,z), .8, .12, b2)
        for j in range(5):
            q = V(s*13.0,y-.6+1.05*j,2.56); (towels(q, pick([2,3,4])) if j%2 else amphora(q, .55)) if random.random() < .85 else None
            if random.random() < .7: towels(V(s*13.0,y-.6+1.05*j,3.66), pick([1,2]))
for i in range(46): a = U(0,tau); p = V(pick([-1,1])*U(8.4,11.2), U(-98,-75)); sandals(p, a)
heap = V(-10.2,-75.4); [sandals(heap+V(U(-1,1),U(-.8,.8),.06*i), U(0,tau)) for i in range(16)]   # the pair one came in is in here somewhere
q = V(10.4,-75.2); slab(q, 2.6, 1.0, 1.0, b2, b4); sandals(q+V(-.6,0,1.0), 1.2, g1); bar(q+V(.5,.3,1.0), q+V(.5,.3,1.9), .08, .08, b1, up=N); box(q+V(.5,.22,1.5), 1.3, .08, .7, scr1); [bar(q+V(.1,.16,z), q+V(.95,.16,z), .03, .05, dark, 'Live') for z in (1.7,1.85,2.0)]; barrier(q, 1.4)
for s in (-1,1): urn(V(s*6.6,-98), 1.0, stand=1.0); banner(V(s*8.5,-72.7,5.0), 1.6, 3.4); brazier(V(s*4.6,-75), 1.6)

# ---- the warm hall: benches, a long shallow pool, the first of the snakes ----
group('Room1')
pool(rect(-6.5,-60,6.5,-41)); lilypads(V(0,-46,.32), 5, 8); [lion_mask(V(s*7.2,y,.1+1.5), V(-s,0), .55, .9) for s in () for y in ()]
slab(V(0,-50.5,0), 2.2, 2.2, 1.3, m2, m1); person(V(0,-50.5,1.3), 0, 1.7, 'raise', head='long', hold='cup', crown=True)
for s in (-1,1):
    for y in (-61,-50.5,-40): column(V(s*10.4,y), 7.2, .55)
    bar(V(s*10.4,-62,7.5), V(s*10.4,-39,7.5), 1.0, .8, [m1,m2]); bar(V(s*10.4,-62,7.06), V(s*10.4,-39,7.06), 1.06, .14, g1, 'Gold'); [swag(V(s*10.4,a,6.9), V(s*10.4,a+9.6,6.9), 1.5, c=(teal1,teal1,teal2)) for a in (-60.5,-50)]
    for y in (-57,-45): couch(V(s*14.4,y), 90, (teal1,teal2)); tray(V(s*13.2,y+2.0), 40)
    brazier(V(s*15,-34), 1.7); urn(V(s*14.8,-65.8), 1.0, (pink1,pink2), 1.0)
sun_mosaic(V(0,-35), 3.6); [inlay([V(s*8.0,-66),V(s*8.0,-33)], .22) for s in (-1,1)]

# ---- the hot pool: steam over everything ----
group('Room2')
c = V(40,-43); pool(disc(40,-43,9.0,26)); annulus(c, 11.4, 11.7, (g1,g2), 44, .04, 'Gold')
for a in around(4): p = c+D(a+pi/4)*4.4; slab(p, 2.4, 2.4, .9, m3, m2); pass
cyl(c, 2.4, .9, [m2,m1], n=12); lathe(c+Z*.9, [(1.0,0,g2),(1.5,.6,(g1,g2)),(2.0,1.0,g1),(1.7,.95,g1)], 14, 'Gold'); steam(c+Z*.9, 16, 8.0); light(c+Z*3, 'warm', 14, 5)
for x,y in ((25,-57),(55,-57),(25,-27),(55,-27)): column(V(x,y), 8.2, .7); brazier(V(x+(2.4 if x < 40 else -2.4),y), 1.7)
for a,b in ((V(25,-57,8.5),V(55,-57,8.5)),(V(25,-27,8.5),V(55,-27,8.5))): bar(a, b, 1.1, .8, [m1,m2]); bar(a-Z*.46, b-Z*.46, 1.16, .14, g1, 'Gold'); [swag(a.lerp(b,i/3)-Z*.4, a.lerp(b,(i+1)/3)-Z*.4, 1.7) for i in range(3)]
for y in (-50,-36): couch(V(56,y), 90, (mag1,mag2)); towels(V(54.6,y+1.9), 5); tray(V(55,y-2.2), 80)
q = V(23.6,-33); slab(q, 1.8, 3.4, .5, m2, m1); [amphora(q+V(U(-.4,.4),-1.1+1.1*i,.5), .9, (teal1,teal2,teal1,blu1)) for i in range(3)]; barrier(q, 1.6)

# ---- the cold plunge: one pool, deep blue, and a queue ----
group('Room3')
pool(rect(31,-9,49,7)); 
with of_kind('Water'): paving(rect(31,-9,49,7), .305, 2.4, (w3,w1,w3), .2)
for s in (-1,1): bar(V(40+s*7,-9.7,.5), V(40+s*7,-7.4,.5), 1.6, .3, m1)
wall(V(33,13.4), V(47,13.4), 4.2, 1.6, block=True); waterfall(V(36,12.6,4.3), V(44,12.6,4.3), 3.9, -N, 1.0); basin(rect(35,8.6,45,11.4), 0, .5, .2, .5)
[lion_mask(V(x,12.5,3.0), -N, .7, 2.0) for x in (34.4,45.6)]
for i in range(9): x = 26.6; y = -14+2.5*i; sandals(V(x+U(-.2,.2),y), pi/2+U(-.2,.2)); 
box(V(26.4,9.6), .14, .14, 2.0, b1); box(V(26.4,9.5,1.3), 1.5, .1, .8, scr1); [bar(V(25.8,9.42,z), V(27.0,9.42,z), .03, .06, dark, 'Live') for z in (1.55,1.7,1.85)]; barrier(V(26.4,9.6), .5)   # "the queue starts here"
for x,y in ((53.4,-13),(53.4,11),(28,-14.6)): cypress(V(x,y), 6.8, pot=True)
for y in (-6,2): couch(V(54.4,y), 90, (blu1,blu2)); tray(V(52.9,y+1.8), 30)

# ---- the quiet pool: Stheno's own. Please be quiet ----
group('Room4')
c = V(-3,16); sun_mosaic(c, 11.5)
for s in (-1,1): pool(rect(-24.4,s*0+ (2 if s < 0 else 22),-16.2,(14 if s < 0 else 36))); 
lilypads(V(-20.3,8,.32), 3.6, 7); lilypads(V(-20.3,29,.32), 3.8, 8); steam(V(-20.3,29,.4), 7, 4.5)
pool([V(-3+cos(a)*13.5, 42.0+sin(a)*6.4) for a in [pi+pi*i/14 for i in range(15)]][::1]); steam(V(-3,39.4,.4), 8, 7); lilypads(V(-3,39.2,.32), 3.4, 6)
slab(V(-3,43.0,0), 22, 1.6, 2.2, m2, m1); [lion_mask(V(x,42.2,2.6), -N, .75, 1.8) for x in (-9,3)]; person(V(-3,43.0,2.2), 0, 2.4, 'sit', head='long', crown=True, seat=.6)
for x,y in ((-14,-5),(8,-5),(15.6,16),(8,37.4),(-14,-5)): column(V(x,y), 8.6, .7)
for a,b in ((V(-14,-5,8.9),V(8,-5,8.9)),): bar(a, b, 1.1, .8, [m1,m2]); bar(a-Z*.46, b-Z*.46, 1.16, .14, g1, 'Gold'); [swag(a.lerp(b,i/2)-Z*.4, a.lerp(b,(i+1)/2)-Z*.4, 1.8, c=(teal1,teal1,teal2)) for i in range(2)]
for x,y,yaw in ((16.4,26,90),(16.4,33,90),(-10.5,-7.6,0)): couch(V(x,y), yaw, (teal1,teal2)); tray(V(x-1.6,y+1.4), 20)
for i in range(7): a = U(0,tau); p = V(U(9,16),U(38,42)) if i%2 else V(U(-24,-18),U(-8,-2)); q = person(p, U(0,360), 1.05, pick(['raise','point','stand']), (m4,m3,m3,m2), head=pick(['short','long','beard'])); barrier(p, .5)   # those who were not quiet
q = V(3.8,-7.6); box(q, .14, .14, 1.9, b1); box(q+V(0,-.1,1.1), 1.7, .1, .9, scr1); [bar(q+V(-.6,-.18,z), q+V(.6,-.18,z), .03, .07, r2, 'Live') for z in (1.35,1.55,1.75)]; barrier(q, .5)
for s in (-1,1): brazier(V(-3+s*13.0,28 if s > 0 else -2), 1.8)

# ---- out in the clouds ----
group('Domes')   # the boilers, seen over the walls: domes of the emperor's own bath
for x,y,r in ((-24,-84,7),(-28,-48,9),(44,-80,9),(38,32,8)): lathe(V(x,y,-20), [(r+1,0,m3),(r+1,24,(m2,m1)),(r+1.4,24.4,m1),(r+1.4,25.2,m1)], 18); lathe(V(x,y,4.6), [(r+1.1,0,g1),(r+1.2,.3,(g1,g2))], 18, 'Gold', cap=False); dome(V(x,y,5.2), r+.6, r*.8, (g1,g2,g3,g1) if x > 40 else (t1,t2,t3,t1)); steam(V(x,y,r*.8+6), 5, 2)
def dome_out(x, y): return min(math.hypot(x-a,y-b)-r for a,b,r in ((-24,-84,9),(-28,-48,11),(44,-80,11),(38,32,10)))
for x,y,h in ((-19,-70,9),(-20,-62,10),(20,-72,9.5),(62,-20,9)): slab(V(x,y,-16), 4.4, 4.4, 15.6, [m2,m3], grs1); cypress(V(x,y,-.4), h, block=False)
group('Far'); far_town(V(-84,60,2), 40, 11, 20, 16, 1); far_town(V(96,70,4), -45, 11, 20, 18, 2); far_town(V(0,140,6), 0, 13, 26, 22, 3)
for x,y,yaw in ((-80,-20,75),(100,-40,-75)): far_arches(V(x,y,-4), yaw, 7, 26, 10)
group('Sky'); clouds(lambda x,y: min(outside(x,y),dome_out(x,y)), -9, 8, count=170, bounds=175)
the_sun(6); the_chain(70)
record('sun', V(16,-26,54), 6.0); [record('chain', V(16+sx*56,-26+sy*46,30)) for sx in (-1,1) for sy in (-1,1)]
record('spawn', V(0,-97,.05)); record('boss', V(-3,16,.05))
Zs = [((0,-94),[(-5,-90),(5,-90),(-6,-82),(6,-83),(0,-80),(-3,-76),(5,-77)]),
      ((0,-66),[(-9,-64),(9,-64),(-12.6,-51),(12.6,-51),(-9,-38),(9,-37.6),(0,-37.6),(-13,-36),(12.6,-42)]),
      ((24,-46),[(26.6,-50),(27,-38),(34,-56.4),(46,-56.4),(53,-50),(53,-41),(47,-29.6),(33,-29.6),(40,-29)]),
      ((40,-16),[(28.6,-10),(28.6,0),(32,10.4),(51.6,-12),(51.8,0),(51.6,6),(48.6,10.8),(28.8,6)])]
for (name,b),((x,y),spots),g in zip(ROOMS,Zs,GATES):
    record('zone', V(x,y,.05), name); [record('spot', V(a,c,.05)) for a,c in spots]; record('gate', V(g[0],g[1]), g[2], 1.8, 4.2)
record('zone', V(16,8,.05), ROOMS[4][0])
for w,ps in {'warm west':((0,-66),(-8.6,-62),(-8.6,-39),(0,-37)), 'warm east':((0,-66),(8.6,-62),(8.6,-46),(18,-46)), 'hot south':((22,-46),(28.6,-52),(40,-54.8),(51,-51),(51.8,-41),(46,-31.4),(40,-24)), 'hot north':((22,-46),(28.2,-41),(33.6,-31.6),(40,-24)), 'cold':((40,-15),(51.4,-11),(51.4,7.6)), 'cold west':((40,-15),(29,-11),(28.8,6.4),(24,8)), 'quiet':((17,8),(8,8),(-3,16),(-13,18),(-12,30),(-3,32),(9,30),(12,18))}.items():
    for x,y in ps: record('way', V(x,y,.03), w)
