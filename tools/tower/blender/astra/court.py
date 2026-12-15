# Blender 5.2 --background --python court.py -- <project> BoughBridges
# Original geometry in metres. XY is the map, Z is height. FBX flips both map axes on import.
import bpy, sys, os, math, random, struct, zlib, pathlib
from math import sin, cos, pi, tau, sqrt
from mathutils import Vector
root, place = sys.argv[sys.argv.index('--')+1:]
out = pathlib.Path(root)/'Assets/World/Tower/Astra/Own'
out.mkdir(parents=True,exist_ok=True)
here = pathlib.Path(__file__).parent
random.seed(77)
U=random.uniform
pick=random.choice
V=lambda x,y,h=0: Vector((x,y,h))
Z=V(0,0,1)
E=V(1,0)
N=V(0,1)
def D(a): return V(cos(a),sin(a))
def around(n): return [i*tau/n for i in range(n)]
# Colour and self-illumination strips. Each cell has a broad gutter for bilinear sampling.
colours = """424660 616888 818baa a6b0c9 c5cfe3 e5eef8
a5aec5 b1bad1 bdc4d8 b5bfd0 999fbb
174153 266078 388394 66b3b0 af8959 eeca83 fff0ba
ffb355 ffeab2 307ec9 57cfff bbf6ff 53688d 817d99 383754
145252 216964 438581 226386 3c91ad 8ad4eb 727791 905a86""".split()
ink,slate,shade,stone,pearl,snow,t1,t2,t3,t4,t5,deep,teal,jade,mint,bronze,gold,ivory,amber,flame,sapphire,azure,ice,wood,bark,night,pine,leaf,sage,water,aqua,spray,rock,wine=range(len(colours))
tiles=[t1,t2,t2,t3,t3,t4,t4,t5]
def swatch(name,emission):
    glow={amber:'f8983f',flame:'ffce74',azure:'269ceb',ice:'80dcff',sapphire:'09296e',mint:'06202a',spray:'102f47',water:'031326',aqua:'061f31',ivory:'41290b'}
    def chunk(t,v): return struct.pack('>I',len(v))+t+v+struct.pack('>I',zlib.crc32(t+v))
    row=b'\0'+b''.join(bytes.fromhex(glow.get(i,'000000') if emission else c)*8 for i,c in enumerate(colours))
    data=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',8*len(colours),8,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(row*8))+chunk(b'IEND',b'')
    p=out/(name+'.png')
    if not p.exists() or p.read_bytes()!=data: p.write_bytes(data)
swatch('Court',False)
swatch('Starlight',True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()
groups={}
records=[]
def record(k,*args):
    fields=[k]
    for v in args:
        if isinstance(v,Vector): fields.extend(f'{n:.4f}' for n in (v.x,v.z,v.y))
        else: fields.append(str(v))
    records.append('|'.join(fields))
def tree(p,s=1,kind=None): record('tree',p,s,U(0,360),'Elder' if kind=='Silver_Giant' else kind or pick(['Willow','Aspen','Linden']))
def bloom(p,s=1): tree(p,s,pick(['Star_Flowers_A','Star_Flowers_B']))
def light(p,c='warm',r=9,v=5): record(c,p,r,v)
def mark(p,k='spot'): record(k,p)
def group(s):
    global current
    current=s
group('Court')
def face(c,*pts,g=None):
    k=g or current
    if not g and c in (flame,amber,ice,azure): k='Gleam_'+current
    bins=groups.setdefault(k,[([],[],[])])
    if len(bins[-1][0])>50000: bins.append(([],[],[]))
    vs,fs,cs=bins[-1]
    fs.append(tuple(range(len(vs),len(vs)+len(pts))))
    vs.extend(tuple(p) for p in pts)
    cs.append(c)
def floor(*pts):
    face(ink,*pts,g='Walk')
def join(a,b,c,g=None):
    for i in range(len(a)):
        face(c if type(c)==int else c[i%len(c)],a[i-1],a[i],b[i],b[i-1],g=g)
def tube(p,q,r,s,c,n=8,g=None,turn=0):
    d=(q-p).normalized()
    x=d.orthogonal().normalized()
    y=d.cross(x)
    ring=[x*cos(a+turn)+y*sin(a+turn) for a in around(n)]
    a=[p+v*r for v in ring]; b=[q+v*s for v in ring]
    join(a,b,c,g)
    cc=c if type(c)==int else c[0]
    face(cc,*reversed(a),g=g); face(cc,*b,g=g)
def cyl(p,r,h,c,s=None,n=12,g=None):
    tube(p,p+Z*h,r,r if s is None else s,c,n,g)
def beam(p,q,w,h,c,g=None):
    side=Z.cross(q-p).normalized()*w/2
    a=[p-side,q-side,q+side,p+side]
    b=[i+Z*h for i in a]
    join(a,b,c,g)
    face(c,*reversed(a),g=g);face(c,*b,g=g)
def block(p,q,w,h=2):
    d=V(q.x-p.x,q.y-p.y).normalized()*.075
    beam(p-d-Z*.45,q+d-Z*.45,w,h+.45,ink,'Barrier')
def box(p,w,d,h,c,x=E,g=None):
    beam(p-x*w/2,p+x*w/2,d,h,c,g)
def solid(p,r,h=3,n=10): cyl(p-Z*.35,r,h+.35,ink,n=n,g='Barrier')
def band(p,r,w,c,n=64):
    pts=[D(a) for a in around(n)]
    for i,d in enumerate(pts):
        e=pts[i-1]
        face(c,p+e*r,p+d*r,p+d*(r-w),p+e*(r-w))
def ribbon(p,q,w,c):
    v=Z.cross(q-p).normalized()*w/2
    face(c,p-v,q-v,q+v,p+v)
def star(p,r,n=8,colour=gold):
    # Gilt compass rose with alternating long and short points and a cut jewel in the hub.
    for a in around(n):
        d=D(a); t=Z.cross(d)
        tip=p+d*r*(1 if round(a*n/tau)%2==0 else .7)
        b=p+d*r*.28
        face(colour,p,b-t*r*.106,tip)
        face(teal,p,tip,b+t*r*.106)
    band(p,r*.65,r*.018,bronze)
    band(p,r*.69,r*.009,pearl)
    band(p+Z*.012,r*.22,r*.04,ivory,16)
    band(p+Z*.014,r*.18,r*.18,jade,16)
def lantern(p,s=1,lit=False):
    for h,r,t,w,c in [(0,.46,.39,.14,bronze),(.14,.31,.43,.67,flame),(.81,.51,.46,.11,gold),(.92,.49,.09,.43,teal),(1.35,.105,.02,.28,ivory)]:
        cyl(p+Z*h*s,r*s,w*s,c,t*s,6)
    for a in around(6):
        d=D(a+pi/2)
        tube(p+(Z*.1+d*.31)*s,p+(Z*.88+d*.45)*s,.043*s,.04*s,bronze,4)
    if lit: light(p+Z*(.55*s),r=8*s,v=6*s)
def post(p,lamp=False,lit=False,s=1):
    for h,w,d,c in [(-.16,1.05,.38,shade),(.22,.87,.13,pearl),(.35,.68,1.02,stone),(1.37,.84,.12,bronze),(1.49,1,.18,snow)]:
        cyl(p+Z*h*s,w*s*.62,d*s,c,n=8)
    if lamp: lantern(p+Z*1.67*s,s,lit)
def vine(p,len_,s=1):
    for j in range(len_):
        d=D(j*2.39)
        b=p+V(sin(j*.7)*.21,cos(j*.3)*.18,-j*.24)*s
        tube(b,b+(d*.31-Z*.48)*s,.3*s,.01,pick([pine,leaf,sage,teal]),4)
def rail(p,q,detail=True,collision=True):
    if collision: block(p,q,.6,1.58)
    for h,w,t,c in [(-.24,.68,.52,stone),(.26,.65,.09,pearl),(1.01,.36,.19,shade),(1.20,.46,.13,pearl),(1.33,.26,.045,gold)]:
        beam(p+Z*h,q+Z*h,w,t,c)
    m=max(1,round((p-q).length/1.36))
    for j in range(m):
        pt=p.lerp(q,(j+.5)/m)
        if detail:
            cyl(pt+Z*.34,.19,.38,pearl,.095,5)
            cyl(pt+Z*.72,.095,.33,pearl,.18,5)
        else: cyl(pt+Z*.31,.11,.73,pearl,n=4)
def shard(p,h,r,lean):
    base=[p+D(a)*r*.72 for a in around(5)]
    mid=[p+D(a+.18)*r+lean*.6+Z*h*(.62+.1*sin(a*2)) for a in around(5)]
    join(base,mid,[sapphire,azure,sapphire,azure,ice])
    for i,b in enumerate(mid): face([ice,azure,ice,azure,ice][i],mid[i-1],b,p+Z*h+lean)
def geode(p,h=3,lit=True):
    shard(p-Z*.16,h,h*.18,E*.32*h)
    for i,a in enumerate(around(6)):
        shard(p+D(a)*h*.2-Z*.16,h*U(.22,.6),h*.085,D(a)*h*.2)
    if lit: light(p+Z*1.4,'cold',h+7,7)
def arch(p,q,h,w=1,c=pearl):
    # Pointed ribs, keystone and imposts
    for a,b in [(p,q),(q,p)]:
        d=(b-a)/2
        path=[a+d*f+Z*h*t for f,t in [(0,0),(0,.48),(.055,.61),(.18,.73),(.39,.84),(.68,.93),(1,1)]]
        for x,y in zip(path,path[1:]): tube(x,y,w*.55,w*.55,c,8)
        for ht in [0,.45]:
            cyl(a+Z*ht*h,w*.83,w*.38,shade,w*.74,8)
            cyl(a+Z*(ht*h+w*.38),w*.75,w*.16,gold,n=8)
    cyl((p+q)/2+Z*(h-w),w*.62,w*2,pearl,.03,6)
def spire(p,r,h):
    # A stone window surround with a stepped reveal, sill, mullion and branching tracery.
    cyl(p-Z*.5,r,h+.5,stone,n=12)
    number=6
    tall=h>r*3.5
    for t,b,w,c in [(0,1.12,.32,shade),(.26,1.075,.25,pearl),(.3,1.04,.18,bronze),(.84,1.06,.34,pearl),(.9,1.13,.26,gold),(.93,1.19,.36,slate)]:
        cyl(p+Z*(t*h),r*b,w,c,n=12)
    for i,a in enumerate(around(number)):
        d=D(a); side=Z.cross(d)
        foot=p+d*r*1.012+Z*(.37*h)
        size=min(.47*h,1.57*r)
        def pane(x,y,depth): return foot+side*(r*x)+Z*(size*y)+d*r*depth
        def outline(w,t,b,v):
            return [pane(x*w,b+y*(t-b),v) for x,y in [(-1,0),(1,0),(1,.58),(.89,.73),(.62,.85),(0,1),(-.62,.85),(-.89,.73),(-1,.58)]]
        surround=outline(.374,1.10,-.04,.065)
        inner=outline(.297,1.02,0,.065)
        join(outline(.374,1.10,-.04,-.083),surround,shade)
        join(surround,inner,pearl)
        join(inner,outline(.268,.975,.02,.012),bronze)
        face(ink,*outline(.28,.99,.01,.004))
        glass=amber if (i+int(h))%4 else gold
        face(glass,*outline(.247,.93,.05,.009))
        def bar(a,b,w,c=teal): tube(pane(*a,.029),pane(*b,.029),w*r,w*r,c,5)
        bar((0,0),(0,.62),.027)
        bar((-.26,.32),(.26,.32),.015)
        for sd in [-1,1]:
            bar((0,.58),(.21*sd,.775),.019)
            bar((sd*.257,.51),(sd*.08,.68),.018)
            bar((sd*.08,.68),(0,.86),.018)
        cyl(pane(0,1.026,.082),r*.062,r*.245,ivory,.012,5)
        box(pane(0,-.045,.025),r*.83,r*.28,.19,pearl,side)
        v=p+D(a+pi/6)*r
        cyl(v,.093*r,.94*h,pearl,.069*r,6)
        for t in [.31,.79,.87]:
            cyl(v+Z*t*h,.119*r,.24,bronze if t==.79 else pearl,n=6)
        tube(v+Z*.78*h,v+Z*.965*h+d*r*.25,r*.071,r*.115,pearl,6)
    # Flared, overlapping tile courses. Dormers at alternate ribs with a tiny gilded spear point.
    ht=r*(3.25 if tall else 1.94)
    base=p+Z*h
    cyl(base-Z*.36,1.23*r,.4,deep,1.37*r)
    cyl(base,1.39*r,.16,gold,1.34*r)
    def rad(t): return r*(.048+.34*(1-t)+.975*(1-t)**3.6)
    for j in range(7):
        a=j/7; b=(j+1)/7
        v=base+Z*(a*ht); u=base+Z*(b*ht)
        cyl(v,rad(a)*1.045,ht/7,[deep,teal,teal,jade,teal,deep],rad(b),12)
        cyl(v,rad(a)*1.051,.085,jade if j%3 else mint,n=12)
        for t in around(6):
            tube(v+D(t)*rad(a)*1.048,u+D(t)*rad(b)*1.048,.023*r,.023*r,pearl,4)
    for a in around(3):
        d=D(a+pi/6);sd=Z.cross(d)
        v=base+d*1.34*r
        tip=base+d*.92*r+Z*.68*r
        for sign in (-1,1):
            q=v+sd*r*.34*sign
            face(teal,*([tip,q,base+Z*.6*r] if sign>0 else [tip,base+Z*.6*r,q]))
            tube(q,tip,.05*r,.027*r,pearl,5)
        face(deep,v-sd*.34*r,v+sd*.34*r,tip)
        tube(v+Z*.03,tip,.026*r,.022*r,gold,5)
    top=base+Z*ht
    cyl(top,.128*r,.34*r,bronze,.064*r,8)
    cyl(top+Z*.34*r,.07*r,.4*r,ivory,.012,6)
    cyl(top+Z*.78*r,.024*r,.18*r,amber,.075*r,6)
    cyl(top+Z*.96*r,.075*r,.19*r,amber,.004,6)
def trunk(p,r,h=72):
    cyl(p-Z*h,r*1.45,h+1,[wood,night,wood,slate],r,12)
    for a in around(7):
        tube(p-Z*2+D(a)*r*.77,p-Z*h+D(a+1)*1.25*r,r*.18,r*.45,[wood,bark,wood],6)
def house(p,r,h):
    trunk(p,r*.76)
    cyl(p-Z*5,r*.85,4,shade,r*1.7)
    cyl(p-Z*1,r*1.74,1,pearl)
    spire(p,r,h)
    tree(p+D(U(0,tau))*r*1.27,r*.33)
def distant_bridge(p,q):
    beam(p-Z,q-Z,4,1,stone)
    v=Z.cross(q-p).normalized()
    for sd in (-1,1):
        a=p+v*sd*1.88;b=q+v*sd*1.88
        rail(a,b,False,False)
        arch(a-Z*12,b-Z*12,11,1.35,stone)
        for i in range(1,5): post(a.lerp(b,i/5),True,False,.87)
def duck(p,s=1):
    cyl(p,.32*s,.37*s,gold,.4*s,8)
    cyl(p+N*.24*s+Z*.32*s,.23*s,.36*s,amber,.19*s,8)
    box(p+N*.485*s+Z*.41*s,.26*s,.25*s,.086*s,bronze)
    for sign in (-1,1): cyl(p+(N*.35+E*sign*.18+Z*.53)*s,.05*s,.08*s,night,n=6)
def paving(x,y,X,Y,z=0,c=None,walk=True):
    # Frosted flags with fine slate joints. One collision quad per plane.
    a=V(x,y,z);b=V(X,y,z);d=V(x,Y,z);e=V(X,Y,z)
    if walk: floor(a,b,e,d)
    face(slate,a,b,e,d)
    m=max(1,round((Y-y)/2.1));n=max(1,round((X-x)/2.8))
    for j in range(m):
        q=[0]+[(i+.5*(j%2))/n for i in range(1-j%2,n)]+[1]
        for l,u in zip(q,q[1:]):
            p=V(x+(X-x)*l+.027,y+(Y-y)*j/m+.027,z+.018)
            w=E*((X-x)*(u-l)-.054);h=N*((Y-y)/m-.054)
            face(c if c!=None else pick(tiles),p,p+w,p+w+h,p+h)
def mirror(p,w,d):
    # Hand laid facets and broken gold reflections, no secondary camera or shader.
    x=E*w/2; y=N*d/2
    face(water,p-x-y,p+x-y,p+x+y,p-x+y)
    for i in range(round(w*d*.54)):
        t=p+x*U(-.89,.89)+y*U(-.95,.95)+Z*U(.009,.027)
        v=E*min(w*.05,U(.15,1.3));k=N*U(.025,.16)
        face(pick([aqua,teal,teal,deep,water,aqua]),t-v,t-k,t+v,t+k)
    for i in range(round(d/8)):
        for s in (-1,1):
            t=p+x*.87*s+y*(2*(i+.5)/round(d/8)-1)
            cyl(t,.61,.22,bronze,.51,8)
            lantern(t+Z*.22,.78,i%2==0)
            for k in range(8):
                pt=t-E*s*(.75+k*.155)+Z*.04+N*U(-.24,.24)
                ribbon(pt-N*.18,pt+N*.18,.078,pick([gold,ivory,aqua]))
    for a,b in [(p-x-y,p+x-y),(p+x-y,p+x+y),(p+x+y,p-x+y),(p-x+y,p-x-y)]:
        beam(a-Z*.5,b-Z*.5,.92,.82,shade)
        beam(a+Z*.32,b+Z*.32,1,.18,pearl)
        beam(a+Z*.5,b+Z*.5,.15,.035,gold)
    box(p-Z*2,w+.72,d+.72,2.52,ink,g='Barrier')
def hedge(p,q,w=2,h=1):
    beam(p,q,w,.35,shade);beam(p+Z*.35,q+Z*.35,w+.15,.15,pearl)
    beam(p+Z*.48,q+Z*.48,w-.22,h*.62,pine)
    block(p,q,w,h+.46)
    n=math.ceil((p-q).length/1.8)
    for i in range(n):
        pos=p.lerp(q,(i+.5)/n)
        cyl(pos+Z*(.48+h*.51),w*.48,U(.19,.42),pick([pine,leaf,sage]),w*.38,7)
        if i%2==0: bloom(pos+Z*(.58+h*.61),U(.84,1.18))
def fence(p,q,step=5,lightEvery=4):
    n=math.ceil((p-q).length/step)
    for i in range(n):
        v=p.lerp(q,i/n)
        rail(v,p.lerp(q,(i+1)/n))
        post(v,i%2==0,i%lightEvery==0)
def garden_gate(p,w,h):
    arch(p-E*w/2,p+E*w/2,h,1.7)
    arch(p-E*(w/2+1.6),p+E*(w/2+1.6),h+2,1.1,stone)
    for s in [-1,1]:
        a=p+E*s*(w/2+.63)
        cyl(a,1.94,.55,stone,n=8)
        cyl(a+Z*.55,1.52,.46,pearl,n=8)
        lantern(a-N*1.22+Z,1.35,True)
        for j in range(3): vine(a-N*.6+E*s*(.35*j)+Z*(h*.62+j*.33),10+j,1.15)
    shard(p+Z*(h+1),3,.6,V(0,0))
def build():
    for key,bins in groups.items():
        for i,(vs,fs,cs) in enumerate(bins):
            name=key+'_%02d'%i
            me=bpy.data.meshes.new(name)
            me.from_pydata(vs,[],fs)
            if key not in ('Walk','Barrier'):
                uv=me.uv_layers.new(name='Surface')
                for poly,c in zip(me.polygons,cs):
                    for j in poly.loop_indices: uv.data[j].uv=((c+.5)/len(colours),.5)
            o=bpy.data.objects.new(name,me)
            bpy.context.collection.objects.link(o)
            print(name,len(fs))
    bpy.ops.export_scene.fbx(filepath=str(out/(place+'.fbx')),apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,mesh_smooth_type='OFF',add_leaf_bones=False,bake_anim=False,object_types={'MESH'})
    (here/(place+'.txt')).write_text('\n'.join(records)+'\n',encoding='utf-8')
exec(compile((here/(place+'.py')).read_text(),place+'.py','exec'))
build()