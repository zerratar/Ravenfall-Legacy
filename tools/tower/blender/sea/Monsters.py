# The floor's monsters that no pack has: the crab, the lantern jelly, the figurehead, and what the cow and the bunny wear
# down here. Not a place: tower-sea-monsters.cs makes skinned prefabs of it. Every part is drawn round its own joint and
# named <monster>-<joint>; a joint's record says where it sits in its parent's (x|height|y, in Unity's axes). Heading +Y.
def joint(m, name, parent, p): group(m+'-'+name); records.append('joint|%.4f|%.4f|%.4f|%s|%s|%s'%(p.x,p.z,p.y,m,name,parent))
kind = 'Part'
def eye(p, r, look=N, lid=None):   # a ball with a pupil that looks the given way, and a heavy lid over it for those with opinions
    for f in icosphere(p, r, 2): face(bone, *f, k='Part')
    x, y = axes(look); q = ring(p+look*r*.80, x, y, r*.62, 8); face(eye_, *q, k='Part'); face(eye_, *ring(p+look*r*1.0, x, y, r*.45, 8), k='Part'); join(q, ring(p+look*r*1.0,x,y,r*.45,8), eye_, 'Part')
    w = p+look*r*1.02+Z*r*.18+x*r*.12; face(fw, *ring(w, x, y, r*.12, 5), k='Part')
    if lid:
        c, tilt = lid; rim = []; top = []
        for i in range(9): a = pi*i/8; d = V(cos(a),sin(a)*.95,0); rim.append(p+d*r*1.12+Z*r*(.10+tilt*cos(a))); top.append(p+d*r*.75+Z*r*.85)
        for i in range(8): face(c, rim[i], rim[i+1], top[i+1], top[i], k='Part')
        face(c, *top, k='Part')
eye_ = C['eye']; cr, crd, crl = red, redd, C['fo']

# ---- the crab ----
joint('crab','Body','',V(0,0,.66))
n = 18
def shell_ring(f, z, back=0): return [V(cos(a)*1.02*f*(1+.05*(sin(a) > .2)), (sin(a)*.70+.02)*f+back, z) for a in around(n)]
rs = [shell_ring(.55,-.26), shell_ring(.86,-.17), shell_ring(1.0,.02), shell_ring(.93,.17,-.01), shell_ring(.66,.34,-.05), shell_ring(.30,.42,-.09)]
for (a,b),c in zip(zip(rs,rs[1:]), ([sail,saild],[orange,crl],[cr,crd],[cr,cr,crl],[cr,crl])): join(a, b, c, 'Part')
face(sail, *reversed(rs[0]), k='Part'); face(crl, *rs[-1], k='Part')
for i in range(9):   # the points along his shell's front
    a = pi*(.12+.76*i/8); q = V(cos(a)*1.03,(sin(a)*.70+.02)*1.02,.06); d = V(cos(a),sin(a)*.8,.25).normalized(); tube(q-d*.05, q+d*.17, .085, .01, orange, 5, k='Part')
def barn_on(p, up, n_, r, s):
    x, y = axes(up)
    for i in range(n_):
        a, d = i*2.4, r*sqrt((i+.4)/n_); q = p+x*cos(a)*d+y*sin(a)*d; o = .075*s; a0, a1, a2 = ring(q-up*.05,x,y,o*1.5,6), ring(q+up*.10*s,x,y,o*.9,6), ring(q+up*.07*s,x,y,o*.5,6); join(a0,a1,[barn,barn,barnd],'Part'); join(a1,a2,bone,'Part'); face(hole,*a2,k='Part')
barn_on(V(-.42,-.18,.31), V(-.25,-.1,1).normalized(), 5, .17, 1); barn_on(V(.5,-.05,.27), V(.35,0,1).normalized(), 3, .12, .9)
for x,h,c in ((.06,.34,pink),(.22,.24,rose)): tube(V(x,-.22,.36), V(x*1.5,-.25,.42+h), .045, .035, c, 5, k='Part'); tube(V(x*1.3,-.24,.42+h*.5), V(x*1.3+.16,-.24,.42+h*.9), .035, .025, c, 5, k='Part')
for x in (-.13,.13): tube(V(x,.70,-.04), V(x*.7,.80,-.12), .06, .03, crd, 5, k='Part')
bar(V(-.24,.735,-.03), V(.24,.735,-.03), .05, .035, dark, 'Part')
for s,S in ((-1,'L'),(1,'R')):
    joint('crab','Eye'+S,'Body',V(s*.25,.50,.27)); tube(V(0,0,-.05), V(0,.05,.30), .07, .055, [crl,cr], 6, k='Part'); eye(V(0,.07,.40), .155, V(-s*.10,.95,.1).normalized(), (crd, -s*.30))
    joint('crab','Arm'+S,'Body',V(s*.80,.36,-.02)); path_tube([V(0,0,0),V(s*.22,.08,.05),V(s*.40,.30,.10)], [.13,.15,.12], [cr,crd,crl,cr], 7, 'Part')
    g = 1.18 if s > 0 else .86   # one claw is the big one
    joint('crab','Claw'+S,'Arm'+S,V(s*.42,.34,.11)); blob(V(s*.02*g,.26*g,0), V(.25,.34,.21)*g, [crd,cr,cr,crl], 26, 'Part', seed=5)
    path_tube([V(s*.10,.45,.0)*g,V(s*.14,.68,.02)*g,V(s*.02,.90,.03)*g], [.15*g,.12*g,.02], [cr,crl,cr,crd], 7, 'Part')
    for t in (.52,.62,.72): blob(V(s*.02,t,.02)*g, V(.045,.045,.045)*g, bone, 8, 'Part')
    joint('crab','Finger'+S,'Claw'+S,V(-s*.12,.42,.02)*g); path_tube([V(0,-.02,0)*g,V(-s*.09,.22,.02)*g,V(s*.03,.44,.03)*g], [.12*g,.09*g,.02], [crl,cr,crd,cr], 7, 'Part')
    for i,y in enumerate((.10,-.18,-.44)):
        k_ = 1-.08*i; joint('crab','Leg%s%d'%(S,i),'Body',V(s*(.84-.09*i),y,-.10)); tube(V(0,0,0), V(s*.52*k_,0,.26), .10, .085, [cr,crd,cr,crl], 6, k='Part')
        joint('crab','Shin%s%d'%(S,i),'Leg%s%d'%(S,i),V(s*.52*k_,0,.26)); path_tube([V(0,0,.02),V(s*.20,0,-.32),V(s*.24,0,-.80)], [.095,.07,.012], [cr,crl,cr,crd], 6, 'Part')

# ---- the lantern jelly: a glowing bell with a face, floating at head height ----
joint('jelly','Body','',V(0,0,1.75)); group('jelly-Body'); s = .72; n = 16
pr = [(.42,.90),(.78,.62),(1.0,.22),(1.08,-.14),(.98,-.30)]; rg = [[V(cos(a)*q,sin(a)*q,z-.10*(i%2)*(z < -.2))*s for i,a in enumerate(around(n))] for q,z in pr]
for i in range(n): face(jl, V(0,0,1.02*s), rg[0][i-1], rg[0][i], k='Part')
for j,(a,b) in enumerate(zip(rg,rg[1:])):
    for i in range(n): face([jl,jb,jb,jd][j] if i%2 else [jb,jb,jd,jb][j], a[i-1], b[i-1], b[i], a[i], k='Part')
face(window, *[v*.86+Z*.03 for v in reversed(rg[-1])], k='Part')
for x in (-1,1):   # a cross little face
    q = V(x*.30,.66,.14); eye(q*1.0, .115, V(x*.12,1,0).normalized()); bar(q+V(-x*.10,.10,.10), q+V(x*.14,.06,.19), .07, .05, purpled, 'Part')
path_tube([V(cos(a)*.11,.755,-.135+sin(a)*.06) for a in [.2+2.74*i/6 for i in range(7)]], .022, purpled, 4, 'Part', caps=False)
for i in range(5): a = i*tau/5+.5; blob(V(cos(a)*.42,sin(a)*.42-.05,.62), V(.10,.10,.05), jt, 9, 'Part')
def strand(a, d, l, w, c):
    m = 7; e = D(a+pi/2); prev = None
    for i in range(m+1):
        t = i/m; q = D(a)*d*(1-.2*t)*s+Z*(-l*t); x = (e*cos(t*3+a)+D(a)*sin(t*3+a))*w*(1-.75*t); now = (q-x, q+x, (.16*l*t*t, a+t*4))
        if prev: face(c[i%2], prev[0], prev[1], now[1], now[0], k='Part', sway=[prev[2],prev[2],now[2],now[2]])
        prev = now
for g in range(4):   # the arms, in four bunches so they can swing
    joint('jelly','Arms%d'%g,'Body',V(cos(g*pi/2+pi/4)*.30,sin(g*pi/2+pi/4)*.30,-.16))
    for i in range(3): strand(g*pi/2+pi/4+(i-1)*.55, .55, 1.15-.12*(i%2), .035, (jt,jb))
    strand(g*pi/2+pi/4, .12, 1.0, .10, (jl,jt))

# ---- the figurehead: carved, painted once, tired ----
ha, hb, dr, drd, sk, skd = goldd, gold, teal, teald, w6, w3
joint('figure','Base','',V(0,0,.0))   # the scroll she was nailed to the bow by, and stands on now
path_tube([V(0,.55-.62*cos(t)*(1-.09*t)-.05*t,.52+.46*sin(t)*(1-.09*t)) for t in [i*.48-1.0 for i in range(14)]], [.30-.016*i for i in range(14)], [w1,w2,w4,w2], 8, 'Part')
box(V(0,-.15,-.0), .95, .95, .16, [w4,w5]); box(V(0,-.15,.14), .72, .72, .14, gold)
for a in (0,1,2,3): d = D(a*pi/2+pi/4); path_tube([V(0,-.15,.30)+d*.10,V(0,-.15,.50)+d*.40,V(0,-.15,.85)+d*.26], [.10,.09,.03], [hb,ha], 5, 'Part')
joint('figure','Body','Base',V(0,-.12,.45))
prof = [(0,.44,.40),(.35,.40,.36),(.75,.30,.26),(1.0,.235,.20),(1.25,.30,.235),(1.45,.33,.23),(1.60,.20,.16)]; nn = 12
rr_ = [[V(cos(a)*rx*(1+.07*(i%2)*(z < .9)),sin(a)*ry*(1+.07*(i%2)*(z < .9))+.05*z*z*.3,z) for i,a in enumerate(around(nn))] for z,rx,ry in prof]
for j,(a,b) in enumerate(zip(rr_,rr_[1:])): join(a, b, [dr,drd] if j < 3 else ([hb,ha] if j == 3 else [dr,dr,drd] if j == 4 else sk), 'Part')
face(sk, *rr_[-1], k='Part'); face(w5, *reversed(rr_[0]), k='Part')
for z in (.98,): cyl(V(0,.02,z), .27, .09, hb, n=10, k='Part')
for x in (-.13,.13): blob(V(x,.225,1.33), V(.14,.10,.13), [dr,dr,drd], 14, 'Part')
blob(V(0,.27,1.46), V(.09,.05,.09), hb, 10, 'Part')
joint('figure','Head','Body',V(0,.08,1.58)); cyl(V(0,0,-.05), .10, .20, sk, n=8, k='Part'); blob(V(0,.03,.33), V(.215,.225,.265), [skd,sk,sk], 46, 'Part', seed=3)
for x in (-1,1):
    q = V(x*.085,.235,.355); face(eye_, *[q+V(u*.045,.018,v*.022) for u,v in ((-1,0),(0,1),(1,0),(0,-1))], k='Part'); bar(q+V(-x*.055,.02,.075), q+V(x*.06,.0,.050), .03, .022, w5, 'Part'); face(rose, *[V(x*.115,.235,.27)+V(u*.03,-.004*abs(u),v*.02) for u,v in ((-1,-1),(1,-1),(1,1),(-1,1))], k='Part')
bar(V(0,.22,.30), V(0,.285,.285), .045, .07, sk, 'Part'); path_tube([V(-.06,.243,.185),V(0,.258,.20),V(.06,.243,.185)], .013, redd, 4, 'Part')
for i in range(9):   # her hair, blown back for forty years
    a = pi+.18+(pi-.36)*i/8; d = V(cos(a),sin(a)*1.0,0); w = .10; path_tube([V(d.x*.10,d.y*.08,.58),V(d.x*.23,d.y*.24,.38),V(d.x*.28,d.y*.42-.05,.08),V(d.x*.30+.05*sin(i*2),d.y*.55-.18,-.22),V(d.x*.26,d.y*.52-.36,-.40)], [.07,.105,.10,.075,.02], [hb,ha,ha], 5, 'Part', flat=.8)
path_tube([V(cos(a)*.225,.02+sin(a)*.235,.455+.03*sin(a)) for a in around(12)]+[V(.225,.02,.455)], .035, [hb,ha], 5, 'Part', caps=False); starfish(V(.17,.20,.50), V(.5,.8,.35).normalized(), .11, star, 'Part')
joint('figure','ArmR','Body',V(.33,.06,1.42)); path_tube([V(0,0,0),V(.06,.32,.02),V(.0,.66,.06)], [.105,.085,.06], [dr,drd,dr], 7, 'Part'); cyl(V(0,0,0)-Z*.10, .13, .20, dr, .10, 8, 'Part'); path_tube([V(.0,.60,.055),V(-.01,.78,.075)], [.065,.07], sk, 6, 'Part'); tube(V(-.02,.80,.095), V(-.03,1.02,.105), .032, .02, sk, 5, k='Part')
for x in (.02,.055): tube(V(x,.80,.05), V(x-.01,.87,.02), .03, .025, skd, 5, k='Part')
ring_a = V(.0,.62,.058); tube(ring_a-N*.03, ring_a+N*.03, .085, .085, hb, 8, k='Part')
joint('figure','ArmL','Body',V(-.33,.04,1.42)); path_tube([V(0,0,0),V(-.24,-.06,-.28),V(-.03,.14,-.50)], [.105,.08,.06], [dr,drd,dr], 7, 'Part'); blob(V(.0,.15,-.51), V(.07,.07,.07), sk, 12, 'Part')
group('figure-Body'); barn_on(V(-.2,-.22,.55), V(-.6,-.75,.1).normalized(), 6, .16, .9); barn_on(V(.30,.02,.32), V(1,.2,.1).normalized(), 4, .12, .9)
for i in range(5): a = 3.6+i*.55; q = V(cos(a)*.36,sin(a)*.31,.42); face([grass,k2][i%2], q, q+D(a+pi/2)*.09, q+D(a)*.10-Z*.42, k='Part')

# ---- what the cow and the bunny wear down here: drawn round the middle of the face, looking +Y, one unit = the head's width ----
def goggles(m, w, c):
    joint(m,'Goggles','',V(0,0,0))
    for x in (-1,1):
        q = V(x*.27*w,.0,0); tube(q-N*.10, q+N*.06, .24, .24, c, 10, k='Part'); tube(q+N*.05, q+N*.08, .19, .19, glass, 10, k='Part')
    bar(V(-.10,.0,0), V(.10,.0,0), .08, .08, c, 'Part'); path_tube([V(cos(a)*.60,-.62+sin(a)*.62,.02) for a in [.10+pi*2*i/16-.0 for i in range(17)] if not (.12 < a/pi < .88)], .045, dark, 4, 'Part', caps=False)
goggles('cow',1.0,orange)
joint('cow','Snorkel','',V(0,0,0)); path_tube([V(.16,.10,-.42),V(.46,.10,-.45),V(.60,-.02,-.30),V(.62,-.10,.35),V(.62,-.12,.95)], .065, [yellow,orange,yellow], 7, 'Part'); tube(V(.62,-.12,.82), V(.62,-.12,1.02), .10, .10, red, 8, k='Part')
joint('cow','Weed','',V(0,0,0))
for i in range(7): a = i*.9; ribbon(V(-.5+.16*i,-.25,.42), D(a+pi/2), .75, .15, pick([(k1,k2),(gk1,gk2)]), lambda t: (.05*t,a), -.35, 'Part')
goggles('bunny',1.0,mint)
joint('bunny','Ring','',V(0,0,0))
def tor(i, j): a, b = i*tau/20, j*tau/8; return V(cos(a)*(.62+.19*cos(b)), sin(a)*(.62+.19*cos(b)), .19*sin(b))
for i in range(20):
    for j in range(8): face([red,sail][int(i//2.5)%2], tor(i,j), tor(i+1,j), tor(i+1,j+1), tor(i,j+1), k='Part')
