# The Silver Stair. The middle level splits around the aqueduct before the final ascent.
width=42
rise=7
run=14
def stairs(x,y,h,w):
    p=V(x,y-run,h)
    q=V(x,y,h+rise)
    floor(p-E*w,p+E*w,q+E*w,q-E*w)
    for i in range(28):
        t=p+N*(.25+i*.5)
        box(t,w*2,.502,(i+1)*.25,stone)
        box(t+Z*((i+1)*.25-.055),w*2,.534,.067,pearl if i%7 else gold)
        for side in [-1,1]:
            box(t+Z*((i+1)*.25+.023)+E*side*(w-1.11),.49,.491,.014,teal)
    for s in [-1,1]:
        a=p+E*w*s;b=q+E*w*s
        # The cheek wall closes the full triangle under the stair.
        face(shade,*([a,b,q+E*w*s-Z*rise] if s<0 else [a,q+E*w*s-Z*rise,b]))
        block(a,q+E*w*s-Z*rise,.65,rise+.9)
        for j in range(4):
            t=a.lerp(b,j/4)
            rail(t,a.lerp(b,(j+1)/4),collision=False)
            post(t,j%2==0,j%2==0,1.08)
        post(b,True,True,1.25)
        bloom(a+E*s*1.41,1.36)
def aqueduct(x,y,h,w):
    p=V(x,y,h)
    box(p+N*.16,w,.32,rise-.18,stone)
    box(p-N*.21+Z*(rise-.57),w,.76,.58,pearl)
    box(p-N*.29+Z*(rise-.72),w,.68,.125,gold)
    block(p-E*w/2,p+E*w/2,.67,rise+1.55)
    fence(p-E*w/2+Z*rise,p+E*w/2+Z*rise)
    for a in range(round(w/6)):
        v=p+E*(a+.5)*w/round(w/6)-E*w/2-N*.29
        arch(v-E*2.85,v+E*2.85,5.86,.68,pearl)
        vine(v+Z*6.72-N*.31,random.randint(6,12),1.37)
def cascade(x,y,z,w):
    p=V(x,y-.48,z+7)
    box(p-N*.46,w+1.56,1.58,.48,shade)
    box(p-N*.46+Z*.48,w+.08,1.58,.085,aqua)
    record('fall',p-N*1.19+Z*.54,w,10.48)
    for s in [-1,1]:
        q=p+E*s*(w/2+.63)-N*.89
        box(q-Z*.72,.85,1.55,1.63,pearl)
        lantern(q+Z*.91,.94)
        vine(q-N*.71,12,1.05)
    t=V(x,y-3.68,z+.137)
    for i in range(3): band(t+Z*.007*i,.66+i*.48,.076,spray,24)
    for j in range(24):
        a=t+V(U(-.67,.67)*w,U(-.51,.68),U(0,.034))
        ribbon(a-E*.285,a+E*.285,U(.04,.17),pick([spray,pearl,aqua]))
    light(t+Z*1.32,'cold',9,4.6)
tiers=[(-82,-38,0,[(0,8)]),(-38,0,7,[(-28,6),(28,6)]),(0,38,14,[(0,9)]),(38,82,21,[])]
for i,(y,Y,h,ways) in enumerate(tiers):
    group('Gallery_%d'%i)
    # Omit the underside of each ramp from collision so nobody can path under the stairs.
    paving(-width,y,width,Y-run,h)
    last=-width
    for x,w in ways:
        paving(last,Y-run,x-w,Y,h)
        aqueduct((last+x-w)/2,Y,h,x-w-last)
        stairs(x,Y,h,w)
        last=x+w
    paving(last,Y-run,width,Y,h)
    if ways: aqueduct((last+width)/2,Y,h,width-last)
    box(V(0,(y+Y)/2,-8),width*2,Y-y,7.97+h,shade)
    for s in [-1,1]:
        a=V(s*width,y,h);b=V(s*width,Y,h)
        fence(a,b)
        beam(a-Z*.73,b-Z*.73,.69,.63,pearl)
        for j in [7,25]:
            p=a+N*j
            tree(p+E*s*5-Z*4,1.38)
            cyl(p+E*s*5-Z*12,4,8,stone,5.8)
        hedge(a+N*4-E*s*2.2,a+N*16-E*s*2.2,2.24,1.23)
        hedge(a+N*21-E*s*2.2,b-N*3-E*s*2.2,2.24,1.23)
        p=V(s*34,y+10,h)
        geode(p,3.8);solid(p,1.52)
        for k in range(3): bloom(p+D(k*2)*2.1,1.06)
        if i in (0,2):
            mirror(V(s*25,Y-5,h+.064),26,8)
            for x in (19,30): cascade(s*x,Y,h,4.31 if x==19 else 3.46)
            hedge(V(s*14,Y-10.4,h),V(s*33,Y-10.4,h),1.63,.65)
            for x in (12,36): post(V(s*x,Y-10,h),True,True,1.35);solid(V(s*x,Y-10,h),.68)
        if i in (1,2) and s==1:
            a=V(s*35,y+7,h+.051);b=V(s*35,y+15,h+.051)
            ribbon(a,a-E*70,.42,teal)
            ribbon(b,b-E*70,.42,teal)
        if i==3:
            hedge(V(s*24,47,h),V(s*24,75,h),2.56,1.24)
            for j in [49,60,71]:
                p=V(s*21,j,h)
                post(p,True,True,1.4);solid(p,.78)
                bloom(p-E*s*1.22,1.33)
            geode(V(s*16,70,h),4);solid(V(s*16,70,h),1.75)
    if i==1:
        mirror(V(0,-5.7,h+.07),37,9.3)
        for x in [-13,0,13]: cascade(x,Y,h,5.45)
        for s in [-1,1]: hedge(V(s*2,-12,h),V(s*17,-12,h),1.78,.74)
    star(V(0,y+(14 if i!=3 else 21),h+.079),8.43)
    if i in (0,3):
        for s in [-1,1]:
            for x,w,c in [(10,.56,teal),(10.55,.16,gold)]: ribbon(V(x*s,y,h+.054),V(x*s,Y,h+.054),w,c)
    if i==0:
        for s in [-1,1]:
            hedge(V(s*15,-76),V(s*34,-76),2.48,1.05)
            p=V(s*16,-65)
            geode(p,3.6);solid(p,1.72)
            for j in range(3): bloom(p+D(j*2.1)*2.1,1.28)
fence(V(-42,-82),V(42,-82))
fence(V(-42,82,21),V(42,82,21))
garden_gate(V(0,80,21),17,18)
for s in [-1,1]:
    for j in range(3):
        x=s*(11+j*10)
        arch(V(x,81,21),V(x+10*s,81,21),11,1.16)
        p=V(x,81,21);solid(p,.94)
    solid(V(s*9.38,80,21),2.06)
group('Vista_Palace')
box(V(0,0,-12),260,260,5,deep)
for side in [-1,1]:
    runways=[]
    for i in range(8):
        p=V(side*U(51,58),-80+24*i,3*(i-2))
        house(p,U(4.5,6.1),U(12,21))
        if i: distant_bridge(runways[-1],p)
        runways.append(p)
        tree(p+E*side*15-Z*5,U(2.4,3.8))
        house(p+E*side*32+N*8,6,U(23,39))
    for j in range(3):
        tree(V(side*U(78,100),-80+76*j,-20),.97,'Silver_Giant')
    for j in range(4):
        house(V(side*(17.5+17*j),97,18),6.37,30-4*j)
        tree(V(side*(17+17*j),87,12),2.4)
    for j in range(3):
        house(V(side*(13+25*j),-106,-9),4.8,18)
        tree(V(side*(7+24*j),-95,-8),1.54)
house(V(0,113,18),9.38,41)
duck(V(6,-6,7.09),1.32)
mark(V(0,-76),'spawn');mark(V(0,59,21),'boss')
for y,xs,z in [(-62,[-26,-7,7,26],0),(-54,[-12,12],0),(-28,[-29,-16,0,16,29],7),(-19,[-19,19],7),(10,[-25,-10,10,25],14),(19,[-19,19],14),(49,[-13,13],21),(73,[0],21)]:
    for x in xs: mark(V(x,y,z))