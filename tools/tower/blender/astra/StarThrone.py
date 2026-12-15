# The celestial dial. Radial voussoirs, an eight-leaf rosette and an open southern chord.
group('The_astrolabe')
r=36
n=64
theta=3*tau/n
half=r*sin(theta)
south=-r*cos(theta)
A=[-pi/2+theta+i*tau/n for i in range(n-5)]
for j in range(18):
    outer=(j+1)*2; inner=j*2
    for i,a in enumerate(around(n)):
        b=a+tau/n
        if sin(a+tau/n/2)<-cos(theta) and j==17:
            def at(t): return V(r*cos(t),south)
        else:
            def at(t): return D(t)*outer
        vs=[D(a)*inner,at(a),at(b),D(b)*inner] if j else [V(0,0),D(a)*outer,D(b)*outer]
        c=sum(vs,V(0,0))/len(vs)
        floor(*vs)
        face(slate,*vs)
        face(pick(tiles) if j not in (12,16) else pick([slate,wood,teal]),*[p.lerp(c,.012)+Z*.018 for p in vs])
for r1,w,c in [(4,.13,bronze),(7.7,.11,teal),(19.8,.15,bronze),(20.2,.09,teal),(24.12,.2,gold),(26.06,.21,gold),(31.98,.16,bronze),(34,.29,gold)]:
    band(Z*.049,r1,w,c)
star(Z*.068,8)
for i,a in enumerate(around(16)):
    d=D(a);s=Z.cross(d)
    tip=d*(22 if i%2==0 else 17)+Z*.064
    base=d*8.15+Z*.064
    m=d*13+Z*.064
    for side in (-1,1):
        p=m+s*side*1.83
        ribbon(base,p,.18,teal)
        ribbon(p,tip,.18,teal)
        ribbon(m+s*side*.92,d*16.5+Z*.065,.12,bronze)
    t=d*25+Z*.068
    face(ivory,t-d*.85,t-s*.58,t+d*.85,t+s*.58)
    if i%2==0:
        t=d*29+Z*.068
        star(t,2.1,4,bronze)
for i,(a,b) in enumerate(zip(A,A[1:])):
    v=D(a)*r;w=D(b)*r
    rail(v,w);post(v,i%2==0,i%4==0,1.34)
    beam(v-Z*2,w-Z*2,.89,2,stone)
    beam(v-Z*1.83,w-Z*1.83,1.16,.33,gold)
    if i%4==0:
        bloom(v-D(a)*1.62,1.6)
        for k in range(3): vine(v+D(a)*.56+D(a+pi/2)*(k-1)*.52+Z*.5,14,1.25)
post(D(A[-1])*r,True,True,1.3)
cyl(-Z*11,21,9,shade,36,64)
trunk(-Z*9,19)
group('The_crown')
# Six paired sweeps of crystal along the skyline, kept low at the camera side.
for side in [-1,1]:
    for j in range(6):
        a=(-.76+j*.36) if side==1 else pi-(-.76+j*.36)
        p=D(a)*33
        cyl(p,1.36,.63,shade,1.14,8)
        cyl(p+Z*.63,1.16,.16,gold,n=8)
        solid(p,1.3)
        shard(p+Z*.75,2+j*.82,.71,D(a)*(1+j*.29))
        bloom(p+D(a+pi/2)*1.8,1.15)
        bloom(p+D(a-pi/2)*1.8,1.15)
        light(p+Z*1.5,'cold',10,4)
# Throne stairs with gilded nosings. A shallow invisible ramp matches the steps for walking.
for j in range(8):
    v=V(0,22.4+j*.65)
    box(v,18-j*.76,.69,(j+1)*.28,stone)
    box(v+Z*((j+1)*.28-.06),18.1-j*.76,.74,.075,gold)
    box(v+Z*((j+1)*.28+.02),4.8,.675,.035,teal)
    if j%2==0:
        for i in [-1,1]:
            q=v+E*i*(8.4-j*.38)+Z*((j+1)*.28)
            lantern(q,1,j%4==0)
            solid(q-Z*2,.46,3)
floor(V(-8.9,22),V(8.9,22),V(6,27.28,2.24),V(-6,27.28,2.24))
for s in [-1,1]:
    block(V(s*9,22),V(s*6.2,27.3),.56,2.55)
box(V(0,30.38),12.28,6.42,2.24,stone)
box(V(0,30.38,2.24),12.5,6.5,.1,pearl)
floor(V(-6.14,27.17,2.24),V(6.14,27.17,2.24),V(6.14,33.59,2.24),V(-6.14,33.59,2.24))
for s in [-1,1]:
    rail(V(s*6.12,27.25,2.34),V(s*6.12,33.6,2.34))
    post(V(s*6.12,27.25,2.34),True,True,1.37)
rail(V(-6.12,33.6,2.34),V(6.12,33.6,2.34))
seat=V(0,30.77,2.34)
box(seat,4,3.8,1.37,bronze)
box(seat+Z*1.37,3.91,3.88,.32,wine)
box(seat+N*1.55,3.84,.68,6.54,teal)
def jewel(p,w,h,c):
    a=p-E*w;b=p+Z*h;d=p+E*w;e=p-Z*h;tip=p-N*w*.58
    for v,u in [(a,e),(e,d),(d,b),(b,a)]: face(c,v,u,tip)
# Gilded feet, upholstered apron and a raised almond-shaped crest.
for j in range(3):
    box(seat+Z*(j*.16),4.6-.24*j,4.35-.21*j,.16,[slate,pearl,gold][j])
box(seat-N*1.91+Z*.48,3.53,.1,.76,deep)
for j in range(-3,4): jewel(seat-N*1.99+E*j*.49+Z*.87,.17,.28,ivory)
for sign in [-1,1]:
    def on(x,z,y):return seat+E*sign*x+Z*z+N*y
    for x,z,w in [(1.68,6.6,.135),(1.43,5.86,.079)]:
        path=[on(x,1.3,1),on(x,z-.6,1),on(x*.88,z+.05,1),on(x*.53,z+.57,1),on(0,z+1.23,1)]
        for a,b in zip(path,path[1:]): tube(a,b,w,w,ivory if x<1.6 else gold,7)
    a=on(1.61,6.48,1.13);b=on(0,7.67,1.13);v=on(0,6.48,1.13)
    face(teal,*([v,a,b] if sign>0 else [v,b,a]))
    for y in [-1.76,1.62]:
        p=on(1.91,.37,y)
        cyl(p,.34,1.82,pearl,.24,8)
        cyl(p+Z*1.78,.37,.31,bronze,.29,8)
    for k in range(3):
        q=on(1.45-k*.21,4.67-k*.62,1.018)
        tube(q,on(.33,4-k*.53,1.018),.055,.019,gold,5)
jewel(seat+N*.86+Z*5.2,.49,1.35,gold)
jewel(seat+N*.6+Z*5.2,.26,.88,azure)
box(seat+N*1.15+Z*1.71,2.93,.19,4.59,wine)
block(seat-E*2,seat+E*2,3.78,6)
for s in [-1,1]:
    box(seat+E*s*1.88,.43,3.94,2.35,gold)
    cyl(seat+E*s*1.88-N*1.63+Z*2.35,.24,.64,ice,.015,6)
    for j in range(5):
        d=E*s
        p=seat+N*1.82+d*(.26+.5*j)
        tube(p,p+Z*(11-j*1.2)+d*j*.8,.58,.02,[pearl,gold,stone],6)
    arch(seat+E*s*6+N*3-Z*2.3,seat+E*s*16+N*1-Z*6,12,1.25)
    for j in range(3):
        q=V(s*(9+j*3),30-j*1.3)
        geode(q,6.7-j*1.4)
        solid(q,1.87)
# The eclipse behind Ilyvaine. Two rings of pierced filigree catch a star between them.
center=V(0,35,12.1)
def polar(a,d): return center+(E*cos(a)+Z*sin(a))*d
for a in around(64):
    b=a+tau/64
    for rad,w,c in [(6.4,.15,ivory),(7.3,.28,gold),(7.78,.075,flame)]:
        tube(polar(a,rad),polar(b,rad),w,w,c,6)
for j,a in enumerate(around(32)):
    tube(polar(a,6.4),polar(a,7.36),.086,.1,bronze,5)
    tube(polar(a,7.4),polar(a,10.8 if j%4==0 else 9.1 if j%2==0 else 8.3),.39,.015,ivory,5)
for j in range(8):
    a=j*tau/8
    tube(center,polar(a,3.25 if j%2==0 else 1.94),.67,.008,[gold,amber,ivory],5)
light(seat+Z*4-N*3,'warm',17,12)
light(center-N*4,'cold',19,14)
group('Processional')
# The cut-stone approach, level with the court.
paving(-half,-89,half,south)
for s in [-1,1]:
    fence(V(half*s,-89),V(half*s,south))
    beam(V(half*s,-89,-2),V(half*s,south,-2),.82,2,stone)
    for x,w,c in [(7,.64,teal),(6.51,.15,gold),(7.5,.16,gold)]:
        ribbon(V(x*s,-89,.05),V(x*s,south,.05),w,c)
    for y in [-86,-74,-61,-48,-38]:
        p=V(s*(half-1.6),y)
        bloom(p,1.26)
        if y in [-74,-48]:
            geode(p,2.6);solid(p,.91)
        tree(V(s*15,y,-14),1.53)
        tube(V(s*15,y,-14),V(0,y,-22),1,3,wood,7)
fence(V(-half,-89),V(half,-89))
box(V(0,(-89+south)/2,-2.16),2*half,89+south,2.13,shade)
star(V(0,-80,.05),5.4)
for y in [-66,-58,-50,-42]:
    p=V(0,y,.054)
    face(gold,p-N*1.24,p+E*.78,p+N*1.24,p-E*.78)
trunk(V(0,-79,-2),6)
group('Vista_Canopy')
for j,a in enumerate(around(27)):
    v=D(a)*U(43,53)-Z*U(17,26)
    tree(v,U(1.63,2.17))
    tube(-Z*34,v,4.1,1.6,[wood,bark,wood],7)
    if j%3==0: tree(v+D(a)*22-Z*14,2.96)
for j in range(22):
    a=tau*j/22
    p=D(a)*U(74,114)-Z*U(26,41)
    if abs(p.x)<19 and p.y>0: continue
    house(p,U(4,6),U(10,24))
for j in range(6): tree(V((-1)**j*U(27,65),-60-j*9,-37),3)
# The very small regent.
p=seat+Z*1.69-N*.58
cyl(p,.43,.46,amber,.56,10)
cyl(p+Z*.39-N*.25,.3,.49,gold,.265,10)
box(p+Z*.54-N*.61,.37,.36,.13,bronze)
for s in [-1,1]:
    cyl(p+Z*.68-N*.482+E*s*.159,.055,.092,night,n=6)
    tube(p+E*s*.432+Z*.31,p+N*.4+E*s*.51+Z*.36,.16,.03,ivory,6)
for a in around(5): cyl(p+Z*.84-N*.25+D(a)*.177,.095,.246,ivory,.011,5)
mark(V(0,-82),'spawn');mark(V(0,0),'boss')
for a in around(16):
    t=a+pi/16
    mark(D(t)*(21.25 if sin(t)>.9 else 23.8))