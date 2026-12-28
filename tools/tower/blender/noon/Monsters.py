# The floor's monsters that no pack has: the sour grapes, and what everybody else wears and carries (snakes for hair, scrolls,
# the tax book, the emperor's crown and staff, the golden calf's garland, the messenger bunny's sandals). Not a place:
# tower-noon-monsters.cs makes prefabs of it. Every part is drawn round its own joint and named <monster>-<joint>; a joint's
# record says where it sits in its parent's (x|height|y, in Unity's axes). Heading +Y.
def joint(m, name, parent, p): group(m+'-'+name); State.kind = 'Part'; State.records.append('joint|%.4f|%.4f|%.4f|%s|%s|%s'%(p.x,p.z,p.y,m,name,parent))
def path(pts, rs, c, n=6, caps=True):
    for i in range(len(pts)-1): tube(pts[i], pts[i+1], rs[i], rs[i+1], c, n, caps=caps and i in (0,len(pts)-2))
def eye(p, r, look=N, lid=None):
    ball(p, r, [wh,wh,cl1], 10, 6); x = V(look.y,-look.x,0).normalized(); y = look.cross(x)*-1; q = p+look*r*.9
    face(dark, *[q+look*r*.10+x*cos(a)*r*.48+y*sin(a)*r*.48 for a in around(8)]); face(dark, *[q+look*r*.10+x*cos(a)*r*.48+y*sin(a)*r*.48 for a in around(8)][::-1]); w = q+look*r*.14+Z*r*.2+x*r*.14; f = [w+x*cos(a)*r*.14+y*sin(a)*r*.14 for a in around(5)]; face(wh, *f); face(wh, *f[::-1])
    if lid: c, tilt = lid; bar(p+x*-r*1.15+Z*r*(.72-tilt)+look*r*.62, p+x*r*1.15+Z*r*(.72+tilt)+look*r*.62, r*.62, r*.36, c)

# ---- sour grapes: a bunch that has been out in the sun for a thousand years ----
joint('grape','Hips','',V(0,0,.42)); blob(V(0,0,.0), V(.12,.12,.12), gp3, 9)
joint('grape','Body','Hips',V(0,0,.0)); r_ = random.Random(4)
for z,R_,n,s in ((.02,.10,3,.15),(.20,.24,6,.17),(.40,.36,9,.18),(.62,.42,10,.185),(.84,.38,9,.18),(1.02,.22,6,.17),(1.12,.0,1,.16)):
    for i in range(n): a = i*tau/n+z*3; q = V(cos(a)*R_,sin(a)*R_*.9,z+r_.uniform(-.03,.03)); ball(q, s*r_.uniform(.92,1.08), r_.choice([[gp1,gp1,gp2],[gp2,gp1,gp1],[gp1,gp3,gp1]]), 8, 5)
for x in (-1,1): eye(V(x*.175,.46,.72), .125, V(x*.12,1,0).normalized(), (gp3, -x*.30))
path([V(cos(a)*.15,.565-abs(cos(a))*.03,.44+sin(a)*.08) for a in [.3+2.54*i/6 for i in range(7)]], [.026]*7, dark, 5)
face(wh, V(-.05,.60,.50), V(.0,.60,.50), V(-.025,.60,.44)); face(wh, V(.0,.60,.50), V(-.05,.60,.50), V(-.025,.60,.44))
path([V(0,0,1.2),V(.02,-.02,1.36),V(.10,-.03,1.50)], [.05,.04,.055], b2, 6)
for a,l in ((.5,.42),(2.3,.46),(4.1,.40)):
    d, e = D(a), D(a+pi/2); q = V(0,0,1.27); f = [q, q+d*l*.45-e*l*.42+Z*.06, q+d*l-Z*.10, q+d*l*.45+e*l*.42+Z*.06]; face((lf1,lf2,lf3)[int(l*50)%3], *f); face(lf3, *f[::-1]); 
for s,S in ((-1,'L'),(1,'R')):
    joint('grape','Arm'+S,'Body',V(s*.44,.10,.66)); path([V(0,0,0),V(s*.16,.04,-.05),V(s*.28,.14,.02),V(s*.36,.24,.0)], [.04,.034,.03,.022], [lf3,c2], 6); d = V(s*.6,.8,0).normalized(); e = V(-d.y,d.x); q = V(s*.36,.24,.0); f = [q-d*.03, q+d*.12-e*.13, q+d*.32, q+d*.12+e*.13]; face(lf2, *f); face(lf1, *f[::-1])
    joint('grape','Leg'+S,'Hips',V(s*.13,0,-.02)); path([V(0,0,0),V(s*.02,.02,-.18),V(s*.02,0,-.34)], [.045,.04,.035], [lf3,c2], 6); blob(V(s*.03,.07,-.36), V(.10,.17,.06), b2, 10, seed=3); [bar(V(s*.03-.10,y,-.31), V(s*.03+.10,y,-.31), .04, .05, b4) for y in (.05,.14)]
joint('grape','Puddle','',V(0,0,.02)); face(wine, *[D(a)*(1.0+.16*sin(a*3)+.1*sin(a*5+1)) for a in around(20)])

# ---- Stheno's hair, up in a towel as far as that goes ----
joint('gorgon','Hair','',V(0,0,0))
ball(V(0,-.02,.13), .128, [snk1,snk2,lf3], 10, 6)
for i in range(17):
    a = i*2.4; f_ = sqrt((i+.5)/17); b = V(cos(a)*.115*f_,sin(a)*.115*f_-.02,.235-.13*f_*f_); out_ = V(cos(a),sin(a)*.9-.10,0); L = .10+.13*f_+.05*((i*7)%5)/5; up = .26-.13*f_+.05*((i*3)%4)/4; ph = i*1.3; e = V(-sin(a),cos(a)); cc = [(snk1,snk2),(snk2,snk1),(lf3,snk1)][i%3]
    if out_.y > .55 and f_ > .75: continue   # not before her eyes
    pts = [b+out_*L*(t+.25*sin(t*3))+Z*(up*sin(t*2.3))+e*.050*sin(t*7+ph)*t for t in [j/7 for j in range(8)]]; path(pts, [.036,.036,.034,.032,.029,.027,.025,.030], list(cc), 6)
    d = (pts[-1]-pts[-2]).normalized(); h = pts[-1]+d*.03; blob(h, V(.044,.044,.034)+V(abs(d.x),abs(d.y),0)*.018, list(cc), 8, seed=2); sd = d.cross(Z).normalized()
    for s in (-1,1): ball(h+sd*s*.027+Z*.022+d*.012, .014, wh if i%4 else rose2, 5, 3)
    if i == 3: lathe(h+Z*.012, [(.055,0,teal1),(.05,.03,cl1),(.02,.055,teal1)], 7)   # one of them takes bathing seriously

# ---- things to carry: each stands on its grip, its long side up ----
joint('senator','Scroll','',V(0,0,0)); tube(V(-.0,0,-.26), V(0,0,.26), .055, .055, [scr1,scr2,scr1], 8); [tube(V(0,0,s*.26), V(0,0,s*.33), .028, .034, g1, 6) for s in (-1,1)]
joint('senator','Page','',V(0,0,0))   # forty parts, and this is the first
pp = [(0,0),(.10,-.16),(.12,-.36),(.10,-.58),(.13,-.80),(.24,-.96),(.44,-1.02),(.66,-1.0),(.84,-1.03)]
for (y0,z0),(y1,z1) in zip(pp,pp[1:]): f = [V(-.23,y0,z0),V(.23,y0,z0),V(.23,y1,z1),V(-.23,y1,z1)]; face(scr1, *f); face(scr2, *f[::-1]); m = [(f[0]+f[3])/2+V(.05,.004,.006), (f[1]+f[2])/2+V(-.06,.004,.006)]; bar(m[0], m[1], .012, .03, b1)
[tube(V(s*.23,0,0), V(s*.29,0,0), .03, .03, g1, 6) for s in (-1,1)]; tube(V(-.23,0,0), V(.23,0,0), .05, .05, [scr2,scr1], 8)
joint('taxman','Book','',V(0,0,0)); box(V(0,.0,-.24), .40, .10, .52, r2); box(V(.015,.0,-.225), .39, .075, .49, scr1); [box(V(0,s*.052,-.24), .40, .012, .52, r1) for s in (-1,1)]; [box(V(s2*.17,.060,z), .06, .012, .06, g1) for s2 in (-1,1) for z in (-.23,.21)]; star_up(V(0,.065,.02), N, .10, rays=8)
joint('taxman','Purse','',V(0,0,0)); blob(V(0,0,-.18), V(.15,.13,.16), [b4,b2,b5], 14); tube(V(0,0,-.06), V(0,0,.02), .05, .09, b4, 8); tube(V(0,0,-.055), V(0,0,-.03), .06, .06, g1, 8); [cyl(V(.10*cos(a),.12*sin(a),-.04+.02*sin(a*2)), .035, .012, g3, n=7) for a in around(5)]
joint('vintner','Cup','',V(0,0,0)); lathe(V(0,0,-.14), [(.13,0,g2),(.05,.05,g1),(.04,.18,g1),(.13,.26,(g1,g2)),(.21,.44,(g1,g3)),(.22,.54,g3),(.19,.54,g2),(.18,.47,wine)], 12); [blob(V(.21*cos(a),.21*sin(a),.36-.05*i), V(.03,.03,.05), wine, 7) for i,a in enumerate((.3,1.9,4.4))]
joint('vintner','Wreath','',V(0,0,0))
for i in range(14): a = i*tau/14; p = V(cos(a)*.125,sin(a)*.145,.135); d = V(-sin(a),cos(a),.5*(-1)**i); o = V(cos(a),sin(a),.2); f = [p, p+d*.06+o*.05, p+d*.13+o*.03, p+d*.06-o*.01+Z*.02]; face((lf1,lf2)[i%2], *f); face(lf3, *f[::-1])
for s in (-1,1): [ball(V(s*(.13+.02*(i%2)),.02+.035*((i*5)%3-1),.12-.035*(i//2)), .024, [gp1,gp2], 6, 3) for i in range(8)]
joint('emperor','Crown','',V(0,0,0))
lathe(V(0,0,.12), [(.128,0,g2),(.138,.0,g1),(.142,.055,(g1,g3)),(.130,.055,g2),(.122,.0,g2)], 14, cap=False)
for i in range(11): a = i*tau/11+pi/2; L = .20 if i%2 == 0 else .13; d = V(cos(a),sin(a),0); e = V(-sin(a),cos(a)); q = d*.136+Z*.165; f = [q-e*.032, q+e*.032, q+d*L*.55+Z*L]; face(g3 if i%2 == 0 else g1, *f); face(g2, *f[::-1])
ball(V(0,.146,.155), .026, [r3,r1], 7, 4)
joint('emperor','Staff','',V(0,0,0)); tube(V(0,0,-.95), V(0,0,.95), .026, .024, [g2,g1], 7); [tube(V(0,0,z), V(0,0,z+.05), .042, .042, g3, 7) for z in (-.95,-.12,.10,.88)]; ball(V(0,0,1.16), .155, [sun1,sun2,sun3], 10, 6)
for i in range(12): a = i*tau/12; d = V(cos(a),0,sin(a)); e = V(-sin(a),0,cos(a)); L = .34 if i%2 == 0 else .26; q = V(0,0,1.16); f = [q+d*.15-e*.045, q+d*.15+e*.045, q+d*L]; face(sun3 if i%2 == 0 else sun4, *f); face(sun1, *f[::-1])

# ---- the golden calf's garland, and what Hopulus and his colleagues wear for work ----
joint('calf','Garland','',V(0,0,0))
path([V(cos(i*tau/16)*.36,0,sin(i*tau/16)*.44) for i in range(17)], [.05]*17, [lf3,c2], 6, caps=False)
for i in range(60):
    a = i*2.4; p = V(cos(a)*.37,0,sin(a)*.45); o = (V(cos(a),0,sin(a))+N*(((i*7)%5)/2-1)*.9).normalized(); q = V(-sin(a),.2*(-1)**i,cos(a)); f = [p, p+o*.13+q*.07, p+o*.24, p+o*.13-q*.07]; face((lf1,lf2,lf3)[i%3], *f); face(lf3, *f[::-1])
    if i%5 == 0: ball(p+o*.10, .075, pick([[rose1,rose2],[wh,cl1],[pink1,pink2]]), 7, 4)
joint('bunny','Cap','',V(0,0,0)); lathe(V(0,0,0), [(1.0,0,g1),(1.02,.10,(g1,g2)),(.84,.44,g1),(.40,.72,(g1,g3)),(.06,.80,g3)], 10)
for s in (-1,1):
    for i in range(4): b = V(s*.98,-.05-.02*i,.16+.10*i); L = 1.15-.2*i; f = [b, b+V(s*.34*L,-.40*L,.42*L), b+V(s*.20*L,-.62*L,.62*L), b+V(0,-.16,.20)]; face((wh,cl1)[i%2], *f); face(cl2, *f[::-1])
joint('bunny','Bag','',V(0,0,0)); box(V(0,0,-.5), .5, 1.0, .85, [b2,b4]); box(V(.02,0,-.02), .56, 1.06, .40, b4); ball(V(.30,0,.02), .09, g1, 6, 4); box(V(-.02,-.15,.30), .06, .6, .34, scr1); box(V(-.08,.18,.30), .06, .5, .26, cl1)
joint('bunny','Sandal','',V(0,0,0)); blob(V(0,.10,.0), V(.52,.86,.12), b2, 12, seed=3); [path([V(cos(q)*.56,y,.02+sin(q)*.72) for q in [pi*i/6 for i in range(7)]], [.07]*7, g1, 5) for y in (-.15,.35)]
for s in (-1,1): f = [V(s*.46,-.35,.25), V(s*.66,-.95,.75), V(s*.62,-.60,.95), V(s*.46,-.05,.40)]; face(wh, *f); face(cl1, *f[::-1])
