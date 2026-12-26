# The Smugglers' Cave (parts 8-3 and 8-8), concept docs/mockups/tower/band8/concept-cave.jpg.
# Rooms cut out of one great rock, open to the water above: the Landing before the skull, through its teeth into the Gold
# Room, the Dock with its pool (over the bridge or round it), the Counting Room, and the Song Cave where the guardian
# performs. A door of old ship's planks between every two.
rooms = [('The Landing',(0,-86),16.5), ('The Gold Room',(0,-36),15.5), ('The Dock',(-34,-2),17.5), ('The Counting Room',(10,20),15.0), ('The Song Cave',(0,67),21.0)]
necks = [((0,-72),(0,-50)), ((-11,-29.5),(-24,-15.5)), ((-20.5,4.8),(-1.5,14.2)), ((7.2,33),(3.9,48))]
def rooms_land(x, y): return max(max(r-math.hypot(x-c[0],y-c[1]) for _,c,r in rooms), max(3.5-seg(x,y,a,b) for a,b in necks))
def land(x, y): return rooms_land(x,y)+.30*sin(x*.41+y*.23)+.25*sin(y*.53-x*.19)
def inside(x, y): return land(x,y)
PL, PR = V(-34,-2), (7.6,6.6)   # the pool
def pool_(x, y): return 1-math.hypot((x-PL.x)/PR[0],(y-PL.y)/PR[1])
def height(x, y):
    h = .30*sin(x*.13+2)*cos(y*.11)+.14*sin(x*.31-y*.22); p = pool_(x,y)
    for a,b in necks: h *= smooth(3,7,seg(x,y,a,b))
    h *= smooth(-.5,-.9,p) if p > -.9 else 1
    return h-3.4*smooth(-.02,.42,p)
def on(x, y, up=0): return V(x, y, height(x,y)+up)
def silt(x, y): return max(.45*smooth(3.5,0,land(x,y)), .5*smooth(-.2,.1,pool_(x,y)))
def inside(x, y): return min(land(x,y), -(pool_(x,y)+.10)*8)
seabed(height, inside, size=120, silt=silt)

# ---- hollows in the walls, for what must not be found ----
def toward(x, y, c): return math.degrees(math.atan2(c[0]-x, y-c[1]))
coves = []
for room,ang,what in ((0,158,'stores'),(0,22,'stores'),(1,8,'gold'),(1,62,'gold'),(1,196,'wheel'),(2,150,'stores'),(2,205,'gold'),(2,95,'wheel'),(3,-32,'stores'),(3,20,'gold'),(4,172,'gold'),(4,8,'stores'),(4,40,'gold'),(4,140,'wheel')):
    _,c,r = rooms[room]; d = D(math.radians(ang)); coves.append((c[0]+d.x*(r+3.2), c[1]+d.y*(r+3.2), 5.4, c, what))
def rock_land(x, y): return max(land(x,y), max(r-math.hypot(x-a,y-b) for a,b,r,_,_ in coves), 9.5-seg(x,y,(-3.5,-64),(3.5,-64)))
top_at = massif(size=112, high=(7.5,12), where=rock_land)
for i,(x,y,r,c,what) in enumerate(coves):
    group('Cove%d'%i); yaw = toward(x,y,c); f = V(c[0]-x,c[1]-y).normalized(); q = V(x,y)+f*2.4; arch(on(q.x,q.y,-.5), yaw, 5.0, 5.4, 1.15, .28); cove_dressing(on(x+f.x*1.5,y+f.y*1.5,0), yaw, 4.2, what); light(V(x,y,3.2)+f*2.2, 'warm', 11, 5); take(x,y,5); take(q.x,q.y,4)
    for u in (-1,0,1): e = V(-f.y,f.x); blob(V(x,y,7.0-abs(u)*.8)-f*(1.2+abs(u))+e*u*3.0, V(3.2,3.0,1.5), [r4,r1,r2,r3], 18)   # its roof

# ---- the skull: nobody carved it, says everybody ----
group('Skull')
SP = V(0,-63)
def big_skull():
    bn = [bone,boned,barn,bone]
    blob(V(0,2.6,12.8), V(8.8,7.6,6.6), bn, 46, seed=11); blob(V(0,-3.0,14.4), V(6.9,2.6,2.2), bn, 26, seed=12); blob(V(0,-3.3,8.0), V(4.9,2.5,1.9), bn, 24, seed=13)
    for s in (-1,1):
        blob(V(s*5.7,-2.4,9.0), V(2.7,2.9,2.4), bn, 22, seed=14+s); path_tube([V(s*6.6,-1.6,8.6),V(s*7.0,-2.2,5.4),V(s*6.0,-2.9,2.2),V(s*5.4,-3.1,-1.0)], [1.9,1.6,1.45,1.7], [bone,boned,barn,boned,bone], 7)
        c = V(s*3.35,-5.75,11.6); rim = [c+V(cos(a)*2.45*(1+.10*cos(2*a+s)),.55*cos(a)*s,sin(a)*2.0*(1+.12*sin(3*a))) for a in around(11)]; face(dark, *rim); face(dark, *reversed(rim)); path_tube(rim+rim[:1], .62, bn, 6, caps=False); blob(c+V(-s*.5,-.1,-.2), V(.34,.22,.34), aqua, 9, 'Live'); light(c-N*2, 'cold', 10, 4)
        barrier(V(s*5.8,-2.8,0), 1.9, 4)
    nose = [V(0,-6.05,10.2),V(1.05,-5.95,8.6),V(0,-6.0,8.95),V(-1.05,-5.95,8.6)]; face(dark, *reversed(nose)); face(dark, *nose); path_tube(nose+nose[:1], .28, bn, 5, caps=False)
    for i in range(8):
        x = -3.85+1.1*i; y = -5.35+.10*x*x*.55; h = [1.5,1.75,2.0,2.2,2.2,1.4,1.75,1.5][i]
        with at_frame(V(x,y,7.2-h), 0, 0, U(-4,4)): box(V(0,0,0), .92, .85, h, [barn,bone,boned])
    for s in (-1,1): crack = [V(s*2.2,-4.1,16.2),V(s*2.9,-3.9,17.2),V(s*2.5,-3.0,18.4)]; path_tube(crack, .10, dark, 4)
with at_frame(SP): big_skull()
for x,y,z,k_ in ((-4,1,18.7,coral),(3.2,3,18.4,coral),(-7.4,2,15.2,coral),(7.6,1,14.9,pipes),(.5,4,19,table)): k_(SP+V(x,y,z), U(1.7,2.6))
for x,z,n in ((-6.6,10.4,11),(7.0,10.2,9),(-5.0,15.4,9),(5.8,3.2,7)): barnacles(SP+V(x,-4.9 if z > 5 else -4.6,z), -N, n, 1.1, 1.7)
drape(SP+V(-6.6,-4.2,14.6), -N, 5, 8, 2.6); drape(SP+V(5.4,-5.4,14.2), -N, 3.4, 6, 1.8); drape(SP+V(0,-5.4,15.6), -N, 2.2, 5, 1.6)
take(-7,-65,3.5); take(7,-65,3.5)

# ---- the doors ----
group('Doors'); leaves(1.8, 4.0); gates = [((0,-55),0), ((-17.6,-22.4),math.degrees(math.atan2(-14,-13))*-1), ((-11,9.5),-math.degrees(math.atan2(19,9.4))), ((5.6,40.4),math.degrees(math.atan2(3.3,15)))]
gates[1] = (gates[1][0], math.degrees(math.atan2(13,14)))

# ---- the Landing ----
group('Landing')
for x in (-3.6,-1.2,1.2,3.6): pass
planks(V(0,-73.5,.16), V(0,-66,.16), 6.6, 0, False)
for s in (-1,1):
    for y in (-73.2,-66.4): bar(V(s*3.6,y,-.8), V(s*3.6,y,1.7), .34, .34, w4, up=N); cyl(V(s*3.6,y,1.2), .28, .26, rope, n=7); barrier(V(s*3.6,y), .4, 3, 6)
    path_tube([V(s*3.6,-73.2,1.35).lerp(V(s*3.6,-66.4,1.35),u)-Z*.4*sin(u*pi) for u in (0,.2,.4,.6,.8,1)], .08, rope, 5, caps=False); fence(V(s*3.6,-73.2), V(s*3.6,-66.4))
chest(on(-10.5,-77.5), 40, 1.7); coins(on(-9.0,-79.6,-.05), 1.7, .6, 50); take(-10,-78.5,3); chest(on(12,-82), -60, 1.6); coins(on(10.6,-83.8,-.05), 1.2, .4, 36); take(11.5,-83,3)
net(on(7.2,-73.6,3.2), on(10.6,-75.4,3.2), 2.3); [(bar(on(x,y,-.8), on(x,y,3.5), .26, .26, w4, up=N), barrier(on(x,y), .4, 3, 6)) for x,y in ((7.2,-73.6),(10.6,-75.4))]; take(9,-74.5,2.4); barrel(on(8.4,-75.8), 5); barrel(on(9.8,-76.8), 5); take(9,-76.4,1.6)
def tent(p, yaw, w=5.0, d=3.6):   # patched canvas on crossed poles, a table under it
    with at_frame(p, yaw):
        for x in (-w/2,w/2):
            for y,h in ((-d/2,3.1),(d/2,2.2)): bar(V(x*1.12,y*1.1,-.6), V(x*.96,y*.9,h+.3), .22, .22, w6, up=N); tube(V(x*.98,y*.92,h-.1), V(x*.98,y*.92,h+.15), .22, .22, rope, 6); barrier(V(x,y), .35, 3, 6)
        n = 6; f = lambda u,v: V(-w/2+w*u, -d/2*1.15+d*1.12*v, 3.15-.95*v-.42*sin(pi*u)*(1-.2*v)-.12*sin(pi*v))
        for i in range(n):
            for j in range(4): face(carl if (i,j) in ((1,1),(4,2)) else [sail,saild][(i+j)%2], f(i/n,j/4), f((i+1)/n,j/4), f((i+1)/n,(j+1)/4), f(i/n,(j+1)/4), k='Sway', sway=[(.05*sin(pi*a),a+b) for a,b in ((i/n,j/4),((i+1)/n,j/4),((i+1)/n,(j+1)/4),(i/n,(j+1)/4))])
        box(V(0,.2,.9), 3.2, 1.5, .14, [w3,w6]); [bar(V(x*1.4,.2+y*.55,-.2), V(x*1.4,.2+y*.55,.9), .2, .2, w4, up=N) for x in (-1,1) for y in (-1,1)]; barrier(V(-.8,.2,0), .9, 2, 6); barrier(V(.8,.2,0), .9, 2, 6)
        face(sandl, V(-.7,-.25,1.06), V(.6,-.35,1.06), V(.7,.55,1.06), V(-.6,.65,1.06)); bar(V(-.3,0,1.08), V(.3,.35,1.08), .07, .02, red); bar(V(-.3,.35,1.08), V(.3,0,1.08), .07, .02, red); lantern(V(1.1,.3,1.05), .8, True, False, 9, 4)
        for x,c in ((-1.15,mintd),(-1.35,k1),(-.95,orange)): tube(V(x,.1+U(-.2,.3),1.04), V(x,.1,1.34), .11, .10, c, 7); 
tent(on(12.0,-91.5), -70); take(12,-91.5,3.4); crate(on(12.6,-95), 10, 1.3); take(12.6,-95,1.3); tent(on(-12.6,-89), 74); take(-12.6,-89,3.4); barrel(on(-11.4,-93.4), 0); take(-11.4,-93.4,1)

# ---- the Gold Room ----
group('Gold')
for x,y,r,h in ((8.8,-27.6,3.0,1.9),(10.8,-32.4,2.0,1.1),(4.6,-24.8,1.8,1.0),(-10.6,-42.8,2.4,1.5),(-12.0,-38.4,1.5,.8),(9.6,-45.6,1.7,.9)): coins(on(x,y,-.08), r, h, int(26*r)); barrier(on(x,y), r*.9, 2); take(x,y,r)
chest(on(6.2,-28.6,.1), -25, 1.8); take(6.2,-28.6,1.9); chest(on(-8.8,-45.4), 150, 1.5); take(-8.8,-45.4,1.6); chest(on(11.4,-42.4), -100, 1.3); take(11.4,-42.4,1.5); light(on(8,-29,2.5), 'warm', 14, 6); light(on(-10,-42,2.5), 'warm', 12, 5)
with at_frame(on(8.8,-27.4,1.75), 20, 0, 14): box(V(0,0,-.1), .9, .9, .16, goldd); cyl(V(0,0,.05), .16, .5, gold, .1, 8); blob(V(0,0,.95), V(.5,.5,.42), [gold,goldd,coin], 14, flat=0)   # somebody's cup, for second place
# ---- the Dock ----
group('Dock')
with of_kind('Live'):
    n = 26; edge_ = [PL+V(cos(a)*PR[0]*1.02,sin(a)*PR[1]*1.02,-.5) for a in around(n)]
    for i in range(n): m = edge_[i-1].lerp(PL,.42)-Z*0; m2 = edge_[i].lerp(PL,.42); face(pick([pool,wt3,wt1]), edge_[i-1], edge_[i], m2, m); face(pick([wt1,pool,wt2]), m, m2, PL-Z*.5)
for i in range(30):
    a = tau*i/30+U(-.06,.06); q = PL+V(cos(a)*PR[0]*1.10,sin(a)*PR[1]*1.12)
    if abs(q.x-PL.x) < 2.9: continue
    rock(on(q.x,q.y,-.3), U(.8,1.5), U(.5,.85), random.random() < .5, False)
for q0,q1 in zip([PL+V(cos(a)*PR[0]*1.12,sin(a)*PR[1]*1.14) for a in around(24)], [PL+V(cos(a)*PR[0]*1.12,sin(a)*PR[1]*1.14) for a in around(24)[1:]+[0]]):
    if min(abs(q0.x-PL.x),abs(q1.x-PL.x)) > 1.9: fence(q0-Z*1, q1-Z*1, .5, 3.4)
planks(V(-34,-13,.10), V(-34,-9.2,.55), 4.0, 0, False); planks(V(-34,-9.2,.55), V(-34,5.2,.55), 4.0, .42, True, (0,4), 5, 1.6); planks(V(-34,5.2,.55), V(-34,9.0,.10), 4.0, 0, False)
rowboat(PL+V(4.4,.8,-.35), 62, 3); rowboat(PL+V(-4.8,-1.6,-.4), 200, -4)
for x,y in ((-45,-10),(-46,6)): crane_(on(x,y), 90 if y > 0 else 70, 8, 5, 'crate'); take(x,y,2.8)
for x,y,r in ((-24,-12,10),(-22.6,-9.6,50),(-25.6,-14,30)): crate(on(x,y), r, 1.4); take(x,y,1.3)
barrel(on(-21.4,-5.8), 0); barrel(on(-22.6,-4.6), 30); take(-22,-5.2,1.6)
# ---- the Counting Room ----
group('Counting')
def desk(p, yaw, w=4.2, what='coins'):
    with at_frame(p, yaw):
        box(V(0,0,.95), w, 1.8, .16, [w3,w6]); [bar(V(x*w*.44,y*.7,-.2), V(x*w*.44,y*.7,.95), .24, .24, w4, up=N) for x in (-1,1) for y in (-1,1)]; [barrier(V(x*w*.28,0,0), 1.0, 2, 6) for x in (-1,1)]
        for i in range(int(w/.5)):   # piles of ten, more or less
            x = -w*.42+i*.5; [disc(V(x+U(-.03,.03),-.35+U(-.03,.03),1.14+.06*j), Z, .15, [coin,gold][j%2], 8, 'Live') for j in range(random.randint(2,9))]
        face(barn, V(.4,.1,1.13), V(1.3,.0,1.13), V(1.4,.7,1.13), V(.5,.8,1.13)); [bar(V(.55,.2+.12*j,1.145), V(1.2,.14+.12*j,1.145), .03, .01, w5) for j in range(4)]; candle(V(-w*.3,.5,1.11), .4); candle(V(-w*.22,.6,1.11), .28); light(V(0,-.3,2.4), 'warm', 10, 4)
        box(V(.3,1.9,0), 1.0, 1.0, .75, [w4,w1]); box(V(-1.2,1.8,0), 1.0, 1.0, .75, [w4,w1])
desk(on(14.6,25.2), -35); take(14.6,25.2,3); desk(on(4.4,26.4), 28, 3.4); take(4.4,26.4,2.6); desk(on(17.6,14.4), -100, 3.6); take(17.6,14.4,2.8)
for x,y,r in ((9,30.6,10),(10.6,31.2,-8),(20.6,20.6,60),(20.4,18.6,75),(4,9.4,30)): crate(on(x,y), r, 1.4); take(x,y,1.3)
crate(on(9.8,30.8,1.42), 32, 1.2); [sack(on(x,y,-.05)) for x,y in ((2.4,10.2),(3.0,11.4),(1.8,11.6),(19.6,16.8))]; take(2.4,11,1.6); coins(on(20,24.6,-.06), 1.6, .8, 34); take(20,24.6,1.8)
with at_frame(on(-1.6,24.8), 60):   # a board: what is owed, and by whom
    for x in (-1.2,1.2): bar(V(x,0,-.5), V(x,0,3.4), .22, .22, w4, up=N)
    box(V(0,0,1.3), 2.7, .14, 1.9, w5); [face(barn, V(x-.32,-.09,z-.3), V(x+.32,-.09,z-.3), V(x+.30,-.10,z+.28), V(x-.32,-.10,z+.3)) for x,z in ((-.8,2.6),(0,2.7),(.8,2.55),(-.4,1.85),(.5,1.8))]; [bar(V(x-.2,-.12,z+d_), V(x+.2,-.12,z+d_), .04, .02, w5, up=N) for x,z in ((-.8,2.6),(0,2.7),(.8,2.55),(-.4,1.85),(.5,1.8)) for d_ in (-.1,.05)]
    barrier(V(-.8,0,0), .5, 2, 6); barrier(V(.8,0,0), .5, 2, 6)
take(-1.6,24.8,1.8)
# ---- the Song Cave: a stage, footlights, and what is left of the audience ----
group('Stage')
SY = 82.0
for i in range(26):   # a red carpet, laid for a better class of audience
    ya, yb = 53+i, 54+i; w_ = lambda y: 1.7+.12*sin(y*1.7)
    if random.random() < .06: continue
    face([car,card][i%2] if i%5 else carl, on(-w_(ya),ya,.05), on(w_(ya),ya,.05), on(w_(yb),yb,.05), on(-w_(yb),yb,.05), k='Live'); [face(goldd, on(s*w_(ya)-s*.22,ya,.07), on(s*w_(ya),ya,.07), on(s*w_(yb),yb,.07), on(s*w_(yb)-s*.22,yb,.07), k='Live') if s > 0 else face(goldd, on(s*w_(ya),ya,.07), on(s*w_(ya)-s*.22,ya,.07), on(s*w_(yb)-s*.22,yb,.07), on(s*w_(yb),yb,.07), k='Live') for s in (-1,1)]
with at_frame(V(0,SY)):
    for i in range(18): x = -7.2+i*.8+.4; bar(V(x,-2.6,1.05), V(x,4.2,1.05), .76, .2, pick([w3,w6,w2,w7]))
    face(w4, V(-7.2,-2.6,-.3), V(7.2,-2.6,-.3), V(7.2,-2.6,1.0), V(-7.2,-2.6,1.0)); bar(V(-7.3,-2.66,1.02), V(7.3,-2.66,1.02), .2, .3, gold)
    for i in range(9): scallop(V(-6.4+i*1.6,-2.9,1.1), .42, 0, 60, (coin,gold)); 
    for x in (-4.8,0,4.8): light(V(x,-3.6,1.8), 'warm', 11, 5)
    for s in (-1,1):   # the curtain
        bar(V(s*7.1,-1.6,-.4), V(s*7.1,-1.6,8.6), .5, .5, w1, up=N); blob(V(s*7.1,-1.6,8.9), V(.5,.5,.6), gold, 12)
        for i in range(8):
            x0, x1 = s*(6.9-i*.42), s*(6.9-(i+1)*.42); y0, y1 = -1.6+.32*(i%2), -1.6+.32*((i+1)%2); g = lambda x,y,t: V(s*6.9+(x-s*6.9)*(1-.62*sin(pi*t*.62)**2), y, 8.2-7.0*t)
            for j in range(6): face([car,card][i%2], g(x0,y0,j/6), g(x1,y1,j/6), g(x1,y1,(j+1)/6), g(x0,y0,(j+1)/6), k='Sway', sway=[(.05*sin(pi*j/6),i*.4)]*2+[(.05*sin(pi*(j+1)/6),i*.4)]*2)
        path_tube([V(s*6.9,-1.9,3.9),V(s*6.0,-2.1,3.7),V(s*5.2,-1.9,4.0)], .14, gold, 6)
    bar(V(-7.6,-1.6,8.5), V(7.6,-1.6,8.5), .4, .4, w4)
    for i in range(14):
        x0, x1 = -7.0+i, -6.0+i; sg = lambda x: .9+.55*abs(sin((x+7)*pi/3.5)); m = 4
        for j in range(m): face([car,card,car][(i+j)%3], V(x0,-1.85-.15*(i%2),8.6-sg(x0)*j/m*1.3), V(x1,-1.85-.15*((i+1)%2),8.6-sg(x1)*j/m*1.3), V(x1,-1.85-.15*((i+1)%2),8.6-sg(x1)*(j+1)/m*1.3), V(x0,-1.85-.15*(i%2),8.6-sg(x0)*(j+1)/m*1.3))
    face(card, V(-6.9,3.6,1), V(6.9,3.6,1), V(6.9,3.6,8.4), V(-6.9,3.6,8.4)); cc = V(0,3.45,5); [face(gold, cc, cc+V(cos(a)*2.2,-.02,sin(a)*2.2), cc+V(cos(a+.2)*.8,-.05,sin(a+.2)*.8), k='Live') for a in around(12)]
    with of_kind('Barrier'): box(V(0,.8,-1), 15.4, 7.4, 6, dark)
take(0,SY,9)
for x,y,r in ((-13.2,66,0),(-9.4,69.5,0),(13.2,66,0),(9.4,69.5,0),(-13.6,73.2,0),(13.6,73.2,0)):   # benches; one of the audience stayed
    with at_frame(on(x,y), math.degrees(math.atan2(x,SY-3-y))): box(V(0,0,.62), 3.6, .8, .16, [w3,w6]); [box(V(s*1.4,0,-.1), .3, .7, .74, w4) for s in (-1,1)]; barrier(V(-.9,0,0), .8, 2, 6); barrier(V(.9,0,0), .8, 2, 6)
    take(x,y,2)
skull(on(-9.6,69.5,1.18), 200, .55, False); coins(on(-9.5,82.5,-.06), 1.6, .8, 30) if False else None
chandelier_at = None

# ---- all over ----
group('Spikes')
for i in range(420):
    x, y = U(-60,40), U(-104,92); o = -rock_land(x,y)
    if not -1.5 < o < 1.6 or not free(x,y,1.3) or any(seg(x,y,a,b) < 6 for a,b in necks) or len([1 for t in taken if t[2] == 1.301]) > 46: continue
    spike(on(x,y), U(2.6,6.5), U(.7,1.25)); take(x,y,1.301)
    if random.random() < .6: q = D(U(0,tau))*1.8; spike(on(x+q.x,y+q.y), U(1.4,3), U(.45,.7))
for i in range(900):   # the foot of the rock, thick with things that grow
    x, y = U(-60,40), U(-106,94); o = -rock_land(x,y)
    if not -2.2 < o < 1.2 or not free(x,y,.8) or any(seg(x,y,a,b) < 4.6 for a,b in necks): continue
    group('Foot_%s%s'%('S' if y < -20 else 'M' if y < 40 else 'N', 'W' if x < -8 else 'E')); r = random.random()
    if r < .30: s = U(.9,1.8); rock(on(x,y), s, U(.6,1.0)); take(x,y,s)
    elif r < .72: pick([coral,coral,pipes,brain])(on(x,y,-.05), U(.7,1.5)); take(x,y,.8)
    elif r < .85: table(on(x,y,-.05), U(.7,1.3)); take(x,y,.9)
    else: tuft(on(x,y), U(1,1.7))
for i in range(500):   # the ledge halfway up it
    x, y = U(-62,42), U(-108,96); o = -rock_land(x,y)
    if not 2.6 < o < 4.0 or not free(x,y,1.6): continue
    group('Ledge_%s%s'%('S' if y < -20 else 'M' if y < 40 else 'N', 'W' if x < -8 else 'E')); z = top_at(x,y); r = random.random(); take(x,y,1.6)
    if r < .5: pick([coral,coral,pipes,table])(V(x,y,z-.15), U(1.0,1.9))
    elif r < .8: blob(V(x,y,z), V(U(1.0,1.9),U(1.0,1.9),U(.8,1.5)), [r1,r2,r3,r4], 16)
    else: q = V(-x,-y).normalized(); drape(V(x,y,z+.2), q, U(2,3.6), 6, 1.8)
for i in range(150):   # and its top
    x, y = U(-70,55), U(-106,98); o = -rock_land(x,y)
    if o < 3.4 or not free(x,y,1.5): continue
    group('Top_%s%s'%('S' if y < -20 else 'M' if y < 40 else 'N', 'W' if x < -8 else 'E')); z = top_at(x,y); r = random.random(); take(x,y,1.5)
    if r < .45: pick([coral,coral,pipes])(V(x,y,z-.2), U(1.6,3.0))
    elif r < .72: blob(V(x,y,z), V(U(1.6,3.2),U(1.6,3.2),U(1.2,2.6)), [r1,r2,r3,r4], 20)
    else: kelp(V(x,y,z-.3), U(7,13), U(1.1,1.6), 3)
for i,((x,y),yaw) in enumerate(gates): lamp_post(on(x,y)+V(0,0), 0) if False else None
for x,y,r in ((-5.2,-79,20),(6.4,-68.6,-20),(-4.6,-30.6,60),(4.4,-46.6,-10),(-27.4,-14.6,40),(-23.8,2.0,-60),(-42,10.4,120),(.6,17.6,40),(14.2,8.6,-30),(3.6,51.4,20),(-8.8,52.6,150),(-18,58,100),(17.4,57.6,-100)):
    if land(x,y) > .4: lamp_post(on(x,y), r); take(x,y,1)
scatter(420, (-54,26,-104,90), lambda x,y: pool_(x,y) < -.35 and y < 78)
with of_kind('Far'): tower_wall()
surface()

# ---- swimmers ----
frames[:] = [Matrix()]
with of_kind('Whale'): whale()
swim('Whale', V(6,0,40), (40,60), 118, .10, 2.0)
school('Fish1', 40, [(fg,fw),(fo,fg)]); school('Fish2', 46, [(fb,fw),(fb,wh3)], .45, (5,9,1.6)); swim('Fish1', V(-20,-10,17), (30,40), 64, .1, 1.4); swim('Fish2', V(6,40,18), (24,44), -70, .5, 1.6)
jelly('Jelly0', 1.0, 3); swim('Jelly0', V(-12,64,9), (6,6), 110, .2, 1.0, True); jelly('Jelly1', .8, 4); swim('Jelly1', V(-38,-2,7), (9,4), -120, .6, .8, True)

# ---- for the scene: the rooms in the order one goes through them ----
spots = [((-7,-84),(6,-80),(-4,-76),(7.5,-88),(-8,-92.6),(5,-73.5),(-1,-83)),
         ((-4,-44),(5,-40),(-6,-35),(2,-32),(-3,-26),(6.6,-36),(0,-38),(-9,-32)),
         ((-25,-9),(-30,-15.4),(-40,-14.6),(-46.4,-3),(-42,9),(-34,12),(-26,9.4),(-24.5,-1),(-34,-2)),
         ((4,17),(10,12.4),(16,19),(9,20),(9.4,26),(1.6,20.6),(12.6,8.6),(14.4,29.6))]
entries = [(0,-97),(0,-49),(-25.5,-13.6),(-1.4,14.4),(3.4,49.2)]
for i,(t,c,r) in enumerate(rooms):
    x, y = entries[i]; record('zone', on(x,y,.05), t)
    if i < 4:
        for a,b in spots[i]: record('spot', on(a,b) if (a,b) != (-34,-2) else V(a,b,.2))
        (x,y),yaw = gates[i]; group('Gate%d'%i); gateway(on(x,y), yaw)
record('spawn', on(0,-97)); record('boss', on(0,68,.05))
for x,y in ((0,-97),(0,-80),(0,-49),(0,-36),(-11,-29.5),(-25,-14),(-22,-2),(-20,5),(-1,14.4),(9,20),(7.2,33),(3.6,49),(0,67)): record('way', on(x,y), 'through')
for x,y in ((-34,-14),(-34,10.4)): record('way', on(x,y), 'bridge')
for x,y,w in ((-6,-84,9),(4,-36,9),(-36,0,10),(10,20,9),(-4,64,11),(6,72,9)): record('shaft', V(x,y,30), w)
for x,y in ((-3,-92),(10,-38),(-38,1),(-30,-5),(-16,60),(17,72)): record('bubbles', on(x,y,.2))
