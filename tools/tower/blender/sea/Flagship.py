# The Flagship (part 8-5), concept docs/mockups/tower/band8/concept-flagship.jpg.
# Through the decks of one enormous ship, from the hole in her bow to the captain's table: the Breach, the Gun Deck, the
# Hold, the Mess, and the Great Cabin where the quartermaster counts what everybody still owes. Her upper decks are gone,
# so one looks down into her from above; a bulkhead with a door between every two rooms.
Y0, Y1 = -88.0, 88.0
rooms = [('The Breach',-86,-53),('The Gun Deck',-53,-17),('The Hold',-17,15),('The Mess',15,45.5),('The Great Cabin',45.5,88)]
bulk = [(-53,-7.0),(-17,8.0),(15,-8.5),(45.5,0.0)]   # where the bulkheads stand, and their doors
CZ, CY = 1.9, 54.0   # the great cabin's floor, and where its stair ends
def W(y): return 17.0*(1-.62*clamp((-60-y)/28)**1.7)*(1-.10*clamp((y-40)/48)**2)
def bulge(z): return 1.7*sin(pi*clamp((z+3)/17))-.4
def side(y, z, s, o=0.0): return V(s*(W(y)+bulge(z)+o), y, z)
def land(x, y):
    hole = 7.0-seg(x,y,(0,-100),(0,-80)); bowl = 15-math.hypot(x,y+103); hold_ = min(W(y)-1.0-abs(x), y+86, -55-y)
    return max(hole, bowl, hold_)+.3*sin(x*.31+y*.17)+.25*sin(y*.41-x*.13)
def inside(x, y): return land(x,y) if y < -56.5 else -1
def height(x, y):
    h = .5*sin(x*.065+3)*cos(y*.057)+.3*sin(x*.13-y*.092)+.2*sin(x*.21+y*.19); inn = min(W(y)+2-abs(x), y-Y0, Y1-y)
    if inn > 0: h = (h*.5-.15)*(1-smooth(-68,-60,y))-.45*smooth(-68,-60,y)
    else: h += 2.4*smooth(0,16,-inn)*(1 if y > -84 else .4*smooth(14,30,abs(x)))
    o = -land(x,y); r = math.hypot(x,y); return h+8*smooth(100,140,r)
def on(x, y, up=0): return V(x, y, height(x,y)+up)
def silt(x, y): l = land(x,y); return max(.5*smooth(-2,-12,l), .85*smooth(-30,-60,l))
seabed(height, inside, silt=silt)
def deck_at(y): return CZ if y > CY else 0.0
def floor_(x, y, up=0): return on(x,y,up) if y < -62 else V(x, y, deck_at(y)+up)

def carriage(p, yaw, s=1.35):   # a ship's gun on its wooden carriage, its muzzle toward +Y of its yaw
    cannon(p+Z*.92, yaw, 1, s)
    with at_frame(p, yaw, scale=s):
        for x in (-1,1):
            for i,(a,b,h) in enumerate(((-1.35,-.75,.55),(-.75,-.1,.82),(-.1,.75,1.02))): bar(V(x*.42,a,.22+h/2), V(x*.42,b,.22+h/2), .17, h, [w3,w6,w3][i])
            for y in (-.95,.40): tube(V(x*.50,y,.30), V(x*.74,y,.30), .32, .32, [w4,w5], 10); tube(V(x*.74,y,.30), V(x*.78,y,.30), .12, .12, goldd, 6)
        for y in (-.95,.40): bar(V(-.6,y,.30), V(.6,y,.30), .16, .16, w5)
        bar(V(-.4,-.5,.4), V(.4,-.5,.4), .8, .12, w4)
# ---- her sides: planks in and out, ribs, ports ----
ports_ = [(-49+5.6*i,1.9) for i in range(6)]; holes = [(-79+12.0*i,7.0) for i in range(14)]
def gone(y, z, s): return z > 10.4+1.1*sin(y*.23+s*1.9)+.8*sin(y*.71+s) or (y < -76 and z < 7.8 and random.random() < .5)
rowh = .78
for s in (-1,1):
    for j in range(16):
        za, zb = -1.6+j*rowh, -1.6+(j+1)*rowh; y = Y0+U(0,3); zm = (za+zb)/2
        while y < Y1-.1:
            L = U(3.2,6.4); e = min(Y1, y+L)
            for (py,pz) in ports_:
                if abs(pz-zm) < .95:
                    if y < py-1.0 < e: e = py-1.0
                    elif py-1.02 <= y < py+1.0: y = py+1.0; e = y+L
            if e-y < .25: y = e+.02; continue
            if gone((y+e)/2, zm, s) or (y < -77 and abs(zm-3) < 4.4 and s*0 == 0 and random.random() < .35): y = e; continue
            group('Side_%s%d'%('W' if s < 0 else 'E',int((y-Y0)//45))); m = max(1,round((e-y)/2.2)); c = pick([pan1,pan2,pan1,w1]) if 4.4 < zm < 9 and y > -56 else pick([w1,w2,w4,w1,w7]); c2 = pick([w4,w5,w1])
            for i in range(m):
                a, b = y+(e-y)*i/m+.03*(i == 0), y+(e-y)*(i+1)/m-.03*(i == m-1); q = [side(a,za+.03,s),side(b,za+.03,s),side(b,zb-.03,s),side(a,zb-.03,s)]; o = [side(a,za+.03,s,.5),side(b,za+.03,s,.5),side(b,zb-.03,s,.5),side(a,zb-.03,s,.5)]
                face(c, *(q[::-1] if s > 0 else q)); face(c2, *(o if s > 0 else o[::-1])); face(w5, q[3], q[2], o[2], o[3]); face(w5, q[2], q[3], o[3], o[2])
                if i == 0: face(w5, q[0], q[3], o[3], o[0]); face(w5, q[3], q[0], o[0], o[3])
                if i == m-1: face(w5, q[1], q[2], o[2], o[1]); face(w5, q[2], q[1], o[1], o[2])
            y = e
    group('Ribs_%s'%('W' if s < 0 else 'E'))
    for i in range(43):
        y = -84+i*4.1; t = min(11.5+1.6*sin(i*1.7+s), 13) if y > -72 else U(5,9)
        if any(abs(y-p) < 1.2 for p,_ in ports_): y += 1.6
        path_tube([side(y,z,s,-.35) for z in [-1.4+(t+1.4)*k/6 for k in range(7)]], [.52,.50,.48,.46,.44,.40,.30], [rib,ribd,rib,ribd], 4)
    for z,w_,h_,c in ((4.3,.6,.42,w4),(9.2,.55,.40,w4),(4.62,.30,.16,goldd)):
        for i in range(36): a, b = Y0+6+i*(Y1-Y0-6)/36, Y0+6+(i+1)*(Y1-Y0-6)/36; bar(side(a,z,s,-.25), side(b,z,s,-.25), w_, h_, c)
    for y,z in holes:   # portholes, the sea behind them
        if y < -62 or y > 80: continue
        n_ = V(-s,0); c = side(y,z,s,-.18); disc(c, n_, 1.05, glass, 12, 'Live'); ring_ = [c+n_*.10+V(0,cos(a)*1.12,sin(a)*1.12) for a in around(12)]; path_tube(ring_+ring_[:1], .20, [gold,goldd], 5, caps=False); bar(c+n_*.1-N*1.1, c+n_*.1+N*1.1, .1, .1, goldd); bar(c+n_*.1-Z*1.1, c+n_*.1+Z*1.1, .1, .1, goldd, up=N); [blob(c+n_*.3+V(0,cos(a)*1.12,sin(a)*1.12), V(.09,.09,.09), gold, 6) for a in around(6)]
    group('Guns')
    for y,z in ports_:   # the gunports and their guns, run out at nobody
        c = side(y,z,s,.1); face(aqua, *[c+V(0,a,b) for a,b in ((-.95,-.75),(.95,-.75),(.95,.8),(-.95,.8))][::-s], k='Live'); [bar(side(y,z+o_,s,-.2)-N*1.2, side(y,z+o_,s,-.2)+N*1.2, .4, .24, goldd) for o_ in (-.85,.9)]; [bar(V(side(y,z,s,-.2).x,y+a,z-.8), V(side(y,z,s,-.2).x,y+a,z+.85), .4, .24, goldd, up=N) for a in (-1.08,1.08)]
        g = V(s*(W(y)-2.3), y, .02); carriage(g, -90*s); barrier(g, 1.7, 3); barrier(g+E*s*1.6, 1.6, 3); light(c-E*s*1.6, 'cold', 7, 3)
        for k,(a,b) in enumerate(((0,0),(.42,0),(.21,.36),(.21,.12))): blob(V(s*(W(y)-1.2)+a*s*-1, y+2.1+b, .24+(.34 if k == 3 else 0)), V(.24,.24,.24), [i1,i3,i2], 12, seed=2)
        tube(V(s*(W(y)-1.0),y-1.9,.1), V(s*(W(y)-.6),y-1.9,3.2), .05, .05, w6, 5); blob(V(s*(W(y)-1.0),y-1.9,.25), V(.14,.14,.26), saild, 8)
    with of_kind('Barrier'):
        for i in range(34): a, b = -86+i*5.1, -86+(i+1)*5.1; bar(V(s*(W(a)+.6),a,2), V(s*(W(b)+.6),b,2), 2.2, 9, dark)
# the side decks above: what is left of the deck there was, with things growing on it
for s in (-1,1):
    for a,b in ((-50,-24),(-14,3),(17,41)) if s < 0 else ((-46,-20),(-6,12),(20,43)):
        group('Gallery_%s'%('W' if s < 0 else 'E')); n = int((b-a)/.62)
        for i in range(n):
            y = a+(i+.5)*(b-a)/n; L = 3.0+U(-.5,.5); bar(V(s*(W(y)+.9),y,5.0), V(s*(W(y)+1.0-L),y,5.0+U(-.04,.04)), .56, .18, pick([w3,w6,w2,w7]))
        for i in range(int((b-a)/4.1)+1): y = a+i*4.1; q = V(s*(W(y)-1.7),y); bar(q-Z*.1, q+Z*4.8, .42, .42, w4, up=N); bar(q+Z*3.4, q+Z*4.7+E*s*1.4, .24, .28, w5); barrier(q, .45, 3, 6); (lantern(q+V(-s*.1,1.9,2.9), 1.05, True, True, 12, 5) if i%2 == 0 else None)
        bar(V(s*(W(a)-1.8),a,4.86), V(s*(W(b)-1.8),b,4.86), .4, .42, w4); bar(V(s*(W(a)-1.9),a,5.05), V(s*(W(b)-1.9),b,5.05), .2, .22, gold)
        for i in range(4): y = U(a+2,b-2); q = V(s*(W(y)-.2),y,5.1); (rock(q-Z*.3, U(.8,1.4), .6, True, False) if i%2 else pick([coral,coral,pipes])(q, U(1.1,1.9))); barnacles(V(s*(W(y)-1.95),y,4.8), (E*-s+Z*.1).normalized(), 7, .7, 1.2)
        for i in range(2): y = U(a+2,b-2); drape(V(s*(W(y)-2.0),y,5.0), E*-s, U(1.6,3.2), 7, 2.0)

# ---- the decks ----
def deck_boards(y0, y1, z, wmul=1.0, ragged=0.0, w_=.86):
    n = 42
    for i in range(n):
        x = -18+(i+.5)*w_; y = y0+(U(0,ragged) if ragged else 0)
        while y < y1-.05:
            e = min(y1, y+U(4,8)); lim = min(W(y),W(e))+1.0
            if abs(x)+w_/2 < lim+.3: group('Deck%d'%int((y0+100)//40)); bar(V(x,y+.02,z-.1+U(-.02,.02)), V(x,e-.02,z-.1+U(-.02,.02)), w_-.05, .2, pick([w3,w6,w2,w3,w7,w2]))
            y = e
    m = max(1,int((y1-y0)/3))
    for i in range(m): a, b = y0+(y1-y0)*i/m, y0+(y1-y0)*(i+1)/m; walk(V(-W(a)+.5,a,z), V(W(a)-.5,a,z), V(W(b)-.5,b,z), V(-W(b)+.5,b,z))
deck_boards(-61, CY-3.4, 0, ragged=3.4); 
with of_kind('Live'): deck_boards(CY, 87.4, CZ)   # scrubbed every day
walk(V(-W(-60)+1,-61,.0), V(W(-60)-1,-61,.0), V(W(-60)-1,-57,.0), V(-W(-60)+1,-57,.0)); walk(*[on(x,y) for x,y in ((-W(-64)+1.4,-64.5),(W(-64)-1.4,-64.5))], V(W(-60)-1,-60.6,.0), V(-W(-60)+1,-60.6,.0))
group('Stair')
for i in range(6):   # up to the great cabin, all across but for the ends
    ya, yb, z = CY-3.0+i*.5, CY-3.0+(i+1)*.5, CZ*(i+1)/6; [face(pick([w3,w6,w2]), V(-6+12*j/4+.02,ya,z), V(-6+12*(j+1)/4-.02,ya,z), V(-6+12*(j+1)/4-.02,yb,z), V(-6+12*j/4+.02,yb,z)) for j in range(4)]; face(w4, V(-6,ya,z-CZ/6), V(6,ya,z-CZ/6), V(6,ya,z), V(-6,ya,z)); face(car, V(-1.8,ya-.02,z+.03), V(1.8,ya-.02,z+.03), V(1.8,yb,z+.03), V(-1.8,yb,z+.03), k='Live'); face(card, V(-1.8,ya-.03,z-CZ/6), V(1.8,ya-.03,z-CZ/6), V(1.8,ya-.03,z+.03), V(-1.8,ya-.03,z+.03), k='Live')
walk(V(-6,CY-3.5,0), V(6,CY-3.5,0), V(6,CY,CZ), V(-6,CY,CZ)); walk(V(-6,CY-.2,CZ), V(6,CY-.2,CZ), V(6,CY+.4,CZ), V(-6,CY+.4,CZ))
for s in (-1,1):
    for i in range(14): x0, x1 = s*(6.3+i*.8), s*(6.3+(i+1)*.8); face(pick([w1,w4,w2]), *[V(a,CY-3.3+.0,z) for a,z in (((x0,-.2),(x1,-.2),(x1,CZ),(x0,CZ)) if s > 0 else ((x1,-.2),(x0,-.2),(x0,CZ),(x1,CZ)))]) if abs(x1) < W(CY)+1 else None
    face(w3, *([V(s*6.3,CY-3.3,CZ-.01),V(s*17.4,CY-3.3,CZ-.01),V(s*17.4,CY+.1,CZ-.01),V(s*6.3,CY+.1,CZ-.01)][::s])); face(w1, *([V(s*6.3,CY-3.3,-.2),V(s*6.3,CY,-.2),V(s*6.3,CY,CZ),V(s*6.3,CY-3.3,CZ)][::-s]))
    fence(V(s*6.3,CY-3.4), V(s*17.6,CY-3.4), .6, 5); fence(V(s*6.25,CY-3.4), V(s*6.25,CY+.2), .4, 5)
    bar(V(s*6.3,CY-3.35,CZ+1.05), V(s*16.8,CY-3.35,CZ+1.05), .34, .24, gold); bar(V(s*6.3,CY-3.35,CZ+.1), V(s*16.8,CY-3.35,CZ+.1), .4, .22, w4)
    for i in range(14): x = s*(6.8+i*.72); cyl(V(x,CY-3.35,CZ+.15), .11, .8, w6, .08, 6)
    for x in (6.3,): bar(V(s*x,CY-3.35,-.2), V(s*x,CY-3.35,CZ+1.5), .56, .56, w4, up=N); blob(V(s*x,CY-3.35,CZ+1.75), V(.3,.3,.34), gold, 12, 'Live'); light(V(s*x,CY-4.4,CZ+1.6), 'warm', 8, 3)
def bulkhead(y, gx, top=6.4):
    group('Bulkhead%d'%int(y+60)); lim = W(y)+.9; x = -lim; i = 0
    while x < lim:
        w = U(.62,.9); m = x+w/2
        if abs(m-gx) > 2.75: t = top-U(0,.7)+(1.2*sin(m*.35) if y < 40 else 0); bar(V(m,y+U(-.05,.05),-.3), V(m,y+U(-.05,.05),t), w-.04, .24, pick([w1,w4,w2,w1]), up=N)
        x += w
    for a,b in ((-lim,gx-2.6),(gx+2.6,lim)):
        for z in (.5,3.0,5.2): bar(V(a,y-.2,z), V(b,y-.2,z), .2, .34, w5); bar(V(a,y+.2,z), V(b,y+.2,z), .2, .34, w5)
        with of_kind('Barrier'): bar(V(a,y,2), V(b,y,2), 1.0, 7, dark)
        for i in range(int((b-a)/5)): q = V(a+2.5+i*5,y,0); lantern(q+V(0,-.7,3.0), .95, True, True, 10, 4); bar(q+V(0,.1,4.25), q+V(0,-.8,4.25), .14, .14, i3)
leaves(1.8, 4.0)
for i,(y,gx) in enumerate(bulk): bulkhead(y, gx)
group('Beams')   # what is left of the deck beams, with the weed hanging from them
for i,y in enumerate((-70,-47,-30,-9,7,24,38)):
    whole = i%3 != 1; z = 10.0; cut = [(-1,1)] if whole else [(-1,-.35),(.45,1)]
    for a,b in cut:
        pts = [V((a+(b-a)*k/6)*(W(y)+1.2), y+.3*sin(k), z+1.1*cos((a+(b-a)*k/6)*pi/2)) for k in range(7)]; path_tube(pts, .42, [w4,w1,w4,w1], 4)
        for k in (1,4): drape(pts[k]-Z*.2, N if k%2 else -N, U(2.5,5), 6, 1.8)
        if whole: chain([pts[3]-Z*.3, pts[3]-Z*1.8], .3, (i1,i3)); lantern(pts[3]-Z*3.4, 1.4, True, True, 15, 6)
        barnacles(pts[2]-N*.42, -N, 8, .8, 1.2); pick([coral,pipes])(pts[5]+Z*.3, U(1.0,1.7))
for y in (-35,30):   # two of her masts come down through it all
    mast(V(0,y,-.4), V(U(-.5,.5),y+.4,19), .95, yaw=8, yards=((.92,9,5),), nest=False, ropes=False); barrier(V(0,y), 1.5, 4); [tube(V(0,y,z), V(0,y,z+.35), 1.08, 1.06, i3, 10) for z in (.0,1.6,3.0)]; take(0,y,2.2); light(V(0,y-1.8,3), 'warm', 9, 3)

# ---- the Breach: how one gets in ----
group('Breach')
for i in range(26):   # broken planks round the hole
    a = pi*(.02+.96*i/25); r = 7.6+U(-.6,.8); q = V(cos(a)*r, -83.5+U(-1.4,1.4), sin(a)*r*.98-.6); d = V(cos(a)*.6,U(-1,.2),sin(a)*.6+U(-.3,.3)).normalized(); bar(q, q+d*U(1.4,3.6), U(.4,.7), .16, pick([w1,w2,w4,w7]), up=V(cos(a),0,sin(a)))
arch_ = [V(cos(a)*8.0,-83.2,sin(a)*7.6-.5) for a in [pi*i/12 for i in range(13)]]; path_tube(arch_, .62, [w4,w5,w1,w5], 6); path_tube([p+V(0,-.5,0)*1+p*0 for p in arch_], .16, [gold,goldd], 5, caps=False)
for s in (-1,1):
    barrier(V(s*8.2,-83.5), 1.3, 4)
    for x in range(3): q = V(s*(9.4+x*1.3),-84.6+x*.9); bar(q-Z, q+Z*U(6,9), 1.2, .3, pick([w1,w2]), up=N)
    lamp_post(on(s*6.4,-90), 90-s*90+90); 
for x,y,s in ((-9.5,-73,1.9),(9.8,-76,1.7),(-11.5,-64,1.6),(12.2,-63,1.8),(-4.2,-79,.9)): rock(on(x,y), s, .75); take(x,y,s*1.5); [pick([coral,coral,pipes,brain,table])(on(x+cos(a)*s*1.1,y+sin(a)*s*1.1), U(.8,1.4)) for a in (U(0,2),U(2,4),U(4,6))]
barrel(on(6.6,-65.4), 20, True, 1.3); take(6.6,-65.4,1.6); barrel(on(8.6,-68), 0, False, 1.3); take(8.6,-68,1.5); rope_coil(on(5.2,-68.2,.02), 1.0); crate(on(-7.6,-59.4,.1), 14, 1.5); take(-7.6,-59.4,1.5); bar(on(-3,-69,.15), on(3.6,-72.4,.3), .7, .24, w2); bar(on(-9,-79,.1), on(-3.4,-75.4,.2), .6, .2, w1)
sg_ = V(0,-95.6,0)   # her figurehead's empty place, and the anchor
with at_frame(on(11.5,-96,.6), 30, 58, 20, .52): anchor()
barrier(on(11.5,-96), 3, 4); barrier(on(8.8,-92.6), 1.6, 3); take(11.5,-96,4)

# ---- the Gun Deck ----
group('GunDeck')
def grating(x, y, w, d, z=0.0):
    with at_frame(V(x,y,z)): box(V(0,0,.0), w+.5, d+.5, .10, w4); face(dark, V(-w/2,-d/2,.115), V(w/2,-d/2,.115), V(w/2,d/2,.115), V(-w/2,d/2,.115)); [bar(V(-w/2+.2+i*.45,-d/2,.14), V(-w/2+.2+i*.45,d/2,.14), .14, .08, w6) for i in range(int(w/.45))]; [bar(V(-w/2,-d/2+.2+i*.45,.16), V(w/2,-d/2+.2+i*.45,.16), .14, .06, w6) for i in range(int(d/.45))]
grating(0,-45,3.4,2.6); grating(0,-25,3.4,2.6); grating(-5,6,3,3)
for x,y in ((-9.5,-21),(-10.8,-20),(10.5,-49.5),(11.6,-48.4)): barrel(V(x,y,0), U(0,90), False, 1.2); take(x,y,1.4); barrier(V(x,y), .9, 3)
rope_coil(V(3.6,-49.6,0), 1.0); rope_coil(V(-4.2,-20.2,0), .9); sack(V(-8,-19.6,0)); sack(V(-7.3,-20.4,0))
# ---- the Hold: a small maze of what she carried ----
group('Hold')
def stack(x, y, yaw, plan):
    with at_frame(V(x,y,0), yaw):
        for i,h in enumerate(plan):
            for z in range(h): crate(V((i-(len(plan)-1)/2)*1.62,U(-.12,.12),z*1.5), U(-7,7), 1.5)
        with of_kind('Barrier'): box(V(0,0,-1), len(plan)*1.62+.2, 1.8, 4, dark)
    take(x,y,len(plan)*.9)
for a in ((-12.4,-11.6,0,(3,2,1)),(-3,-9.6,80,(1,2)),(3.4,-2.6,8,(2,3,1)),(12.6,1.4,86,(2,2,3)),(-12.6,1.0,92,(3,2)),(-1.0,8.4,-10,(1,2,2)),(13.0,10.6,0,(3,2)),(9.6,-8.6,20,(1,1))): stack(*a)
for x,y,r in ((-6.4,-12.6,0),(-5.2,-13.2,20),(7.0,8.6,0),(8.2,9.4,30),(-8.6,11.4,0),(-14.2,8.2,0)): barrel(V(x,y,0), r, False, 1.15); barrier(V(x,y), .8, 3); take(x,y,1.2)
[sack(V(x,y,0), 1.1) for x,y in ((6.6,-1.6),(7.4,-2.6),(-9.4,-4.4),(-10.2,-3.6),(-9.2,-3.0),(4.2,6.8))]
net(V(-15.6,-6,5.6), V(-9.6,-7,6.4), 3.6); net(V(10,4,6.6), V(16,6,5.4), 3.2)
with at_frame(V(-11.8,6.6,0), 24):   # a cage, with whoever is still waiting for the customs man
    box(V(0,0,0), 2.4, 1.8, .2, w4); box(V(0,0,2.0), 2.4, 1.8, .2, w4); [bar(V(x,y,.2), V(x,y,2.0), .1, .1, i3, up=N) for x in [-1.1+.44*i for i in range(6)] for y in (-.8,.8)]; [bar(V(x,y,.2), V(x,y,2.0), .1, .1, i3, up=N) for x in (-1.1,1.1) for y in (-.4,0,.4)]; blob(V(0,0,.55), V(.42,.40,.36), [orange,oranged], 14); [blob(V(x,-.42,.72), V(.09,.09,.09), eye, 7) for x in (-.16,.16)]; barrier(V(0,0,0), 1.5, 3)
take(-11.8,6.6,1.8)
# ---- the Mess ----
group('Mess')
def mess_table(x, y, yaw):
    with at_frame(V(x,y,0), yaw):
        box(V(0,0,1.0), 4.4, 1.5, .16, [w3,w6]); [box(V(s*1.6,0,0), .24, 1.1, 1.0, w4) for s in (-1,1)]
        for s in (-1,1): box(V(0,s*1.45,.55), 4.2, .55, .12, [w2,w7]); [box(V(q*1.5,s*1.45,0), .2, .4, .55, w4) for q in (-1,1)]
        for i in range(4): q = V(-1.6+i*1.05,(-1)**i*.35,1.16); tube(q, q+Z*.05, .26, .30, st3, 9); (blob(q+Z*.1, V(.12,.2,.07), fw, 8) if i%2 else tube(q+V(.42,0,0), q+V(.42,0,.32), .1, .11, w6, 7))
        candle(V(0,0,1.16), .4); light(V(0,0,2.4), 'warm', 9, 4); barrier(V(-1.1,0,0), 1.5, 2, 6); barrier(V(1.1,0,0), 1.5, 2, 6)
    take(x,y,3)
for a in ((-9.5,24.4,90),(9.6,22.4,84),(-9.8,35.6,92),(9.4,37.6,96)): mess_table(*a)
def hammock(a, b, c=(sail,saild)):
    n = 8; d = b-a; f = V(-d.y,d.x).normalized(); P = lambda t,u: a.lerp(b,t)-Z*1.1*sin(pi*t)+f*u*.62*sin(pi*clamp(t*1.0))**.6+Z*.30*u*u*sin(pi*t)
    for i in range(n):
        for u0,u1 in ((-1,-.35),(-.35,.35),(.35,1)): q = [P(i/n,u0),P((i+1)/n,u0),P((i+1)/n,u1),P(i/n,u1)]; face(c[i%2], *q, k='Sway', sway=[(.06,1)]*4); face(c[1], *q[::-1], k='Sway', sway=[(.06,1)]*4)
for x,y in ((-15,20),(15.0,30),(-14.8,30),(14.8,41)): hammock(V(x,y-3.2,3.0), V(x,y+1.0,3.0), pick([(sail,saild),(nv1,nv2),(car,card)]))
with at_frame(V(0,41.6,0)):   # the galley: a stove that never went out, for reasons nobody asks about
    box(V(-4.6,0,0), 3.0, 1.9, 1.3, [i3,i1]); box(V(-4.6,-.98,.25), 1.3, .06, .7, k='Live', c=window2); tube(V(-4.6,.4,1.3), V(-4.6,.4,7.4), .32, .32, i3, 8); tube(V(-4.6,-.1,1.35), V(-4.6,-.1,2.1), .72, .82, [i1,i2], 10); disc(V(-4.6,-.1,2.0), Z, .74, gk2, 10); light(V(-4.6,-2.2,1.2), 'warm', 9, 5); barrier(V(-4.6,0,0), 1.9, 4); [tube(V(-6.6+.0,.2+i*.4,3.1-.1*i), V(-6.6,.2+i*.4,2.5), .05, .05, i3, 5) for i in range(3)]
take(-4.6,41.6,2.6)
# ---- the Great Cabin ----
group('Cabin')
def star8(c, r, k_='Live', n_=None):
    for a in around(8): r2_ = r*(1 if round(a/(pi/4))%2 == 0 else .55); [face(cc, c-N*.05, *( (c+V(cos(a+s*.42),0,sin(a+s*.42))*r*.3, c+V(cos(a),0,sin(a))*r2_) if s < 0 else (c+V(cos(a),0,sin(a))*r2_, c+V(cos(a+s*.42),0,sin(a+s*.42))*r*.3)), k=k_) for s,cc in ((-1,gold),(1,goldd))]
yb = 87.6; lim = W(yb)+.6   # the stern wall
for j in range(13):
    x = -lim; z0, z1 = CZ-.6+j*.8, CZ-.6+(j+1)*.8
    while x < lim-.05:
        e = min(lim, x+U(2,4.5)); m = (x+e)/2
        face(pick([pan1,pan2,pan1]) if j > 3 else pick([w1,w2,w7]), V(x+.02,yb,z0+.02), V(e-.02,yb,z0+.02), V(e-.02,yb,z1-.02), V(x+.02,yb,z1-.02)); face(w5, V(e,yb+.5,z0), V(x,yb+.5,z0), V(x,yb+.5,z1), V(e,yb+.5,z1)); x = e
for z,c in ((CZ+2.6,goldd),(CZ+9.8,w4)): bar(V(-lim,yb-.15,z), V(lim,yb-.15,z), .4, .4, c)
for x in (-12.2,-7.4,7.4,12.2):   # stern windows
    arc = [(-1.5,0),(1.5,0),(1.5,3.4),(1.2,4.3),(.65,4.9),(0,5.1),(-.65,4.9),(-1.2,4.3),(-1.5,3.4)]; q = V(x,yb-.12,CZ+3.1); face(glass, *[q+V(a,0,b) for a,b in arc], k='Live'); f = [q+V(a*1.08,-.12,b*1.03-.1) for a,b in arc]; [bar(u, v, .3, .3, gold, up=N) for u,v in zip(f,f[1:]+f[:1])]; [bar(q+V(a,-.1,0), q+V(a,-.1,4.6), .12, .14, w4, up=N) for a in (-.5,.5)]; [bar(q+V(-1.5,-.1,b), q+V(1.5,-.1,b), .12, .14, w4) for b in (1.3,2.6,3.8)]; light(q+V(0,-2.4,2.6), 'cold', 11, 4)
n = 8; P = lambda i,j: V(-2.9+5.8*i/n, yb-.35-.18*sin(i*1.5), CZ+9.6-7.4*j/6-(1.0*(1-abs(2*i/n-1)) if j == 6 else 0))   # the banner
for i in range(n):
    for j in range(6): face([car,carl][i%2] if j < 5 else card, P(i,j), P(i+1,j), P(i+1,j+1), P(i,j+1)); 
bar(V(-3.4,yb-.4,CZ+9.7), V(3.4,yb-.4,CZ+9.7), .3, .3, gold); [bar(P(0 if s < 0 else n,0)-N*.05, P(0 if s < 0 else n,6)-N*.05, .2, .1, gold, up=N) for s in (-1,1)]; star8(V(0,yb-.75,CZ+6.2), 2.0)
with at_frame(V(0,82.2,CZ)):   # the captain's table, laid for ten; nobody has come for a while
    box(V(0,0,1.05), 13.0, 2.4, .22, [w3,w2]); [box(V(x,0,0), .7, 1.6, 1.05, w4) for x in (-5.2,0,5.2)]
    face(car, V(-6.6,-.62,1.285), V(6.6,-.62,1.285), V(6.6,.62,1.285), V(-6.6,.62,1.285), k='Live'); [face(gold, V(-6.6,s*.62-.05,1.295), V(6.6,s*.62-.05,1.295), V(6.6,s*.62+.05,1.295), V(-6.6,s*.62+.05,1.295), k='Live') for s in (-1,1)]
    for x in (-4.9,-3.3,3.3,4.9): tube(V(x,0,1.28), V(x,0,1.5), .3, .1, gold, 7); [candle(V(x+o,0,1.5), .4+.16*(o == 0)) for o in (-.22,0,.22)]
    for x in (-4.1,0,4.1): light(V(x,-1.6,2.6), 'warm', 11, 5)
    h_ = Hull(3.6,1.3,.75, keel=1.55, strakes=5, seed=8)   # a model of her, before
    with at_frame(V(0,0,0), 90): h_.skin(0,1, miss=0, seglen=1.2, thick=.04); h_.deck(.05,.92,w=.3); h_.rails(0,1,gold,cap=.08)
    for x,hh in ((-.8,1.9),(.2,2.2),(1.0,1.6)): tube(V(x,0,2.1), V(x,0,2.1+hh), .05, .03, w4, 5); [face([sail,saild][j%2], *[V(x+.08+.16*(b == .5),y,2.3+hh*(.18+.27*j)+hh*.23*b) for y,b in ((-.46+.07*j,0),(.46-.07*j,0),(.40-.07*j,1),(-.40+.07*j,1))]) for j in range(3)]; [face(saild, *[V(x+.07,y,2.3+hh*(.18+.27*j)+hh*.23*b) for y,b in ((-.46+.07*j,0),(-.40+.07*j,1),(.40-.07*j,1),(.46-.07*j,0))]) for j in range(3)]
    for i in range(5):
        for s in (-1,1):   # red chairs
            if s < 0 and i == 2: continue
            with at_frame(V(-5+i*2.5,s*2.0,0), 0 if s < 0 else 180, 0, 0):
                box(V(0,0,.62), 1.0, 1.0, .16, w4); box(V(0,0,.78), .84, .84, .12, carl); bar(V(0,-.46,.7), V(0,-.60,2.5), 1.0, .14, w4, up=N); bar(V(0,-.36,.95), V(0,-.48,2.3), .74, .1, carl, up=N); [bar(V(a*.42,b*.42,0), V(a*.42,b*.42,.64), .12, .12, w5, up=N) for a in (-1,1) for b in (-1,1)]; [blob(V(a*.46,-.60,2.6), V(.1,.1,.13), gold, 7) for a in (-1,1)]
    with of_kind('Barrier'): box(V(0,0,-1), 14.0, 5.6, 4, dark)
for x,y in ((-8.6,60),(8.6,60),(0,72)):   # chandeliers from what is left of the roof
    chain([V(x,y,CZ+12.5),V(x,y,CZ+9.6)], .34, (goldd,gold)); chandelier(V(x,y,CZ+9.8), 2.0, 2.4)
for y in (58.5,71.5,84): pts = [V((-1+2*k/10)*(W(y)+1.0), y, CZ+8.6+3.6*cos((-1+2*k/10)*pi/2)) for k in range(11)]; path_tube(pts, .5, [w4,w1,w4,w1], 4); path_tube([p-Z*.42-N*.3 for p in pts], .12, [gold,goldd], 5, caps=False)
with at_frame(V(-13.2,60.8,CZ), 60):   # a sphere of brass rings that says where the sun is; it is wrong
    cyl(V(0,0,0), .8, .3, w4, .7, 10); cyl(V(0,0,.3), .16, 1.5, gold, .12, 8); c = V(0,0,3.0)
    for ax,ay in ((E,Z),(N,Z),(E,N),((E+N).normalized(),(Z*.9+E*.3-N*.3).normalized())): q = [c+(ax*cos(a)+ay*sin(a))*1.25 for a in around(18)]; path_tube(q+q[:1], .09, [gold,goldd], 5, caps=False)
    blob(c, V(.34,.34,.34), coin, 14, 'Live'); barrier(V(0,0,0), 1.3, 3)
take(-13.2,60.8,2)
def bookcase(x, y, yaw):
    with at_frame(V(x,y,CZ), yaw):
        box(V(0,.35,0), 3.0, .12, 4.6, w5); [bar(V(s*1.5,0,0), V(s*1.5,0,4.6), .16, .9, w4, up=N) for s in (-1,1)]
        for j in range(5):
            bar(V(-1.5,0,.12+j*1.1), V(1.5,0,.12+j*1.1), .9, .14, w4); b = -1.35
            while j < 4 and b < 1.2: w = U(.12,.26); h = U(.55,.88); (box(V(b+w/2,-.05,.2+j*1.1), w-.02, .5, h, pick([car,nv1,gk1,w6,goldd,teald])) if random.random() < .86 else None); b += w
        barrier(V(-.8,0,0), .8, 3, 6); barrier(V(.8,0,0), .8, 3, 6)
bookcase(-15.2,67.5,90); bookcase(-14.9,71.4,90); take(-15,69.5,3)
with at_frame(V(15.05,66.5,CZ+4.6), -90):   # the admiral, a good likeness
    box(V(0,.05,-1.7), 3.0, .12, 3.6, pan2)
    for a,b in (((-1.5,-1.7),(1.5,-1.7)),((1.5,-1.7),(1.5,1.9)),((1.5,1.9),(-1.5,1.9)),((-1.5,1.9),(-1.5,-1.7))): bar(V(a[0],-.1,a[1]), V(b[0],-.1,b[1]), .34, .34, gold, up=N)
    blob(V(-.1,-.10,-.1), V(.85,.16,.62), [orange,fg,oranged], 20); face(oranged, V(.6,-.2,-.1), V(1.25,-.2,-.65), V(1.2,-.2,.45)); blob(V(-.55,-.26,.10), V(.12,.05,.13), eye, 8); face(redd, V(-.85,-.27,-.28), V(-.5,-.27,-.34), V(-.55,-.27,-.26))
    with at_frame(V(-.25,-.12,.42), 0, 0, -8, .55): tricorn(1.0)
with at_frame(V(14.6,73.5,CZ), -90): box(V(0,0,0), 3.4, 1.2, 1.3, [w2,w4]); [tube(V(x,0,1.3), V(x,0,1.3+h), r, r*.6, c, 8) for x,h,r,c in ((-1.1,.9,.26,blue),(-.4,.6,.22,mintd),(.4,1.0,.18,gk1))]; skull(V(1.1,0,1.62), 10, .36, False); barrier(V(-.8,0,0), .9, 2, 6); barrier(V(.8,0,0), .9, 2, 6)
take(14.6,73.5,2.4)
for s in (-1,1):
    for y in (57.5,64,78): q = side(y,CZ+3.8,s,-.5); wall_lamp(q, E*-s, 1.5)
    chest(V(s*13.4,80.5,CZ), s*-60+180, 1.4); coins(V(s*12.0,79.0,CZ-.03), 1.0, .4, 30); barrier(V(s*13.4,80.5), 1.4, 2); take(s*13,80,2.4)
for i in range(16):   # a carpet from the stair to the table
    ya, yb_ = CY+.05+i*1.55, CY+.05+(i+1)*1.55; face([car,card][i%2], V(-1.8,ya,CZ+.035), V(1.8,ya,CZ+.035), V(1.8,yb_,CZ+.035), V(-1.8,yb_,CZ+.035), k='Live'); [face(gold, V(s*1.8-.1,ya,CZ+.045), V(s*1.8+.1,ya,CZ+.045), V(s*1.8+.1,yb_,CZ+.045), V(s*1.8-.1,yb_,CZ+.045), k='Live') for s in (-1,1)]
star_ = V(0,66,CZ+.05)

# ---- outside: her bow, the reef she lies on ----
group('Bow')
path_tube([V(0,-85,9.4),V(0,-92,11.5),V(.3,-101,15)], [.9,.7,.4], [w4,w1,w4,w5], 7); [path_tube([V(s*5.4,-85.5,9.0),V(s*2.6,-90.5,9.8),V(0,-94,11.4)], .30, [gold,goldd], 5) for s in (-1,1)]
def blocked(x, y, r): return land(x,y) > r*.4-1 or (abs(x) < W(clamp(y,Y0,Y1))+3.2+r and Y0-2 < y < Y1+4+r) or (abs(x) < 12+r and y < -84) or not free(x,y,r*.8)
def more(x, y, R, h, front):
    if random.random() < .5:
        q = D(U(0,tau))*R*U(.6,1.0); a, b = x+q.x, y+q.y
        if not blocked(a,b,1): group('Kelp_%s%s'%('S' if y < 0 else 'N','W' if x < 0 else 'E')); giant_kelp(on(a,b), U(14,24), U(.9,1.2), 3)
old_land = land
def land(x, y): return max(old_land(x,y), min(W(clamp(y,Y0,Y1))+3.5-abs(x), y-Y0+2, Y1+4-y))
reef_edge(blocked, extent=(-62,62,-124,112), extra=more, back=(7,15))
land = old_land
scatter(200, (-30,30,-118,-64), lambda x,y: True)
for i in range(130):   # and what grew inside her: along the walls, never in the way
    y = U(-82,44); s = pick([-1,1]); x = s*(W(y)-U(.2,1.0)); 
    if not free(x,y,1.0) or any(abs(y-p) < 2.8 for p,_ in ports_) or any(abs(y-b) < 1.2 for b,_ in bulk): continue
    group('Grown_%s'%('W' if s < 0 else 'E')); q = floor_(x,y,-.05); r = random.random(); take(x,y,1.0)
    if r < .3: rock(q, U(.7,1.3), .7, True, False)
    elif r < .8: pick([coral,coral,pipes,brain])(q, U(.7,1.4))
    else: tuft(q, U(1,1.7)) if y < -62 else pick([pipes,coral])(q, U(.8,1.2))
with of_kind('Far'):
    for i,(x,y,yaw,pi_,ro,L,t0,t1) in enumerate([(-96,-30,24,6,12,54,0,1),(98,14,-60,-5,-12,58,0,.85)]): group('Wreck%d'%i); far_wreck(on(x,y,-.8), yaw, pi_, ro, L, 150+i, t0, t1)
    tower_wall()
surface()

# ---- swimmers ----
frames[:] = [Matrix()]
with of_kind('Whale'): whale()
swim('Whale', V(4,4,42), (34,60), 116, .10, 1.6)
school('Fish1', 40, [(fg,fw),(fo,fg)]); school('Fish2', 40, [(fb,fw),(fb,wh3)], .45, (5,9,1.6)); swim('Fish1', V(0,-10,17), (28,54), 78, .1, 1.4); swim('Fish2', V(0,10,20), (30,66), -88, .5, 1.6)

# ---- for the scene ----
spots = [((-6,-78),(5,-75),(-4,-66),(3,-61),(9,-58.4),(-10,-57.6)),
         ((-6,-46),(6,-44),(-8,-38),(7,-34),(-6,-30),(5,-27),(9.5,-40),(-9,-25),(0,-29)),
         ((8,-13.4),(-8,-8),(8.4,-4),(-4.6,-3),(0,3),(6.6,3.6),(-6.4,8.6),(2.6,11.6),(-1.4,-14)),
         ((-4,20),(3.6,19),(-4.4,30),(4.4,28),(12.6,29.6),(-3,36),(4,35.6),(4,42),(-12.4,41.6))]
entries = [(0,-105),(-7,-49.5),(8,-13.6),(-8.5,18.4),(0,48.2)]
for i,(t,a,b) in enumerate(rooms):
    x, y = entries[i]; record('zone', floor_(x,y,.05), t)
    if i < 4:
        for u,v in spots[i]: record('spot', floor_(u,v,.03))
        y, gx = bulk[i]; group('Gate%d'%i); gateway(V(gx,y,0), 0, fill=2.7)
record('spawn', on(0,-105)); record('boss', V(0,68,CZ+.05))
for x,y in ((0,-105),(0,-84),(0,-70),(-3,-60),(-7,-49.5),(-5,-35),(6,-22),(8,-13.6),(7,1),(-3,4.6),(-8.5,18.4),(-4,30),(0,41),(0,48.2),(0,52.5),(0,68)): record('way', floor_(x,y) if not 50.5 < y < 54 else V(x,y,1.0), 'through')
for x,y,w in ((0,-100,9),(-4,-72,8),(5,-36,9),(-5,-2,9),(4,30,9),(-6,62,9),(7,70,9)): record('shaft', V(x,y,30), w)
for x,y in ((-8,-101),(10,-70),(-11,-18.6),(11,-14.6),(13.6,18.4)): record('bubbles', floor_(x,y,.2))
