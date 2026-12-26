# Saltlantern, the town of floor 8, concept docs/mockups/tower/band8/concept-town-a.jpg.
# A village on the bed of a sea that went away: a lighthouse on its rock in the middle, its lamp lit every night in case
# the sea comes back; houses made of upturned boats; an inn in the back half of a ship; a smithy in the bones of a whale;
# a fish market without fish. In the south-east lies the last puddle of the sea, and somebody is always fishing in it.
R0 = 44.0
def land(x, y): return max(R0-math.hypot(x, (y-1)*.98), 8.5-seg(x,y,(0,-50),(0,-36)))+.6*sin(x*.21+y*.13)+.4*sin(y*.31-x*.17)
def inside(x, y): return land(x,y) if math.hypot(x-PX,y-PY) > PR+.8 else -1
PX, PY, PR = 29.5, -24.5, 6.4   # the last puddle
LX, LY, RH = 0.0, 13.0, 4.2      # the lighthouse, and how high its rock is
def height(x, y):
    h = .5*sin(x*.065+3)*cos(y*.057)+.3*sin(x*.13-y*.092)+.2*sin(x*.21+y*.19); o = -land(x,y); h *= .22+.78*smooth(-6,14,o)
    h += 9*smooth(12,58,o)+.6*smooth(3,12,o); r = math.hypot(x-PX,y-PY); return h-1.5*(1-smooth(PR-3.0,PR+1.0,r))+.28*smooth(PR-.6,PR+.6,r)*(1-smooth(PR+.8,PR+2.6,r))
def on(x, y, up=0): return V(x, y, height(x,y)+up)
def silt(x, y): return .6*smooth(-2,-14,land(x,y))
seabed(height, inside, silt=silt)
def toward(yaw): a = math.radians(yaw); return V(sin(a),-cos(a))   # where the front (-Y) of something with this yaw looks
built = []   # (x, y, r): nothing grows here

# ---- the lighthouse ----
group('LighthouseRock')
LC = V(LX,LY); n = 26; jag = [U(-.35,.45) for _ in range(n)]
def rk(i, r, z, k_=1.0): a = i*tau/n; return LC+D(a)*(r+jag[i%n]*k_)+Z*z
for (ra,za),(rb,zb) in (((10.9,-1.2),(10.1,1.5)),((10.1,1.5),(9.7,3.1)),((9.7,3.1),(9.35,RH))):
    for i in range(n): c = pick([r1,r2,r1,r4,r3]); a, b, c_, d = rk(i,ra,za),rk(i+1,ra,za),rk(i+1,rb,zb,.6),rk(i,rb,zb,.6); m = (a+b+c_+d)/4+D((i+.5)*tau/n)*U(-.1,.45); [face(pick([r1,r2,r3,r4]) if j else c, p, q, m) for j,(p,q) in enumerate(((a,b),(b,c_),(c_,d),(d,a)))]
face(r3, *[rk(i,9.35,RH,.6) for i in range(n)]); walk(*[LC+D(i*tau/n)*9.0+Z*RH for i in range(n)])
for ra,rb,m in ((4.6,6.2,18),(6.2,7.9,24)):   # flagstones round the tower
    for i in range(m): a, b = tau*(i+.04)/m, tau*(i+.96)/m; face(pick([pv1,pv2,pv3]), LC+D(a)*(ra+.05)+Z*(RH+.03), LC+D(a)*(rb-.05)+Z*(RH+.03), LC+D((a+b)/2)*(rb-.03)+Z*(RH+.03), LC+D(b)*(rb-.05)+Z*(RH+.03), LC+D(b)*(ra+.05)+Z*(RH+.03))
barrier(LC, 10.0, RH-.5, 20); barrier(LC, 4.9, RH+5, 16)
A0, A1, NS = math.radians(-118), math.radians(-28), 17   # the stair round its front
def st(t, r, z=0): a = A0+(A1-A0)*t; return LC+D(a)*r+Z*(RH*t+z)
group('RockStair')
for i in range(NS):
    a, b = i/NS, (i+1)/NS; z = RH*(i+1)/NS; q = [LC+D(A0+(A1-A0)*t)*r+Z*z for t,r in ((a,9.0),(a,12.4),(b,12.4),(b,9.0))]; low_ = [V(v.x,v.y,-.6) for v in q]
    face(pick([pv1,pv3,st3]), *q); face(pv2, low_[0], low_[1], q[1], q[0]); 
    face(st4, low_[1], low_[2], q[2], q[1]); rows_ = max(1,round((z+.6)/.62))
    for j in range(rows_):   # its outer side, of cut stones
        za, zc = -.6+(z+.6)*j/rows_, -.6+(z+.6)*(j+1)/rows_; cu = (0,.5,1) if (i+j)%2 else (0,1); d_ = D(A0+(A1-A0)*(a+b)/2)
        for u,v in zip(cu,cu[1:]): p0, p1 = low_[1].lerp(low_[2],u+.03), low_[1].lerp(low_[2],v-.03); o = d_*(.06+U(0,.10)); face(pick([st1,st3,st2,pv2,st1]), V(p0.x,p0.y,za+.03)+o, V(p1.x,p1.y,za+.03)+o, V(p1.x,p1.y,zc-.03)+o, V(p0.x,p0.y,zc-.03)+o)
    face(st2, low_[2], low_[3], q[3], q[2])
for i in range(8): walk(st(i/8,9.4), st(i/8,12.1), st((i+1)/8,12.1), st((i+1)/8,9.4))
walk(LC+D(A0-.12)*9.6+Z*-.05, LC+D(A0-.12)*12.1+Z*-.05, st(0,12.1), st(0,9.6)); walk(st(1,8.0), st(1,12.1), LC+D(A1+.28)*11.6+Z*RH, LC+D(A1+.28)*8.0+Z*RH); walk(st(.90,8.4,RH*.10), st(.90,9.6), st(1,9.6), st(1,8.4))
q = [LC+D(A1+.30*t)*r+Z*RH for t,r in ((0,9.0),(0,12.4),(1,12.0),(1,9.0))]; face(pv1, *q); face(st1, V(q[1].x,q[1].y,-.6), V(q[2].x,q[2].y,-.6), q[2], q[1]); face(st2, V(q[2].x,q[2].y,-.6), V(q[3].x,q[3].y,-.6), q[3], q[2])
with of_kind('Barrier'):
    for i in range(3,9): a, b = st(i/9,10.9), st(min(1,(i+1)/9)+(.1 if i == 8 else 0),10.9); bar(V(a.x,a.y,RH*i/9/2-1), V(b.x,b.y,RH*i/9/2-1), 3.0, RH*i/9+1.2, dark)
posts_ = [st(t,12.2) for t in (.0,.17,.34,.51,.68,.85,1.0)]+[LC+D(A1+.28)*11.8+Z*RH]
for i,p in enumerate(posts_): bar(p-Z*.4, p+Z*1.35, .26, .26, w4, up=N); cyl(p+Z*1.0, .22, .2, rope, n=6); (lantern(p+Z*1.35, .95, True, False, 11, 5) if i in (0,3,6) else None)
for a,b in zip(posts_,posts_[1:]): [path_tube([a.lerp(b,u)+Z*(h-.25*sin(u*pi)) for u in (0,.25,.5,.75,1)], .06, rope, 4, caps=False) for h in (1.15,.6)]; fence(a, b, .4, 1.6)
rail_ = [LC+D(A1+.28+i*(tau-(A1-A0)-.28)/15)*(9.0 if i else 11.0)+Z*RH for i in range(1,16)]
for i,p in enumerate(rail_): bar(p-Z*.4, p+Z*1.2, .24, .24, w4, up=N)
for a,b in zip(rail_,rail_[1:]): path_tube([a.lerp(b,u)+Z*(1.05-.22*sin(u*pi)) for u in (0,.25,.5,.75,1)], .06, rope, 4, caps=False)

group('Lighthouse')
TH, BANDS = 19.0, 6; TB = RH; m = 22
def tr_(z): t = z/TH; return 4.35-1.35*t-.35*sin(t*pi)*.6
rows = BANDS*3
for j in range(rows):
    za, zb = TH*j/rows, TH*(j+1)/rows; redb = (j//3)%2 == 0
    for i in range(m):
        o = .5*(j%2); a, b = tau*(i+o)/m, tau*(i+1+o)/m; c = pick([red,red,te2]) if redb else pick([fw,sail,fw])
        face(c, LC+D(a)*tr_(za)+Z*(TB+za), LC+D(b)*tr_(za)+Z*(TB+za), LC+D(b)*tr_(zb)+Z*(TB+zb), LC+D(a)*tr_(zb)+Z*(TB+zb))
tube(LC+Z*(TB-.2), LC+Z*(TB+.7), 4.75, 4.65, [st1,st2,st3], m)
P = lambda x,z,o=0: V(LX+x, LY-4.75+o, TB+z)   # the door
arched(P, -1.5, 1.5, 0, 3.3, 0, .85, 1.75, (st1,st3), (tr1,tr2), .35); face(w2, *[P(x,z,.33) for x,z in ((-.85,0),(.85,0),(.85,1.75),(.6,2.35),(0,2.6),(-.6,2.35),(-.85,1.75))]); [bar(P(-.6+.3*i,.05,.30), P(-.6+.3*i,2.3,.30), .04, .05, w5, up=N) for i in range(5)]; blob(P(.55,1.1,.2), V(.09,.09,.09), gold, 8); disc(P(0,1.95,.26), -N, .28, window, 8, 'Live')
for s in (-1,1): face(st2, P(s*1.5,0,0), P(s*1.5,0,2.0), P(s*1.5,3.3,2.0), P(s*1.5,3.3,0)); wall_lamp(P(s*1.25,2.7,-.05), -N, .9)
face(tr1, P(-1.7,3.3,-.2), P(1.7,3.3,-.2), P(1.7,3.55,1.6), P(-1.7,3.55,1.6)); bar(P(-1.7,3.35,-.1), P(1.7,3.35,-.1), .3, .24, tr1)
def port(c, d, r, lit=True):   # a round window in a brass ring, on a wall that looks along d
    x, y = axes(d); disc(c, d, r, window if lit else glass, 12, 'Live'); q = [c+d*.08+x*cos(a)*r*1.08+y*sin(a)*r*1.08 for a in around(12)]; path_tube(q+q[:1], r*.17, [gold,goldd], 5, caps=False); bar(c+d*.05-x*r, c+d*.05+x*r, .08, .08, w5); bar(c+d*.05-Z*r, c+d*.05+Z*r, .08, .08, w5, up=d)
for a,z in ((-.9,7.4),(-2.2,10.2),(-1.2,14.4),(.6,11.5),(2.4,8.5),(1.5,14.5)): d = D(a); port(LC+d*(tr_(z)+.06)+Z*(TB+z), d, .62)
sa, sb, sn = -.62, -.62+tau*.80, 40   # the outer stair; the step that rusted through is still missing
for i in range(sn):
    t = i/(sn-1); a = sa+(sb-sa)*t; z = .3+9.6*t; r = tr_(z)
    if i == 13: continue
    bar(LC+D(a)*(r-.1)+Z*(TB+z), LC+D(a)*(r+1.35)+Z*(TB+z), .55, .13, pick([w3,w6,w2]))
    if i%4 == 0: q = LC+D(a)*(r+1.25)+Z*(TB+z); bar(q-Z*.5, q+Z*1.1, .12, .12, w4, up=N); bar(LC+D(a)*(r-.05)+Z*(TB+z-1.0), q-Z*.1, .12, .14, w5)
for h in (1.0,.55): path_tube([LC+D(sa+(sb-sa)*t)*(tr_(.3+9.6*t)+1.25)+Z*(TB+.3+9.6*t+h) for t in [i/36 for i in range(37)]], .05, rope, 4, caps=False)
d = D(sb+.1); q = LC+d*(tr_(10.4)+.05)+Z*(TB+10.0); x_ = Z.cross(d); face(w2, *[q+x_*u+Z*v for u,v in ((-.55,0),(.55,0),(.55,1.5),(.3,1.95),(-.3,1.95),(-.55,1.5))]); bar(q+d*.7-x_*1.0-Z*.05, q+d*.7+x_*1.0-Z*.05, 1.5, .14, w3)
g = TB+TH   # the gallery and the lamp
for ra,za,rb,zb,c in ((tr_(TH),-1.1,4.6,0,(tr1,tr2)),(4.6,0,4.7,.35,(w4,w1)),(2.5,.35,2.5,1.0,(red,te2)),(3.0,4.7,3.1,5.0,(goldd,gold)),(3.4,5.0,2.4,6.4,(red,te2)),(2.4,6.4,.9,7.4,(te2,red)),(.9,7.4,.35,7.7,(goldd,gold)),(.35,7.7,.05,9.6,(gold,goldd))): join([LC+D(a)*ra+Z*(g+za) for a in around(16)], [LC+D(a)*rb+Z*(g+zb) for a in around(16)], list(c))
face(w3, *[LC+D(a)*4.7+Z*(g+.35) for a in around(16)]); face(w5, *[LC+D(-a)*3.4+Z*(g+4.98) for a in around(16)]); blob(LC+Z*(g+7.9), V(.42,.42,.42), gold, 14)
join([LC+D(a)*2.35+Z*(g+1.0) for a in around(12)], [LC+D(a)*2.35+Z*(g+4.7) for a in around(12)], [lamp,window], 'Live')
for a in around(12): bar(LC+D(a)*2.42+Z*(g+.9), LC+D(a)*2.42+Z*(g+4.8), .14, .14, goldd, up=D(a))
for i in range(12): a, b = i*tau/12, (i+1)*tau/12; [bar(LC+D(p)*2.44+Z*(g+u), LC+D(q_)*2.44+Z*(g+v), .09, .09, gold) for p,q_,u,v in ((a,b,1.0,2.85),(b,a,1.0,2.85),(a,b,2.85,4.7),(b,a,2.85,4.7))]
for i in range(16): a = i*tau/16; bar(LC+D(a)*4.5+Z*(g+.3), LC+D(a)*4.5+Z*(g+1.5), .15, .15, w4, up=N); [bar(LC+D(a)*4.5+Z*(g+h), LC+D(a+tau/16)*4.5+Z*(g+h), .12, .12, c) for h,c in ((1.45,gold),(.95,w4))]
for a in around(8): bar(LC+D(a+.2)*(tr_(TH)-.05)+Z*(g-1.8), LC+D(a+.2)*4.4+Z*(g-.1), .22, .3, w4)
light(LC+Z*(g+2.8), 'warm', 34, 14); record('beam', LC+Z*(g+2.8)); take(LX,LY,12.8); built.append((LX,LY,13))
group('RockFoot')
with at_frame(on(-10.6,2.2,.3), 25, 4, 16, .36): anchor()
barrier(on(-10.6,2.2), 1.8, 3); take(-10.6,2.2,2.6); chain([on(-9.2,.4,.2),on(-11.4,-.4,.2),on(-13.4,.5,.2)], .30)
for a in (-122,-100,-78,-56,-38):   # and along the stair
    q = LC+D(math.radians(a))*13.3; (pick([coral,pipes,tuft,brain,coral])(on(q.x,q.y,-.1), U(.6,1.1)), pick([tuft,rock])(on(q.x+U(-.9,.9),q.y-.3), .6)) if a not in (-122,) else None
for a in (-150,-168,165,140,112,85,60,33,12,-8): r = U(11.2,12.0); q = LC+D(math.radians(a))*r; rock(on(q.x,q.y), U(1.1,2.0), .8); barrier(on(q.x,q.y), 1.5, 2); [pick([coral,pipes,coral,brain,table])(on(q.x+cos(b)*1.6,q.y+sin(b)*1.6), U(.8,1.5)) for b in (U(0,3),U(3,6))]
for a in (-140,170,100,70,20): q = LC+D(math.radians(a))*9.3+Z*(RH-.1); drape(q, D(math.radians(a)), U(1.8,3.2), 6, 1.6); pick([coral,pipes])(LC+D(math.radians(a+9))*8.5+Z*RH, U(.7,1.1))

# ---- the houses: boats, the wrong way up ----
def boat_house(x, y, yaw, w=4.1, H=5.6, L=10.5, c1=(red,te2), c2=(nv1,nv2), door=1, smoke=True, lit=True, at=0.0, key=None):
    with at_frame(on(x,y,at), yaw):
        zb = .95; k = 9; prof = [(w*cos(a)**.72 if a < pi/2-1e-3 else 0, zb+(H-zb)*sin(a)**.92) for a in [pi/2*i/k for i in range(k+1)]]; seg_ = 9
        def f(t): return 1.0 if t < .5 else max(.05, 1-((t-.5)/.5)**2.4)
        def S(t, i, s, o=0.0): px, pz = prof[i]; return V(s*(px*f(t)+(o if i < k else 0)), -.55+t*(L+.55), pz+(o*.6 if i > 1 else 0)-(.5*(1-f(t))*(pz-zb) if t > .5 else 0))
        for s in (-1,1):
            for i in range(k):
                c = c1 if i < 2 else c2 if i == 2 else (w3,w2,w7,w6,w2)
                for j in range(seg_):
                    a, b = j/seg_, (j+1)/seg_; o = U(0,.05); q = [S(a+.002,i,s,o),S(b-.002,i,s,o),S(b-.002,i+1,s,o+.05),S(a+.002,i+1,s,o+.05)]; face(pick(c), *(q if s > 0 else q[::-1]))
                    if i == 0: g_ = [V(q[0].x,q[0].y,-.8),V(q[1].x,q[1].y,-.8)]; r_ = [V(v.x,v.y,zb) for v in q[:2]]; face(pick([st1,st2,st3]), *((g_[0],g_[1],r_[1],r_[0]) if s > 0 else (g_[1],g_[0],r_[0],r_[1])))
            path_tube([S(0,i,s,.10) for i in range(k+1)], .24, [w4,w1,w4,w5], 5); path_tube([S(j/8,0,s,.14) for j in range(9)], .17, [w4,w5], 5)
            path_tube([S(.33,i,s,.12) for i in range(k+1)], .10, [rope,roped], 5, caps=False); path_tube([S(.36,i,s,.12) for i in range(k+1)], .10, [rope,roped], 5, caps=False)
        path_tube([S(j/10,k,1,.05)+Z*.12 for j in range(11)]+[S(1,4,1,.1)+N*.25,V(0,L+.3,-.4)], .22, [w4,w5,w1,w5], 5)
        # its front, of stones, and what is in it
        def wide(z): 
            if z <= zb: return w-.12
            for (a,h),(b,g_) in zip(prof,prof[1:]):
                if h <= z <= g_: return max(.03,a+(b-a)*(z-h)/(g_-h)-.12)
            return .03
        rowsf = 9; P = lambda x_,z,o=0: V(x_,.25+o,z)
        for j in range(rowsf):
            za, zc = -.6+(H+.45)*j/rowsf, -.6+(H+.45)*(j+1)/rowsf; a, b = wide(za), wide(zc); nb = max(1,round(a*2/1.15)); of = .5*(j%2)
            cuts = [-1]+[-1+2*(i+of)/nb for i in range(nb+1) if -1 < -1+2*(i+of)/nb < 1]+[1]
            for u,v in zip(cuts,cuts[1:]): o = U(-.05,.02); face(pick([tr1,tr2,mz5,tr2,mz1]), P(u*a+.03,za+.03,o), P(v*a-.03,za+.03,o), P(v*b-.03,zc-.03,o), P(u*b+.03,zc-.03,o))
        face(barnd, *[P(s*(wide(z)+.05),z,.06) for s,z in [(-1,-.6),(1,-.6)]+[(1,z) for z in (zb,2.2,3.4,4.5,H-.1)]+[(-1,z) for z in (H-.1,4.5,3.4,2.2,zb)]])
        dx, wx = door*1.05, -door*1.75; arc = [(dx+a,b) for a,b in ((-.72,0),(.72,0),(.72,1.75),(.5,2.25),(0,2.5),(-.5,2.25),(-.72,1.75))]; face(w2, *[P(a,b,-.10) for a,b in arc]); [bar(P(dx-.5+.25*i,.05,-.13), P(dx-.5+.25*i,2.1,-.13), .035, .05, w5, up=N) for i in range(5)]
        o_ = [P(a+(a-dx)*.16,b*1.05,-.12) for a,b in arc[1:]+arc[:1]]; [bar(u, v, .26, .34, tr2, up=N) for u,v in zip(o_,o_[1:])]; blob(P(dx-.45*door,1.05,-.2), V(.08,.08,.08), gold, 8); disc(P(dx,1.85,-.14), -N, .24, window if lit else teald, 8, 'Live'); box(P(dx,-.35,-.55), 2.0, 1.0, .42, [pv1,pv2,pv3])
        port(P(wx,1.95,-.10), -N, .74, lit); port(P(0,H*.70,-.10), -N, .46, lit); box(P(wx,.62,-.38), 1.7, .5, .36, w3); [pick([coral,pipes])(P(wx-.55+.55*i,.94,-.38), U(.30,.42)) for i in range(3)]
        wall_lamp(P(dx-door*1.05,2.75,-.12), -N, .95); barnacles(P(-door*w*.72,1.1,-.12), -N, 7, .6, 1.0)
        if smoke:
            cx, cy = -door*w*.62, L*.42; box(V(cx,cy,1.5), 1.15, 1.15, H-.2, [st1,st2,st3,st1]); box(V(cx,cy,H+1.3), 1.45, 1.45, .3, tr2); face(dark, *[V(cx+a*.42,cy+b*.42,H+1.62) for a,b in ((-1,-1),(1,-1),(1,1),(-1,1))])
            if key: record('bubbles', world(V(cx,cy,H+1.7)))
        drape(S(.55,3,-door,.12), E*-door, U(1.4,2.4), 6, 1.6); pick([coral,coral,pipes])(S(.62,k,1,.0)-Z*.1, U(.8,1.3)); tuft(V(w*.9,-.9,-.05), .9); tuft(V(-w*.95,-.7,-.05), 1.0)
        with of_kind('Barrier'): box(V(0,L*.36,-1), w*2+.3, L*.74, 6, dark); box(V(0,L*.82,-1), w*1.1, L*.30, 6, dark)
    f_ = toward(yaw); built.append((x-f_.x*L*.5,y-f_.y*L*.5,L*.62)); take(x-f_.x*L*.5,y-f_.y*L*.5,L*.55)
homes = [(-23.5,13.5,60,dict(c1=(red,te2),c2=(nv1,nv2),door=1,key=1)), (-29.5,29.5,38,dict(c1=(teal,teald),c2=(ye1,ye2),door=-1,key=1)), (-12.5,34.5,14,dict(c1=(nv1,nv2),c2=(sail,saild),door=1,key=1)), (3.5,39,-4,dict(c1=(orange,oranged),c2=(teal,teald),door=-1)),
         (39.8,10,-82,dict(c1=(ye1,ye2),c2=(red,te2),door=1,key=1)), (-41,-7,86,dict(c1=(purple,purpled),c2=(sail,saild),door=-1,L=9))]
for i,(x,y,yaw,kw) in enumerate(homes): group('House%d'%i); boat_house(x,y,yaw,**kw)
for i,(x,y,yaw,c1,c2) in enumerate([(-55,14,75,(red,te2),(sail,saild)),(-47,38,48,(ye1,ye2),(nv1,nv2)),(-18,57,16,(teal,teald),(red,te2)),(12,60,-10,(nv1,nv2),(orange,oranged)),(56,-8,-95,(teal,teald),(sail,saild)),(-52,-28,118,(orange,oranged),(nv1,nv2))]): group('Hill%d'%i); boat_house(x,y,yaw,c1=c1,c2=c2,smoke=i%2 == 0,at=-.2); lamp_post(on(x+toward(yaw).x*4+3,y+toward(yaw).y*4), U(0,360), 4.2, False)

# ---- the Dry Anchor: the back half of a ship ----
IX, IY, IW = 25.0, 20.5, -50
group('Inn')
with at_frame(on(IX,IY,-.1), IW):
    zs = [(-1.0,4.6),(1.0,5.9),(3.2,6.7),(5.4,6.9),(8.4,6.5),(12.2,5.7)]
    def hw(z):
        for (a,p),(b,q) in zip(zs,zs[1:]):
            if a <= z <= b: return p+(q-p)*(z-a)/(b-a)
        return zs[-1][1]
    def wf(y): return 1.0 if y < 13 else max(.06,1-((y-13)/15.0)**2.2)
    def top_(y): return 12.2 if y < 9.5 else 8.6+.02*(y-9.5)**1.6
    S = lambda y,z,s,o=0.0: V(s*(hw(z)*wf(y)+o), y, z)
    for s in (-1,1):
        y = 0
        for j in range(13):
            za, zb = -1.0+j*1.02, -1.0+(j+1)*1.02; y = 0
            while y < 27.9:
                e = min(28,y+U(3,5.5)); e = 9.5 if y < 9.5 < e and za > 7.6 else e
                if zb < top_((y+e)/2)+.2:
                    c = pick([nv1,nv2]) if 8.0 < (za+zb)/2 < 11.6 and y < 9.4 else pick([w1,w2,w4,w1,w7]); o = U(0,.06); mm = max(1,round((e-y)/2.6))
                    for i in range(mm): a, b = y+(e-y)*i/mm+.02, y+(e-y)*(i+1)/mm-.02; q = [S(a,za+.03,s,o),S(b,za+.03,s,o),S(b,zb-.03,s,o),S(a,zb-.03,s,o)]; face(c, *(q if s > 0 else q[::-1]))
                y = e
        for z,w_,c in ((3.1,.5,w4),(7.95,.6,gold),(5.4,.4,w4)): path_tube([S(y,z,s,.08) for y in [28*i/16 for i in range(17)]], w_*.45, [c,goldd if c == gold else w5], 5)
        path_tube([S(y,12.2,s,.05)+Z*.1 for y in (0,3,6,9.5)], .26, [gold,goldd], 5); bar(S(9.5,7.6,s,.05), S(9.5,12.6,s,.05), .5, .5, w4, up=N)
        for i in range(8): a = 9.6+i*2.0; b = a+2.0; bar(S(a,8.6,s,0)+Z*(top_(a)-8.6+.1), S(b,8.6,s,0)+Z*(top_(b)-8.6+.1), .45, .28, w4)
        for y,z in ((3.2,4.4),(7.2,4.4),(11.2,4.4),(15.0,4.6),(4.6,9.8)): port(S(y,z,s,.10), V(s,0,0), .72)
        for y in (2,9.2): light(S(y,4.2,s,1.6), 'warm', 9, 4)
        drape(S(13,8.6,s,.3), E*s, 3.2, 8, 2.4); barnacles(S(6,1.2,s,.1), (E*s+Z*.1).normalized(), 11, 1.2, 1.6); barnacles(S(17,2.0,s,.1), (E*s+Z*.1).normalized(), 11, 1.2, 1.6)
    for i in range(12): x = -5.4+i*.98; bar(V(x,.2,11.4), V(x,9.4,11.4), .92, .2, pick([w3,w6,w2,w7]))
    for i in range(13): x = -6.0+i*1.0; bar(V(x,9.5,7.9), V(x,26*(1-abs(x)/26)-abs(x)*.6,8.0), .94, .2, pick([w3,w6,w2,w7]))
    face(w4, V(-6.0,9.45,7.9), V(6.0,9.45,7.9), V(5.7,9.45,12.2), V(-5.7,9.45,12.2))
    P = lambda x,z,o=0: V(x,o,z)   # the stern
    for j in range(13):
        za, zb = -1.0+j*1.02, min(12.2,-1.0+(j+1)*1.02); x = -1; low_ = zb < 3.9
        nb = 5; of = .5*(j%2); cuts = [-1]+[-1+2*(i+of)/nb for i in range(nb+1) if -1 < -1+2*(i+of)/nb < 1]+[1]
        for u,v in zip(cuts,cuts[1:]): face(pick([nv1,nv2]) if za > 7.9 else pick([w1,w2,w7,w4]), P(u*hw(za)+.03,za+.03), P(v*hw(za)-.03,za+.03), P(v*hw(zb)-.03,zb-.03), P(u*hw(zb)+.03,zb-.03))
    face(w5, *[P(s*hw(z),z,.08) for s,z in [(-1,-1),(1,-1),(1,3.2),(1,5.4),(1,8.4),(1,12.2),(-1,12.2),(-1,8.4),(-1,5.4),(-1,3.2)]])
    # the door, its steps, its lamps, two blue banners
    Q = lambda x,z,o=0: V(x,-.45+o,z); arched(Q, -2.1, 2.1, -.2, 4.0, 0, 1.25, 1.75, (w3,w6,w2), (gold,goldd), .5, 10)
    for s in (-1,1): face(w4, Q(s*2.1,-.2), Q(s*2.1,-.2,.5), Q(s*2.1,4.0,.5), Q(s*2.1,4.0)); [bar(Q(s*(.18+.29*i),0,.38), Q(s*(.18+.29*i),1.75+sqrt(max(0,1.5-(.18+.29*i)**2))*.85,.38), .27, .1, pick([w2,w1,w3]), up=N) for i in range(4)]; box(Q(s*2.15,-.2,.05), .5, .6, 4.5, gold); wall_lamp(Q(s*2.2,3.3,-.25), -N, 1.3); blob(Q(s*.16,1.1,.26), V(.1,.1,.1), gold, 8)
    bar(Q(-2.5,4.15,0), Q(2.5,4.15,0), .8, .35, gold)
    for i,wd in enumerate((6.4,5.2)): box(V(0,-1.5+i*.5,-.35), wd, 2.2-i*.7, .30+i*.22, [pv1,pv2,pv3])
    for s in (-1,1):
        b = V(s*4.15,-.35,4.3); bar(b-E*1.0, b+E*1.0, .16, .16, gold); nn_ = 5
        for i in range(nn_): za, zb = -3.0*i/nn_, -3.0*(i+1)/nn_; face(nv1 if i%2 else nv2, *[b+V(x*.85,-.10-.10*sin(z*1.6),z) for x,z in ((-1,za),(1,za),(1,zb),(-1,zb))], k='Sway', sway=[(.03*-z/3,s) for z in (za,za,zb,zb)])
        face(nv1, b+V(-.85,-.1,-3.0), b+V(.85,-.1,-3.0), b+V(0,-.1,-3.8)); c = b+V(0,-.30,-1.5)
        for u,v,ww in ((V(0,0,-.7),V(0,0,.6),.13),(V(-.35,0,.35),V(.35,0,.35),.12),(V(-.5,0,-.35),V(0,0,-.75),.12),(V(.5,0,-.35),V(0,0,-.75),.12)): bar(c+u, c+v, .05, ww, gold, up=N if False else Z.cross((v-u).normalized()) if abs((v-u).normalized().z) < .99 else N)
    # the gallery: a bay with three great windows
    G = lambda x,z,o=0: V(x,-1.35+o,z); gz0, gz1 = 5.0, 8.6; gw = 5.1
    face(pan1, G(-gw,gz0), G(gw,gz0), G(gw,gz1), G(-gw,gz1)); [face(pan2, G(s*gw,gz0), G(s*(gw+.5),gz0,1.4), G(s*(gw+.5),gz1,1.4), G(s*gw,gz1)) if s < 0 else face(pan2, G(s*(gw+.5),gz0,1.4), G(s*gw,gz0), G(s*gw,gz1), G(s*(gw+.5),gz1,1.4)) for s in (-1,1)]
    for x in (-3.3,0,3.3): window_at(G, x, 6.75, 2.0, 2.9, True, None, True, False); light(G(x,6.6,-2.0), 'warm', 9, 4)
    for x in (-4.95,-1.65,1.65,4.95): bar(G(x,gz0-.2,-.15), G(x,gz1+.2,-.15), .34, .34, gold, up=N)
    for z,c,h in ((gz0-.1,gold,.4),(gz0-.5,w4,.4),(gz1+.15,gold,.45)): bar(G(-gw-.35,z,-.05), G(gw+.35,z,-.05), .6, h, c)
    face(w5, G(-gw,gz0-.6), G(-gw,gz0-.6,1.5), G(gw,gz0-.6,1.5), G(gw,gz0-.6)); tiles(G(-gw-.4,gz1+.3,-.4), G(gw+.4,gz1+.3,-.4), G(gw+.2,gz1+1.3,1.4), G(-gw-.2,gz1+1.3,1.4), 3, .7, (teal,teald,teal))
    for x in (-4.4,-1.65,1.65,4.4): path_tube([V(x,-.1,3.6),V(x,-.9,3.9),V(x,-1.4,4.5)], [.14,.2,.26], [goldd,gold], 5)
    for s in (-1,1): port(P(s*3.5,10.7,-.06), -N, .62)
    m_ = P(0,10.5,-.2)
    for i in range(9): a0, a1 = pi*(-.05+1.1*i/9), pi*(-.05+1.1*(i+1)/9); am = (a0+a1)/2; q = lambda a,r,o: m_+V(cos(a)*r,-o,sin(a)*r); face(gold, m_-Z*.5-N*.15, q(a0,1.35,.08), q(am,1.5,.32)); face(goldd, m_-Z*.5-N*.15, q(am,1.5,.32), q(a1,1.35,.08))
    cr = [V(-5.9+11.8*i/12, -.1, 12.2+1.5*(1-(abs(i-6)/6)**1.6)+(.25 if i in (0,12) else 0)) for i in range(13)]; path_tube(cr, .34, [gold,goldd,gold], 6)
    for i in range(12): a, b = cr[i], cr[i+1]; face(nv2 if i%2 else nv1, V(a.x,-.05,12.1), V(b.x,-.05,12.1), b, a); face(nv2, V(b.x,.1,12.1), V(a.x,.1,12.1), a, b)
    for x,h in ((-5.7,12.6),(0,13.9),(5.7,12.6)): cyl(V(x,0,h), .14, .7, goldd, n=6); lantern(V(x,0,h+.7), 1.7, x == 0, False, 15, 6)
    mast(V(0,15,7.9), V(.8,15.6,25), .55, yaw=6, yards=((.50,6.2,4.0),(.80,4.4,3.0)), nest=True, ropes=False); mast(V(0,6,11.4), V(-.5,5.4,22), .42, yaw=-5, yards=((.62,4.2,3.2),), nest=False, ropes=False)
    # the anchor that gave the place its name hangs over the door, dry
    bar(V(6.2,-.2,4.9), V(8.6,-1.6,5.1), .3, .34, w4); chain([V(8.5,-1.55,4.95),V(8.5,-1.55,4.0)], .22)
    with at_frame(V(8.5,-1.55,1.95), 40, 0, 0, .135): anchor()
    solid = [(0,13,13.4),(13,20,11),(20,26,7)]
    with of_kind('Barrier'): [box(V(0,(a+b)/2,-1), w_, b-a, 9, dark) for a,b,w_ in solid]; box(V(0,-.9,-1), 5.0, 2.4, 1.5, dark) if False else None
    for a,b in ((0,6),(9,14),(16,24)): [coral(V(s*(hw(0)*wf(a)+U(.7,1.6)),U(a,b),0), U(.9,1.5)) for s in (-1,1)]
    bess = world(V(3.4,-3.4,0)); inn_seats = []
    for i,(x,y) in enumerate(((-6.2,-5.0),(6.6,-6.2),(-1.6,-9.0))):   # barrels for tables, crates for chairs
        q = V(x,y,0); barrel(q, 20*i, False, 1.05); disc(q+Z*1.5, Z, .95, w3, 12); cyl(q+Z*1.42, .95, .1, w6, n=12); candle(q+Z*1.5, .35); light(q+Z*2.4, 'warm', 7, 3)
        for a in (.4+i,2.5+i,4.6+i): c = q+D(a)*1.55; tube(c, c+Z*.62, .32, .36, [w2,w3,w1], 8); barrier(c, .35, 1, 6); cyl(q+D(a)*.55+Z*1.52, .11, .26, w6, n=7)
        t = world(q); take(t.x,t.y,2.8); built.append((t.x,t.y,2.6))
for t in (4,12,20): f_ = toward(IW); built.append((IX-f_.x*t,IY-f_.y*t,9.5)); take(IX-f_.x*t,IY-f_.y*t,8.5)

# ---- the smithy in the whale ----
SX, SY, SW_ = -26.5, -6.0, 90
group('Smithy')
with at_frame(on(SX,SY,-.05), SW_):   # its open side looks at the square; the skull lies at the south end
    spine = lambda t: V(-7.2+15.5*t, 1.0+.3*sin(t*5), 6.6-1.9*t*t-.6*(1-t)**3)
    pts = [spine(i/18) for i in range(19)]; path_tube(pts, [.42-.22*i/18 for i in range(19)], [bone,boned,bone], 7)
    for i in range(1,18): p = pts[i]; r = .62-.30*i/18; tube(p-E*.16, p+E*.16, r, r, [bone,boned,fw], 7); bar(p, p+Z*(1.05-.5*i/18)+E*.25, .16, .24, bone)
    path_tube([spine(1),V(9.6,1.0,3.4),V(11.2,.8,1.5),V(12.6,.3,.35),V(14.0,-.6,.2)], [.22,.2,.17,.13,.06], [bone,boned], 6)
    for i in range(9):   # the ribs; the front ones rest on a beam so that one can walk in
        t = .10+.80*i/9; p = spine(t); w_ = 4.6-1.2*t-.8*(i == 0); z1 = p.z
        path_tube([p,V(p.x+.1,p.y+w_*.55,z1-.15),V(p.x+.2,p.y+w_*.95,z1-1.5),V(p.x+.3,p.y+w_*1.02,z1-3.4),V(p.x+.3,p.y+w_*.9,-.5)], [.26,.27,.25,.22,.16], [bone,boned,fw,bone], 6)
        path_tube([p,V(p.x+.1,p.y-w_*.55,z1-.1),V(p.x+.2,p.y-w_*.98,z1-1.1),V(p.x+.3,-3.95,3.2),V(p.x+.32,-4.15,2.4)], [.26,.27,.25,.22,.10], [bone,boned,fw,bone], 6)
        if i < 8 and i != 3:   # old planks and a sail between them for a roof
            u = spine(t+.80/9); [face(pick([w3,w2,w6,w7]) if i%3 else (sail if j%2 else saild), *(lambda a,b,c,d: (a,b,c,d))(V(p.x+.2,p.y-w_*a0,z1-h0+.22),V(u.x-.1,u.y-w_*a0,u.z-h0+.22),V(u.x-.1,u.y-w_*a1,u.z-h1+.22),V(p.x+.2,p.y-w_*a1,z1-h1+.22))) for j,(a0,h0,a1,h1) in enumerate(((.02,-.05,.30,.02),(.32,.02,.60,.14),(.62,.16,.95,.98)))]
            [face(pick([w3,w2,w7]), V(u.x-.1,u.y+w_*a0,u.z-h0+.22),V(p.x+.2,p.y+w_*a0,z1-h0+.22),V(p.x+.2,p.y+w_*a1,z1-h1+.22),V(u.x-.1,u.y+w_*a1,u.z-h1+.22)) for a0,h0,a1,h1 in ((.02,-.05,.55,.12),(.57,.15,.95,1.45))]
    bar(V(-6.4,-3.95,3.0), V(6.6,-3.95,2.6), .38, .42, w4)
    for x in (-6.2,-1.9,2.4,6.4): bar(V(x,-3.95,-.6), V(x,-3.95,2.8), .38, .38, w1, up=N); bar(V(x,-3.95,2.0), V(x+(.9 if x < 6 else -.9),-3.95,2.75), .22, .24, w5, up=N)
    # the skull
    with at_frame(V(-8.6,-.6,.2), 14, 0, 0, 1.12):
        for (a,ra,rz,za),(b,rb,rzb,zb),c in (((1.6,1.5,1.5,3.6),(.2,1.95,1.75,3.5),0),((.2,1.95,1.75,3.5),(-1.8,1.75,1.35,3.1),1),((-1.8,1.75,1.35,3.1),(-4.2,1.05,.75,2.3),0),((-4.2,1.05,.75,2.3),(-6.6,.55,.42,1.5),1),((-6.6,.55,.42,1.5),(-7.6,.18,.16,1.15),0)):
            A = [V(a,.6+cos(q)*ra,za+sin(q)*rz) for q in around(12)]; B = [V(b,.6+cos(q)*rb,zb+sin(q)*rzb) for q in around(12)]; join(A, B, [bone,fw,bone,boned]); (face(boned, *A) if a == 1.6 else None)
        for s in (-1,1):
            e = V(-.6,.6+s*1.72,3.6); disc(e+N*s*.16, V(-.15,s,.05).normalized(), .74, dark, 10); q = [e+N*s*.18+V(cos(a)*.86,0,sin(a)*.80) for a in around(10)]; path_tube(q+q[:1], .19, [bone,boned], 5, caps=False)
            path_tube([V(1.4,.6+s*1.7,2.2),V(-.6,.6+s*1.95,1.1),V(-3.4,.6+s*1.25,.45),V(-6.6,.6+s*.3,.25)], [.42,.40,.32,.18], [bone,boned,fw], 6)
            for i in range(7): x = -2.0-i*.62; q = V(x,.6+s*(1.25-.12*i),.72-.03*i); tube(q, q+Z*.34, .12, .02, fw, 5); q = V(x,.6+s*(1.2-.13*i),2.1-.17*i-.55+.04*i); tube(q, q-Z*.32, .12, .02, fw, 5)
        disc(V(-2.0,.6,4.42), Z, .34, dark, 8)
    barrier(V(-9.2,0,0), 2.6, 4); barrier(V(-13.4,-.6,0), 1.7, 3); barrier(V(-11.4,-.3,0), 2.0, 3)
    # hearth, chimney, tools, two anvils
    box(V(.6,2.4,0), 4.2, 2.6, 1.15, [st1,st2,st3,st2]); box(V(-1.1,2.4,1.1), .8, 2.6, 1.9, [st1,st2,st3]); box(V(2.3,2.4,1.1), .8, 2.6, 1.9, [st2,st1,st3]); box(V(.6,2.6,2.9), 4.6, 2.8, .8, [st1,st3,st2,st4]); box(V(.6,3.0,3.6), 2.4, 2.0, 5.6, [st1,st2,st3,st2]); box(V(.6,3.0,9.2), 2.9, 2.5, .4, tr2)
    face(dark, V(-.7,2.9,1.15), V(1.9,2.9,1.15), V(1.9,2.9,2.9), V(-.7,2.9,2.9)); blob(V(.6,2.0,1.15), V(1.15,.75,.30), [window2,window], 16, 'Live'); [face(pick([flame,window,window2]), V(.6+x-.2,2.0+U(-.3,.2),1.25), V(.6+x+.2,2.0,1.25), V(.6+x+U(-.1,.1),2.1,1.25+h), k='Live') for x,h in ((-.7,.7),(-.35,1.1),(0,1.45),(.35,1.0),(.7,.75))]
    light(V(.6,.4,1.9), 'warm', 13, 9); record('bubbles', world(V(.6,3.0,9.7)))
    for x in (-3.0,3.2):
        cyl(V(x,-2.7,0), .52, .62, [w2,w1,w4], .46, 9); box(V(x,-2.7,.62), .66, .42, .22, i3); box(V(x,-2.7,.84), .42, .30, .16, i1); box(V(x,-2.7,1.0), 1.15, .50, .24, [i2,i4,i1]); tube(V(x+.55,-2.7,1.14), V(x+1.05,-2.7,1.18), .19, .02, i2, 7); box(V(x-.1,-2.75,1.24), .6, .10, .05, window, 'Live'); light(V(x,-2.9,1.9), 'warm', 4, 2)
    box(V(-4.9,3.6,0), 3.0, .16, 3.2, [w2,w1]); [(bar(V(-6.0+.5*i,3.45,1.5), V(-6.0+.5*i,3.45,2.7), .09, .09, w6, up=N), box(V(-6.0+.5*i,3.42,2.55), .36,.18,.22, i1)) for i in range(5)]; barrel(V(5.6,2.6,0), 0); barrel(V(4.7,3.3,0), 0); [box(V(5.0+.0*i,.6,.18*i), 1.5-.1*i, .7, .17, [i2,i4]) for i in range(4)]
    lantern(V(-1.9,-4.15,1.55), .95, True, True, 9, 4); lantern(V(2.4,-4.15,1.45), .95, True, True, 9, 4); drape(V(4.0,-3.6,4.3), -N, 1.5, 5, 1.6); coral(spine(.35)+Z*.4, 1.0); pipes(spine(.7)+Z*.2, .8); barnacles(V(-8.4,-1.95,4.0), -N, 9, .7, 1.1)
    with of_kind('Barrier'): box(V(.2,.4,-1), 13.6, 7.0, 6, dark)
    craft = [world(V(x,-4.9,0)) for x in (-4.0,-2.2,2.4,4.2)]; craft_at = world(V(0,-2.7,1))
built += [(SX,SY,9),(SX,SY-9,6),(SX,SY-13,4)]; take(SX,SY,8); take(SX,SY-8,5.5); take(SX+1,SY-13,3)

# ---- the square: the fish nobody talks about, among its coral ----
group('Square'); CX, CY_ = 0.0, -9.0
for i in range(15): a = i*tau/15; q = on(CX+cos(a)*4.3,CY_+sin(a)*4.3); blob(q+Z*.10, V(U(.72,.92),U(.6,.8),U(.42,.62)), [pv2,pv1,pv3,st3], 14, flat=.6)
blob(on(CX,CY_,-.2), V(4.0,4.0,.55), [r1,r2,r3], 26)
with at_frame(on(CX,CY_,.1), 20):
    for a,b,za,zb in ((1.25,1.1,0,1.1),(1.1,1.25,1.1,1.35)): tube(V(0,0,za), V(0,0,zb), a, b, [st1,st2,st3], 8)
    f0 = V(0,0,2.25); blob(f0, V(1.25,.72,.86), [st2,st3,st1,st3], 30, seed=5); face(st1, f0+V(1.0,0,0), f0+V(2.0,.1,.8), f0+V(1.7,0,0), f0+V(2.0,-.1,-.8)); face(st2, f0+V(2.0,-.1,-.8), f0+V(1.7,0,0), f0+V(2.0,.1,.8), f0+V(1.0,0,0)); face(st3, f0+V(-.4,0,.8), f0+V(.6,0,.75), f0+V(.5,0,1.35)); face(st3, f0+V(.6,0,.75), f0+V(-.4,0,.8), f0+V(.5,0,1.35))
    for s in (-1,1): blob(f0+V(-.62,s*.50,.24), V(.19,.12,.19), fw, 9); blob(f0+V(-.70,s*.60,.26), V(.09,.07,.09), eye, 7); face(st1, f0+V(0,s*.62,-.1), f0+V(.7,s*1.05,-.35), f0+V(.5,s*.6,-.4)); face(st1, f0+V(.5,s*.6,-.4), f0+V(.7,s*1.05,-.35), f0+V(0,s*.62,-.1))
    tube(f0+V(-1.28,0,-.06), f0+V(-1.05,0,-.05), .17, .24, [st2,st4], 8)
barrier(on(CX,CY_), 4.6, 2, 14); take(CX,CY_,5.4)
for i in range(18): a = i*2.4; r = 1.7+1.9*sqrt((i%9)/9); pick([coral,pipes,coral,table,brain,tuft,coral])(on(CX+cos(a)*r,CY_+sin(a)*r,.25), U(.55,1.05))
paving(on(CX,CY_), 5.4, 7.2, miss=.12); paving(on(CX,CY_), 7.4, 9.0, miss=.42)
for i in range(120):   # flat stones where people walk most
    a, b, ww = pick([(V(0,-46),V(0,-18),2.4),(V(8,-6),V(17,8),2.0),(V(-8,-9),V(-18,-7),2.0),(V(-7,-3),V(-16,16),1.8),(V(8,-12),V(24,-20),1.8),(V(17,14),V(16,29),1.6),(V(-14,20),V(-6,30),1.6),(V(-7,-15),V(-22,-24),1.7)]); q = a.lerp(b,U(0,1)); x, y = q.x+U(-ww,ww), q.y+U(-ww,ww); rr_ = U(.45,.85); t = U(0,1)
    if math.hypot(x-LX,y-LY) > 13.2 and math.hypot(x-CX,y-CY_) > 9.2: face(pick([pv1,pv2,pv3]), *[on(x+cos(c+t)*rr_*U(.8,1.1),y+sin(c+t)*rr_*U(.7,1.0),.045) for c in around(6)])
# lanterns on lines between four masts, the lighthouse and the inn
group('Lines')
MS = [(-16.5,3.5,9.5),(-10.5,-19.5,8.4),(11,-19.5,8.4),(16.5,-1.0,9.2)]
for x,y,h in MS:
    p = on(x,y); d = V(U(-.3,.3),U(-.3,.3)); path_tube([p-Z*1,p+Z*h*.5+d*.5,p+Z*(h+.8)+d], [.34,.28,.18], [w4,w1,w4,w5], 7); [cyl(p+Z*z, .40, .35, rope, n=8) for z in (.8,h*.6)]; bar(p+Z*(h-.5)+V(-1.2,.3)+d, p+Z*(h-.4)+V(1.2,-.3)+d, .2, .22, w1); lantern(p+Z*(h-2.6)+V(-1.1,.27)+d, 1.15, True, True, 13, 6); barrier(p, .5, 3, 6); take(x,y,1.3)
def garland(a, b, sag=2.2, n=6):
    f = lambda t: a.lerp(b,t)-Z*sag*4*t*(1-t); path_tube([f(i/14) for i in range(15)], .05, [roped,rope], 4, caps=False)
    for i in range(n): q = f((i+.5)/n); lantern(q-Z*.95, .62, False, True)
tops = [on(x,y,h) for x,y,h in MS]; gal = LC+Z*(TB+11.5)
garland(tops[0], tops[1], 2.4, 7); garland(tops[1], tops[2], 1.6, 7); garland(tops[2], tops[3], 2.2, 6); garland(tops[0], gal+V(-3.4,-1), 2.0, 5); garland(tops[3], gal+V(3.4,-1), 2.0, 5)
with at_frame(on(IX,IY,-.1), IW): inn_line = world(V(-5.7,-.3,11.6))
garland(tops[3], inn_line, 2.4, 6); garland(gal+V(1.5,-3), inn_line, 3.0, 6)

# ---- the fish market, and what it sells ----
group('Market')
stall(on(22.5,-6.0), -72, 4.6, (nv1,sail), 'none', 'cloth'); stall(on(23.0,-12.4), -98, 4.6, (red,sail), 'none', 'cloth'); stall(on(28.5,-3.4), -20, 4.2, (teal,sail), 'shells', 'cloth')
for x,y,r in ((22.5,-6.0,3),(23,-12.4,3),(28.5,-3.4,3)): take(x,y,r); built.append((x,y,r+.4))
def painted(p, s, c, yaw):   # a stone somebody painted to look like a fish
    with at_frame(p, yaw, scale=s): blob(V(0,0,.16), V(.42,.24,.19), c, 14, 'Live'); face(c[0], V(.3,0,.18), V(.62,.22,.18), V(.62,-.22,.18), k='Live'); blob(V(-.22,-.10,.30), V(.06,.06,.05), fw, 7, 'Live'); blob(V(-.23,-.12,.335), V(.03,.03,.03), eye, 6, 'Live')
with at_frame(on(22.5,-6.0), -72):
    for i,(x,y,c) in enumerate(((-1.6,-.6,(fb,s2)),(-.75,-.5,(orange,yellow)),(.15,-.65,(pink,rose)),(1.05,-.5,(fb,s2)),(1.7,-.7,(yellow,ye2)))): painted(V(x,y,.95), .95, c, U(-30,30))
for x,y,r in ((19.6,-9.4,10),(25.6,-9.0,40),(20.0,-15.8,25)): crate(on(x,y,-.05), r, 1.15); take(x,y,1.1)
for x,y in ((26.6,-13.6),(25.9,-1.2)): barrel(on(x,y,-.05), U(0,90)); take(x,y,1.0)
net(on(19.6,-17.8,3.0), on(25.0,-16.4,3.0), 2.0); [ (bar(on(x,y,-1), on(x,y,3.2), .24, .24, w4, up=N), barrier(on(x,y), .4, 3, 6), take(x,y,.8)) for x,y in ((19.6,-17.8),(25.0,-16.4))]

# ---- the last puddle of the sea, a pier into it ----
group('Puddle')
wz = .02; face(pool, *[V(PX+cos(a)*(PR+.55),PY+sin(a)*(PR+.55),wz) for a in around(26)], k='Live')
for i in range(26): a, b = i*tau/26, (i+1)*tau/26; [face(c, V(PX+cos(a)*r,PY+sin(a)*r,wz+.02), V(PX+cos(b)*r,PY+sin(b)*r,wz+.02), V(PX+cos(b)*(r+w_),PY+sin(b)*(r+w_),wz+.02), V(PX+cos(a)*(r+w_),PY+sin(a)*(r+w_),wz+.02), k='Live') for r,w_,c in ((PR+.05,.45,foaml),(PR*.62,.10,foaml))]
with of_kind('Barrier'): cyl(V(PX,PY,-1.5), PR+.4, 2.2, dark, n=20)
planks(on(PX-8.6,PY+1.2,.25), V(PX-1.6,PY+.4,.55), 2.6, 0, True, (4,), 5, 1.6); take(PX,PY,PR+1.4); take(PX-7,PY+1,2)
for i in range(9): a = [.3,.9,1.7,2.4,3.9,4.5,5.1,5.6,6.1][i]; q = V(PX+cos(a)*(PR+1.5),PY+sin(a)*(PR+1.5)); rock(on(q.x,q.y), U(.7,1.4), .7); pick([coral,pipes,tuft,tuft])(on(q.x+U(-1,1),q.y+U(-1,1)), U(.7,1.2))
painted(V(PX+2.0,PY-1.0,-.02), 1.5, (orange,yellow), 40)   # the one fish anybody has ever caught here
built.append((PX,PY,PR+2))
group('Slip')   # a boat being made ready, in case
with at_frame(on(37.0,-12.5,.75), 12, 0, 3):
    b = Hull(8.4,3.0,1.9, keel=-.5, strakes=7, seed=71); b.skin(0,1, stripe=(.74,red), miss=0, seglen=2.6, thick=.1); b.ribs(.1,.9, step=1.3, w=.14, inset=.1); b.rails(0,1,w4,cap=.22); b.deck(.12,.86,u=.55,w=.5); face(w2, *[b.p(0,u,s) for s,u in ((-1,1),(-1,.6),(-1,.2),(1,.2),(1,.6),(1,1))]); mast(V(0,.4,.2), V(.2,.3,7.6), .2, yaw=8, yards=((.72,1.9,2.4),), nest=False, ropes=False); solid_hull(b, .04, .96, 1.5, 4, 0)
for y in (-15,-12.5,-10): bar(on(35.0,y,.15), on(39.0,y+.6,.15), .4, .4, w1); [bar(on(37+s*1.9,y+.3,0), on(37+s*1.2,y+.3,1.3), .22, .22, w4, up=N) for s in (-1,1)]
take(37,-12.5,4); built.append((37,-12.5,5)); barrel(on(33.6,-8.0), 0); take(33.6,-8.0,1); rope_coil(on(33.8,-16.6,.02), .8)

# ---- work and rest ----
group('Yards')
def log_(a, b, r): tube(a, b, r, r*.94, [w4,w5,w1,w4,w5], 9, caps=False); d = (b-a).normalized(); x_, y_ = axes(d); [face(c, *ring(p+d*o,x_,y_,q,9)) if sgn > 0 else face(c, *reversed(ring(p+d*o,x_,y_,q,9))) for p,sgn in ((a,-1),(b,1)) for q,c,o in ((r*.97,w6,0),(r*.55,w3,.012*sgn))]
q = on(16.5,-32.5); log_(q+V(-3.6,-.4,.95), q+V(3.6,.4,.95), .62); [(bar(q+V(x-.7,y,.0), q+V(x+.5,y,1.25), .2, .2, w4, up=N), bar(q+V(x+.7,y,.0), q+V(x-.5,y,1.25), .2, .2, w4, up=N)) for x,y in ((-2.4,-.3),(2.4,.3))]; bar(q+V(-3.5,0,-.2)-Z*.0, q+V(3.5,0,-.2), 1.2, .5, w5, 'Barrier') if False else barrier(q, 1.3, 1.5); barrier(q+V(-2.4,0), 1.2, 1.5); barrier(q+V(2.4,0), 1.2, 1.5); take(q.x,q.y,4)   # a mast on trestles, for whoever has an axe
[log_(q+V(x-2.0,y,z), q+V(x+2.0,y+.1,z), .42) for x,y,z in ((5.2,-2.4,.4),(5.2,-3.3,.4),(5.2,-2.85,1.12))]; barrier(q+V(5.2,-2.8), 2.1, 2); built.append((17.5,-33.5,6))
c = V(-39.0,1.5)   # ore in the rock
for x,y,s in ((-40.5,2.5,2.4),(-41.0,-.2,1.9),(-39.8,5.2,1.7)):
    rock(on(x,y), s, .95); barrier(on(x,y), s*.95, 2)
    for i in range(6): a = U(-1.1,1.1); d = D(a); w_ = on(x,y,s*U(.25,.75))+d*s*.80; k_ = (d+Z*U(.3,1)+N*U(-.5,.5)).normalized(); tube(w_, w_+k_*U(.5,.95), .24, .03, pick([[aqua,mint],[jb,jl]]), 5, k='Live')
    take(x,y,s*1.2)
light(on(-38,2,2.0), 'cold', 9, 5); built.append((-40,2.5,4.4))
for i in range(26):   # the herbs Maren presses her oil from
    x, y = -37.5+U(-3.2,3.0), 15.8+U(-2.6,2.6); tuft(on(x,y,-.05), U(.7,1.2)); (blob(on(x,y,U(.5,.9)), V(.14,.14,.14), pick([yellow,pearl,rose]), 7, 'Live') if i%2 else None)
take(-37.5,15.8,3.6); built.append((-37.5,15.8,4)); barrel(on(-33.6,18.8), 0); take(-33.6,18.8,1)
FX, FY = -26.5, -30.0   # sea cabbages in rows, and one that is a sponge and has not said so
for j in range(3):
    y = FY-2.4+j*2.4; bar(on(FX-4.0,y,.08), on(FX+4.0,y+.0,.08), 1.3, .4, [w5,w4]); [bar(on(FX-4.1,y+s*.72,.18), on(FX+4.1,y+s*.72,.18), .14, .4, w3) for s in (-1,1)]
    for i in range(8):
        p = on(FX-3.5+i,y,.28)
        if j == 1 and i == 5: brain(p-Z*.1, .55, (ye1,ye2)); continue
        if j == 2: tuft(p, .8); continue
        for r,h,c in ((.42,.10,(gk1,gk5)),(.30,.26,(gk2,gk1)),(.17,.38,(k4,gk2))): [face(c[k_%2], p+Z*.02, p+D(a-.42)*r+Z*h*.7, p+D(a)*r*1.18+Z*h, p+D(a+.42)*r+Z*h*.7) for k_,a in enumerate([U(0,1)+q_*tau/6 for q_ in range(6)])]
    barrier(on(FX-2.6,y), .9, 1, 6); barrier(on(FX,y), .9, 1, 6); barrier(on(FX+2.6,y), .9, 1, 6)
p = on(FX+5.8,FY-1.6); bar(p-Z*.5, p+Z*2.4, .16, .16, w4, up=N); bar(p+V(-.9,0,1.7), p+V(.9,0,1.75), .13, .13, w4); blob(p+Z*2.5, V(.34,.32,.36), [orange,yellow], 14); [blob(p+V(s*.13,-.28,2.56), V(.06,.05,.07), eye, 7) for s in (-1,1)]; [face(c_, p+V(-.6,-.06,1.75), p+V(-.42,-.1,.7), p+V(.42,-.1,.7), p+V(.6,-.06,1.75)) for c_ in (nv1,)]; face(nv2, p+V(.6,.06,1.75), p+V(.42,.1,.7), p+V(-.42,.1,.7), p+V(-.6,.06,1.75))   # a scare-gull; there have been no gulls
with at_frame(p+Z*2.72, 0, 0, 6, .42): tricorn(1.0)
take(FX,FY,5.6); built.append((FX,FY,6.2))
TX_, TY_ = -37.0, -20.5   # two sea snails in a pen, neither in any hurry
pen = [V(TX_+cos(a)*4.6,TY_+sin(a)*4.4) for a in around(12)]
for i in range(12):
    a, b = on(pen[i-1].x,pen[i-1].y), on(pen[i].x,pen[i].y); bar(a-Z*.5, a+Z*1.25, .24, .24, w4, up=N); [bar(a+Z*h, b+Z*h, .12, .16, w3) for h in (.5,1.0)]; fence(a, b, .4, 1.4)
def snail(p, yaw, s, c):
    with at_frame(p, yaw, scale=s):
        path_tube([V(0,2.2,.08),V(0,1.2,.22),V(0,0,.34),V(0,-1.2,.38),V(0,-2.0,.62)], [.12,.42,.62,.52,.40], [cin,cind,cin], 9, flat=.62)
        for x in (-.2,.2): tube(V(x,-2.05,.8), V(x*1.9,-2.45,1.5), .07,.05, cind, 5); blob(V(x*1.95,-2.48,1.58), V(.14,.14,.14), fw, 8); blob(V(x*1.95,-2.60,1.60), V(.06,.05,.07), eye, 6)
        k_ = V(0,.35,1.25); w0_ = [ (k_+V(U(0,0)+.0,cos(t)*r,sin(t)*r)+E*o, r2__) for t,r,o,r2__ in [(-.6+i*.62, 1.05*(1-i/19), .02*i, .52*(1-i/19)+.05) for i in range(17)]]; path_tube([q_ for q_,_ in w0_], [r_ for _,r_ in w0_], c, 8)
snail(on(TX_+.8,TY_+1.2), 60, 1.0, [cout,orange,cout,coutd]); snail(on(TX_-1.6,TY_-1.6), 150, .8, [pink,rose,sail,rose]); [tuft(on(TX_+x,TY_+y), 1.0) for x,y in ((2.6,-1.8),(-2.6,1.6),(.4,-3.0))]; take(TX_,TY_,5.4); built.append((TX_,TY_,5.6))
for x in (-16.2,-13.4,-10.6):   # figureheads nobody missed: something to hit
    p = on(x,-38.6); bar(p-Z*.6, p+Z*1.0, .3, .3, w4, up=N); path_tube([p+Z*.8,p+Z*1.4,p+Z*1.9], [.34,.46,.30], [w2,w3,w7,w2], 8); blob(p+Z*2.35, V(.28,.28,.34), [w3,w6], 12); bar(p+V(-.95,0,1.65), p+V(.95,0,1.7), .17, .17, w3); [cyl(p+Z*z, .40, .14, rope, n=8) for z in (.95,1.35)]; barrier(p, .6, 3, 6); take(x,-38.6,1.2)
built.append((-13.4,-39.2,3))
for y in (-1.2,1.2,3.6) if False else (-21.5,): pass
for x,y in ((40.6,-1.6),(41.0,1.4),(40.2,4.0)):   # butts of rope for the archers
    p = on(x,y); c = p+Z*1.55; [disc(c-E*(.02+.03*i), -E, r, cc, 14) for i,(r,cc) in enumerate(((1.05,saild),(.80,red),(.55,sail),(.28,red)))]; q = [c+V(.1,cos(a)*1.08,sin(a)*1.08) for a in around(14)]; path_tube(q+q[:1], .17, [rope,roped], 5, caps=False); [bar(p+V(.9,s*.8,-.3), p+V(.1,s*.35,2.6), .16, .16, w4, up=N) for s in (-1,1)]; barrier(p, 1.0, 3, 6); take(x,y,1.6)
built.append((41,1.2,4)); c = on(40.6,-1.6,1.75); [bar(c+V(-.9,.2+.1*i,.1*i), c+V(-.05,.25+.12*i,.12*i), .05, .05, w6) for i in range(2)]
pearl_clam(on(16.0,32.5,-.1), -28, .42); barrier(on(16,32.5), 2.6, 3); take(16,32.5,4.2); built.append((16,32.5,4.6)); light(on(15,30.8,2.0), 'cold', 9, 5)   # the healer's
with at_frame(on(-4.5,30.0)):   # a brass sphere that turns with the tides there used to be
    cyl(V(0,0,-.3), 1.5, .55, [pv1,pv2,pv3], 1.35, 10); cyl(V(0,0,.25), .20, 1.0, gold, .14, 8); c = V(0,0,2.55)
    for ax,ay in ((E,Z),(N,Z),(E,N),((E+N).normalized(),(Z*.9+E*.3-N*.3).normalized())): q = [c+(ax*cos(a)+ay*sin(a))*1.35 for a in around(18)]; path_tube(q+q[:1], .09, [gold,goldd], 5, caps=False)
    blob(c, V(.55,.55,.55), [pearl,aqua], 18, 'Live'); light(c-N*1.4, 'cold', 9, 6); barrier(V(0,0,0), 1.6, 3)
take(-4.5,30,2.6); built.append((-4.5,30,2.6))
with at_frame(on(-20.0,24.0), 40):   # the alchemist's table
    box(V(0,0,.95), 3.4, 1.2, .14, [w3,w6]); [box(V(s*1.35,0,0), .3, .9, .95, w4) for s in (-1,1)]
    for x,h,r,c in ((-1.3,.55,.20,blue),(-.8,.35,.16,jb),(.9,.65,.20,mint),(1.35,.4,.17,pink)): p = V(x,.1,1.09); tube(p, p+Z*h*.6, r, r*.9, c, 8, k='Live'); tube(p+Z*h*.6, p+Z*h, r*.45, r*.35, c, 6, k='Live'); cyl(p+Z*h, r*.4, .1, w6, n=6)
    tube(V(0,0,1.09), V(0,0,1.7), .30, .46, [i1,i3,i2], 9); disc(V(0,0,1.72), Z, .43, aqua, 9, 'Live'); light(V(0,-.5,2.1), 'cold', 7, 4); barrier(V(-.8,0,0), .9, 2); barrier(V(.8,0,0), .9, 2)
take(-20,24,2.6); built.append((-20,24,2.6))
with at_frame(on(31.4,14.2), 20):   # Bess's soup; it is mostly kelp
    [blob(V(cos(a)*1.0,sin(a)*1.0,.14), V(.3,.3,.24), [r1,r2,r3], 10) for a in around(9)]; [bar(V(cos(a)*.8,sin(a)*.8,.1), V(0,0,.55), .2, .2, w5) for a in around(5)]; blob(V(0,0,.25), V(.6,.6,.3), [window2,window], 12, 'Live'); [face(flame, V(x-.16,y,.35), V(x+.16,y,.35), V(x,y,1.0), k='Live') for x,y in ((0,-.4),(-.35,-.1),(.35,-.1),(0,.3))]
    [bar(V(cos(a)*1.5,sin(a)*1.5,-.2), V(cos(a)*.1,sin(a)*.1,3.3), .13, .13, w4, up=N) for a in (.5,2.6,4.7)]; tube(V(0,0,3.1), V(0,0,2.0), .03, .03, i3, 4); prof = [(.35,1.0),(.72,1.15),(.82,1.5),(.74,1.85),(.84,1.95)]; [tube(V(0,0,h), V(0,0,g_), a, b_, [i1,i3,i2], 10, caps=False) for (a,h),(b_,g_) in zip(prof,prof[1:])]; disc(V(0,0,1.86), Z, .74, gk2, 10); light(V(0,-.6,1.4), 'warm', 9, 6); barrier(V(0,0,0), 1.5, 2)
take(31.4,14.2,2.6); built.append((31.4,14.2,2.6)); record('bubbles', on(31.4,14.2,1.9))
# the resting place: a sail over cushions, somebody's rugs, a bottle full of light
RX, RY = -14.0, -27.5
group('Rest')
poles = [on(RX+cos(a)*6.2,RY+sin(a)*5.6) for a in (.5,2.1,3.7,5.3)]; hs = (3.6,4.6,3.4,4.0)
for p,h in zip(poles,hs): bar(p-Z*.5, p+Z*h, .24, .24, w4, up=N); barrier(p, .4, 3, 6); cyl(p+Z*(h-.3), .22, .2, rope, n=6)
A = [p+Z*h for p,h in zip(poles,hs)]; n_ = 8; sc = lambda u,v: A[0].lerp(A[1],u).lerp(A[3].lerp(A[2],u),v)-Z*.9*sin(u*pi)*sin(v*pi)
for i in range(n_):
    for j in range(n_): q = [sc(a/n_,b/n_) for a,b in ((i,j),(i+1,j),(i+1,j+1),(i,j+1))]; cc = (sail,te3)[i%2]; face(cc, *q, k='Sway', sway=[(.05*sin(a*pi/n_)*sin(b*pi/n_),1) for a,b in ((i,j),(i+1,j),(i+1,j+1),(i,j+1))]); face(cc, *[v-Z*.02 for v in q[::-1]], k='Sway', sway=[(.05*sin(a*pi/n_)*sin(b*pi/n_),1) for a,b in ((i,j+1),(i+1,j+1),(i+1,j),(i,j))])
rests = []
def rug(x, y, yaw, w_, l_, c):
    with at_frame(on(x,y,.05), yaw): m_ = 7; [face(c[i%len(c)], V(-w_/2,-l_/2+l_*i/m_,0), V(w_/2,-l_/2+l_*i/m_,0), V(w_/2,-l_/2+l_*(i+1)/m_,0), V(-w_/2,-l_/2+l_*(i+1)/m_,0), k='Live') for i in range(m_)]
rug(RX,RY,12,6.6,6.4,(car,card,carl,car,gold,card,carl))
for i in range(8):
    a = .35+i*tau/8; x, y = RX+cos(a)*2.9, RY+sin(a)*2.7; blob(on(x,y,.13), V(.55,.55,.17), pick([(carl,car),(nv1,nv2),(ye1,ye2),(teal,teald)]), 16, 'Live', flat=.5, seed=4); rests.append((x,y,'Sit'))
for x,y,r,c in ((RX-7.9,RY+1.8,75,(sail,nv1)),(RX-7.6,RY-1.4,100,(sail,te3)),(RX+7.4,RY-2.4,-80,(sail,teal))): rug(x,y,r,1.3,2.5,(c[1],c[0],c[1],c[1],c[0],c[1],c[1])); blob(on(x,y,.12)+V(-toward(r).x*.95,-toward(r).y*.95), V(.45,.35,.14), sail, 12, 'Live'); rests.append((x,y,'Sleep'))
p = on(RX,RY,.05); cyl(p, .9, .35, [w3,w6], n=10); tube(p+Z*.35, p+Z*1.25, .44, .40, [mint,aqua,mintd], 9, k='Live'); tube(p+Z*1.25, p+Z*1.55, .40, .16, [mint,aqua], 9, k='Live'); tube(p+Z*1.55, p+Z*1.95, .15, .17, [mint,mintd], 7, k='Live'); cyl(p+Z*1.9, .13, .22, w6, n=7); blob(p+Z*.85, V(.25,.25,.28), lamp, 12, 'Live'); light(p+Z*1.6, 'cold', 9, 5); barrier(p, .9, 2); take(RX,RY,9); built.append((RX,RY,8.6))
# Pearl's post box, for letters to the sea; it is full
group('Post')
p = on(-10.6,-2.2); bar(p-Z*.5, p+Z*1.1, .26, .26, w4, up=N); box(p+V(0,0,1.0), .95, .75, .85, red); tube(p+V(0,-.38,1.85), p+V(0,.38,1.85), .475, .475, [red,te2,red], 12); box(p+V(0,-.40,1.55), .6, .06, .12, dark); bar(p+V(.5,.1,1.6), p+V(.5,.1,2.3), .06, .1, yellow, up=N); box(p+V(.5,-.05,2.1), .06, .4, .24, yellow); barrier(p, .7, 2, 6); take(p.x,p.y,1.8)
def bottle(p, yaw, tilt, s=1.0):
    with at_frame(p, yaw, tilt, 0, s): tube(V(0,0,0), V(0,0,.62), .20, .19, [mint,mintd,aqua], 8, k='Live'); tube(V(0,0,.62), V(0,0,.80), .19, .08, [mint,mintd], 8, k='Live'); tube(V(0,0,.80), V(0,0,1.02), .08, .08, mintd, 6, k='Live'); cyl(V(0,0,1.0), .07, .12, w6, n=6); tube(V(0,0,.12), V(0,0,.55), .11, .11, fw, 6, k='Live')
for x,y,r,t in ((-.5,.7,0,2),(.2,.95,40,3),(.75,.5,90,0),(-1.0,-.1,120,84),(1.1,-.5,30,86),(-.55,-.9,200,84)): bottle(p+V(x,y,.12 if t > 50 else 0), r, t)
[bottle(p+V(x,0,1.75), 0, a) for x,a in ((-.1,-60),(.15,-50))]
# how high the tide will be: a striped pole; the mark is over everybody's heads
p = on(6.5,-27.5); [tube(p+Z*(h*.6-.6), p+Z*(h*.6), .17, .17, [red,sail][h%2], 8, caps=h == 13) for h in range(14)]; box(p+V(0,-.18,7.0), 1.1, .08, .34, w3); barrier(p, .4, 3, 6); take(p.x,p.y,1)

# ---- the edges ----
def blocked(x, y, r): return land(x,y) > r*.4-1 or (abs(x) < 9+r and y < -40) or any(math.hypot(x-a,y-b) < c+r*.9 for a,b,c in built)
def more(x, y, R, h, front):
    if y < -44 and abs(x) < 26: return   # the way the camera comes in
    if random.random() < (.3 if front else .8):
        q = D(U(0,tau))*R*U(.5,1.0); a, b = x+q.x, y+q.y
        if not blocked(a,b,1): group('Kelp_%s%s'%('S' if y < 0 else 'N','W' if x < 0 else 'E')); giant_kelp(on(a,b), U(12,24), U(.9,1.2), 3)
    if front and random.random() < .3: group('Fans'); fan(on(x,y,h*.6), U(1.4,2.4), U(-40,40))
reef_edge(blocked, extent=(-78,78,-90,84), extra=more, back=(9,19))
for x,y,r in ((-6.2,-24,0),(6.2,-38,90),(-6,-42,-90),(-19.5,-14.5,40),(-19,6.5,150),(19,3.5,60),(12.5,24.5,-30),(-12.5,25.5,20),(-31,-24.5,0),(32,-17.0,120),(33.5,3,-90),(-32.6,7.5,0),(8,-24,-60)):
    if free(x,y,.4): lamp_post(on(x,y), r); take(x,y,1.2)
group('Nooks')
for x,y,s in ((-20,-20.5,1.1),(21.5,-24.5,1.3),(-33.5,-12.5,1.2),(13,-36.5,1.2),(28.5,8.5,1.1),(9.5,28,1.3),(-20.5,30.5,1.2),(-34,-31,1.7),(-7.2,-36.5,1.0),(31,-6.5,1.0)):
    if not free(x,y,s): continue
    rock(on(x,y), s, .75); barrier(on(x,y), s, 2); take(x,y,s*1.5); [pick([coral,pipes,tuft,coral,brain,table])(on(x+cos(a)*s*1.05,y+sin(a)*s*1.05), U(.6,1.1)) for a in (U(0,2),U(2,4),U(4,6))]
scatter(330, (-46,46,-52,46), lambda x,y: math.hypot(x-LX,y-LY) > 13 and not any(math.hypot(x-a,y-b) < c for a,b,c in built))
with of_kind('Far'):
    for i,(x,y,yaw,pi_,ro,L,t0,t1) in enumerate([(-100,24,-24,6,14,58,0,1),(92,-54,60,-5,-12,56,0,.85),(84,70,130,6,10,60,.1,1)]): group('Wreck%d'%i); far_wreck(on(x,y,-.8), yaw, pi_, ro, L, 230+i, t0, t1)
    tower_wall()
surface()
frames[:] = [Matrix()]
with of_kind('Whale'): whale()
swim('Whale', V(8,10,40), (38,56), 124, .12, 1.5)
school('Fish1', 44, [(fg,fw),(fo,fg)]); school('Fish2', 50, [(fb,fw),(fb,wh3)], .45, (5,9,1.6)); swim('Fish1', V(0,8,17), (22,24), 56, .1, 1.4); swim('Fish2', V(4,4,24), (36,34), -78, .5, 1.6)
jelly('Jelly0', 1.0, 3); swim('Jelly0', V(-26,20,12), (10,8), 120, .2, 1.0, True); jelly('Jelly1', .8, 5); swim('Jelly1', V(28,-14,11), (9,8), -130, .6, 1.0, True)

# ---- for the scene ----
def work(k, pts, at):
    for x,y in pts: record('work', on(x,y,.03), on(at[0],at[1]), k)
work('Healing', [(12.9,29.2),(14.6,28.4),(11.6,30.8)], (16,32.5)); work('Cooking', [(29.0,13.0),(30.2,11.7),(32.0,11.3)], (31.4,14.2)); work('Woodcutting', [(14.4,-30.2),(16.5,-30.1),(18.6,-30.0)], (16.5,-32.5)); work('Gathering', [(-33.0,14.2),(-32.9,16.0),(-35.4,11.4)], (-37.5,15.8))
work('Farming', [(-29.1,-25.4),(-27.3,-25.4),(-25.5,-25.4),(-23.7,-25.4)], (-26.5,-30)); work('Taming', [(-31.2,-19.6),(-31.2,-21.4),(-32.2,-17.0)], (-37,-20.5)); work('Ranged', [(33.0,-1.0),(33.2,1.0),(33.2,5.2)], (40.8,1.2)); work('Melee', [(-16.2,-36.6),(-13.4,-36.6),(-10.6,-36.6)], (-13.4,-60))
work('Mining', [(-36.9,1.2),(-37.0,3.0),(-37.1,4.9),(-37.7,-.8)], (-41,2.4)); work('Magic', [(-4.5,27.4),(-6.6,28.0),(-2.4,28.0)], (-4.5,30)); work('Alchemy', [(-18.0,22.0),(-19.4,21.2),(-16.9,23.4)], (-20,24)); work('Crafting', [(p.x,p.y) for p in craft], (craft_at.x,craft_at.y))
work('Fishing', [(20.6,-21.0),(20.4,-26.4),(23.6,-31.8),(26.0,-33.0)], (PX,PY)); work('Sailing', [(33.4,-13.8),(33.4,-12.0),(33.2,-10.2)], (37,-12.5))
for x,y,k in rests: record('rest', on(x,y,.05), on(RX,RY) if k == 'Sit' else on(x*2-RX,y+.01), k)
a = math.radians(-112); mp = LC+D(a)*6.9+Z*(RH+.03); record('mark', mp, mp+E, 'maren'); record('mark', on(18.2,-7.0,.03), on(10,-7.6), 'haddock'); record('mark', on(-8.9,-3.6,.03), on(-4,-22), 'pearl'); f_ = toward(IW); record('mark', V(bess.x,bess.y,height(bess.x,bess.y)+.03), V(bess.x,bess.y,0)+f_, 'bess')
record('mark', on(0,-40), on(0,-30), 'spawn')
for (x,y),(u,v) in (((-3,-32),(0,13)),((3,-22),(20,-8)),((-9,-16),(0,-9)),((-15,-9),(-26,-6)),((8.5,-15),(0,-9)),((9.5,-4),(25,20)),((14,-12),(22,-10)),((16,6),(25,20)),((12,1.5),(0,13)),((-6,-.5),(0,-9)),((-13.5,8),(-23,13)),((-14.5,18),(-20,24)),((-8.5,27),(-4,30)),((3,29.5),(3,39)),((12.5,26),(16,32)),((20.5,-19.5),(29,-24)),((30.5,-14.5),(37,-12)),((31,1.5),(41,1)),((27.5,5.5),(31,14)),((-31.5,5.0),(-40,2)),((-22,-20),(-26,-30)),((-18,-33.5),(-13,-39)),((9.5,-30),(16,-32)),((3.5,-37),(0,0)),((-28.5,20.5),(-29,30))): record('stroll', on(x,y,.03), on(u,v))
for p,q in ((V(-10,-70,20),V(2,8,9)),(V(4,-40,7),V(0,6,8)),(V(17,-22,7.5),V(-10,2,4)),(V(12,-1,6.5),V(26,21,6.5)),(V(-12,-9,16),V(0,13,25))): record('shot', p, q)
for x,y,w in ((-6,-30,9),(10,-10,8),(-18,-2,8),(22,8,8),(-24,26,8),(30,-26,8),(-34,-24,8)): record('shaft', V(x,y,34), w)
for x,y in ((-41.5,8.5),(29.8,-24)): record('bubbles', on(x,y,.3))
