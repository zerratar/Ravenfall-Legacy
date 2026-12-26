# The Ship Graveyard (parts 8-1 and 8-6), concept docs/mockups/tower/band8/concept-graveyard.jpg.
# South to north: a cove, a field of sand with an anchor as big as a house, a great ship broken in two with the way between
# its halves, a dark trench with two ways over it (two lashed masts in the west, a wreck wedged across it in the east,
# walked over by its deck), and the ring where the guardian waits on a giant ship's wheel, under the stern of a galleon.
lands = [((0,-95),(0,-60),15), ((-4,-58),(6,-58),29), ((0,-44),(0,-4),12.5), ((-40,0),(44,-1),11), ((-38,41),(-30,44),12),
         ((-30,46),(30,48),13), ((0,66),(0,66),29), ((-40,58),(-46,60),11), ((30,62),(47,62),11),
         ((-30,28),(-30,40),9), ((30,-12),(30,-4),9)]   # the landings of the two crossings
def seg(x, y, a, b):
    dx, dy = b[0]-a[0], b[1]-a[1]; l = dx*dx+dy*dy; t = clamp(((x-a[0])*dx+(y-a[1])*dy)/l) if l else 0
    return math.hypot(x-a[0]-dx*t, y-a[1]-dy*t)
def land(x, y): return max(r-seg(x,y,a,b) for a,b,r in lands)+.9*sin(x*.31+y*.17)+.7*sin(y*.41-x*.13)
def middle(x): return 22+5*sin(x*.045)
def trench(x, y): return abs(y-middle(x))-(6.4+1.1*sin(x*.13))       # below 0: over it
def inside(x, y): return min(land(x,y), trench(x,y)-1.4)
level = [(0,64,16,.2), (-30,4,7,.25), (-30,30.5,7,.25), (30,-10,7,.1), (30,63,8,.1), (0,-92,8,.2)]
def height(x, y):
    h = .55*sin(x*.065+1)*cos(y*.057)+.32*sin(x*.13-y*.092)+.22*sin(x*.21+y*.19)
    for a,b,r,z in level: h += (z-h)*(1-smooth(r*.55, r, math.hypot(x-a,y-b)))
    o = -land(x,y)
    if o > 0: h += 13*smooth(3,60,o)+1.5*smooth(0,9,o)+1.4*smooth(6,30,o)*sin(x*.12+y*.05)*sin(y*.11-x*.03)
    h -= (17+3*sin(x*.2))*(1-smooth(-3.6,.9,trench(x,y)))*smooth(-19,-7,land(x,y))
    h += 1.9*exp(-((y+13.5)/4.5)**2)*smooth(13,22,abs(x+2))*(1-smooth(44,60,abs(x)))+1.6*exp(-((y+35.5)/4)**2)*smooth(13,22,abs(x+2))*(1-smooth(44,60,abs(x)))
    h += 2.4*exp(-((x-27)**2+(y+59)**2)/34)
    return h
def on(x, y, up=0): return V(x, y, height(x,y)+up)
def silt(x, y):
    l = land(x,y); return max((1-smooth(-.8,2.4,trench(x,y)))*smooth(-19,-7,l), .62*smooth(1.5,-9,l), .85*smooth(-9,-40,l))
seabed(height, inside, silt=silt)
taken = []
def free(x, y, r): return all(math.hypot(x-a,y-b) > r+c for a,b,c in taken)
def take(x, y, r): taken.append((x,y,r))

# ---- the great ship, broken in two ----
def solid_hull(s, t0, t1, top, n=8, extra=.4):
    with of_kind('Barrier'):
        for i in range(n):
            a, b = t0+(t1-t0)*i/n, t0+(t1-t0)*(i+1)/n; w = 2*max(s.half(a),s.half(b))+extra
            bar(V(0,(a-.5)*s.L,top/2-2), V(0,(b-.5)*s.L,top/2-2), w, top+4, dark)
def castle(s, t0, t1, h, body=(w2,w3,w7), windows=4, trim=gold):
    # a house on the deck at the stern: boards on its sides, a lit front, a railed roof with lanterns
    n = max(2, round((t1-t0)*s.L/2.2)); rr = s.r
    def P(t, side, z): q = s.p(t,1,side,.25); return V(q.x*(1-.03*z/h), q.y, q.z+z)
    for side in (-1,1):
        for i in range(n):
            a, b = t0+(t1-t0)*i/n, t0+(t1-t0)*(i+1)/n
            for j in range(4):
                za, zb = h*j/4+.04, h*(j+1)/4-.04; pts = [P(a,side,za),P(b,side,za),P(b,side,zb),P(a,side,zb)]; face(rr.choice(body), *pts)
            bar(P(a,side,0), P(a,side,h), .4, .4, w4, up=N)
            bar(P(a,side,h+.1), P(b,side,h+.1), .6, .32, trim if i%1 == 0 else w4); bar(P(a,side,h+1.35), P(b,side,h+1.35), .36, .24, w4); bar(P(a,side,h), P(a,side,h+1.4), .22, .22, w5, up=N)
            if i%2 == 1:
                q = (P(a,side,h*.55)+P(b,side,h*.55))/2+E*side*.1; d = (P(b,side,0)-P(a,side,0)).normalized()
                face(window, *[q+d*x+Z*z for x,z in ((-.55,-.6),(.55,-.6),(.55,.4),(0,.8),(-.55,.4))], k='Live')
                for x in (-.6,0,.6): bar(q+d*x-Z*.75, q+d*x+Z*.8, .14, .16, w5, up=N)
        bar(P(t1,side,0), P(t1,side,h+1.5), .5, .5, trim, up=N)
    a, b = P(t1,-1,0), P(t1,1,0); y = a.y; W = b.x-a.x; z0 = a.z-1.5
    for j in range(6): z = z0+(h+1.5)*j/6; face(rr.choice(body), V(a.x,y,z+.03), V(b.x,y,z+.03), V(b.x,y,z+(h+1.5)/6-.03), V(a.x,y,z+(h+1.5)/6-.03))
    for i in range(windows):
        x = a.x+W*(i+.5)/windows; z = a.z+h*.42
        face(window, *[V(x+u,y+.1,z+v) for u,v in ((-.6,-.7),(.6,-.7),(.6,.5),(0,.95),(-.6,.5))], k='Live')
        for u in (-.68,0,.68): bar(V(x+u,y+.16,z-.85), V(x+u,y+.16,z+.9), .16, .16, w5, up=N)
        bar(V(x-.7,y+.16,z-.05), V(x+.7,y+.16,z-.05), .14, .14, w5)
    light(V(0,y+3,a.z+2), 'warm', 14, 6)
    for z,c in ((a.z+h+.1,trim),(a.z+h+1.35,w4)): bar(V(a.x,y,z), V(b.x,y,z), .4, .3, c)
    for i in range(9): bar(V(a.x+W*i/8,y,a.z+h), V(a.x+W*i/8,y,a.z+h+1.4), .2, .2, w5, up=N)
    roof = [P(t0+(t1-t0)*i/n,1,h) for i in range(n+1)]
    for p,q in zip(roof,roof[1:]):
        k = 12
        for i in range(k): u, v = -1+2*i/k+.01, -1+2*(i+1)/k-.01; face(rr.choice([w3,w6,w2,w7]), V(p.x*u,p.y,p.z), V(p.x*v,p.y,p.z), V(q.x*v,q.y,q.z), V(q.x*u,q.y,q.z))
big = Hull(104, 24, 14.5, keel=-4.6, strakes=25, seed=4)
group('Stern_half')
with at_frame(V(-4,-25,-.6), -86, 1.5, 9):
    jag = lambda u,side: .385-.075*u+.022*sin(u*21+side*2)
    big.skin(0,.42, whole=lambda t,u,side: t < jag(u,side), stripe=(.78,red), ports=[(t,.70) for t in (.09,.15,.21,.27)], miss=.02)
    big.ribs(.02,.40, top=lambda t,side: 1.0)
    big.deck(.03,.315, ragged=.04); big.rails(.17,.30); big.transom(rows=((.60,5),(.86,5)), lanterns=2)
    castle(big, .0, .155, 4.4)
    mast(V(1,-.24*104,3), V(-7,-.19*104+4,27), .85, yaw=78, yards=((.58,13,8),(.83,8,5)))
    solid_hull(big, 0, .35, 13); 
    for t in (.10,.2,.3):
        for u in (.35,.55): q = big.p(t+U(-.03,.03),u,1); barnacles(q+E*.2, (E+Z*.2).normalized(), 9, 1.3, 1.6); q = big.p(t+U(-.03,.03),u,-1); barnacles(q-E*.2, (-E+Z*.2).normalized(), 9, 1.3, 1.6)
    q = big.p(.36,.93,1); lantern(q+V(-.4,1.4,-1.7), 1.5, True, True, 15, 7); bar(q-N*.4, q+V(-.4,1.6,.1), .26, .26, w4)
    q = big.p(.33,.95,-1); lantern(q+V(.4,1.4,-1.7), 1.5, True, True, 15, 7); bar(q-N*.4, q+V(.4,1.6,.1), .26, .26, w4)
group('Bow_half')
with at_frame(V(1,-23,-.9), -97, -2.5, -11):
    jag2 = lambda u,side: .625+.085*u+.02*sin(u*19+side)
    big.skin(.58,1, whole=lambda t,u,side: t > jag2(u,side), stripe=(.78,red), ports=[(t,.70) for t in (.76,.82,.88)], miss=.02)
    big.ribs(.63,.97, top=lambda t,side: 1.0)
    big.deck(.70,.95, ragged=.04); big.rails(.71,.985)
    bow = big.p(1,1,1); path_tube([V(0,bow.y-6,bow.z-.6),V(0,bow.y+4,bow.z+2.2),V(0,bow.y+13,bow.z+5.4)], [.65,.55,.25], [w1,w2,w4], 8)
    for t in (.15,.4,.7): c = V(0,bow.y-6,bow.z-.6).lerp(V(0,bow.y+13,bow.z+5.4),t); tube(c, c+V(0,.4,.12), .68, .68, rope, 8)
    mast(V(-1,.24*104,3), V(8,.17*104,25), .8, yaw=98, yards=((.60,12,7),(.84,7,4)))
    solid_hull(big, .67, 1, 13)
    for t in (.74,.84,.92):
        for side in (-1,1): q = big.p(t,.45,side); barnacles(q+E*side*.2, (E*side+Z*.2).normalized(), 9, 1.3, 1.6)
    q = big.p(.69,.93,-1); lantern(q+V(.4,-1.4,-1.7), 1.5, True, True, 15, 7); bar(q+N*.4, q+V(.4,-1.6,.1), .26, .26, w4)
    q = big.p(.70,.95,1); lantern(q+V(-.4,-1.4,-1.7), 1.5, True, True, 15, 7); bar(q+N*.4, q+V(-.4,-1.6,.1), .26, .26, w4)
group('Ribcage')
# the ribs of her middle still stand in the sand, curling over the way through, with some planks left on them
def rib_at(x, side, a, rx=12.4, rz=11.2): return V(x+.02*(a-60)*.12, -24.8+side*cos(math.radians(a))*rx, -.6+sin(math.radians(a))*rz)
cage = [(-14.6,120,112),(-11.2,96,118),(-7.8,108,84),(-4.6,62,74),(4.8,70,58),(8.2,86,110),(11.6,116,94),(15.0,108,121)]
for x,a0,a1 in cage:
    for side,end in ((-1,a0),(1,a1)):
        m = 11; path_tube([rib_at(x,side,-8+(end+8)*i/m) for i in range(m+1)], [.66-.32*i/m for i in range(m+1)], [rib,ribd,rib,w4], 4); barrier(on(x,-24.8+side*12.2), .75, 5)
for lo,hi in ((0,4),(4,8)):   # what is left of her sides: strakes close together low down, a few odd ones above
    for side in (-1,1):
        run = cage[lo:hi]; a = 4.0
        while a < 100:
            i = 0
            while i < 3:
                k = min(3, i+random.choice([1,2,3])); ends = [r[1 if side < 0 else 2] for r in run[i:k+1]]
                if a < min(ends)-5 and random.random() < (.93 if a < 22 else .66 if a < 38 else .20):
                    c = pick(woods); e0, e1 = (U(.5,1.6) if i == 0 else .1), (U(.5,1.6) if k == 3 else .1); up_ = V(0,side*cos(math.radians(a)),sin(math.radians(a)))
                    q = [rib_at(r[0],side,a,12.95,11.75) for r in run[i:k+1]]; q[0] -= E*e0; q[-1] += E*e1
                    for u,v in zip(q,q[1:]): bar(u-E*.04, v+E*.04, .92, .17, c, up=up_)
                i = k
            a += 4.7
for p,q in (((-16,-24.6),(-3.5,-25.1)),((2.5,-24.2),(16,-24.9))): bar(on(*p,-.22), on(*q,-.2), 1.1, .6, w4)   # her keel, in the sand
for x,a in ((-11.2,74),(8.2,70)): c = rib_at(x,-1,a); tube(c, c-Z*1.4, .05, .05, rope, 4); lantern(c-Z*2.7, 1.25, True, True, 13, 6)
for x0,x1 in ((-62,-16),(17,60)): take((x0+x1)/2,-24,0)
def big_ship(x, y): return -39 < y < -9.5 and (x < -8 or x > 7)
group('Seabed')
for i in range(26):   # what fell out of her: planks half in the sand
    x, y = U(-16,16), U(-46,-3)
    if abs(x) < 5.5 and random.random() < .7: continue
    d = D(U(0,tau)); p = on(x,y,.02); bar(p-d*U(1,2.2), p+d*U(1,2.2)+Z*U(-.1,.14), U(.4,.6), .16, pick(woods))

# ---- the anchor, its chain running back to the ship ----
group('Anchor')
with at_frame(on(27,-59,-2.0), 24, 9, -15, 1.05): anchor(); top = world(V(0,0,14.6))
ax = D(math.radians(24))
for t in (-6.5,-3.2,0,3.2,6.5): barrier(on(27,-59)+ax*t, 2.3, 5)
take(27,-59,8.5)
barnacles(on(27,-59,3.2)-N*1.2, V(0,-.8,.6), 11, 1.5, 2.2); barnacles(on(27,-59,1.6)+ax*4-N*1.0, V(0,-.7,.7), 9, 1.4, 2)
line = [top, top+V(1.8,2.5,-5), V(31,-53,5.6), on(31.5,-49.5,.3), on(27,-46,.25), on(20,-44.5,.22), on(15,-41,.25), on(13.5,-36,.3), V(14.5,-31,3.4)]
def curve(ps, n=10):
    o = []
    for i in range(len(ps)-1):
        a, b, c, d = ps[max(0,i-1)], ps[i], ps[i+1], ps[min(len(ps)-1,i+2)]
        for j in range(n): t = j/n; o.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return o+[ps[-1]]
chain(curve(line), 1.35)

# ---- the ways over the trench ----
group('Mast_bridge')
def deck_bridge(x, y0, y1, w, z0, rise):
    n = int((y1-y0)/.62)
    def P(y, dx=0, z=0): t = (y-y0)/(y1-y0); return V(x+dx, y, z0+rise*sin(t*pi)+z)
    for sx in (-w*.34,w*.34):
        path_tube([P(y0-6,sx*1.25,-.9),P(y0,sx,-.55),P((y0+y1)/2,sx,-.6),P(y1,sx,-.55),P(y1+(9 if sx > 0 else 4),sx*1.4,-.6)], [.62,.66,.6,.5,.32], [w1,w2,w4,w2], 8)
        for t in (.1,.3,.5,.7,.9): y = y0+(y1-y0)*t; tube(P(y,sx,-.56)-N*.35, P(y,sx,-.56)+N*.35, .8, .8, rope, 8)
    for i in range(n):
        y = y0+(i+.5)*(y1-y0)/n; a = U(-.03,.03); ww = w/2+U(-.25,.3); bar(P(y+a,-ww,-.09), P(y-a,ww,-.09+U(-.02,.03)), .56, .16, pick([w3,w6,w2,w7,w3]))
    m = 8
    for i in range(m): a, b = y0-.6+(y1-y0+1.2)*i/m, y0-.6+(y1-y0+1.2)*(i+1)/m; walk(P(a,-w/2+.3), P(a,w/2-.3), P(b,w/2-.3), P(b,-w/2+.3))
    for s in (-1,1):
        posts = [y0+.4+(y1-y0-.8)*i/6 for i in range(7)]
        for i,y in enumerate(posts):
            q = P(y,s*(w/2+.05)); bar(q-Z*.6, q+Z*1.7+E*s*U(-.05,.15), .26, .26, w4, up=N); cyl(q+Z*1.35, .24, .22, rope, n=6)
            if i in (0,3,6): lantern(q+Z*1.75, .85, True, False, 10, 4.5)
        for a,b in zip(posts,posts[1:]):
            for h in (1.45,.8): pts = [P(a,s*(w/2+.05),h).lerp(P(b,s*(w/2+.05),h),t)-Z*.28*sin(t*pi) for t in (0,.25,.5,.75,1)]; path_tube(pts, .07, rope, 4, caps=False)
            fence(P(a,s*(w/2+.05)), P(b,s*(w/2+.05)))
deck_bridge(-30, 6.5, 28.2, 6.6, .42, .9)

group('Wreck_bridge')
WX, WY = 30, 27.5
mid = Hull(60, 14, 9.6, keel=-4.6, strakes=17, seed=11)
with at_frame(V(WX,WY,0)):
    a, b = .135, .875; j3 = lambda t,u,side: a+.05*(1-u)+.018*sin(u*23+side) < t < b-.03*(1-u)+.018*sin(u*17-side)
    mid.skin(a,b, whole=j3, stripe=(.76,teal), miss=.025, seglen=6.5); mid.ribs(a-.02,b+.02, step=2.7, top=lambda t,side: .97 if .16 < t < .85 else .72, w=.4)
    mid.deck(a+.005,b-.005, ragged=.012); mid.rails(.17,.845)
    zs = [(a+(b-a)*i/10) for i in range(11)]; wd = 5.0
    for s,t in zip(zs,zs[1:]):
        p, q = mid.deck_z(s)+.02, mid.deck_z(t)+.02; walk(V(-wd,(s-.5)*60,p), V(wd,(s-.5)*60,p), V(wd,(t-.5)*60,q), V(-wd,(t-.5)*60,q))
        with of_kind('Barrier'): bar(V(0,(s-.5)*60,p-3.4), V(0,(t-.5)*60,q-3.4), 2*mid.half((s+t)/2)+.4, 4, dark)
        for side in (-1,1): fence(V(side*5.4,(s-.5)*60,p), V(side*5.4,(t-.5)*60,q), .7, 2)
    # the stump of her mast, a hatch with a glow in it, what is left on deck
    zz = mid.deck_z(.5); path_tube([V(0,-1,zz-1),V(.2,-1,zz+3.4),V(.9,-1.2,zz+5.0)], [.75,.68,.5], [w1,w2,w4,w2], 8); face(w6, *[V(.9+cos(t)*.45,-1.2+sin(t)*.45,zz+5.02) for t in around(8)]); barrier(V(0,-1,zz), .9, 4)
    for z in (.6,1.8): cyl(V(0,-1,zz+z), .8, .4, rope, n=8)
    box(V(0,8.6,mid.deck_z(.64)-.1), 3.0, 2.4, .42, w4); face(aqua, *[V(x*1.2,8.6+y*.9,mid.deck_z(.64)+.34) for x,y in ((-1,-1),(1,-1),(1,1),(-1,1))], k='Live')
    for x in (-.8,0,.8): bar(V(x,7.5,mid.deck_z(.64)+.4), V(x,9.7,mid.deck_z(.64)+.4), .16, .12, w5)
    barrier(V(0,8.6,mid.deck_z(.64)), 1.6, 1); light(V(0,8.6,mid.deck_z(.64)+1.4), 'cold', 9, 4)
    barrel(V(-4.2,-9,mid.deck_z(.35)), 20); barrel(V(-4.3,-7.4,mid.deck_z(.37)), 60); crate(V(4,4,mid.deck_z(.56)), 15, 1.3); cannon(V(4.3,-11,mid.deck_z(.32)), -90, -3, .9); cannon(V(-4.3,13,mid.deck_z(.71)), 90, -3, .9)
    for t,s in ((.18,-1),(.18,1),(.5,-1),(.5,1),(.83,-1),(.83,1)): q = mid.p(t,1,s); cyl(q, .13, .9, goldd, n=6); lantern(q+Z*.9, 1.0, True, False, 11, 5)
def ramp(p, q, w):
    d = (q-p).normalized(); f = V(d.x,d.y).normalized(); s = f.cross(Z); n = int((q-p).length/.6)
    walk(p-s*w/2-f*.8-Z*.25, p+s*w/2-f*.8-Z*.25, p+s*w/2, p-s*w/2); walk(p-s*w/2, p+s*w/2, q+s*w/2+f*1.0, q-s*w/2+f*1.0)
    for o in (-w*.36,0,w*.36): bar(p+s*o-Z*.5, q+s*o-Z*.42, .5, .5, w4)
    for i in range(n): c = p.lerp(q,(i+.5)/n)-Z*.08; ww = w/2+U(-.2,.25); bar(c-s*ww, c+s*ww+Z*U(-.03,.03), .54, .16, pick([w3,w6,w2,w7,w3]))
    for o in (-1,1):
        for t in (.02,.35,.68,.98):
            c = p.lerp(q,t)+s*o*(w/2+.1); g = height(c.x,c.y); bar(V(c.x,c.y,min(g,c.z)-1), c+Z*1.5, .3, .3, w5, up=N); cyl(c-Z*.35, .34, .34, rope, n=6)
        path_tube([p.lerp(q,t)+s*o*(w/2+.1)+Z*(1.35-.3*abs(sin(t*pi*3))) for t in [i/18 for i in range(19)]], .075, rope, 4, caps=False)
        fence(p+s*o*(w/2+.25), q+s*o*(w/2+.25), .5, 2)
        for t in (.25,.5,.75,1): c = p.lerp(q,t); fence(V(c.x,c.y,-.5)+s*o*(w/2+.1)-f*.8, V(c.x,c.y,-.5)+s*o*(w/2+.1)+f*.8, .6, max(.6,c.z-.6)) if c.z > 2.6 else None
za, zb = mid.deck_z(a), mid.deck_z(b)
ramp(on(WX,-8.5,.08), V(WX,WY+(a-.5)*60+.4,za), 7.4); ramp(on(WX,64.5,.08), V(WX,WY+(b-.5)*60-.4,zb), 7.4)
take(WX,-2,6); take(WX,6,6); take(WX,52,6); take(WX,60,6); take(-30,4,5); take(-30,31,5)

# ---- the guardian's ring: the wheel in the sand, the galleon's stern over it ----
group('Ring')
wheel(V(0,64,.2), 9.6, 11, .05)
gal = Hull(84, 38, 28, keel=-7, strakes=28, seed=21)
group('Galleon')
with at_frame(V(3,143,-1), 4, 3, 7):
    gal.skin(0,.62, u0=.12, stripe=(.70,teal), seglen=9, ports=[(t,.62) for t in (.05,.12,.19,.26)], miss=.03, lo=True); gal.ribs(0,.6, step=6, w=.7)
    gal.transom(rows=((.45,7),(.65,7),(.86,6)), body=(teal,teald,teal), lit=.66, lanterns=3); castle(gal, 0, .2, 7, windows=5)
    gal.rails(.2,.6)
    mast(V(0,-18,18), V(-6,-14,52), 1.3, yaw=8, yards=((.45,22,12),(.75,14,8)))
    y = -42.6; q = gal.p(0,.565,1)   # her name board, the paint long gone
    bar(V(-6.5,y-.3,q.z), V(6.5,y-.3,q.z), .5, 1.5, goldd); bar(V(-6.1,y-.6,q.z), V(6.1,y-.6,q.z), .3, 1.1, w5)
    bar(V(0,y-1.0,-7), V(0,y-.7,gal.p(0,.42,1).z), 1.2, 2.6, w4, up=N)
barrier(V(0,107,0), 15, 6, 10)

# ---- corners worth walking to ----
group('Corners')
clam(on(-50,62), -70, 1.25); take(-50,62,5)
for x,y,r,l in ((-41,66,30,False),(-43,52,80,True),(43,69,10,False),(45.5,68,50,False),(44,55,130,True),(-21,-79,0,False),(-23,-77.5,40,False),(-20.5,-76.5,70,True),(38,-7,20,False),(-45,-6,0,False),(-46.5,-4,30,True),(14,-86,10,False)):
    barrel(on(x,y,.45 if l else -.08), r, l); take(x,y,1)
for x,y,r in ((51,60,25),(48.6,57.5,70),(-23.5,-74.6,15),(47,-5,30),(-47,4,55),(12.6,-88.4,30)): crate(on(x,y,-.1), r, U(1.1,1.5), U(-7,7)); take(x,y,1.2)
chest(on(49.5,65), 215, 1.35); take(49.5,65,1.8); light(on(48.4,63.6,1.6), 'warm', 9, 5)
chest(on(-28,-70), -120, 1.15, False); take(-28,-70,1.6)
for x,y,r in ((-34,-52,40),(-31,-56,65),(47,2,200),(-19,87,150),(22,86,215),(-13,-88,60)): cannon(on(x,y,-.25), r, U(-16,4)); take(x,y,2)
def rowboat(p, yaw, roll):   # someone rowed down here once
    r = Hull(7.5, 3, 1.7, keel=-.4, strakes=5, seed=33)
    with at_frame(p, yaw, 4, roll):
        r.skin(0,1, miss=.02, seglen=2.4, thick=.08); r.ribs(.08,.9, step=1.1, w=.12, inset=.08); r.rails(0,1,w5,cap=.18)
        for t in (.3,.55,.75): bar(V(-r.half(t)*.95,(t-.5)*7.5,.72), V(r.half(t)*.95,(t-.5)*7.5,.72), .5, .1, w3)
        face(w2, *[r.p(0,u,s) for s,u in ((-1,1),(-1,.6),(-1,.2),(1,.2),(1,.6),(1,1))]); lantern(V(0,3.0,1.35), .9, True, False, 11, 5)
        bar(V(-1.7,-1.5,1.35), V(2.4,1.0,1.2), .1, .1, w6); barrier(V(0,-1.6,0), 1.5, 2); barrier(V(0,1.6,0), 1.4, 2)
rowboat(on(-9.5,-93,.2), 28, 14); take(-9.5,-93,4)
for x,y,r in ((6.2,-84,200),(-13,-70,20),(-9.5,-46,150),(9,-45,220),(-20,6.5,160),(8,8.5,180),(-22,33.5,10),(13,34,-20),(-26,72,60),(27,74,-60),(-13,91,30),(14,91,-30),(-40,48,40)):
    lamp_post(on(x,y), r); take(x,y,1.2)

# ---- rocks and reef along the edge of the walked sand, thinning out into the dark ----
def reef(x, y, s, tall):
    p = on(x,y); rock(p, s, tall); take(x,y,s*.8)
    for _ in range(pick([1,2,2,3])):   # things grow at its foot and on top of it
        a = U(0,tau); q = on(x+cos(a)*s*1.12, y+sin(a)*s*1.12)
        pick([coral,coral,coral,pipes,pipes,brain,table,lambda p,s: tuft(p,s*1.3)])(q, U(.8,1.5))
    if s > 2.2: pick([coral,pipes,table])(p+Z*s*tall*.52, U(.9,1.5))
pts = []
def zone_of(x, y): return 'Reef_%s%s'%('S' if y < -40 else 'M' if y < 30 else 'N', 'W' if x < 0 else 'E')
def near_wreck(x, y, r): return abs(x-WX) < 8.4+r and -10 < y < 65   # her deck and ramps are walked on
def formation(x, y, R, h, fine=True):
    # ledges of rock leaning on each other, tall in the middle and stepping down, one or two kinds of coral grown over them
    group(zone_of(x,y)); g = height(x,y); kinds = random.sample([coral,coral,pipes,table,brain], 2); hues = random.sample([(pink,rose),(orange,yellow),(purple,rose),(mint,barn),(yellow,oranged),(purple,purpled)], 2)
    ledges = [(x,y,R*.62,h)]+[(x+cos(a)*R*.62,y+sin(a)*R*.62,R*U(.36,.5),h*U(.3,.72)) for a in [U(0,.6)+i*tau/6 for i in range(6)]]
    for a,b,r,t in ledges:
        z = min(g,height(a,b)); blob(V(a,b,z+t*.18), V(r*U(1.05,1.25),r*U(1.0,1.2),t*1.35), [r4,r4,r1,r2,r3], 22, flat=.60); barrier(V(a,b,z), r*1.02, t)
        if not fine or near_wreck(a,b,1.5): continue
        tz = z+t*.18+t*1.35*.61
        for _ in range(2 if r > 1.6 else 1): k = random.randrange(2); kinds[k](V(a+U(-.45,.45)*r,b+U(-.45,.45)*r,tz-.1), U(.8,1.35), hues[k])
        if random.random() < .5: q = U(0,tau); barnacles(V(a,b,z+t*.62)+D(q)*r*.98, (D(q)+Z*.35).normalized(), 9, 1.0, 1.4)
    if fine:
        for i in range(int(R*3.2)):   # its foot, thick with it
            a = U(0,tau); d = R*U(.98,1.32); p = on(x+cos(a)*d,y+sin(a)*d); k = random.randrange(2)
            if trench(p.x,p.y) < .8 or near_wreck(p.x,p.y,1): continue
            if random.random() < .22: tuft(p, U(1,1.6))
            elif random.random() < .2: rock(p, U(.5,1.1), .7, False, False)
            else: kinds[k](p-Z*.05, U(.6,1.25), hues[k])
    if h > 5 or random.random() < .4:
        for _ in range(3):
            a = U(0,tau); q = on(x+cos(a)*R*.95,y+sin(a)*R*.95)
            if abs(q.x-WX) < 13 and -12 < q.y < 66 or land(q.x,q.y) > -2: continue   # none over the wreck's deck, none where one walks
            kelp(q, U(8,17), U(1.0,1.5), pick([2,3]))
    pts.append((x,y,R)); take(x,y,R*1.05)
tries = 0
while tries < 24000:   # the edge of the sand: low ledges, side by side
    tries += 1; x, y = U(-85,85), U(-122,112); o = -land(x,y); R = U(3.0,5.2)
    if not R*1.02 < o < R*1.02+1.6 or trench(x,y) < R+.3 or big_ship(x,y) or near_wreck(x,y,R*1.15) or (abs(x) < 24 and y > 90) or any(math.hypot(x-a,y-b) < (R+r)*.70 for a,b,r in pts): continue
    formation(x, y, R, U(1.6,3.6))
front = len(pts); tries = 0
while tries < 6000:   # behind them, higher ones standing in the dark
    tries += 1; x, y = U(-100,100), U(-134,122); o = -land(x,y); R = U(5.5,9)
    if not 12 < o < 30 or trench(x,y) < R*.7 or near_wreck(x,y,R*1.2) or (abs(x+4) < 66 and -44 < y < -4) or (abs(x) < 34 and y > 84) or any(math.hypot(x-a,y-b) < (R+r)*(.92 if r < 5.4 else 1.25) for a,b,r in pts): continue
    formation(x, y, R*.8, U(8,19), o < 18)
for x,y,s in ((-14.5,-55.5,2.0),(1.5,-69,1.6),(-31,-48.5,2.4),(-30,-9.5,1.7),(-28.5,53,2.1),(25,70.5,2.1),(-9,47.5,1.7),(11.5,49.5,1.6),(6,88,1.8),(-3,-83,1.4),(19,-45.5,1.5),(9,-14,1.3)):
    group('Seabed'); rock(on(x,y), s, .75); take(x,y,s*1.6)   # a few stones out on the open sand
    for _ in range(4): a = U(0,tau); pick([coral,pipes,tuft,coral])(on(x+cos(a)*s*1.05,y+sin(a)*s*1.05), U(.55,1.0))
for i in range(900):   # the rim of the trench: low stones and coral, so it is seen before it is stepped at
    x, y = U(-70,70), U(5,42); t = trench(x,y)
    if not .1 < t < 1.7 or abs(x+30) < 5.4 or abs(x-WX) < 8.2 or not free(x,y,.8): continue
    if any(math.hypot(x-a,y-b) < 1.5 for a,b,_ in pts[-160:]): continue
    group('Trench_W' if x < 0 else 'Trench_E'); s = U(.7,1.35); pts.append((x,y,s)); rock(on(x,y), s, .8, False, True)
    if random.random() < .55: pick([coral,pipes,brain,tuft,coral])(on(x+U(-.8,.8),y+U(-.6,.6)), U(.6,1.0))
for i in range(60):   # what lives down in it glows
    x = U(-68,68); y = middle(x)+U(-4,4)
    if near_wreck(x,y,1): continue
    group('Trench_W' if x < 0 else 'Trench_E'); p = on(x,y)
    pick([pipes,pipes,coral,brain])(p, U(1.2,2.6), pick([(aqua,blue),(blue,aqua),(aqua,mintd),(purple,purpled)]))
    if i%5 == 0: light(p+Z*3.5, 'cold', 17, 9)
    if i%3 == 0 and abs(x-WX) > 11 and abs(x+30) > 7: kelp(p, U(8,14), 1.3, 2)
for x in range(-66,67,6):
    for sg in (-1,1):   # the walls of it
        y = middle(x)+sg*(6.6+1.1*sin(x*.13)); group('Trench_W' if x < 0 else 'Trench_E'); s = U(2.6,3.8); blob(V(x+U(-1,1),y+sg*1.0,-6-U(0,3)), V(s*1.3,s*.8,s*1.4), [r4,r4,r1,r1,r2], 18)
        if land(x,y) < -9: continue
        for dx,dz in ((1.5,-9.5),(4.2,-6.2)): s = U(2.4,3.6); blob(V(x+dx,middle(x+dx)+sg*(6.2+1.1*sin((x+dx)*.13)),dz-U(0,2)), V(s*1.2,s*.8,s*1.3), [r4,r4,r1,r1,r2], 18)
        s = U(2.2,3.2); blob(V(x+3+U(-1,1),y+sg*.9,-2.7-U(0,1)), V(s*1.3,s*.7,s*.9), [r4,r1,r1,r2,r3], 18, flat=.6)
for x0,x1,y in ((-56,-17,-39.3),(-56,-17,-10.6),(18,54,-37.5),(18,54,-9.6)):   # the sand against the broken ship's sides is grown over
    x = x0
    while x < x1:
        q = on(x,y+U(-.8,.8)); group('Hull_foot_W' if x < 0 else 'Hull_foot_E')
        if land(q.x,q.y) > -3 and free(q.x,q.y,.6) and not (abs(q.x-WX) < 7 and q.y > -12): pick([coral,pipes,coral,brain,table,tuft,lambda p,s: rock(p,s*1.4,.7,True,s > 1)])(q, U(.8,1.6))
        x += U(1.6,3.2)

# ---- small things on the open sand, nothing to trip on ----
spots = [(-8,-75),(8,-74),(-21,-62),(-10,-61),(3,-62),(14,-68),(-17,-49),(-2,-49),(13,-52),(0,-24),(-39,0),(-22,-3),(-9,3),(5,-3),(17,2),(42,-1),(WX,14.5),(WX,41),
         (-36,44),(-18,42),(4,41),(-21,58),(-16,77),(17,78),(20,57),(-41,60),(44,62)]
group('Seabed')
for i in range(420):
    x, y = U(-60,60), U(-108,96)
    if inside(x,y) < .6 or not free(x,y,.7) or big_ship(x,y) and abs(x) > 5 or math.hypot(x,y-64) < 11.5: continue
    r = random.random(); p = on(x,y); edge = land(x,y) < 4.5
    if r < .22 or edge and r < .5: tuft(p, U(.6,1.1))
    elif r < .55: blob(p-Z*.08, V(U(.18,.5),U(.18,.45),U(.14,.3)), [r1,r2,r3], 9)
    elif r < .66: starfish(p+Z*.02, Z, U(.4,.75), pick([star,star,pink,purple]))
    elif r < .80: scallop(p+Z*.02, U(.3,.6), U(0,360), 24, pick([(shell,shelld),(barn,rose),(yellow,barn)]))
    elif r < .86 and edge: coral(p, U(.5,.8))
    elif r < .9: d = D(U(0,tau)); path_tube([p-d*.6+Z*.08,p+Z*.1,p+d*.6+Z*.08], [.05,.09,.05], bone, 5)

# ---- far away: other wrecks, and the wall of the tower the sea stands in ----
def far_wreck(p, yaw, pitch, roll, L, seed, t0=0, t1=1):
    s = Hull(L, L*.24, L*.17, keel=-L*.04, strakes=10, seed=seed)
    with at_frame(p, yaw, pitch, roll):
        s.skin(t0,t1, miss=.13, seglen=4.5, lo=True, ragged=.09); s.ribs(max(0,t0-.05),min(1,t1+.05), step=5, w=.55); s.deck(t0+.03,t1-.03,w=1.6); s.rails(t0+.03,t1-.03)
        for t,h in ((.3,.55),(.62,.5)):
            if t0 < t < t1: mast(V(0,(t-.5)*L,s.deck_z(t)), V(U(-.1,.1)*L,(t-.5)*L+U(-.06,.06)*L,s.deck_z(t)+h*L), .6, yaw=U(-15,15), yards=((.55,.24*L,.13*L),(.82,.16*L,.09*L)))
        if t0 == 0: s.transom(rows=((.78,4),), lanterns=0)
with of_kind('Far'):
    for i,(x,y,yaw,pi_,ro,L,t0,t1) in enumerate([(-92,-62,35,6,14,58,0,.7),(94,-34,-60,-5,-12,62,0,1),(-88,58,160,9,-20,54,0,.8),(92,74,205,4,16,58,0,1),(-58,-122,-30,-8,10,46,.2,1),(62,-116,70,7,-15,50,0,.75),(-54,122,100,5,12,50,0,1),(62,120,20,-6,-9,46,0,.8)]):
        group('Wreck%d'%i); far_wreck(on(x,y,-.8), yaw, pi_, ro, L, 50+i, t0, t1)
    R, bays, top_ = 156, 36, 46
    for i in range(bays):
        group('Wall%d'%(i//9)); a = i*tau/bays; d = D(a); s = Z.cross(d); c = d*R; W = 2*R*sin(pi/bays)
        def P(x, z, o=0): return c+s*x-d*o+Z*z
        for x in (-W/2,):   # a pier with its buttress
            for w,z0,z1,o,cc in ((4.6,-6,6,2.6,s3),(3.6,6,30,2.0,s1),(4.2,30,32,2.5,s4),(3.0,32,top_+1,1.7,s2)): bar(P(x,z0,o), P(x,z1,o), w, w, [cc,cc,s3,cc], up=d)
        for z0,z1,w in ((3,27,7.6),(33.5,43.5,5.6)):   # tall windows with the sea's light behind them
            arc = [(-w,z0),(w,z0),(w,z1-6*(w/7.6)),(w*.8,z1-3*(w/7.6)),(w*.42,z1-1),(0,z1),(-w*.42,z1-1),(-w*.8,z1-3*(w/7.6)),(-w,z1-6*(w/7.6))]
            face(glass, *[P(x,z,.1) for x,z in arc]); ot = [(x*1.17,z+(.9 if z > z0 else -.9)) for x,z in arc]
            for (p,q),(e,f) in zip(zip(arc,arc[1:]+arc[:1]),zip(ot,ot[1:]+ot[:1])): face(s4, P(*p,1.3), P(*q,1.3), P(*f,1.3), P(*e,1.3)); face(s3, P(*p,.1), P(*q,.1), P(*q,1.3), P(*p,1.3)); face(s2, P(*e,1.3), P(*f,1.3), P(*f,0), P(*e,0))
            for x in (-w/3,w/3): bar(P(x,z0,.4), P(x,z1-2.2*(w/7.6),.4), .7, .7, s3, up=d)
            bar(P(-w,(z0+z1)/2,.4), P(w,(z0+z1)/2,.4), .6, .6, s3)
        face(s1, P(-W/2,-8), P(W/2,-8), P(W/2,top_+2), P(-W/2,top_+2)); bar(P(-W/2,30.4,2.4), P(W/2,30.4,2.4), 4.6, 1.1, s4); bar(P(-W/2,32.8,4.2), P(W/2,32.8,4.2), .7, .5, s4)
        for j in range(8): x = -W/2+(j+.5)*W/8; bar(P(x,30.9,4.2), P(x,32.8,4.2), .55, .55, s2, up=d)
        if i%2 == 0: lantern(P(-W/2,20,4.4), 3.4, False, True)
surface()

# ---- swimmers ----
frames[:] = [Matrix()]
with of_kind('Whale'): whale()
school('Fish1', 46, [(fg,fw),(fo,fg)]); school('Fish2', 60, [(fb,fw),(fb,wh3)], .45, (5,9,1.6)); school('Fish3', 34, [(pink,fw),(purple,rose)], .5, (4,6,1.2))

# ---- for the scene ----
for x,y in ((-30,3),(-30,17),(-30,32),(WX+3,-9),(WX+3,2),(WX+3,27),(WX+3,54),(WX+3,65)): record('cross', on(x,y))   # both ways over must work by themselves
record('spawn', on(0,-92)); record('boss', on(0,64))
for x,y in spots:
    z = V(x,y,mid.deck_z((y-WY)/60+.5)+.02) if x == WX else on(x,y); record('spot', z)
for x,y,w,l in ((-6,-70,9,1),(20,-46,7,1),(-26,-40,8,1),(3,-20,8,1),(-34,10,7,1),(16,16,8,1),(-12,58,10,1),(14,74,9,1),(-44,64,7,1),(42,58,7,1),(38,-74,9,1),(-40,-78,9,1)): record('shaft', V(x,y,34), w)
for x,y in ((-24,-73),(33,-52),(-13,-33),(17,-14),(-50,65),(-12,21),(8,24),(52,63),(-27,80),(24,88),(-44,18),(52,26)): record('bubbles', on(x,y,.2))
print('rocks', len(pts))
