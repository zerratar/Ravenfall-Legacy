# The Maelstrom (part 8-10, Captain Fathom), concept docs/mockups/tower/band8/concept-maelstrom.jpg.
# The eye of a whirlpool that stands still. The group comes in from the south onto a half ring of sand, goes round it west
# or east under the kraken's arms, and in over a neck of sand to the great compass, where the captain waits before his own
# stern. Walls of water all round, with the ships that did not make it still in them.
M, RA, RR = V(0,10), 27.0, 52.0   # the eye, the compass's edge, the ring's middle
aw, ae = math.radians(197), math.radians(343)
def land(x, y):
    dx, dy = x-M.x, y-M.y; r = math.hypot(dx,dy); a = math.atan2(dy,dx)%tau; ends = [M+D(b)*RR for b in (aw,ae)]
    ring_ = 8.6-abs(r-RR) if aw < a < ae else max(8.6-math.hypot(x-e.x,y-e.y) for e in ends)
    neck = max(6.4-seg(x,y,(M+D(b)*20)[:2],(M+D(b)*RR)[:2]) for b in (aw,ae))
    return max(RA+.6-r, ring_, neck, 15-seg(x,y,(0,-62),(0,-46)))+.35*sin(x*.31+y*.17)+.3*sin(y*.41-x*.13)
def inside(x, y): return land(x,y)
def height(x, y):
    r = math.hypot(x-M.x,y-M.y); h = .5*sin(x*.065+3)*cos(y*.057)+.3*sin(x*.13-y*.092)+.2*sin(x*.21+y*.19); h *= smooth(27,36,r); o = -land(x,y)
    if r > RA+2 and o > 0: h -= 1.5*smooth(1,5,o)*(1 if r < RR-6 else 0)
    if r > 66: h += 9*smooth(66,96,r)
    return h
def on(x, y, up=0): return V(x, y, height(x,y)+up)
def silt(x, y): l = land(x,y); return max(.5*smooth(-2,-12,l), .85*smooth(-16,-44,l))
seabed(height, inside, silt=silt)
def ar(a, r, z=0.0): return M+D(a)*r+Z*z

# ---- the compass: slabs in rings, a star over them, waves between ----
group('Compass')
with of_kind('Live'):
    for ra,rb,n in ((2.6,5.4,14),(5.4,8.2,22),(8.2,11.2,28),(11.2,14.2,36),(14.9,18.2,42),(18.2,21.4,50),(22.2,24.9,56),(24.9,27.2,60)):
        t = U(0,1)
        for i in range(n):
            if rb > 27 and random.random() < .16: continue
            a, b = tau*(i+t)/n, tau*(i+1+t)/n; g = .04; face(pick([mz1,mz1,mz5,mz1,tr2]), ar(a+g/rb,rb-.04,.05), ar((a+b)/2,rb-.03,.05), ar(b-g/rb,rb-.04,.05), ar(b-g/ra,ra+.04,.05), ar(a+g/ra,ra+.04,.05))
    face(st4, *[ar(a,27.2,.015) for a in around(60)])
    for ra,rb,c in ((14.2,14.9,mz3),(21.4,22.2,mz2),(2.2,2.7,mz3)):
        for i in range(60): a, b = tau*i/60, tau*(i+1)/60; face(c, ar(a,rb,.09), ar(b,rb,.09), ar(b,ra,.09), ar(a,ra,.09))
    face(mz2, *[ar(a,2.25,.13) for a in around(24)])
    for j in range(16):   # the star: long points north, south, east and west, shorter ones between
        a = -pi/2+j*tau/16; r = 20.4 if j%4 == 0 else 13.4 if j%2 == 0 else 7.6; z = .19-.03*(0 if j%4 == 0 else 1 if j%2 == 0 else 2); w = .30 if j%4 == 0 else .30 if j%2 == 0 else .2; rb = 4.6 if j%2 == 0 else 4.0
        for s,c in ((-1,mz2),(1,mz3 if j%4 == 0 else mz5 if j%2 == 0 else st2)): face(c, *[v for v in ((ar(a,2.3,z),ar(a+s*w,rb,z-.02),ar(a,r,z-.02)) if s < 0 else (ar(a,2.3,z),ar(a,r,z-.02),ar(a+s*w,rb,z-.02)))][::1])
    for j in range(4):
        a = -pi/2+j*pi/2; face(mz3, ar(a,22.9,.13), ar(a+.045,24.6,.13), ar(a,27.0,.13), ar(a-.045,24.6,.13))   # a gilt point outside the rings
        for s in (-1,1):   # three waves rolling along each quarter
            for i in range(3):
                b = a+pi/4+s*(.13+i*.20); c = ar(b,17.7,.12); e = D(b+pi/2)*s; o = D(b); pts = []
                for q in range(15): u = q/14; th = u*tau*1.15; rr = 1.35*(1-u*.78); pts.append(c+e*(cos(th)*rr*1.05)+o*(sin(th)*rr+.25))
                pts = [c+e*(1.4+2.0)-o*1.55, c+e*2.5-o*1.0]+pts
                for u,v in zip(range(len(pts)-1),range(1,len(pts))):
                    p, q = pts[u], pts[v]; d = (q-p).normalized(); n_ = Z.cross(d); wa, wb = .34*(1-.7*u/len(pts))+(.12 if u < 3 else 0), .34*(1-.7*v/len(pts))+(.12 if v < 3 else 0); face(mz4, p-n_*wa, q-n_*wb, q+n_*wb, p+n_*wa)
group('Kerb')
for i in range(72):   # its edge, half gone; open where one comes in and before the stair
    a = tau*(i+.5)/72; m = min(abs((a-b+pi)%tau-pi) for b in (aw,ae,pi/2))
    if m < .29 or random.random() < .22: continue
    q = ar(a,RA+1.5); bar(q+D(a+pi/2)*1.05-Z*.3, q-D(a+pi/2)*1.05-Z*.3+Z*U(-.12,.12), 1.1, U(1.1,1.7), [st1,st3,st2,st1])
for b in (aw,ae):
    for s in (-1,1):
        q = ar(b+s*.30,RA+2.2); box(q-Z*1.2, 2.0, 2.0, 3.6, [st1,st3,st2]); box(q+Z*2.4, 2.4, 2.4, .4, tr1); lantern(q+Z*2.8, 1.5, True, False, 15, 6); barrier(q, 1.4, 3); take(q.x,q.y,2)
for a in (math.radians(228),math.radians(312),math.radians(26),math.radians(154),math.radians(262),math.radians(281)):
    q = ar(a,RA+2.6); box(q-Z*2.2, 1.8, 1.8, 4.2, [st1,st3,st2]); box(q+Z*2.0, 2.2, 2.2, .35, tr2); lantern(q+Z*2.35, 1.35, True, False, 13, 5); take(q.x,q.y,2)

# ---- the captain's stern, and his chair ----
group('Stern')
SC, SR, SH = V(0,76), 26.0, 16.5; a0, a1 = math.radians(206), math.radians(334); cols = 26
def sp(t, z, o=0.0): a = a0+(a1-a0)*t; r = SR+z*.13+.6*sin(z*.32)+o; return V(SC.x+cos(a)*r*1.12, SC.y+sin(a)*r, z)
wins = [(.10,8.2),(.21,8.2),(.32,8.2),(.68,8.2),(.79,8.2),(.90,8.2),(.10,3.4),(.21,3.4),(.79,3.4),(.90,3.4)]
for j in range(17):
    z0, z1 = -2+j*1.03, -2+(j+1)*1.03; off = (j%3)*.33
    for i in range(cols//2+1):
        t0, t1 = clamp((i-off)*2/cols), clamp((i+1-off)*2/cols)
        if t1-t0 < .01: continue
        n = 3; o = U(.0,.12); c = pick([w2,w1,w7,w3,w1])
        for q in range(n): u, v = t0+(t1-t0)*q/n+(.0015 if q == 0 else 0), t0+(t1-t0)*(q+1)/n-(.0015 if q == n-1 else 0); face(c, sp(u,z0+.03,o), sp(v,z0+.03,o), sp(v,z1-.03,o), sp(u,z1-.03,o))
for i in range(cols): u, v = i/cols, (i+1)/cols; face(w5, sp(u,-2,-.12), sp(v,-2,-.12), sp(v,SH,-.12), sp(u,SH,-.12)); face(pick([w3,w6,w2]), sp(u,SH,.3), sp(v,SH,.3), V(sp(v,SH).x*.80,SC.y-4,SH), V(sp(u,SH).x*.80,SC.y-4,SH)); face(w1, V(sp(u,SH).x*.8,SC.y-4,SH), V(sp(v,SH).x*.8,SC.y-4,SH), V(sp(v,SH).x*.8,SC.y-3,-2), V(sp(u,SH).x*.8,SC.y-3,-2))
for z,o,c,w,h in ((.9,.35,w4,.7,.5),(5.9,.45,goldd,.75,.42),(11.4,.45,gold,.75,.42),(SH,.65,w4,1.0,.6),(SH+1.9,.55,gold,.5,.35)):
    for i in range(cols): bar(sp(i/cols,z,o), sp((i+1)/cols,z,o), w, h, c)
for i in range(cols+1): t = i/cols; cyl(sp(t,SH,.55), .17, 1.8, w6, .12, 6) if i%2 else bar(sp(t,SH-.2,.55), sp(t,SH+2.2,.55), .45, .45, w4, up=N)
for t in (0,.155,.265,.385,.615,.735,.845,1): path_tube([sp(t,z,.3) for z in (-2,1,4,7,10,13,SH)], .42, [rib,ribd,rib,ribd], 4)
for t,z in wins:
    c = sp(t,z,.22); a = a0+(a1-a0)*t; d = D(a); e = Z.cross(d); arc = [(-1.15,-1.5),(1.15,-1.5),(1.15,.7),(.95,1.35),(.5,1.8),(0,1.95),(-.5,1.8),(-.95,1.35),(-1.15,.7)]
    on_ = random.random() < .85; face(window if on_ else r4, *[c+e*x+Z*y for x,y in arc], k='Live'); f = [c+d*.12+e*x*1.10+Z*y*1.07 for x,y in arc]; [bar(p, q, .28, .34, gold, up=d) for p,q in zip(f,f[1:]+f[:1])]; bar(c+d*.08-Z*1.5, c+d*.08+Z*1.9, .12, .12, w5, up=d); [bar(c+d*.08-e*1.1+Z*y, c+d*.08+e*1.1+Z*y, .12, .12, w5) for y in (-.7,.1,.8)]
    if on_ and z > 5: light(c+d*2.6, 'warm', 11, 4)
P0 = lambda x,z,o=0: V(x, sp(.5,6).y-.55-o, z)   # the great doors under the crest
arched(lambda x,z,o=0: P0(x,z,-o), -4.4, 4.4, 2.6, 12.4, 0, 2.5, 6.6, (w4,w1), (gold,goldd), .5, 10); [bar(P0(-2.1+.6*i,2.6,-.35), P0(-2.1+.6*i,6.8+2.4*sqrt(max(0,1-((-2.1+.6*i)/2.5)**2)),-.35), .56, .2, pick([w2,w7,w1]), up=N) for i in range(8)]; [bar(P0(-2.4,z,-.2), P0(2.4,z,-.2), .16, .34, i3) for z in (4.2,6.4)]
skull(P0(0,SH+.2,.9), 0, 3.0)
for s in (-1,1):   # gilt scrolls either side of it
    path_tube([P0(s*(2.6+1.9*sin(u*2.6)+u*.9),SH-1.0-u*1.4+1.2*sin(u*3.4),.8) for u in [i/12*2 for i in range(13)]], [.62-.036*i for i in range(13)], [gold,goldd], 6)
for t,l in ((.40,8.5),(.60,8.5),(.05,6),(.95,6)):   # red banners down its front, weed and shells all over it
    a = a0+(a1-a0)*t; d = D(a); e = Z.cross(d); top = sp(t,SH-1.2,.9); bar(top-e*1.7, top+e*1.7, .25, .25, w4); cloth(top-e*1.5, top+e*1.5, l, c=(car,card), n=6, m=6, torn=.35, belly=.25, out_=d)
    for q in range(6): c = top+d*.28-Z*(l*.36); u = q*pi/3; face(gold, c+(e*cos(u)+Z*sin(u))*.95, c+(e*cos(u+pi/6)+Z*sin(u+pi/6))*.3, c, c+(e*cos(u-pi/6)+Z*sin(u-pi/6))*.3, k='Live')
for t,z,l in ((.13,SH,5),(.29,SH,3.6),(.72,SH,4.2),(.88,SH,5.5),(.03,11,4),(.97,11,3.4),(.25,5.7,2.6),(.78,5.7,2.8)): d = D(a0+(a1-a0)*t); drape(sp(t,z,.95), d, l, 7, 2.4)
for t,z in ((.07,6.8),(.16,1.8),(.27,2.2),(.36,5),(.64,2.6),(.73,6.6),(.84,1.6),(.95,7.5),(.44,12.9),(.57,13.1)): barnacles(sp(t,z,.25), (D(a0+(a1-a0)*t)+Z*.1).normalized(), 11, 1.1, 1.7)
for t in (.10,.24,.36,.66,.80,.92): pick([coral,coral,pipes])(sp(t,SH+.1,-1.4), U(1.2,2.0))
group('Dais')
DY0, DY1, DZ, DW = 37.6, sp(.5,3).y+2, 2.6, 7.6   # a stair up from the ring to where he sat
for i in range(7):
    y0, y1, z = DY0+i*.62, DY0+(i+1)*.62, DZ*(i+1)/7; [face(pick([pv1,pv3,st3]), V(-5.4+10.8*j/5+.03,y0,z), V(-5.4+10.8*(j+1)/5-.03,y0,z), V(-5.4+10.8*(j+1)/5-.03,y1,z), V(-5.4+10.8*j/5+.03,y1,z)) for j in range(5)]; face(pv2, V(-5.4,y0,z-DZ/7), V(5.4,y0,z-DZ/7), V(5.4,y0,z), V(-5.4,y0,z))
yt = DY0+7*.62
for i in range(9): face(pick([w3,w6,w2,w7]), V(-DW+2*DW*i/9+.03,yt,DZ), V(-DW+2*DW*(i+1)/9-.03,yt,DZ), V(-DW+2*DW*(i+1)/9-.03,DY1,DZ), V(-DW+2*DW*i/9+.03,DY1,DZ))
face(w5, V(-DW,yt,-1), V(DW,yt,-1), V(DW,yt,DZ), V(-DW,yt,DZ))
for s in (-1,1):
    face(w1, V(s*DW,yt,-1), V(s*DW,DY1,-1), V(s*DW,DY1,DZ), V(s*DW,yt,DZ)); face(st2, V(s*5.4,DY0,-1), V(s*5.4,yt,-1), V(s*5.4,yt,DZ), V(s*5.4,DY0,.3)); bar(V(s*5.8,DY0-.2,1.4), V(s*5.8,yt+.2,DZ+1.3), .5, .32, w4); [bar(V(s*5.8,DY0+q*1.4,.2+q*.8), V(s*5.8,DY0+q*1.4,1.5+q*.85), .3, .3, w4, up=N) for q in range(4)]
    c = V(s*6.6,DY0-.9,0); box(c-Z, 2.3, 2.3, 3.6, [st1,st3,st2]); box(c+Z*2.6, 2.7, 2.7, .4, tr1); lantern(c+Z*3.0, 1.7, True, False, 16, 7); take(c.x,c.y,2)
    bar(V(s*DW,yt,DZ+1.3), V(s*DW,DY1,DZ+1.3), .4, .3, gold); [cyl(V(s*DW,yt+.3+q*1.1,DZ), .14, 1.2, w6, .1, 6) for q in range(int((DY1-yt)/1.1))]
face(car, V(-1.7,yt+.1,DZ+.05), V(1.7,yt+.1,DZ+.05), V(1.7,DY1-1.4,DZ+.05), V(-1.7,DY1-1.4,DZ+.05)); [face(car if i%2 else card, V(-1.7,DY0+i*.62-.02,DZ*(i+1)/7+.03), V(1.7,DY0+i*.62-.02,DZ*(i+1)/7+.03), V(1.7,DY0+(i+1)*.62,DZ*(i+1)/7+.03), V(-1.7,DY0+(i+1)*.62,DZ*(i+1)/7+.03)) for i in range(7)]
with at_frame(V(0,yt+3.6,DZ), scale=1.55):   # the chair, empty: he is standing on the compass
    box(V(0,0,0), 3.4, 2.6, .9, [w4,w1]); box(V(0,-.05,.9), 2.5, 2.1, .4, car); bar(V(0,1.05,.8), V(0,1.55,5.4), 2.7, .4, goldd, up=N); bar(V(0,.78,1.2), V(0,1.24,5.0), 2.1, .16, carl, up=N)
    for s in (-1,1): bar(V(s*1.5,.9,.6), V(s*1.5,1.6,6.0), .42, .5, w1, up=N); blob(V(s*1.5,1.62,6.2), V(.34,.34,.38), gold, 12, 'Live'); bar(V(s*1.5,-1.0,1.9), V(s*1.5,1.1,2.0), .45, .3, w4); bar(V(s*1.5,-.95,.8), V(s*1.5,-.95,1.9), .34, .34, w4, up=N); blob(V(s*1.5,-1.05,2.05), V(.28,.28,.24), gold, 10, 'Live')
    skull(V(0,1.15,5.6), 0, .62, False); [bar(V(0,1.45,4.9), V(s*1.9,1.6,6.3), .16, .16, i3, up=N) for s in (-1,1)]
with of_kind('Barrier'): box(V(0,DY0+12,-1), 2*DW+1, 24.5, 8, dark)
group('Rigging')
for s in (-1,1):   # what is left of the rigging, red rags on it
    m0 = on(s*31,42,0); mast(m0-Z*1, m0+V(s*.8,.6,15), .55, yaw=s*12, yards=(), nest=False, ropes=False); barrier(m0, 1, 4); take(m0.x,m0.y,2)
    m1 = on(s*40,29,0); mast(m1-Z*1, m1+V(s*1.0,-.4,11), .45, yaw=s*20, yards=(), nest=False, ropes=False); barrier(m1, 1, 4); take(m1.x,m1.y,2)
    for a,b,n,dr in ((sp(.03 if s < 0 else .97,SH+1.6,.6),m0+V(s*.7,.5,14),3,3.6),(m0+V(s*.6,.4,12.4),m1+V(s*.9,-.3,10),2,3.2)):
        k_ = 10; r_ = [a.lerp(b,i/k_)-Z*2.4*sin(pi*i/k_) for i in range(k_+1)]; path_tube(r_, .12, [rope,roped], 5, caps=False)
        for i in range(n): u = 1+i*3; cloth(r_[u], r_[u+2], dr, c=(car,card), n=5, m=4, torn=.6, belly=.35, out_=V(0,-1))
mt = V(0,SC.y-6,SH); mast(mt-Z*2, mt+V(1.6,-1,20), 1.0, yaw=6, yards=((.55,13,8),(.85,8,5)))
for t in (.06,.94): bar(sp(t,SH,.55), sp(t,SH+3.6,.55), .4, .4, w4, up=N); lantern(sp(t,SH+3.7,.55), 2.0, True, False, 18, 7)

# ---- the kraken: only its arms, and only for now ----
arms = [(math.radians(214),39,17,2.0),(math.radians(326),39.5,17,2.0),(math.radians(252),39,13,1.5),(math.radians(290),38.6,14,1.6),(math.radians(172),44,25,2.9),(math.radians(8),44,25,2.9),(math.radians(146),52,20,2.3),(math.radians(35),53,20,2.3),(math.radians(226),69,22,2.6),(math.radians(316),69.5,22,2.6),(math.radians(250),67,15,1.8),(math.radians(293),67.5,16,1.8)]
for i,(a,r,L,w) in enumerate(arms):
    q = ar(a,r); group('Kraken%d'%(i//3)); inw = r > 60 or r < 42 and i%2 == 0 or 3 < i < 8
    yaw = math.degrees(a)-90+(0 if inw else 180); tentacle(on(q.x,q.y,-.4), yaw+U(-14,14), L, w, U(.92,1.08)); take(q.x,q.y,w*1.8)

# ---- something older than ships ----
group('Ruins')
for a,r,h,wh in ((205,63.5,10,True),(219,62.5,9,False),(240,63,10,True),(300,63,10,True),(321,62.5,9,False),(335,63.5,10,True),(183,37,8,True),(357,37,8,True),(270,36,7,False)):
    b = math.radians(a); q = ar(b,r); 
    if free(q.x,q.y,2.2): ruin(on(q.x,q.y,-.3), a+90, 4.4, h, wh); take(q.x,q.y,3.6)
def blocked(x, y, r): return land(x,y) > r*.4-1 or (abs(x) < 34+r*.5 and y > 36) or not free(x,y,r*.8)
def more(x, y, R, h, front):
    if random.random() < (.10 if front else .5):
        q = D(U(0,tau))*R*U(.6,1.0); a, b = x+q.x, y+q.y
        if land(a,b) < -2 and not blocked(a,b,1): group('Kelp_%s'%('W' if x < 0 else 'E')); kelp(on(a,b), U(11,19), U(1.2,1.7), 3)
reef_edge(blocked, extent=(-84,84,-84,74), extra=more, low=(1.4,3.0), back=(6,13))
for x,y,R,h in ((-22,41,4.5,5),(22,41,4.5,5),(-33,50,6,8),(33,50,6,8)): ledges(x, y, R, h, lambda a,b,r: land(a,b) > .5 or abs(a) < 12)
group('Nooks')
for i,(x,y,s) in enumerate(((-15,-70,1.6),(14,-69,1.5),(-9,-34,1.3),(10,-35,1.2),(-46,-22,1.3),(47,-20,1.4),(-53,-8,1.2),(54,-9,1.2))): rock(on(x,y), s, .75); take(x,y,s*1.5); [pick([coral,pipes,tuft,coral,brain])(on(x+cos(a)*s*1.05,y+sin(a)*s*1.05), U(.6,1.1)) for a in (U(0,2),U(2,4),U(4,6))]
for x,y,r in ((-5.5,-60,20),(6,-52,200),(-36,-32,60),(36,-31,-60)): lamp_post(on(x,y), r); take(x,y,1.2)
anchor_ = on(10,-59); [frames.append(frames[-1] @ (Matrix.Translation(anchor_) @ Matrix.Rotation(.9,4,'X') @ Matrix.Rotation(.5,4,'Y'))), anchor(.5), frames.pop()]; barrier(anchor_, 1.6, 3); take(10,-59,2.5)
chest(on(-8.5,-66), 40, 1.2); take(-8.5,-66,1.6); barrel(on(-11,-57), 30, True); take(-11,-57,1.2); crate(on(12,-65), 25, 1.3); take(12,-65,1.3); cannon(on(-52,-14), 60, 8, 1.1); take(-52,-14,2)
scatter(330, (-64,64,-80,12), lambda x,y: math.hypot(x-M.x,y-M.y) > RA+2)
group('Rubble')
for _ in range(40):   # slabs lifted out of the compass's edge
    a = U(0,tau); q = ar(a,RA+U(-1.0,1.6)); 
    if min(abs((a-b+pi)%tau-pi) for b in (aw,ae,pi/2)) > .3:
        with at_frame(q+Z*.05, U(0,360), U(-9,9), U(-9,9)): box(V(0,0,0), U(.7,1.5), U(.5,1.0), .22, [mz1,mz5,st3])
with of_kind('Far'):
    whirlpool(M, 97, 140, 50)
    for i,(a,r,z,yaw,pi_,ro,L,t0,t1) in enumerate([(150,100,17,250,24,30,40,0,1),(118,104,27,225,-12,26,30,0,1),(58,102,24,-40,16,-30,34,0,1),(24,100,15,-75,-22,-34,42,0,.8),(196,99,12,300,14,38,34,.15,1),(340,99,13,-120,12,-36,36,0,1),(232,98,22,330,-14,30,30,0,1),(306,99,20,-150,16,-28,32,0,.85)]):
        q = ar(math.radians(a),r,z); group('Wreck%d'%i); far_wreck(q, yaw, pi_, ro, L, 120+i, t0, t1)
surface()

# ---- swimmers ----
frames[:] = [Matrix()]
with of_kind('Whale'): whale()
swim('Whale', V(4,4,42), (40,46), 104, .30, 1.6)
school('Fish1', 46, [(fg,fw),(fo,fg)]); school('Fish2', 60, [(fb,fw),(fb,wh3)], .45, (5,9,1.6))
swim('Fish1', V(0,8,20), (58,54), 70, .1, 2.0); swim('Fish2', V(0,8,28), (66,62), 82, .5, 2.4)

# ---- for the scene ----
for w,s in (('west',-1),('east',1)):
    for x,y in ((0,-60),(s*24,-37),(s*42,-20),(s*49.5,-5),(s*24,2.8),(0,8)): record('way', on(x,y), w)
record('spawn', on(0,-64)); record('boss', V(0,12,.2))
for s in (-1,1):
    for x,y in ((7,-46),(15,-39),(12,-47),(23,-41),(27,-32),(34,-31),(38,-22),(44,-25),(43,-13),(50,-15),(47,-5),(53,-3),(38,-1)): record('spot', on(s*x,y))
for x,y,w in ((0,10,15),(-17,20,9),(16,2,9),(0,-58,9),(-46,-16,8),(45,-14,8),(-28,58,8),(30,57,8)): record('shaft', V(x,y,30), w)
for x,y in ((-37,-8),(38,-10),(0,-26),(-20,44),(21,44),(-14,-66)): record('bubbles', on(x,y,.2))
for a in (200,240,300,340,20,160): q = ar(math.radians(a),36); light(V(q.x,q.y,3), 'cold', 14, 4)
