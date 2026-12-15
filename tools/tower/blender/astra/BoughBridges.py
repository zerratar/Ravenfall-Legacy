# Cross sections of the promenade. A broad loop round the wounded tree, clear sight through each bend.
stations=[(-4,-105,0,6),(-4,-100,0,12),(-4,-88,0,13),(-4,-81,0,10),(-6,-76,.3,6),
 (-13,-60,2,6),(-14,-54,2,12),(-13,-43,2,14),(-11,-37,2,11),(-6,-31,2,7),
 (8,-19,4,8),(12,-14,4,13),(15,-6,4,17),(15,6,4,17),(13,14,4,14),(9,20,4,8),
 (-5,35,6,7),(-10,41,6,11),(-13,50,6,13),(-12,57,6,10),(-8,62,6,6),
 (0,75,8,7),(1,80,8,15),(1,87,8,19),(1,98,8,19),(1,105,8,14),(1,109,8,7)]
def span(a,b):
    x,y,z,r=a; X,Y,H,R=b
    count=round((Y-y)/2)
    for j in range(count):
        u=j/count;v=(j+1)/count
        A=V(x,y,z).lerp(V(X,Y,H),u); B=V(x,y,z).lerp(V(X,Y,H),v)
        L=r+(R-r)*u; M=r+(R-r)*v
        def row(t,w):
            k=max(3,round((L+M-3)/2.5))
            return [t+E*i for i in [-w,-w+.75,-w+1.15]+[(2*i/k-1)*(w-1.28) for i in range(k+1)]+[w-1.15,w-.75,w]]
        aa=row(A,L);bb=row(B,M)
        for k in range(len(aa)-1):
            t=min(k,len(aa)-2-k)
            co=[pearl,teal,gold][t] if t<3 else pick(tiles)
            poly=[aa[k],aa[k+1],bb[k+1],bb[k]]
            center=sum(poly,V(0,0))/4
            face(slate,*poly)
            face(co,*[p.lerp(center,.026)+Z*.014 for p in poly])
        floor(aa[0],aa[-1],bb[-1],bb[0])
    for sign in (-1,1):
        p=V(x+sign*r,y,z);q=V(X+sign*R,Y,H)
        beam(p-Z*1.6,q-Z*1.6,.6,1.58,shade)
        beam(p-Z*.62,q-Z*.62,.89,.23,pearl)
        beam(p-Z*1.74,q-Z*1.74,.94,.17,bronze)
        n=math.ceil((p-q).length/5.6)
        for i in range(n):
            pos=p.lerp(q,i/n)
            rail(pos,p.lerp(q,(i+1)/n))
            post(pos,i==0,i==0 and sign==(1 if y%3 else -1))
            if i==0 and r>=10:
                bloom(pos-E*sign*1.32,1.27)
                for dx in [-1,0,1]:
                    vine(pos+E*sign*.48+N*dx*.51+Z*.48,random.randint(6,16),1.25)
                if y in [-100,-43,-6,14,50,87]: geode(pos-E*sign*3.1,2.1);solid(pos-E*sign*3.1,.8)
    face(shade,V(x-r,y,z-1.55),V(X-R,Y,H-1.55),V(X+R,Y,H-1.55),V(x+r,y,z-1.55))
for i,(a,b) in enumerate(zip(stations,stations[1:])):
    group('Procession_%d'%(i//5))
    span(a,b)
for x,y,h,r in [stations[0],stations[-1]]:
    a=V(x-r,y,h);b=V(x+r,y,h)
    rail(a,b);beam(a-Z*1.72,b-Z*1.72,.7,1.7,shade)
    for i in range(5): post(a.lerp(b,i/4),i%2==0)
for x,y,h,r in [(-4,-94,0,6),(-13,-48,2,6),(15,0,4,12),(-12,49,6,5),(1,93,8,12)]:
    p=V(x,y,h)
    star(p+Z*.046,r)
    trunk(p-Z*1.5,r*.84)
    cyl(p-Z*9,r*.8,7.36,shade,r*1.36)
for a,b in [(4,5),(9,10),(15,16),(20,21)]:
    for s in (-1,1):
        def at(i):
            x,y,h,r=stations[i];return V(x+s*r,y,h-12)
        arch(at(a),at(b),10,1.22)
        tube(at(a)-Z,at(a)+Z*11,1.12,.87,stone)
        tube(at(b)-Z,at(b)+Z*11,1.12,.87,stone)
group('The_wound')
# Sapphire heart in the trunk. Set the crown high, keep roots below the cut stone.
tree(V(-19,0,2),1.02,'Silver_Giant')
geode(V(-8,-6,4),8.4)
for i in [-1,1]:
    geode(V(-7,i*4,2),3.7)
for x,y,z in [(-4,-94,0),(-13,-48,2),(15,0,4),(-12,49,6),(1,93,8)]:
    for s in [-1,1]:
        p=V(x+s*(13 if y!=0 and y!=93 else 18.6),y,z-8)
        tree(p,1.02)
        tube(p-Z,p-E*s*12-Z*11,1.3,3,wood,7)
# Flanking arcades, lanterns and descending bridges, offset in height.
for side in [-1,1]:
    group('Lattice_west' if side<0 else 'Lattice_east')
    run=[]
    for j,(x,y,z) in enumerate([(40,-111,-11),(32,-79,-7),(51,-43,0),(55,-4,-9),(38,29,-5),(48,62,3),(37,103,-6)]):
        p=V(x*side+(4 if side>0 else 0),y+side*6,z)
        if run: distant_bridge(run[-1],p)
        run.append(p)
        house(p,U(4,6),U(10,19))
        if j in (0,2,4,6):
            tree(p+E*side*24-Z*5,U(.63,1.05),'Silver_Giant')
            q=p+E*side*37+N*19+Z*5
            distant_bridge(p,q);house(q,6,19)
    for j in range(10):
        p=V(side*U(78,116),-129+j*29,U(-28,12))
        house(p,U(4,7),U(20,37))
        tree(p-Z*20+N*12,3.8)
    for j in range(12):
        p=V(side*U(26,69),-117+j*21,U(-45,-31))
        tree(p,U(2,3.6))
    for j in range(4):
        p=V(side*(22+j*20),U(128,156),U(-16,9))
        house(p,5,U(21,35))
for y,h in [(-70,-17),(29,-12),(73,-19)]:
    p=V(-37,y-19,h);q=V(41,y+22,h)
    house(p,3,6);house(q,3,6)
    distant_bridge(p,q)
group('Vista_heartwood')
# Spiralling buttress roots framing the impact. A second tier of roofs behind the end court.
shard(V(-10,-5,7),9,1.6,V(3,-1))
for side in [-1,1]:
    p=V(side*14,139,-17);q=V(side*41,152,-12)
    distant_bridge(p,q)
    house(p,5.5,31)
    house(p+V(side*6,7,0),3,18)
    tree(q,1,'Silver_Giant')
    p=V(side*22,-132,-16)
    house(p,6,20)
    tree(p+E*side*20,.85,'Silver_Giant')
    distant_bridge(p,V(side*41,-105,-12))
    for j in range(4):
        house(V(side*U(53,76),-93+j*59,-9),3.7,U(20,33))
duck(V(-17,-88,1.67),.9)
mark(V(-4,-96),'spawn')
mark(V(1,93,8),'boss')
for y,xs,z in [(-82,[-7,1],0),(-54,[-19,-10],2),(-44,[-17,-7],2),(-34,[-8],2),(-14,[8,17],4),(-4,[6,16,25],4),(8,[6,16,25],4),(43,[-11],6),(53,[-17,-7],6)]:
    for x in xs: mark(V(x,y,z))