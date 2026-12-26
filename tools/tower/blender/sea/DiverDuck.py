# The duck of floor 7, dressed for floor 8: somebody gave it a diving helmet. One of them hides in every place of the floor
# (tower-sea-ducks.cs puts them there). It sits on the origin and looks toward -Y, a good metre tall.
group('Duck')
def lathe(rows, c, mid=V(0,0,0), n=12, k='Live'):   # rows of (radius along X, along Y, height, forward)
    rings = [[mid+V(cos(a)*rx, sin(a)*ry-f, z) for a in around(n)] for rx,ry,z,f in rows]
    for i,(a,b) in enumerate(zip(rings, rings[1:])):
        for j in range(n): face(c[i] if isinstance(c, list) else c, a[j-1], a[j], b[j], b[j-1], k=k)
    face(c[0] if isinstance(c, list) else c, *reversed(rings[0]), k=k); face(c[-1] if isinstance(c, list) else c, *rings[-1], k=k)
# the body, its tail up
lathe(((.24,.32,0,0),(.42,.55,.12,.01),(.47,.62,.30,.01),(.42,.56,.46,.03),(.27,.36,.58,.10)), [ye2,ye1,ye1,yellow,yellow])
for s in (-1,1):   # wings held close
    w = [V(s*.44,-.18,.42), V(s*.53,.05,.36), V(s*.50,.42,.44), V(s*.47,.10,.20)]
    face(ye2, *(w if s > 0 else w[::-1])); face(ye2, *(w[::-1] if s > 0 else w))
t = [V(-.20,.46,.36), V(.20,.46,.36), V(0,.80,.68)]; u = V(0,.50,.54)
face(ye1, t[0], t[2], t[1]); face(yellow, t[0], u, t[2]); face(yellow, u, t[1], t[2])
# the head, seen through the window
hm = V(0,-.14,.93)
lathe(((.10,.10,-.20,0),(.21,.21,-.12,0),(.25,.25,.02,0),(.19,.19,.17,0),(.07,.07,.24,0)), yellow, hm, 10)
bar(hm+V(0,-.20,-.05), hm+V(0,-.375,-.07), .20, .07, orange, k='Live'); bar(hm+V(0,-.20,-.09), hm+V(0,-.34,-.115), .16, .04, oranged, k='Live')
for s in (-1,1): disc(hm+V(s*.105,-.232,.05), V(s*.38,-1,.12), .050, eye, 8, k='Live'); disc(hm+V(s*.112,-.244,.068), V(s*.38,-1,.12), .017, lamp, 6, k='Live')
# the helmet: a copper pot open at the front, a ring round the window with a bolt here and there, a collar and a tap on top
R, HO = .43, []
for i in range(9):
    phi = .62+(pi-.62)*i/8; HO.append([hm+V(cos(a)*sin(phi)*R, -cos(phi)*R, sin(a)*sin(phi)*R) for a in around(14)])
for i,(a,b) in enumerate(zip(HO, HO[1:])):
    for j in range(14): face([goldd,gold,gold,goldd,gold,gold,goldd,goldd][i], a[j-1], b[j-1], b[j], a[j], k='Live'); face(rust, a[j], b[j], b[j-1], a[j-1], k='Live')
q, w = sin(.62)*R, hm.y-cos(.62)*R
ringpts = [V(cos(a)*q, w, hm.z+sin(a)*q) for a in around(14)]
for a,b in zip(ringpts, ringpts[1:]+ringpts[:1]): bar(a, b, .075, .075, goldd, k='Live')
for i in range(0,14,2): blob(ringpts[i]+V(0,-.045,0), V(.032,.028,.032), [gold], 6, 'Live')
for s in (-1,1): disc(hm+V(s*(R+.012),.02,.03), V(s,0,0), .15, aqua, 8, k='Live'); [bar(hm+V(s*(R+.0),.02+cos(a)*.15,.03+sin(a)*.15), hm+V(s*(R+.0),.02+cos(a+tau/8)*.15,.03+sin(a+tau/8)*.15), .05, .05, goldd, k='Live') for a in around(8)]
lathe(((.40,.40,-.10,0),(.46,.46,-.04,0),(.46,.46,.02,0),(.36,.36,.07,0)), [goldd,gold,gold,goldd], V(0,-.12,.59), 14)
cyl(hm+Z*(R-.03), .07, .13, goldd, n=8, k='Live'); bar(hm+V(-.12,0,R+.11), hm+V(.12,0,R+.11), .045, .045, red, k='Live')
# the hose, which goes nowhere in particular
path_tube([hm+V(0,.36,.10), hm+V(.06,.60,.10), hm+V(.20,.74,-.20), hm+V(.42,.72,-.62), V(.72,.52,.05), V(.98,.10,.045), V(.86,-.32,.045)], [.05]*7, card, 7, k='Live')
