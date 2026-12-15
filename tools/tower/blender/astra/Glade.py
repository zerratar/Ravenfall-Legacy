# A broken cloister, two long water gardens and the impact basin.
group('The_parterre')
for data in [(-42,-64,42,-12),(-42,12,42,64),(-42,-12,-12,12),(12,-12,42,12)]:
    paving(*data,c=rock)
for i in [-1,1]:
    for j in [-1,1]:
        # A pale processional walk ends at the broken lip of the impact.
        paving(-10, min(j*12,j*64),10,max(j*12,j*64),.034,walk=False) if i==1 else None
        a=V(i*8,j*12,.079);b=V(i*8,j*64,.079)
        ribbon(a,b,.76,teal);ribbon(a+E*i*.54,b+E*i*.54,.12,gold)
        paving(min(i*12,i*42),-6,max(i*12,i*42),6,.034,walk=False) if j==1 else None
        # Sunken blue water with lantern reflections. The basin kerb sits proud of the paving.
        p=V(i*22.5,j*28.5,.045)
        mirror(p,13,35)
        for s in [-1,1]:
            x=i*(22.5+s*7.7)
            hedge(V(x,j*14),V(x,j*29),1.85,.61)
            hedge(V(x,j*35),V(x,j*45),1.85,.72)
            post(V(x,j*32),True,True,1.32)
            solid(V(x,j*32),.58)
        hedge(V(i*15,j*48),V(i*30,j*48),2.6,.72)
        for y in [11,46]:
            v=V(i*22.5,j*y,.55)
            cyl(v,1.1,.42,shade,.9,8); lantern(v+Z*.42,1.12,True)
        for y in [18,43]:
            p=V(i*36,j*y)
            cyl(p,2.61,.39,stone,n=12);cyl(p+Z*.39,2.4,.15,pine)
            solid(p,2.55)
            tree(p+Z*.4,.79)
            for a in around(4): bloom(p+D(a)*1.58+Z*.48,1.09)
        p=V(i*13.2,j*10.4)
        cyl(p,1.96,.5,slate);cyl(p+Z*.5,1.6,1.43,stone,1.31,8);cyl(p+Z*1.93,1.63,.32,pearl,n=8)
        solid(p,1.9,5)
        record('statue',p+Z*2.25,1.65,180 if j==1 else 0,'01' if i==1 else '02')
        bloom(p-N*1.92,1.3);bloom(p+N*1.88,1.25)
        light(p+Z*3,'cold',8,3)
        for k in range(4):
            q=V(i*U(11.9,14),j*(19+k*6))
            bloom(q,1.36)
        for y in [54,60]:
            hedge(V(i*19,j*y),V(i*39,j*y),2.6,1.28)
    fence(V(i*42,-64),V(i*42,64))
    fence(V(-42,i*64),V(42,i*64))
    star(V(0,i*47,.09),6,8,teal)
# A true depression edged with lifted, broken paving. The outer ring fits the square cutout.
group('First_impact')
rings=[]
for r,z in [(12,0),(10,.26),(7.7,1),(6.4,-.23),(4,-1.7),(.1,-2.16)]:
    ring=[]
    for a in around(48):
        d=D(a)
        v=d*(12/max(abs(d.x),abs(d.y)))+Z*.046 if r==12 else d*(r*U(.94,1.06))+Z*(z+U(-.17,.23))
        ring.append(v)
    if rings: join(rings[-1],ring,[rock,shade,slate,ink,shade] if r<10 else [shade,rock,t5,rock,t1])
    rings.append(ring)
cyl(V(0,0,-2.4),4.3,.83,deep)
solid(V(0,0,-2.5),9.2,6,36)
for a in around(22):
    d=D(a)
    p=d*U(6.6,9)+Z*.18
    tube(p-Z*.6,p+d*U(.35,1.3)+Z*U(.64,1.82),U(.72,1.5),U(.45,.94),[slate,rock,ink,shade],5)
    q=d*10+Z*.38
    ribbon(q,d*U(12.4,15.2)+Z*.095,U(.076,.19),azure if int(a*19)%3==0 else ink)
for j in range(90):
    a=U(0,tau); d=D(a);u=U(7.5,11.3)
    p=d*u+Z*max(.025,(10-u)*.3)
    r=U(.12,.66)
    tube(p-Z*.22,p+d*r*.37+Z*r*U(.33,1.08),r,r*.75,[shade,slate,rock,t5],5)
    if j%5==0:
        q=d*10+Z*.46; t=d*U(11.6,13)+Z*.125+D(a+pi/2)*.24
        ribbon(q,t,.09,azure)
        ribbon(t,t+d*1.14+D(a-1)*.52,.045,azure)
shard(V(-1,0,-2),10.85,2.02,V(4,1))
shard(V(-.7,-1.1,-.28),6,1.08,V(-1.3,-1.6))
for i,a in enumerate(around(10)):
    d=D(a)
    shard(d*U(2.4,4.2)-Z*1.63,U(2.35,5.3),U(.36,.86),d*1.56)
    light(d*6+Z*1.35,'cold',8,3.8) if i%2==0 else None
group('Cloister')
for s in [-1,1]:
    for j in range(10):
        p=V(s*41.7,-60+12*j)
        if (j+s)%4!=0: arch(p,p+N*12,9.3,1.05)
        else:
            cyl(p,.9,3.1,pearl,.69,9)
            tube(p+N*2+Z*.55,p+N*7+Z*.55,.66,.63,stone,9)
        for k in range(3): vine(p+N*(k*.32-.4)-E*s*.56+Z*5,12,1.23)
        tree(p+E*s*6+N*3,1.74)
        bloom(p-E*s*1.45,1.7)
    for j in range(4):
        p=V(s*(9+j*8),63)
        arch(p,p+E*s*8,9.6,1.07)
        tree(p+N*6,1.63)
    for y in [-54,-36,-18,18,36,54]:
        p=V(s*10.51,y)
        post(p,True,True,1.21);solid(p,.6)
        for d in [-1,1]: bloom(p+N*1.65*d,1.1)
garden_gate(V(0,63),14,14)
group('Vista_Garden')
box(V(0,0,-5),255,255,2.4,pine)
box(V(0,0,-3.3),83.9,127.9,3.28,shade)
for i in [-1,1]:
    for j in range(15):
        p=V((j-7)*6.5,i*U(69,75),-3.1)
        tree(p,U(.9,1.48))
    for j in range(75):
        v=V(U(-53,53),i*U(65,75),-2.85) if j%2==0 else V(i*U(43,54),U(-65,65),-2.85)
        cyl(v,U(2,5),U(1.7,3.4),pick([leaf,pine,wood,teal]),U(1.1,2.3),7)
        if j%3==0: tree(v,U(.49,.83))
    for j in range(4):
        p=V(0,i*74+j*1.5,-2.62);box(p,19,3,1.8+j*.42,slate)
for i in [-1,1]:
    for j in [-1,1]:
        p=V(i*22.5,j*28.5,.105)
        for k in range(9):
            b=p+V(U(-4.3,4.3),U(-15,15))
            for u in range(4):
                t=b+D(u*2.39)*U(.3,.84)
                cyl(t,U(.28,.48),U(.04,.1),pick([sage,leaf,pine]),n=8)
            for u in range(6):
                d=D(u*tau/6)
                tube(b+Z*.06,b+d*.43+Z*.24,.12,.021,pearl,4)
        for k in range(6):
            b=p+V(U(-4,4),U(-14,14))
            band(b,U(.39,1.16),.037,spray,20)
            band(b,1.37,.024,aqua,20)
        for k in range(8):
            b=p+V(U(-5.4,5.4),U(-14,14))
            for m in range(6):
                t=b+N*m*.36+E*U(-.35,.35)
                ribbon(t-E*.5,t+E*.5,U(.07,.25),pick([slate,deep,teal]))

for j,a in enumerate(around(38)):
    v=V(65*cos(a),83*sin(a),-2.65)
    tree(v,2.85)
    if j%2==1: spire(v*1.23,U(4,8),U(17,35))
for i in range(-4,5):
    q=V(9*i,96,-3)
    spire(q,5.6,40-abs(i)*6)
for s in [-1,1]:
    for j in range(5): tree(V(s*89,-80+j*43,-35),.68,'Silver_Giant')
# Duck hidden on the south-west mirror pond.
duck(V(-20,-33,.095),1.44)
mark(V(0,-57),'spawn');mark(V(0,43),'boss')
for y,xs in [(-43,[-6,6]),(-32,[-8,2]),(-21,[-5,6]),(-6,[-32,-21,21,32]),(5,[-32,-21,21,32]),(20,[-7,6]),(29,[-7,6]),(53,[-15,15]),(-53,[-15,15])]:
    for x in xs: mark(V(x,y,.06))