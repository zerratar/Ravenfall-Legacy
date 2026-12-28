# The Forum (parts 9-4 and 9-9), concept docs/mockups/tower/band9/concept-forum.jpg.
# One big square between two temples: in through the triumphal arch from the south, stalls on both sides (it has been market
# day for a thousand years), statues of the emperor doing everything well, and the rostra in the north where taxes are read out.
F = [V(-48,-62),V(48,-62),V(48,50),V(34,66),V(-34,66),V(-48,50)]; S0 = rect(-15,-104,15,-61.8)
def boxout(x, y, b): return max(b[0]-x, x-b[2], b[1]-y, y-b[3])
def outside(x, y): return min(boxout(x,y,(-48,-62,48,64)), boxout(x,y,(-15,-104,15,-60)), boxout(x,y,(-76,-36,-46,40)), boxout(x,y,(46,-36,76,40)))
group('Way'); floor(S0, 0, 2.0, seed=81); cliff(S0, 0, 26); carpet(V(0,-101), V(0,-74), 4.6); [inlay([V(s*8,-102),V(s*8,-64)], .26) for s in (-1,1)]
for s in (-1,1):
    balustrade(V(s*14.6,-103.6), V(s*14.6,-62.6), every=8); 
    for i,y in enumerate((-98,-88,-78)): cypress(V(s*11.8,y), 7.4, pot=True) if i%2 == 0 else urn(V(s*11.8,y), 1.1, stand=1.2)
balustrade(V(-14.6,-103.6), V(14.6,-103.6), every=7)

# ---- the triumphal arch ----
group('Arch')
def triumph(y):
    for s in (-1,1):
        wall(V(s*8.4-3.2,y), V(s*8.4+3.2,y), 11.4, 5.0, caps=False); 
        for f in (-1,1):
            for x in (5.9,10.9): column(V(s*x,y+f*3.1), 9.2, .62, block=False)
            bar(V(s*8.4-3.5,y+f*3.2,9.7), V(s*8.4+3.5,y+f*3.2,9.7), 1.5, .9, [m1,m2]); bar(V(s*8.4-3.6,y+f*3.4,9.2), V(s*8.4+3.6,y+f*3.4,9.2), 1.2, .14, g1, 'Gold'); banner(V(s*8.4,y+f*2.75,8.8), 2.3, 6.0, 0 if f < 0 else 180)
        fence(V(s*5.0,y-1.8), V(s*5.0,y+1.8), .4, 5) if False else None
        with of_kind('Barrier'): box(V(s*8.4,y,-1), 7.6, 8.0, 8, 0)
    arch_ring(V(0,y,6.2), E, 4.9, .9, 5.4, n=14)
    for f in (-1,1):   # over the arch, between the towers
        n = 14
        for i in range(n):
            x0, x1 = -cos(pi*i/n)*4.9, -cos(pi*(i+1)/n)*4.9; h0, h1 = 6.2+sin(pi*i/n)*4.9, 6.2+sin(pi*(i+1)/n)*4.9; q = [V(x0,y+f*2.5,h0),V(x1,y+f*2.5,h1),V(x1,y+f*2.5,11.4),V(x0,y+f*2.5,11.4)]; face(marble[i%4], *(q if f < 0 else q[::-1]))
        with gold(): arch_ring(V(0,y+f*2.75,6.2), E, 5.82, .2, .25, (g1,g3,g1,g2), 'Gold', 14)
        with gold(): [star_up(V(s*4.3,y+f*2.6,10.4), N*f, .6) for s in (-1,1)]
    cornice(V(-12.2,y,11.4), V(12.2,y,11.4), 6.2, h=.7); bar(V(-10.6,y,13.7), V(10.6,y,13.7), 5.0, 2.8, [m1,m2,m2,m2]); cornice(V(-11,y,15.1), V(11,y,15.1), 5.4, h=.5)
    with gold():
        for f in (-1,1): [leaf_wall(V(s*(.5+.85*j),y+f*2.55,13.2+.05*j*j), N*f, s*f, 1.0) for s in (-1,1) for j in range(7)]
    with at_frame(V(0,y,16.0), 0): person(V(0,0,0), 0, 3.0, 'raise', (m2,m1,m1,m6), (r1,r2), hold='cup', crown=True)
    for s in (-1,1): lion(V(s*8.0,y,16.0), 0, .8, plinth=0, block=False)
triumph(-66)

# ---- the square ----
group('Square'); floor(F, 0, 2.7, seed=82); cliff(F, 0, 30, skip=(1,)); c = V(0,-8); sun_mosaic(c, 13.5)
annulus(c, 15.4, 15.7, (g1,g2), 64, .04, 'Gold'); annulus(c, 18.6, 18.9, (g1,g2), 64, .04, 'Gold'); annulus(c, 15.7, 18.6, (pv3,sd4), 64, .025)
n = 44   # a ring of keys, in brick red as in the old days
for i in range(n):
    a = i*tau/n; d, e = D(a), D(a+pi/2); u = tau*17.1/n; q = [(0,.3),(0,2.4),(.74,2.4),(.74,1.0),(.38,1.0),(.38,1.7)]; inlay([c+D(a+x*tau/n)*(15.95+y*.96) for x,y in q], .3, .045, t1, k='Live')
for s in (-1,1): inlay([V(s*3.0,-60),V(s*3.0,-28)], .3); inlay([V(s*3.0,12),V(s*3.0,38)], .3); inlay([V(s*20,-8),V(s*44,-8)], .3)
rail = [((48,-61.4),(16,-61.4)),((-16,-61.4),(-48,-61.4)),((-47.4,-61),(-47.4,-37)),((47.4,-61),(47.4,-37)),((-47.4,38),(-47.4,50)),((47.4,38),(47.4,50))]
[balustrade(V(*a), V(*b), every=8) for a,b in rail]
bridge = V(0,-62)

# ---- the two temples: Commerce in the west, Admiration (of the emperor) in the east ----
group('Temples')
for s in (-1,1):
    slab(V(s*61,2,-26), 32, 78, 29.4, [m2,m3,m2,m3], pv3); 
    with of_kind('Solid'): stair(V(s*36,2,0), V(s*45.4,2,3.4), 17, 14, carpet=4.5, walk_=False)
    with of_kind('Barrier'): box(V(s*45,2,-1), 19, 21, 8, 0); box(V(s*61,2,-1), 32, 78, 8, 0)
    temple(V(s*49.5,2,3.4), 90 if s < 0 else -90, 28, 20, 11.5, 8, 2, block=False)
    for y in (-26,30): house(V(s*58,y,3.4), 90 if s < 0 else -90, 12, 11, 2, shutters=(teal1,teal2) if s < 0 else (blu1,blu2), block=False, balcony=True)
    for y in (-14.5,18.5): lion(V(s*42.4,y), 90 if s < 0 else -90, 1.05) if False else person_on(V(s*41.5,y)) if False else None
def himself(p, yaw, s, pose, hold=None, robe=(r1,r2), h=3.0):   # the emperor, on a plinth of his own
    slab(p, 5.0, 5.0, .5, m2, m1); slab(p+Z*.5, 3.9, 3.9, h-1.0, [m1,m2,m1,m2], m1); slab(p+Z*(h-.5), 4.5, 4.5, .5, m1, m1); slab(p+Z*(h-.72), 4.1, 4.1, .22, g1, g1, 'Gold'); barrier(p, 3.0, 5)
    with at_frame(p, yaw): [leaf_wall(V(x*(.14+.3*j),-1.97,h*.42+.07*j*j), -N, x, .42) for x in (-1,1) for j in range(5)] if State.kind != 'x' else None
    with gold(): pass
    person(p+Z*h, yaw, s, pose, (m3,m2,m1,m6), robe, hold=hold, crown=True)
group('Himself')
himself(V(-37,-20), 65, 4.0, 'point'); himself(V(37,-20), -65, 4.0, 'stand', 'scroll', (mag1,mag2)); himself(V(-37,27), 115, 3.6, 'raise', 'cup', (gp1,gp3)); himself(V(37,27), -115, 3.6, 'raise', 'spear')
himself(V(0,20.5), 0, 0.42, 'point', None, (r1,r2), 2.2)   # the budget ran out

# ---- market day ----
def stall(p, yaw, c, goods, w=4.6):
    with at_frame(p, yaw):
        for x in (-w/2+.15,w/2-.15): [bar(V(x,y,0), V(x,y,2.5+(.55 if y > 0 else 0)), .16, .16, b2, up=N) for y in (-1.2,1.1)]
        awning(V(0,1.25,3.15), w+.4, 2.7, c, 0, .7); box(V(0,-.4,0), w-.3, 1.3, .95, [b2,b4,b2,b1]); face(c[0], V(-w/2+.1,-1.09,.98), V(w/2-.1,-1.09,.98), V(w/2-.1,.28,.98), V(-w/2+.1,.28,.98), k='Live'); face(c[0], V(-w/2+.1,-1.1,.4), V(w/2-.1,-1.1,.4), V(w/2-.1,-1.1,.98), V(-w/2+.1,-1.1,.98), k='Live'); bar(V(-w/2+.1,-1.12,.42), V(w/2-.1,-1.12,.42), .05, .1, g1, 'Gold')
        for i in range(9): rose(V(-w/2+w*(i+.5)/9,-1.5,2.38+.05*(i%2)), .13, (wh,cl1)); blob(V(-w/2+w*(i+.5)/9,-1.46,2.28), V(.2,.12,.12), lf1, 7, 'Live')
        for i in range(4): x = -w/2+.7+(w-1.4)*i/3; goods(V(x,-.45,.98), i)
        crate(V(-w/2-.75,.3), 8, .95); basket(V(w/2+.75,-.2), pick(['apples','oranges','bread','grapes']), 1.1)
        with of_kind('Barrier'): box(V(0,-.1,-1), w+2.4, 3.0, 3, 0)
def fruit(p, i): basket(p, ['grapes','oranges','apples','oranges'][i], .8)
def food(p, i): (cheese(p, 1.5), None)[1] if i%2 == 0 else (bread(p, 1.4), bread(p+V(.1,.35,0), 1.2, 30))
def pots(p, i): amphora(p, .75+.1*(i%2), [(t1,t2,t1,t3),(teal1,teal2,teal1,blu1),(t3,t1,t2,t1),(gp2,gp1,gp2,gp3)][i])
def suns(p, i): star_up(p+V(0,-.1,.62), -N, .5) if i%2 else (cyl(p, .3, .06, g1, n=10, k='Gold'), blob(p+Z*.34, V(.28,.28,.28), [g2,g1,g3], 12, 'Gold'))
def cloths(p, i): [box(p+Z*(.17*j), .8, .8, .16, pick([[r1,r3],[teal1,teal2],[gp1,gp2],[blu1,blu3],[g1,g2]]), 'Live') for j in range(3+i%2)]
def noses(p, i): [blob(p+V(U(-.3,.3),U(-.3,.3),.14), V(.12,.20,.16), [m3,m2,m1], 8, 'Live') for _ in range(4)]   # genuine, from statues. All sizes
group('Market_W'); st = [(r1,cl1),(teal1,cl1),(g1,cl1),(blu1,cl1),(gp1,cl1)]
for i,(y,g) in enumerate(((-52,fruit),(-42,pots),(-32,food),(38,cloths),(47,suns))): stall(V(-40,y), 90, st[i%5], g)
group('Market_E')
for i,(y,g) in enumerate(((-52,cloths),(-42,noses),(-32,fruit),(38,food),(47,pots))): stall(V(40,y), -90, st[(i+2)%5], g)
group('Market_M')
for x,y,yaw,g,k in ((-25,-50,160,food,0),(25,-50,200,suns,2),(-25,30,60,fruit,3),(25,30,-60,cloths,1)): stall(V(x,y), yaw-180 if abs(y) > 40 else yaw, st[k], g)
for x,y in ((-30,-38),(30,-38),(-27,12),(27,12)): olive(V(x,y), 4.8, 1.05, pot=True, fruit=True)
for x,y in ((-18,-57),(18,-57),(-32,55),(32,55)): cypress(V(x,y), 8.4, pot=True)
feast(V(-13,-46), 12, 6, 1.5); feast(V(14,-44), -14, 6, 1.5); parasol(V(-13.2,-43.4), 2.0, 3.2); parasol(V(14.4,-41.2), 2.0, 3.2, (teal1,cl1))

# ---- the rostra, and the tax man's desk ----
group('Rostra'); r0 = V(0,52); poly = [V(-19,44),V(19,44),V(24,65.4),V(-24,65.4)]
floor(poly, 1.8, 2.0, seed=83); cliff(poly, 1.8, 1.8, arches=False, trim_=True); stair(V(0,37.6,0), V(0,44,1.8), 16, 7, carpet=4.4); sun_mosaic(V(0,54.5,1.8), 7.5)
for a,b in (((-9.6,44.4),(-18.8,44.4)),((9.6,44.4),(18.8,44.4)),((-19.3,44.6),(-23.8,64.6)),((19.3,44.6),(23.8,64.6))): balustrade(V(*a,1.8), V(*b,1.8))
for x in (-20,-12,-4,4,12,20): column(V(x,64.4,1.8), 8.4, .6)
bar(V(-21,64.4,10.7), V(21,64.4,10.7), 1.5, 1.0, [m1,m2]); bar(V(-21,64.4,10.1), V(21,64.4,10.1), 1.56, .16, g1, 'Gold'); [swag(V(-20+8*i,64.0,10.0), V(-12+8*i,64.0,10.0), 1.9) for i in range(5)]; [banner(V(x,63.6,9.6), 1.9, 5.4) for x in (-16,16)]
def coins(p, r=1.0, n=26):
    with gold(): blob(p+Z*.1*r, V(r,r,.55*r), [g2,g1,g3], 16); [cyl(p+V(cos(i*2.4)*r*sqrt(i/n),sin(i*2.4)*r*sqrt(i/n),.55*r*(1-i/n)+.02), .13, .05, pick([g1,g3]), n=7) for i in range(n)]
for x,y,r in ((-14.6,60,1.5),(-12,61.4,1.0),(14.8,59.4,1.3),(12.4,61.2,1.6),(-16.4,56.8,.8)): coins(V(x,y,1.8), r); barrier(V(x,y,1.8), r)
box(V(11,49,1.8), 3.0, 1.4, 1.0, [b2,b4]); [box(V(11-.9+.6*i,49,2.8), .5, .6, .2+.18*i, scr1, 'Live') for i in range(4)]; barrier(V(11,49,1.8), 1.7)
with at_frame(V(-11,49,1.8), 0): bar(V(0,0,0), V(0,0,2.8), .16, .16, g1, 'Gold', up=N); bar(V(-1.3,0,2.7), V(1.3,0,2.5), .12, .12, g1, 'Gold'); [cyl(V(x,0,z), .5, .1, g3, .62, 10, 'Gold') for x,z in ((-1.3,1.5),(1.3,1.1))]; [tube(V(x+q,0,z+.1), V(x,0,z+1.15), .02, .02, g2, 4) for x,z in ((-1.3,1.5),(1.3,1.3)) for q in (-.45,.45)]
barrier(V(-11,49,1.8), 1.2)
for x in (-7,7): brazier(V(x,46,1.8), 1.8)

# ---- out in the clouds: the city it is the middle of ----
group('Far'); far_town(V(0,132,4), 0, 14, 30, 26, 3); far_town(V(-98,86,0), 40, 11, 22, 18, 1); far_town(V(102,84,2), -45, 11, 22, 20, 2); far_town(V(-92,-84,-4), 120, 8, 16, 12, 4)
for x,y,yaw in ((-62,-78,35),(64,-80,-35),(0,98,0)): far_arches(V(x,y,-4), yaw, 7, 28, 10)
group('Sky'); clouds(outside, -10, 8, count=170, bounds=175)
the_sun(6.5); the_chain(80)
record('spawn', V(0,-99,.09)); record('boss', V(0,-8,.09)); record('sun', V(0,20,62), 6.5); [record('chain', V(sx*62,20+sy*56,34)) for sx in (-1,1) for sy in (-1,1)]
for w,ps in {'way':((0,-96),(0,-74),(0,-58),(0,-28),(0,14)), 'west':((0,-58),(-19,-44),(-26,-26),(-30,-6),(-26,20),(-13,34),(0,35.6)), 'east':((0,-58),(19,-44),(26,-26),(30,-6),(26,20),(13,34),(0,35.6))}.items():
    for x,y in ps: record('way', V(x,y,.03), w)
for x,y,z in ((0,35.6,0),(0,46,1.8),(0,58,1.8)): record('way', V(x,y,z), 'rostra')
for x,y,z in ((-4,-84,0),(4,-80,0),(-6,-56,0),(7,-55,0),(-20,-41,0),(21,-39,0),(0,-38,0),(-9,-33,0),(10,-32,0),(-22,-26,0),(23,-25,0),(-24,-10,0),(24,-9,0),(-29,1,0),(29,2,0),(-16,8,0),(16,8,0),(-9,18,0),(9,19,0),(-19,21,0),(19,21,0),(-32,-46,0),(32,-46,0),(-33,14,0),(33,14,0),(-15,37,0),(15,37,0),(-6,55,1.8),(6,56,1.8),(-31,44,0),(31,44,0)): record('spot', V(x,y,z+.05))
