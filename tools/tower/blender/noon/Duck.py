# The duck of floors 7 and 8, on holiday: sunglasses, a laurel wreath somebody will miss, and a rubber ring. One of them hides
# in every place of floor 9 (tower-noon-ducks.cs puts them there). It sits on the origin and looks toward -Y, a good metre tall.
group('Duck'); State.kind = 'Live'
yl, yd, yk = g3, sun1, g1
def egg(rows, c, mid=V(0,0,0), n=12):   # rows of (radius along X, along Y, height, forward)
    rings = [[mid+V(cos(a)*rx, sin(a)*ry-f, z) for a in around(n)] for rx,ry,z,f in rows]
    for i,(a,b) in enumerate(zip(rings, rings[1:])):
        for j in range(n): face(col(c,i), a[j-1], a[j], b[j], b[j-1])
    face(col(c,0), *reversed(rings[0])); face(col(c,len(rows)-2), *rings[-1])
def both(c, *p): face(c, *p); face(c, *p[::-1])
egg(((.24,.32,0,0),(.42,.55,.12,.01),(.47,.62,.30,.01),(.42,.56,.46,.03),(.27,.36,.58,.10)), [yk,yk,yl,yl])
for s in (-1,1): both(yk, V(s*.44,-.18,.42), V(s*.55,.05,.36), V(s*.52,.42,.46), V(s*.47,.10,.20))
t = [V(-.20,.46,.36), V(.20,.46,.36), V(0,.80,.70)]; u = V(0,.50,.54); both(yk, t[0], t[2], t[1]); face(yl, t[0], u, t[2]); face(yl, u, t[1], t[2])
hm = V(0,-.14,.86)
egg(((.10,.10,-.24,0),(.24,.24,-.14,0),(.29,.29,.02,0),(.23,.23,.20,0),(.08,.08,.28,0)), yl, hm)
bar(hm+V(0,-.22,-.05), hm+V(0,-.42,-.06), .22, .07, or1); bar(hm+V(0,-.22,-.10), hm+V(0,-.37,-.115), .17, .045, t3)
# sunglasses, a little down the bill
for s in (-1,1):
    q = hm+V(s*.125,-.292,.055); f = [q+V(cos(a)*.105,-abs(cos(a))*-.0-.012+s*cos(a)*.035,sin(a)*.080) for a in around(9)]; both(dark, *f)
    both(w4, q+V(-.05,-.022,.035), q+V(-.015,-.022,.045), q+V(-.045,-.022,-.01)); bar(q+V(s*.09,.02,.03), hm+V(s*.29,.02,.05), .022, .03, dark)
bar(hm+V(-.05,-.31,.07), hm+V(.05,-.31,.07), .02, .028, dark)
# the wreath
for i in range(16):
    a = pi/2+.35+(tau-.7)*i/15; p = hm+V(cos(a)*.27, sin(a)*.27, .13+.05*sin(a)); o_ = V(cos(a),sin(a),.9).normalized(); d = V(-sin(a),cos(a),0)*(1 if cos(a) > 0 else -1)*-1
    both(g2 if i%2 else lf1, p, p+o_*.07+d*.05, p+o_*.10+d*.15, p+o_*.02+d*.08)
# the ring
R, r = .60, .135
for i in range(16):
    a, b = i*tau/16, (i+1)*tau/16; ra = [V(cos(a)*(R+cos(k)*r)*.92, sin(a)*(R+cos(k)*r)*1.12, .22+sin(k)*r) for k in around(8)]; rb = [V(cos(b)*(R+cos(k)*r)*.92, sin(b)*(R+cos(k)*r)*1.12, .22+sin(k)*r) for k in around(8)]
    for k in range(8): face((rose1,wh)[i//2%2], ra[k-1], rb[k-1], rb[k], ra[k])
