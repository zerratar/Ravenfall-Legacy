# Freestanding furniture, with its own colliders below Walkable. No edits to the room kit.
def desk(p,d,rack=False):
    side=Z.cross(d)
    def slab(x,y,z,w,l,h,c):
        box(p+d*x+side*y+Z*z,w,l,h,c,d)
    def books(x,y,z,count):
        for j in range(count):
            c=pick([teal,deep,wood,wine,bronze])
            q=p+side*y+d*x+Z*(z+j*.145)
            v=D(U(-.25,.25)+math.atan2(d.y,d.x))
            box(q,.86,.61,.143,c,v)
            box(q+Z*.022,.84,.622,.098,ivory,v)
            box(q+Z*.135,.88,.63,.016,c,v)
            if j==count-1: star(q+Z*.164,.24,4)
    for x in [-1.76,1.76]:
        slab(x,0,0,.25,1.36,1.3,slate)
        slab(x,0,.16,.34,1.48,.13,bronze)
    slab(0,0,.93,3.8,1.39,.24,deep)
    slab(0,0,1.14,4,1.59,.18,bronze)
    slab(0,0,1.32,3.95,1.54,.085,teal)
    if rack:
        for i in range(3):
            slab(0,0,.18+i*.77,4,1.23,.118,bronze)
            for k in range(16):
                x=(k-7.5)*.212
                h=U(.42,.645)
                slab(x,0,.30+i*.77,.186,1.02,h,pick([teal,deep,wine,rock,pine,gold]))
                slab(x,0,.42+i*.77,.19,1.033,.048,ivory)
        slab(0,0,2.52,4.14,1.54,.16,bronze)
        for x in [-1.85,1.85]: slab(x,0,1.29,.21,1.25,1.3,slate)
        books(.95,.12,2.68,3)
        lantern(p+Z*2.68-d*1.41,.84,True)
    else:
        books(1.38,.32,1.405,4)
        books(.96,-.44,1.405,2)
        for j in [-1,1]:
            slab(j*.334,0,1.42,.66,1,.092,ivory)
            for k in range(5): slab(j*.342,(k-2)*.135,1.514,.442,.033,.009,bronze)
        lantern(p+Z*1.405-d*1.34,.94,True)
    block(p-d*1.93,p+d*1.93,1.51,2.75 if rack else 1.53)
group('Reading_tables')
for x in [-5.7,5.7]:
    for y in [-73,-61.5]: desk(V(x,y),N)
for x in [-6,6]: desk(V(x,-90),N)
group('Quiet_stacks')
def reading_light(p):
    cyl(p,.58,.21,slate,.51,8)
    cyl(p+Z*.21,.41,1.31,teal,.29,8)
    cyl(p+Z*1.52,.38,.26,gold,.64,8)
    lantern(p+Z*1.78,1.06,True)
    solid(p,.56)
for y in [-57.825,-53.48,-44.78]: reading_light(V(21.33,y))
for y in [-30,-24]: reading_light(V(-26.31,y))
desk(V(16,-34),E)
desk(V(35,-25),N,True)
group('Index_of_stars')
for y in [-6,1,7]:
    desk(V(11,y),N,True)
for y in [-7,6]: desk(V(-19.5,y),N)
duck(V(-19.5,6,1.53),.61)
# Fill the four boards in each original case. Positions are centres of the existing instances.
# Independent rectangular bindings, inset labels and foil bands. No geometry sampled from the pack.
def volumes(p,d):
    for j,(z,n) in enumerate([(.39,9),(1.30,9),(2.14,8),(3.04,7)]):
        if j==3 and U(0,1)<.25: n=4
        palette=pick([[teal,wine,deep,wood],[teal,jade,wood,ink],[bronze,wine,rock,teal]])
        for i in range(n):
            if U(0,1)<.095 and i in (0,1,n-1): continue
            b=p+d*(i-(n-1)/2)*.214+Z*(z-.009)
            h=U(.43,.64) if j<3 else U(.34,.48)
            depth=U(.51,.647)
            box(b,.201,depth,h,pick(palette),d)
            box(b+Z*(h-.014),.141,depth-.083,.022,ivory,d)
            box(b+Z*.095,.207,depth+.019,.036,bronze if i%2 else gold,d)
            box(b+Z*(h*.62),.13,depth+.023,.083,gold if i%3 else ivory,d)
group('Reading_hall_books')
for x in [-17.5,-12.5,12.5,17.5]: volumes(V(x,-79.1),E)
for x in [-12.5,-7.5,7.5,12.5,17.5]: volumes(V(x,-55.9),E)
for y in [-67.5,-62.5]: volumes(V(-19.1,y),N)
volumes(V(7.5,-39.1),E)
group('Eastern_collection')
for j,y in enumerate([-77.391,-73.043,-68.696,-64.348,-60,-55.652,-51.304,-46.957,-42.609]):
    for x in [35.9,38.4]: volumes(V(x,y),E)
    if j in (2,3): continue
    volumes(V(21.6,y),E)
    if j!=8: volumes(V(24.1,y),E)
group('Western_collection')
for j,x in enumerate([2.439,-1.829,-6.098,-10.366,-14.634,-18.902,-23.171,-27.439]):
    volumes(V(x,-38.4),N)
    if j>0: volumes(V(x,-35.9),N)
    if j not in (3,4):
        for y in [-16.6,-19.1]: volumes(V(x,y),N)
for x in [-11,-13.6,1,3.6]: volumes(V(x,13.2),E)
