# Blender 5.2 --background --python glimmerroot.py -- <project>
# Original geometry in metres. XY is the map, Z is height. FBX flips both map axes on import.
import bpy, sys, os, math, random, struct, zlib, pathlib
from math import sin, cos, pi, tau, sqrt
from mathutils import Vector
root, place = sys.argv[-1], 'Glimmerroot'
out = pathlib.Path(root)/'Assets/World/Tower/Astra/Own'
out.mkdir(parents=True,exist_ok=True)
here = pathlib.Path(__file__).parent
random.seed(704)
U=random.uniform
pick=random.choice
V=lambda x,y,h=0: Vector((x,y,h))
Z=V(0,0,1)
E=V(1,0)
N=V(0,1)
def D(a): return V(cos(a),sin(a))
def around(n): return [i*tau/n for i in range(n)]
# Colour and self-illumination strips. Each cell has a broad gutter for bilinear sampling.
colours = """514260 746584 97869a c8b7b1 eedbc5 fff6dd
c2ada7 c9b6ad d4c2b9 c6b8b2 b29fa6
21433f 296458 3f8072 80c2a8 ae6844 edab52 ffe3a1
ff9635 ffd17d 3372ae 26bcec 9cefff 925836 623b30 392a39
1c4234 47734a 72a151 19618f 238cb8 88cdea 817784 b8495c
456341 526f43 65854e 86a656 38553d 345133 283e36
ed8b48 b38ee9 6196dc f3aab1 886043 72452e 453127 d69c6a
b5cccf cde6f6 8a9eb2 61768d 29786f 236552 4d8862 588e65 6ba26c
ae7146 804636 d98d52 764636 b6cf82 e6b575 f3b175""".split()
ink,slate,shade,stone,pearl,snow,t1,t2,t3,t4,t5,deep,teal,jade,mint,bronze,gold,ivory,amber,flame,sapphire,azure,ice,wood,bark,night,pine,leaf,sage,water,aqua,spray,rock,wine=range(34)
moss,fern,grass,lime,ivy,shadeleaf,fir,apricot,lilac,cornflower,rose,oak,chestnut,umber,honey,silver,frost,steel,iron,lagoon,shingle,spruce,laurel,seafoam,copper,terra,clay,cacao,pea,butter,butterscotch=range(34,len(colours))
tiles=[t1,t2,t2,t3,t3,t4,t4,t5]
def swatch(name):
    def chunk(t,v): return struct.pack('>I',len(v))+t+v+struct.pack('>I',zlib.crc32(t+v))
    row=b'\0'+b''.join(bytes.fromhex(c)*8 for i,c in enumerate(colours))
    data=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',8*len(colours),8,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(row*8))+chunk(b'IEND',b'')
    p=out/(name+'.png')
    if not p.exists() or p.read_bytes()!=data: p.write_bytes(data)
swatch('GlimmerrootHoney')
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
    if len(bins[-1][0])>52000: bins.append(([],[],[]))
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

# All surfaces below are made here. Keep the rest of the court assets read-only.
def row(p,q,n):
    return [p.lerp(q,i/(n-1)) for i in range(n)]
def polyline(pts,r,c,n=5):
    for a,b in zip(pts,pts[1:]): tube(a,b,r,r,c,n)
def surround(p,r,w,c,n=20):
    for a in around(n): tube(p+D(a)*r,p+D(a+tau/n)*r,w,w,c,5)
def roundel(p,d,r,w,c,n=18):
    tube(p-d*w/2,p+d*w/2,r,r,c,n)
def jewel(p,r,c=flame,up=N,side=E,points=5):
    # A plump, five-pointed fallen star, visible from both sides.
    axis=side.cross(up).normalized()
    ring=[p+(side*sin(a)+up*cos(a))*r*(.46 if i%2 else 1) for i,a in enumerate(around(points*2))]
    for j,b in enumerate(ring):
        face(c,b,ring[j-1],p+axis*.26*r)
        face(c,ring[j-1],b,p-axis*.26*r)
def stars(p,count=9,r=1.38,s=.22):
    for j in range(count):
        v=p+D(j*2.39996)*r*sqrt((j+.4)/count)
        jewel(v+Z*s*.41,U(.61,1.4)*s,pick([amber,flame,flame,ice]),D(j+.9),D(j+.9+pi/2))
def moon(p,side,r,c=flame):
    # Two arcs sharing a pair of cusps in the sign's plane.
    for j in range(24):
        def rim(t,b):
            a=pi*.31+1.38*pi*t
            x=cos(a);y=sin(a)
            if b: x+=.82*sin(pi*t)**1.55
            return p+(side*x+Z*y)*r
        a=j/24;b=(j+1)/24
        v=[rim(a,0),rim(b,0),rim(b,1),rim(a,1)]
        face(c,*v);face(c,*reversed(v))
def leafpetal(p,d,w,h,c):
    a=Z.cross(d).normalized()
    pts=[p,p+d*.48-a*w+Z*h,p+d,p+d*.48+a*w+Z*h]
    for j,b in enumerate(pts):
        face(c,pts[j-1],b,p+d*.5+Z*(h+w*.54))
def posy(p,s,flowers=True):
    # Low folded leaves and pale flowers, merged straight into each bed.
    for j in range(9):
        a=j*2.4
        leafpetal(p,(D(a)*U(.48,.98)+Z*U(.33,.79))*s,.23*s,.14*s,pick([leaf,ivy,sage,fern]))
    if flowers:
        c=pick([lilac,rose,cornflower,snow,snow,ivory])
        for j in range(4):
            q=p+D(j*1.59)*U(.14,.46)*s+Z*U(.54,.87)*s
            tube(q-Z*.49*s,q,.022*s,.02*s,ivy,4)
            for a in around(5):
                d=D(a+j)*s*.23
                face(c,q,q+d*.7-Z.cross(d)*.39+Z*.046*s,q+d,q+d*.7+Z.cross(d)*.39+Z*.046*s)
            cyl(q,.072*s,.07*s,gold,.04*s,5)
def bed(p,q,w=1.8):
    beam(p,q,w,.37,shade);beam(p+Z*.37,q+Z*.37,w+.14,.21,pearl)
    beam(p+Z*.58,q+Z*.58,w-.27,.07,moss)
    block(p,q,w,1.14)
    for t in row(p,q,max(2,round((p-q).length/1.26))): posy(t+Z*.62,w*.61)
def arcbed(center,r,a,b,width=1.46):
    n=math.ceil(r*(b-a)/1.44)
    for j in range(n):
        d=D(a+(b-a)*j/n);e=D(a+(b-a)*(j+1)/n)
        p=center+d*r;q=center+e*r
        beam(p-Z*.05,q-Z*.05,width,.39,stone)
        beam(p+Z*.34,q+Z*.34,width+.13,.15,pearl)
        beam(p+Z*.49,q+Z*.49,width-.21,.06,leaf)
        block(p,q,width,1)
        posy((p+q)/2+Z*.52,1.03)
def lamp(p,d=E,lit=True,s=1,banner=False):
    a=p+Z*3.86*s
    tube(p,a,.15*s,.115*s,cacao,7)
    for h in [.15,.66,3.54]: cyl(p+Z*h*s,.23*s,.14*s,gold,n=7)
    cyl(p,.43*s,.51*s,stone,.34*s,8);solid(p,.38*s,3.85*s)
    tube(a,a+d*1.33*s,.13*s,.1*s,oak,6)
    tube(a-Z*.69*s,a+d*.83*s,.08*s,.08*s,copper,5)
    v=a+d*1.04*s
    tube(v,v-Z*.45*s,.043*s,.043*s,bronze,4)
    lantern(v-Z*1.62*s,.78*s)
    if lit: light(v-Z*1.26*s,'warm',8.6,6.8)
    if banner:
        b=a-d*.65*s
        tube(a,b-d*.7*s,.084*s,.07*s,gold,5)
        box(b-Z*2.27*s,1.03*s,.055,2.18*s,teal,d)
        for i in [-1,1]:
            tube(b-Z*.1*s+d*i*.48*s,b-Z*2.28*s+d*i*.48*s,.04,.045,gold,4)
            jewel(b-Z*1.12*s+Z.cross(d)*i*.052,.4*s,ivory,Z,d,4)
def rustic(p,q,step=3.4,h=1.21):
    n=math.ceil((p-q).length/step)
    for t in row(p,q,n+1):
        cyl(t,.165,h+.19,oak,.126,6);cyl(t+Z*(h+.19),.154,.095,copper,.084,6)
    for z in [.41,h-.16]: beam(p+Z*z,q+Z*z,.134,.17,chestnut)
    block(p,q,.32,h+.22)
def pave(x,y,X,Y,z,walk=False):
    a=V(x,y,z);b=V(X,y,z);c=V(X,Y,z);d=V(x,Y,z)
    if walk:floor(a,b,c,d)
    face(shade,a,b,c,d)
    n=round((Y-y)/1.27) or 1
    m=round((X-x)/1.92) or 1
    for j in range(n):
        cols=[0]+[(i+.5*(j%2))/m for i in range(1-j%2,m)]+[1]
        for l,u in zip(cols,cols[1:]):
            p=a+E*((X-x)*l+.018)+N*((Y-y)*j/n+.018)+Z*.009
            e=E*((X-x)*(u-l)-.036);f=N*((Y-y)/n-.036)
            face(pick(tiles),p,p+e,p+e+f,p+f)
def radial(p,r0,r1,steps):
    # Catch the tiny chord gaps where two successive circular courses change joint count.
    cyl(p-Z*.008,r1-.027,.005,shade,n=76)
    for j in range(steps):
        u=(r1-r0)/steps
        r=r0+j*u
        n=8*max(2,round((r+.5*u)*.43))
        for a in around(n):
            t=a+j*.12;v=t+tau/n
            poly=[p+D(t)*r,p+D(t)*(r+u),p+D(v)*(r+u),p+D(v)*r]
            center=sum(poly,V(0,0))*.25
            face(shade,*poly)
            face(pick(tiles) if j not in (0,steps-1) else pick([pearl,stone,t1]),*[k.lerp(center,.026)+Z*.012 for k in poly])
def mound(p,r,h,c):
    k=[p+D(a)*r*U(.9,1.12) for a in around(11)]
    for j in range(3):
        q=[p+(pt-p-Z*(pt.z-p.z))*(.92 if j==0 else .7 if j==1 else .49)+Z*h*(.41+.28*j+U(-.065,.055)) for pt in k]
        join(k,q,c);k=q
    face(c[0] if type(c)==list else c,*k)
def pine_tree(p,h):
    cyl(p,h*.06,h*.75,chestnut,h*.032,6)
    for i in range(4):
        cyl(p+Z*h*(.18+i*.16),h*(.27-.04*i),h*(.42-.025*i),[ivy,fir,shadeleaf,leaf,ivy],.018,8)
def signed(p,d): return p.dot(d)

# Cottage fronts face d. u is right as seen from outside.
def window(p,d,w,h,near,door=False,lit=True):
    u=Z.cross(d)
    def pt(x,y,f):return p+u*x*w+Z*h*y+d*f
    def shape(s,t,f):
        return [pt(x*s,y*t,f) for x,y in [(-.5,0),(.5,0),(.5,.57),(.46,.72),(.32,.865),(0,1),(-.32,.865),(-.46,.72),(-.5,.57)]]
    back=shape(1.25,1.08,-.06);frame=shape(1.25,1.08,.116)
    join(back,frame,oak)
    join(frame,shape(1,1,.117),chestnut)
    join(shape(1,1,.117),shape(.9,.95,.055),honey)
    face((teal if door else amber if lit else lagoon),*shape(.94,.97,.042))
    if not near:
        tube(pt(0,.01,.111),pt(0,.96,.111),.065,.065,oak,4)
        tube(pt(-.45,.52,.11),pt(.45,.52,.11),.063,.063,oak,4)
        for side in [-1,1]:tube(pt(0,.52,.1),pt(side*.38,.7,.1),.057,.05,oak,4)
        return
    def bar(x,y,X,Y,r=.037,c=oak):
        tube(pt(x,y,.096),pt(X,Y,.096),w*r,w*r,c,5)
    bar(0,0,0,.96)
    bar(-.45,.52,.45,.52)
    for s in [-1,1]:
        bar(0,.52,s*.38,.7,.027)
        bar(s*.22,.625,0,.82,.018)
        if door:
            for j in range(3):bar(s*(.12+j*.132),0,s*(.12+j*.132),.52,.012,jade)
            bar(s*.42,.09,s*.076,.09,.024,gold)
            roundel(pt(s*.12,.34,.147),d,.085,.077,gold)
        else:
            bar(s*.31,0,s*.31,.53,.019)
    box(p+d*.1-Z*.106,w*1.35,.49,.153,oak,u)
    box(p+d*.105-Z*.035,w*1.38,.54,.055,honey,u)
    if door:
        jewel(pt(0,.675,.132),w*.22,flame,Z,u,4)
        box(p+d*.33-Z*.12,w*1.37,1,.14,stone,u)
    else:
        lantern(p+d*.254+Z*.025,min(.43,w*.27))
        # Corbels beneath the sill, little trailing leaves on the light side.
        for s in [-1,1]:
            q=p+u*s*w*.52
            tube(q-Z*.43,q+d*.28-Z*.084,.061,.073,honey,5)
            v=q+d*.32
            for j in range(5):
                leafpetal(v-Z*(.162*j),d*.167+u*s*.146*(-1)**j-Z*.289,.131,.025,[leaf,ivy,sage][j%3])
            for i in [-1,0,1]:
                tube(v+u*.121*i,v+u*.162*i+Z*(.232-.056*abs(i))+d*.116,.113,.039,rose if s>0 else snow,5)
def roof(p,r,h,d,near,tone):
    # Swept eaves and fish-scale shingles, alternating seams by course.
    yaw=math.atan2(d.y,d.x)
    def radius(t): return r*(.051+.53*(1-t)+.42*(1-t)**2.8)
    def ring(t,n,s=1):
        return [p+Z*h*t+D(a+yaw)*radius(t)*s for a in around(n)]
    n=16
    low=ring(0,n)
    join([k-Z*.24 for k in low],low,oak)
    face(umber,*reversed([k-Z*.24 for k in low]))
    for j in range(6):
        a=j/6;b=(j+1)/6
        join(ring(a,n,1.025),ring(b,n),tone)
        if near:
            ntiles=max(8,round(radius(a)*tau/1.12))
            for k,ang in enumerate(around(ntiles)):
                t=ang+yaw+pi*(j%2)/ntiles
                def scale(x,y):
                    u=(j+y)/6
                    return p+Z*(u*h+.015)+D(t+x*tau/ntiles)*(radius(u)*1.018+.056)
                c=pick(tone)
                pts=[scale(-.49,.18),scale(-.29,-.008),scale(0,-.093),scale(.29,-.008),scale(.49,.18),scale(.48,1),scale(-.48,1)]
                for l in range(1,len(pts)-1):face(c,pts[0],pts[l],pts[l+1])
                for l in range(4): face(fir,pts[l]-Z*.064,pts[l+1]-Z*.064,pts[l+1],pts[l])
    top=p+Z*h
    cyl(top,.31,.43,bronze,.14,7)
    cyl(top+Z*.4,.15,.68,gold,.013,6)
    if near:
        for i in [-1,1]:
            # Front dormer and a curved wooden fascia
            u=Z.cross(d)
            a=p+d*r*.916+u*r*.33*i-Z*.08
            b=p+d*r*.81+u*r*.23*i+Z*h*.23
            t=p+d*r*.68+Z*h*.49
            q=p+Z*h*.4
            for v,w in [(a,b),(b,t)]:
                tube(v,w,.151,.141,honey,6)
                pts=[v,w,q]
                if (w-v).cross(q-v).z<0:pts.reverse()
                face(tone[1],*pts)
                face(tone[1],*reversed(pts))
            poly=[p+d*r*.92-Z*.2,a,b,t,p+d*r*.68+Z*.1]
            face(oak,*poly);face(oak,*reversed(poly))
        jewel(p+d*r*.941+Z*.39,.372,flame,Z,Z.cross(d),4)
def cottage(name,p,r,h,d,theme=0,far=False):
    # Higher detail and silhouette-only versions are paired by the Unity builder.
    u=Z.cross(d);yaw=math.atan2(d.y,d.x)
    tone=[[teal,shingle,spruce,laurel],[ivy,spruce,laurel,seafoam],[lagoon,shingle,teal,jade]][theme]
    if not far: solid(p,r*1.053,h,14)
    for level in ([1] if far else [0,1]):
        group('Vista_hamlet' if far else name+'_L'+str(level))
        near=level==0
        n=8
        for i,a in enumerate(around(n)):
            f=D(yaw+a);v=Z.cross(f);b=p+f*r
            w=r*math.tan(pi/n)*2
            box(b-f*.2-Z*.38,w+.17,.4,h+.38,pearl,v)
            box(b-Z*.33,w+.12,.41,1.06,stone,v)
            box(b+Z*.67,w+.15,.48,.16,oak,v)
            box(b+Z*(h-.52),w+.18,.42,.45,chestnut,v)
            pole=b-v*w/2
            cyl(pole,.192,h,oak,.158,7)
            if near:
                for s in [-1,1]:
                    tube(pole+Z*(h-1.6),pole+Z*(h-.29)+v*s*.72,.131,.17,oak,5)
                for t in [.75,h-1.5]:cyl(pole+Z*t,.238,.14,copper,n=6)
            if i==0:
                window(b+Z*.082,f,min(w*.62,2.38),min(h*.75,3.8),near,True)
                if near:
                    for side in [-1,1]:
                        q=b+v*side*w*.399+Z*2.7
                        tube(q,q+f*.79,.096,.092,oak,5)
                        lantern(q+f*.67-Z*1.03,.674)
            else:
                window(b+Z*1.32,f,min(2.15,w*.58),min(2.92,h*.54),near,False,(i%3!=0 or not far))
                if near and i in (1,7,2,6):
                    for j in [-1,1]:
                        vine(pole+f*.36+v*.146*j+Z*(h-.13),5+i%3,.88)
        roof(p+Z*h,r*1.283,r*(.88 if theme else .79),d,near,tone)
        q=p+u*r*.53-d*.23*r+Z*(h-.23)
        box(q,1.05,1.04,r*.91,stone,u)
        box(q+Z*(r*.91-.25),1.3,1.26,.37,terra,u)
        box(q+Z*(r*.91+.12),.83,.81,.032,night,u)
        if near:
            for j in range(5): box(q+Z*(r*.91-.65-j*.45)+d*.53+u*U(-.23,.23),.4,.048,.22,bronze,u)
# Roots hug the gate, smoothing across each new ring. Their UVs use the court's Heartwood atlas.
root_meshes=[]
def rootwood(path,rads,segments=12):
    vs=[];fs=[];uvs=[];normals=[]
    for j,p in enumerate(path):
        tangent=(path[min(j+1,len(path)-1)]-path[max(0,j-1)]).normalized()
        if j==0:u=tangent.orthogonal().normalized()
        u=(u-tangent*tangent.dot(u)).normalized()
        v=tangent.cross(u)
        for k in range(segments+1):
            a=k*tau/segments+j*.134
            d=u*cos(a)+v*sin(a)
            vs.append(tuple(p+d*rads[j]*(1+.105*sin(a*4+j*.44))))
            normals.append(tuple((d+tangent*.061).normalized()))
            uvs.append((.007+.486*k/segments,j*.291))
            b=len(vs)-1
            if j and k: fs.append((b-segments-2,b-segments-1,b,b-1))
    root_meshes.append((vs,fs,uvs,normals))
def export():
    for key,bins in groups.items():
        for i,(vs,fs,cs) in enumerate(bins):
            name=key+'_%02d'%i
            me=bpy.data.meshes.new(name)
            me.from_pydata(vs,[],fs)
            if key not in ('Walk','Barrier'):
                uv=me.uv_layers.new(name='Surface')
                for poly,c in zip(me.polygons,cs):
                    for j in poly.loop_indices:uv.data[j].uv=((c+.5)/len(colours),.5)
            bpy.context.collection.objects.link(bpy.data.objects.new(name,me))
    vs=[];fs=[];uvs=[];ns=[]
    for vert,faces,coords,norm in root_meshes:
        k=len(vs); vs.extend(vert);fs.extend([tuple(i+k for i in f) for f in faces]);uvs.extend(coords);ns.extend(norm)
    me=bpy.data.meshes.new('Heartwood');me.from_pydata(vs,[],fs)
    layer=me.uv_layers.new(name='Grain')
    for loop in me.loops: layer.data[loop.index].uv=uvs[loop.vertex_index]
    me.polygons.foreach_set('use_smooth',[True]*len(fs))
    me.normals_split_custom_set_from_vertices(ns)
    bpy.context.collection.objects.link(bpy.data.objects.new('Heartwood',me))
    print(len(groups),'mesh groups',sum(len(m.polygons) for m in bpy.data.meshes),'faces',sum(1 for line in records if line.split('|')[0] in ('warm','cold')),'lights')
    bpy.ops.export_scene.fbx(filepath=str(out/'Glimmerroot.fbx'),apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,mesh_smooth_type='OFF',add_leaf_bones=False,bake_anim=False,object_types={'MESH'})
    (here/'glimmerroot.txt').write_text('\n'.join(records)+'\n',encoding='utf-8')

# The riverbank, central crescent of paving and three stepped lanes.
def stand(kind,p,goal,side,count=3):
    for j in range(count):
        q=p+side*(j-(count-1)/2)*1.62
        record('work',q,goal,kind)
def st(p,g):record('stroll',p,g)
def mark(n,p,f): record('mark',p,p+f,n)
def pad(x,y,X,Y,z=0,c=fern):
    a=V(x,y,z);b=V(X,y,z);q=V(X,Y,z);d=V(x,Y,z)
    floor(a,b,q,d)
    face(c,a,b,q,d)
def steps(x,w):
    a=V(x,7);b=V(x,16,4.5)
    floor(a-E*w,a+E*w,b+E*w,b-E*w)
    for j in range(18):
        t=a+N*(j*.5+.25);h=(j+1)*.25
        box(t,2*w,.5,h,stone)
        box(t+Z*(h-.059),2*w+.035,.54,.076,pearl if j%4 else t2)
    for i in [-1,1]:
        p=a+E*i*w;q=b+E*i*w
        block(p,q-Z*4.5,.51,5.75)
        beam(p-Z*.22,q-Z*.22,.57,.53,stone)
        for t in row(p,q,5):
            cyl(t,.155,1.19,oak,n=7);cyl(t+Z*1.19,.176,.17,gold,.045,7)
        for h in [.48,.99]:beam(p+Z*h,q+Z*h,.153,.149,oak)
        for v in [p,q]:
            post(v,True,False,.81)
        posy(p+E*i*.74,1.15)
def terrace(x,X):
    pad(x,7,X,16)
    a=V(x,16);b=V(X,16)
    block(a,b,.8,5.58)
    beam(a,b,.83,4.52,stone)
    beam(a+Z*4.23,b+Z*4.23,1.14,.29,pearl)
    rustic(a+Z*4.5,b+Z*4.5,3.8,1.05)
    for v in row(a+E*1.39,b-E*1.39,max(2,round((X-x)/2.64))):
        box(v-N*.4,.47,.42,4.45,shade)
        vine(v-N*.71+Z*4.57,random.randint(6,15),1.37)
    if X-x>8:bed(a+E*1.25-N*1.76,b-E*1.25-N*1.76,1.91)
group('Lanes')
pad(-38,-38,11,-22)
pad(-38,-22,38,7)
pad(-38,16,38,35,4.5)
for x,X in [(-38,-31.6),(-24.4,-5.7),(5.7,24.4),(31.6,38)]:terrace(x,X)
for x,w in [(-28,3.6),(0,5.7),(28,3.6)]:steps(x,w)
for side in [-1,1]:
    # The village edge is continuous including the drop beside the stairs.
    rustic(V(38*side,-38 if side<0 else -22),V(38*side,16))
    rustic(V(38*side,16,4.5),V(38*side,35,4.5))
    beam(V(38*side,16),V(38*side,35),.78,4.48,shade)
rustic(V(-38,35,4.5),V(38,35,4.5))
rustic(V(-38,-38),V(11,-38))
rustic(V(11,-38),V(11,-22))
for x,X in [(11,22),(30,38)]:rustic(V(x,-22),V(X,-22))
box(V(-13.5,-30,-3),49,16,2.978,rock)
box(V(0,-3,-3),76,38,2.97,rock)
box(V(0,25.5,-3),76,19,7.44,rock)
# Wide stone routes with changing width, moss between paving and the planters.
pave(-5.4,-38,5.4,-16,.008)
pave(-32,-18,34,-12,.023)
pave(-30,1,29,6.99,.018)
pave(-30,-12,-23,1,.021)
pave(-31.5,-29,-24,-18,.012)
pave(11,-12,18,1,.016)
pave(-5.69,5,5.69,7,.034)
pave(-31.55,16,31.55,23,4.512)
pave(-6.5,23,6.5,34,4.512)
for s in [-1,1]:
    for j in range(3):posy(V(6.6*s,-25-j*4),1.3)
well=V(0,-2)
radial(well+Z*.064,3.3,15.1,9)
for i in [-1,1]:
    for j in [-1,1]:lamp(V(i*11,j*9-2),-i*E,True,1.03,True)
    lamp(V(i*5.7,-32),-i*E,True,.97,True)
    lamp(V(i*6.28,7.3),-i*E,True,.99)
    lamp(V(i*6.45,23.8,4.5),-i*E,True,1.06,True)
    lamp(V(i*24,-12),i*E,False,.89)
    lamp(V(i*24,23.63,4.5),-i*E,False,.89)
for x,y in [(-7,-27),(7.5,-21),(-11,-15),(6,-13),(16,-14),(-21,1),(32,-9),(-18,10),(-27,-22),(-12,-34),(13,7)]:
    stars(V(x,y,.053),random.randint(4,8),1.35,.174)
group('Moonwell')
# Hollow stone drum, cut voussoirs and a luminous bowl of ripples and water lilies.
for j,a in enumerate(around(32)):
    d=D(a);e=D(a+tau/32-.006)
    for r,w,h,z,c in [(4.25,.78,.26,.066,t1),(4.07,.51,.58,.32,pick(tiles)),(4.21,.77,.24,.89,pearl if j%4 else honey)]:
        pts=[well+v+Z*z for v in [d*(r-w),d*r,e*r,e*(r-w)]]
        rim=[v+Z*h for v in pts];join(pts,rim,c);face(c,*rim)
solid(well,4.21,1.22,32)
cyl(well,3.6,.865,water,n=48)
for j,a in enumerate(around(48)):
    d=D(a);e=D(a+tau/48)
    for t,r in enumerate([.81,1.64,2.41,3.59]):
        v=well+Z*.872;l=[0,.81,1.64,2.41][t]
        face(pick([[azure,ice,ice],[aqua,spray,azure],[aqua,spray,water],[water,aqua,lagoon]][t]),v+d*l,v+d*r,v+e*r,v+e*l)
for j,r in enumerate([.51,.91,1.71,2.47,3.36]):
    band(well+Z*.895,r,.051,ice if j%2==0 else spray,48)
for j,a in enumerate(around(10)):
    d=D(a);p=well+d*U(2.41,3.22)+Z*.91
    cyl(p,.32,.034,leaf,n=8)
    for t in around(6):
        tube(p+Z*.04,p+D(t)*.32+Z*.16,.096,.018,rose if j%2 else snow,4)
    cyl(p+Z*.12,.07,.07,flame,n=5)
for i in range(35):
    p=well+D(i*2.39)*U(.43,3.34)+Z*U(1.02,1.98)
    jewel(p,U(.056,.136),ice,Z,D(i),4)
jewel(well+Z*1.85,.86,ice,Z,E,4);jewel(well+Z*1.85,.7,azure,Z,N,4)
light(well+Z*2,'cold',12,13)
for i in [-1,1]:
    arcbed(well+Z*.078,5.65,(-.84 if i==1 else pi-.84),(.2 if i==1 else pi+.2),1.4)
stand('Healing',V(0,3.72),well,E)
# The closed silver doors are set directly into the south face of the Elder.
group('The_silver_gate')
gate=V(0,32.4,4.5)
def gateframe(p,d,w,h):
    u=Z.cross(d)
    def pt(x,y,f):return p+u*x*w+Z*h*y+d*f
    def shape(s,f):return [pt(x*s,y*s,f) for x,y in [(-.5,0),(.5,0),(.5,.6),(.45,.72),(.33,.84),(0,1),(-.33,.84),(-.45,.72),(-.5,.6)]]
    for s,t,c,f in [(1.37,1.24,stone,.16),(1.24,1.16,frost,.31),(1.16,1.09,steel,.48),(1.09,1,silver,.57)]:
        join(shape(s,-.46),shape(s,f),iron)
        join(shape(s,f),shape(t,f),c)
        join(shape(t,f),shape(t,-.38),shade)
    face(iron,*shape(1,.04))
    for j in range(-5,6):
        x=j*.086
        top=1-abs(x)*.68
        tube(pt(x,0,.085),pt(x,top-.036,.085),.095,.087,steel,5)
    for s in [-1,1]:
        leafpts=[pt(x*s,y,.21) for x,y in [(.029,.05),(.438,.05),(.438,.55),(.381,.67),(.255,.786),(.029,.92)]]
        face(teal if s>0 else lagoon,*leafpts[::s])
        polyline(leafpts+[leafpts[0]],.12,silver)
        for j in range(3):
            y=.18+.16*j
            line=[pt(x*s,y+k,.36) for x,k in [(.03,0),(.18,.062),(.24,.145),(.32,.204)]]
            polyline(line,.114,frost)
            tube(line[1],pt(.34*s,y+.069,.36),.105,.039,silver,6)
        roundel(pt(.092*s,.31,.52),d,.27,.15,gold)
        q=pt(.6*s,0,.23)
        cyl(q,1.15,.42,stone,n=8);cyl(q+Z*.42,.85,5.78,silver,.53,8)
        cyl(q+Z*6.2,.95,.46,steel,1,8)
        lantern(q+d*.8+Z*1.52,1.35,True)
        vine(q+u*s*.54+d*.68+Z*6.55,13,1.3)
    jewel(pt(0,.813,.7),1.18,ice,Z,u,4)
    jewel(pt(0,1.145,.74),1.07,flame,Z,u,8)
gateframe(gate,-N,7.88,10.68)
# Deep jambs and an inset star above the doors.
box(gate+N*1.41,14.45,2.77,6.52,iron)
for s in [-1,1]:
    for j in range(5):
        d=V(.65*s,-.22,.93)
        p=gate+V(s*(5.68-j*.17),-.18,6.24+j*.89)
        vine(p,6,1.04)
        leafpetal(p,d,.32,.26,jade)
    for j in range(10):
        p=gate+V(s*U(5.41,6.4),U(-1.32,-.69))
        posy(p,1.02)
    for j in range(4):
        tube(gate+V(s*3.47,-.28,1+j*.94),gate+V(s*2.83,-.28,1+j*.94),.085,.057,gold,5)
    polyline([gate+V(x*s,-.28,z) for x,z in [(0,13.2),(3.1,11.06),(4.38,9.54),(5.12,7.78)]],.094,gold)
    for j in range(8):
        p=gate+V(s*(.29+j*.46),-.36,12.76-j*.338)
        jewel(p,.17,ivory,Z,E,4)
block(gate-E*6,gate+E*6,1.71,11)
light(gate-N*3+Z*4,'cold',13,5)
tree(V(0,59,1.5),1.39,'Elder')
# A recessed bark backing behind the silver lintel. Keep the adjoining roots outside the door swing.
rootwood([V(0,44,-2),V(0,44,9),V(0,44,17),V(1,45,24),V(0,50,37)],[10.5,10,9.82,10.48,7.15],22)
for s in [-1,1]:
    # A cascade of buttress roots with dwellings set into the gaps.
    for coords,rs in [
        ([(1,47,45),(6,42,33),(6.7,40,23),(7.7,36,16),(8.9,32,10),(10.2,29,5),(11.8,26,-2)],[6,5.4,4.2,3.1,2.87,2.74,2.2]),
        ([(1,49,39),(7,44,28),(13,46,22),(19,44,13),(27,42,10),(36,40,4),(48,36,-2)],[8,6,6.5,5,4.1,3.14,2]),
        ([(4,45,24),(12,44,15),(16,39,12),(21,40,11),(26,37,7),(32,35,3)],[5.6,4.5,3.5,2.81,2.23,1.5]),
        ([(1,51,27),(8,46,16),(13,42,11),(14,38,8),(18,36,5),(18,35,3)],[6,5,4,3.1,2,1.5])]:
        rootwood([V(x*s,y,z) for x,y,z in coords],rs,14)
    block(V(s*8,34,4.5),V(s*11,27.5,4.5),5.24,8)
    bed(V(s*7.85,25,4.5),V(s*11.7,25,4.5),2.02)
    for j in range(5):posy(V(s*(7+j*.85),26.76,4.5),1.56)

def stool(p,d,back=True,s=1):
    u=Z.cross(d)
    for i in [-1,1]:
        for j in [-1,1]:
            v=p+(u*.375*i+d*.36*j)*s
            tube(v,v+Z*.65*s,.085*s,.062*s,chestnut,6)
    box(p+Z*.58*s,s,.97*s,.15*s,oak,u)
    box(p+Z*.734*s,.93*s,.87*s,.088*s,wine,u)
    if back:
        for i in [-1,1]:
            v=p+(u*.424*i-d*.42)*s
            tube(v+Z*.64*s,v+Z*1.72*s,.077*s,.067*s,oak,6)
            cyl(v+Z*1.72*s,.098*s,.16*s,gold,.024*s,5)
        for h in [1.01,1.3,1.54]:
            box(p-d*.42*s+Z*h*s,s,.117*s,.15*s,oak,u)
    solid(p,.56*s,1.5)
stool(V(4.09,28.94,4.52),-N,True,1.33)
mark('lirael',V(2.12,28.27,4.52),-N)
mark('spawn',V(0,-35.13),N)
def jar(p,s=1,c=flame):
    for h,r,t,w,col in [(0,.255,.32,.11,copper),(.11,.29,.31,.44,lagoon),(.55,.31,.188,.18,spray),(.73,.19,.19,.14,bronze),(.87,.218,.2,.095,honey)]:
        cyl(p+Z*h*s,r*s,w*s,col,t*s,8)
    for d in [N,-N,E,-E]:
        jewel(p+(d*.31+Z*.37)*s,.248*s,c,Z,Z.cross(d))
def kettle(p):
    for a in around(8):cyl(p+D(a)*.95,.36,.4,rock,.29,7)
    for i in [-1,0,1]:
        q=p+E*i*.33+Z*.23
        tube(q-N*.62,q+N*.61,.18,.18,chestnut,6)
        cyl(q+Z*.14,.25,.71,amber,.032,5)
    for h,r,t,w,c in [(.74,.49,.93,.35,iron),(1.09,.93,.82,.59,ink),(1.68,.82,.94,.18,copper)]:
        cyl(p+Z*h,r,w,c,t,14)
    cyl(p+Z*1.86,.8,.025,apricot,n=16)
    for j in range(13):
        cyl(p+D(j*2.39)*U(.17,.72)+Z*1.882,.078,.043,pick([lime,ivory,terra]),n=5)
    tube(p+Z*1.86+E*.28,p+Z*2.61+E*.67,.049,.075,honey,6)
    for i in [-1,1]:
        q=p+E*i*1.14
        tube(q,q+Z*2.85,.083,.086,cacao,6)
    tube(p+Z*2.67-E*1.38,p+Z*2.67+E*1.38,.081,.087,oak,6)
    solid(p,1.45,2.7)
    light(p+Z*1.4,'warm',7,7)
# Lantern Root. The crescent is a cut shape on both sides of the iron sign.
inn=V(23,1.8);front=V(-.8,-.6)
cottage('LanternRoot',inn,6.64,6.24,front,1)
group('Supper')
light(inn+front*8.46+Z*2.66,'warm',12,8.5)
for detail in (0,1):
    group("LanternRoot_L"+str(detail))
    sign=V(14.55,-3.3,5.06)
    tube(sign+E*4.68,sign+Z*2.32+E*4.68,.142,.152,chestnut,7)
    tube(sign+E*4.94+Z*1.95,sign-E*1.79+Z*1.95,.136,.152,oak,7)
    tube(sign+E*4.52+Z*.3,sign+E*1.66+Z*1.95,.097,.097,bronze,6)
    u=V(.876,-.482).normalized();d=u.cross(Z)
    for i in [-1,1]:
        q=sign+u*.88*i
        tube(q+Z,sign+u.x*E*.88*i+Z*1.96,.053,.053,gold,5)
    roundel(sign,d,1.63,.32,copper,24);roundel(sign,d,1.48,.36,umber,24)
    for i in [-1,1]:
        moon(sign+d*i*.201,u,1.06)
        jewel(sign+d*i*.211+u*.56+Z*.45,.268,flame,Z,u,4)
group("Supper")
for j in range(2):
    p=[V(17,-9.6),V(25,-10)][j]
    cyl(p,.53,1.04,oak,.37,8);cyl(p+Z*1.02,1.4,.161,chestnut,n=14)
    cyl(p+Z*1.183,1.34,.056,honey,n=14);solid(p,1.37,1.31)
    lantern(p+Z*1.238,.57,True)
    for a in [0,pi*.61,pi*1.16]:
        v=p+D(a)*.83+Z*1.24
        cyl(v,.19,.26,stone,.34,9);cyl(v+Z*.257,.288,.02,terra,n=9)
        cyl(v+Z.cross(D(a))*.49,.141,.32,teal,n=8)
        stool(p+D(a)*1.98,-D(a),False,.91)
kettle(V(23.23,-6.73))
stand('Cooking',V(20.72,-7.65),V(23.23,-6.73),N)
mark('hollyhock',V(15.86,-2.62),-E)
for j in range(3):
    q=V(28.1+j*.68,-4.55+j*.71)
    cyl(q,.6,1.42,oak,.56,10);solid(q,.58,1.6)
    for h in [.22,1.18]:cyl(q+Z*h,.63,.1,iron,n=10)
    jar(q+Z*1.42,.84)
# The sweeper lives where a root dips to the top of the left stairs.
hut=V(-17.6,28.9,4.5)
cottage('SweepsEnd',hut,4.5,4.88,V(-.27,-.963).normalized(),2)
group('Wishes')
bench=V(-14.32,24.07,4.51)
for i in range(3):
    box(bench+Z*(.27+i*1.12),4.21,.96,.16,oak)
    for j in range(5):jar(bench+E*(j-2)*.77+Z*(.43+i*1.12),U(.76,1.08),pick([ice,flame,amber]))
for s in [-1,1]:box(bench+E*2.07*s,.156,1,2.86,chestnut)
block(bench-E*2.13,bench+E*2.13,1.05,3)
for j in range(3):
    p=V(-22+j*.52,25.39,4.5)
    tube(p,p+Z*2.85+E*(.53-j*.21)+N*.36,.061,.053,oak,6)
    for k in range(8):
        d=D(k*tau/8)
        tube(p+d*.29,p+Z*.84+N*.1+E*(.12-j*.05),.074,.042,butter,4)
    cyl(p+Z*.49,.214,.16,terra,n=6)
    solid(p,.26,2)
for i in range(3):stars(V(-21.6+i*.43,24.36,4.56+i*.108),13-i*4,1.32-i*.4,.26)
for j in range(7):
    jewel(V(-21.6+j*.226,24.36+sin(j)*.25,4.77+sin(pi*j/6)*.35),.281,flame if j%2 else amber,Z,D(.6*j))
light(bench-N*1.37+Z*2,'warm',10,7.8)
mark('tobias',V(-18.9,22.58,4.51),-N)
def bunny(p,s=1,c=pearl):
    def ball(offset,r,h):
        q=p+offset*s
        cyl(q,r*.57*s,h*.48*s,c,r*s,8);cyl(q+Z*h*.48*s,r*s,h*.52*s,c,r*.49*s,8)
    ball(V(0,0),.43,.79);ball(V(0,-.17,.54),.365,.638)
    for i in [-1,1]:
        q=p+V(.126*i,-.11,1.06)*s
        tube(q,q+V(.13*i,.04,.68)*s,.128*s,.042*s,c,6)
        tube(q-N*.105*s,q+V(.117*i,-.018,.55)*s,.066*s,.02*s,rose,5)
        roundel(p+V(i*.154,-.488,.876)*s,-N,.062*s,.081*s,night,7)
        roundel(p+V(i*.154-.014,-.535,.897)*s,-N,.021*s,.014*s,snow,6)
        ball(V(.076*i,-.495,.688),.093,.165)
    roundel(p+V(0,-.593,.803)*s,-N,.049*s,.041*s,wine,5)
group('Forty_stars')
basket=V(-14.25,-5.7,.09)
for j in range(8):cyl(basket+Z*j*.112,.77+j*.052,.118,honey if j%2==0 else oak,.78+j*.051,14)
for a in around(13):
    d=D(a);tube(basket+d*.757,basket+d*1.18+Z*.923,.048,.045,chestnut,5)
for j in range(40):
    a=j*2.4;r=sqrt(j/40)*1.013
    jewel(basket+D(a)*r+Z*(1.3-.35*r+.11*sin(a)),U(.156,.26),pick([amber,ice,flame,flame]),Z,D(a*.7))
bunny(basket+N*.69+Z*.72,1.13,snow)
solid(basket,1.17,1.59)
light(basket-N*.74+Z*1.35,'warm',5,1.15)
mark('wren',V(-12.09,-5.69),E)
bed(V(-16.18,-9.15),V(-16.18,-3.73),1.81)
for j in range(3):posy(basket+E*(j-1)*1.08-N*1.26,.89)
# A covered book balcony embedded in the tree and the glass lookout above the lake.
cottage('Archive',V(-13.35,36.98,16),4.31,5.65,V(-.16,-.987).normalized(),0)
group('Observatory')
cyl(V(-13.35,36.98,10.8),2.88,5.26,shade,5.91,16)
for j in range(8):
    a=pi*(1.06+j*.125)
    q=V(-13.35,36.98,16)+D(a)*5.5
    post(q,j%3==0,False,.69)
    if j<7:beam(q+Z*.64,V(-13.35,36.98,16.64)+D(a+.125*pi)*5.5,.14,.12,oak)
    vine(q,7+j%4,1.26)
obs=V(21.3,30,4.5)
cyl(obs,4.98,7.1,stone,4.15,16)
solid(obs,4.97,12)
for j,a in enumerate(around(10)):
    d=D(a)
    window(obs+d*4.77+Z*1.53,d,1.54,3.54,True)
    tube(obs+D(a+.314)*4.91,obs+D(a+.314)*4.32+Z*7.31,.24,.21,pearl,6)
cyl(obs+Z*6.92,4.19,.97,pearl,5.73,18)
cyl(obs+Z*7.89,5.73,.27,bronze,n=18)
platform=obs+Z*8.15
for i,a in enumerate(around(12)):
    p=platform+D(a)*5.37;q=platform+D(a+tau/12)*5.37
    rail(p,q,False,False);post(p,i%3==0,False,.78)
    if i%2==0:vine(p+D(a)*.35,9,1.4)
for i,a in enumerate(around(10)):
    c=platform+N*1.9
    path=[c+D(a)*(3.48*cos(t*pi/14))+Z*4.11*sin(t*pi/14) for t in range(8)]
    polyline(path,.092,gold)
    if i not in (6,7,8):
        path2=[c+D(a+tau/10)*(3.48*cos(t*pi/14))+Z*4.11*sin(t*pi/14) for t in range(8)]
        for j in range(7):face(teal,path[j],path2[j],path2[j+1],path[j+1])
lens=platform-N*2+Z*2.89
dirn=V(.82,-.38,.58).normalized()
for a in around(3):tube(platform-N*2+D(a)*1.34,lens,.117,.225,oak,6)
for a,b,r,c in [(-2,-.8,.34,bronze),(-.8,1.8,.53,oak),(1.8,4.9,.69,copper),(4.9,5.3,.84,gold),(5.3,5.34,.714,ice)]:
    tube(lens+dirn*a,lens+dirn*b,r*.89,r,c,12)
for j in [-.8,.1,1.83,3.85]:roundel(lens+dirn*j,dirn,.63 if j<1 else .741,.18,gold)
light(platform+Z*2,'warm',12,10)
# The aerial walkway is outside the playable boundary.
for j in range(20):
    def link(t):return V(-10.2+31.2*t,36.5+sin(pi*t)*1.41,16-3.34*t+sin(pi*t)*1.35)
    p=link(j/20);q=link((j+1)/20)
    beam(p-Z*.84,q-Z*.84,2.91,.854,stone)
    beam(p-N*1.31+Z*.95,q-N*1.31+Z*.95,.18,.12,chestnut)
    if j%2==0:post(p-N*1.31,j%4==0,False,.74);vine(p-N*1.45,9,1.05)

# Small work courts. The markers sit in the apron between props and through routes.
group('Meadow')
for j in range(3):
    p=V(-35.42,-18+j*1.14,.47)
    tube(p-N*1.21,p+N*1.21,.56,.58,chestnut,9)
    for i in [-1,1]:roundel(p+N*i*1.237,N,.46,.067,honey,8)
block(V(-35.42,-19.23),V(-35.42,-15.58),1.27)
stand('Woodcutting',V(-33.52,-16.98),V(-35.4,-17),N)
for j in range(6):
    p=V(-35.79+U(-.46,.46),-8.47+j*1.15)
    posy(p,1.52)
    for a in range(3):
        q=p+E*U(.48,.97)+N*U(-.56,.53)
        h=U(.3,.7)
        cyl(q,.11,h,pearl,.084,6);cyl(q+Z*h,.37,.229,clay,.085,7)
block(V(-35.5,-8.6),V(-35.5,-2.62),1.57,1.26)
stand('Gathering',V(-33.38,-5.51),V(-35.31,-5.5),N)
# Carrots, pumpkins and leafy rows by the hearth.
for y in [-35,-32.7]:
    p=V(-26.1,y)
    box(p,10.64,2.1,.38,chestnut);box(p+Z*.38,10.32,1.88,.065,umber)
    for i in range(9):
        q=p+E*(i-4)*1.12+Z*.43
        if y==-35:
            posy(q,.83,False)
            for x in [-1,0,1]:cyl(q+E*.26*x,.11,.21,clay,.17,6)
        else:
            for a in around(7):
                t=q+D(a)*.219
                cyl(t,.14,.27,clay,.224,6);cyl(t+Z*.27,.224,.24,apricot,.13,6)
            cyl(q+Z*.46,.079,.26,leaf,.047,5)
    block(p-E*5.31,p+E*5.31,2.11,1.04)
stand('Farming',V(-26,-30.19),V(-26,-32.7),E,4)
for a,b in [((-37,4),(-32,4)),((-32,4),(-32,11)),((-32,11),(-37,11)),((-37,11),(-37,4))]:
    rustic(V(*a),V(*b),2,.98)
box(V(-34.5,7.5,-.05),4.97,6.96,.07,grass)
box(V(-34.5,7.5,-.33),5.03,7,1.62,ink,g='Barrier')
for j in range(4):bunny(V(-35.61+(j%2)*2.18,5.75+(j//2)*3.47,.07),1.21,pick([pearl,honey,stone]))
stand('Taming',V(-30.31,4.82),V(-34.5,7.5),N)
# Hearth and quilts
fire=V(-16.1,-23.53)
radial(fire+Z*.018,.14,5.74,4)
for a in around(12):
    cyl(fire+D(a)*1.37,.413,.48,rock,.33,7)
    v=fire+D(a)*.68
    tube(v,fire+Z*.93,.25,.19,chestnut,6)
    tube(v+Z*.32,fire+Z*U(1.02,1.67)+D(a)*.28,.21,.019,amber if a>3 else flame,5)
for j in range(10):
    a=j*tau/10
    q=fire+D(a)*(4.89 if j in [6,7,8] else 3.34)
    if j in [6,7,8]:
        box(q+Z*.045,2.67,1.59,.055,wine,D(a))
        box(q+D(a)*1+Z*.09,.5,1.43,.107,pearl,D(a))
        record('rest',q,fire,'Sleep')
    else:
        cyl(q+Z*.041,.69,.067,bronze,.636,8)
        record('rest',q,fire,'Sit')
solid(fire,1.67)
light(fire+Z*2,'warm',13,17)
lamp(V(-22.86,-25),E,True,.89)
# Target row beyond the west stairs, star quarry on the eastern shelf.
group('High_workshops')
for j in range(3):
    p=V(-36+j*2.08,32.27,4.5)
    for i in [-1,1]:tube(p+E*i*.72,p+Z*2.26,.105,.074,chestnut,5)
    for k in range(5):roundel(p+Z*1.77-N*k*.045,-N,.936-.186*k,.112,terra if k%2==0 else snow,16)
    solid(p,.92,2.75)
    q=V(-27.9+j*2.09,32.22,4.5)
    cyl(q,.15,2.37,oak,n=7)
    cyl(q+Z*.84,.44,1,butter,.56,7);cyl(q+Z*1.93,.36,.51,butter,.29,8)
    cyl(q+Z*2.41,.4,.136,wine,n=8)
    tube(q+Z*1.58-E*.89,q+Z*1.58+E*.89,.13,.13,oak,6)
    roundel(q+Z*1.42-N*.57,-N,.32,.11,terra)
    solid(q,.78,2.55)
stand('Ranged',V(-33.95,24.61,4.5),V(-33.95,32.27,4.5),E)
stand('Melee',V(-26.04,30.23,4.5),V(-25.77,32.22,4.5),E)
for j in range(5):
    q=V(30.27+j*1.16,U(31,32.7),4.5)
    mound(q,1.4,U(.91,2.23),[iron,steel,rock,slate])
    tube(q+Z*.53,q+Z*U(2.42,3.54)+E*U(-.67,.67),.39,.027,[ice,azure,sapphire],5)
block(V(29.39,31.75,4.5),V(36,31.75,4.5),3.97,3)
stand('Mining',V(32.76,28.17,4.5),V(32.76,32,4.5),E,4)
magic=V(14.86,25.79,4.5)
cyl(magic,1.68,.56,steel,1.44,12)
band(magic+Z*.58,1.41,.074,ice,16)
for a in around(6):
    jewel(magic+D(a)*1.1+Z*.62,.25,azure,D(a),D(a+pi/2),4)
cyl(magic+Z*.79,.04,1.07,azure,.64,5)
cyl(magic+Z*1.86,.64,1.42,ice,.017,5)
solid(magic,1.66)
light(magic+Z*2,'cold',8,6)
stand('Magic',V(14.86,23.11,4.5),magic,E)
for n,y in [('Alchemy',-13.8),('Crafting',8.4)]:
    p=V(35,y)
    box(p,1.63,5.9,1.16,oak)
    box(p+Z*1.16,1.81,6.21,.185,honey)
    block(p-N*3,p+N*3,1.83,1.72)
    stand(n,p-E*(2.08 if n=='Crafting' else 2.4),p,N)
    lantern(p+N*2.51+Z*1.35,.86,True)
    if n=='Alchemy':
        for j in range(9):
            b=p+N*(-2.51+(j//2)*1.03)+E*(j%2-.5)*.81+Z*1.35
            c=pick([lilac,ice,jade,rose,wine])
            cyl(b,.196,.38,c,.289,8);cyl(b+Z*.38,.289,.246,c,.112,8);cyl(b+Z*.62,.097,.241,lagoon,n=7)
            cyl(b+Z*.84,.14,.074,gold,n=7)
    else:
        for i in [-1,0,1]:
            q=p+N*i*1.49+Z*1.35
            box(q,.79,.78,.16,iron);box(q+Z*.16,.47,.54,.42,ink)
            box(q+Z*.58,.64,.98,.219,steel)
            tube(q+Z*.69+N*.42,q+Z*.69+N*.89,.216,.021,steel,6)
# Quay and low water. Stone shore, timber slips and a little sailboat.
group('Starwater')
box(V(0,-29,-3.84),235,186,3.21,water)
for j in range(480):
    p=V(U(-58,82),U(-95,3),U(-.61,-.58))
    ribbon(p,p+E*U(.3,2.38),U(.047,.16),pick([aqua,lagoon,spray,teal]))
for j in range(23):
    q=V(26,-22.26-j*.52)
    box(q-Z*.33,8.06,.5,.34,pick([oak,honey,bronze]))
floor(V(22,-34),V(30,-34),V(30,-22),V(22,-22))
for s in [-1,1]:
    p=V(26+s*4,-34);q=p+N*12
    block(p,q,.28,.97)
    beam(p,q,.32,.22,chestnut)
    for t in row(p,q,4):
        cyl(t-Z*1.52,.23,2.32,oak,n=7)
        cyl(t+Z*.64,.252,.14,butter,n=7)
    lantern(p+Z*.8,.79,True)
    lantern(q+Z*.8,.79)
rustic(V(22,-34),V(30,-34),2.71,1)
stand('Fishing',V(23.23,-28.43),V(18,-28.43),N,4)
stand('Sailing',V(28.68,-28.25),V(33,-28.25),N,3)
boat=V(33.18,-28.71,-.61)
hull=[boat+V(cos(a)*1.79,sin(a)*4.56) for a in around(16)]
top=[v+Z*(.9+.38*abs((v-boat).y/4.56)**4) for v in hull]
join([boat+(p-boat)*.66-Z*.31 for p in hull],top,oak)
face(chestnut,*[p+Z*.51 for p in hull])
for i,v in enumerate(top):
    tube(top[i-1],v,.116,.116,honey,5)
    face(oak,v,top[i-1],hull[i-1]+Z*.49,hull[i]+Z*.49)
for y in [-2.4,1.77]:box(boat+N*y+Z*.79,2.94,.76,.14,honey)
cyl(boat+Z*.46,.126,6.32,oak,.092,7)
v=[boat+Z*6.37,boat+Z*1.82-N*.07,boat+Z*1.73-N*3.23]
face(ivory,*v);face(ivory,*reversed(v))
jewel(boat+Z*3.12-N*1.11,.53,teal,Z,N,4)
for s in [-1,1]:
    for j in range(9):
        p=V(26+s*U(5,14),-35-j*3,-.56)
        ribbon(p-E*.71,p+E*.71,.16,gold if j%2==0 else aqua)

# Village gardens and the banks beyond the fences.
cottage('Wildthyme',V(-19.42,8.2),4.3,4.74,V(.52,-.854).normalized(),1)
group('Kitchen_gardens')
for s in [-1,1]:
    bed(V(s*7.68,-30),V(s*7.68,-24),2.24)
    bed(V(s*9.39,-22.67),V(s*9.39,-19.35),1.85)
    for j in range(5):posy(V(s*8.46,-30+j*1.22),1.47)
    for j in range(4):posy(V(s*(9+j*1.18),-10.59,.05),1.22)
    for y in [-33.7,-23.53,-18.96]:lantern(V(s*7.63,y),.95)
    for y in [-36,-20]:stars(V(s*6.2,y,.03),6,1.21,.19)
    for j in range(8):
        x=s*(6.9+1.23*j)
        posy(V(x,12.41),U(1.13,1.9))
    bed(V(s*8.24,8.52),V(s*12.69,8.52),1.51)
    for j in range(4):
        posy(V(s*(6.81+j*1.11),29.12,4.5),1.38)
    p=V(s*13.1,11.23)
    tree(p,.48,'Linden');solid(p,1.01,5)
    stars(p-N*1.53,7)
    for x,y in [(8.8,-28.3),(9.8,-20),(13.7,9.3),(9.4,13.4)]:
        bloom(V(x*s,y),.96)
for p,q,w in [((-21,-10),(-21,-3),2),((-31,-20),(-25,-20),1.73),((20,-20),(12,-20),1.82),((31,-18),(35,-18),1.38),((-11,-31),(-18,-31),1.7),((36,-7),(36,2),1.92)]:
    bed(V(*p),V(*q),w)
for x,y,s in [(-20,-6,.62),(35,-.3,.54),(-32,-23,.62),(-23.3,12,.49),(20,13,.44)]:
    p=V(x,y);tree(p,s);solid(p,.84,4.9)
    for j in range(3):posy(p+D(j*2.08)*1.03,1.35)
for x,y in [(-19,-8),(-22,2),(-36,-12),(22,-19),(36,-8),(-21,-32)]:
    lamp(V(x,y),E if x<0 else -E,False,.87)
for s in [-1,1]:
    for j in range(7):
        p=V(s*(31+j),17.1,4.5)
        posy(p,1.51)
    for j in range(8):
        p=V(s*(11+j),-12.31,.04)
        if j<3:posy(p,1.28)
        else:stars(p,3,.75,.178)
# The moonwell valley
for s in [-1,1]:
    for x,y,h,r in [(45,3,2,4.51),(44,21,6,5.23),(37,44,10,5.1),(26,48,15,4.1),(15,49,21,3.8)]:
        group('Vista_banks')
        q=V(s*x,y)
        mound(q-Z*4,11.2,h+3.84,[shadeleaf,moss,fern,ivy])
        cyl(q-Z*3.5,r+2.2,h+3.46,slate,r+1.16,14)
        cyl(q+Z*(h-.43),r+1.26,.46,stone,r+1.43,14)
        for j in range(9):
            pt=q+Z*h+D(pi*(j+.5)/9+pi)*(r+1.04)
            vine(pt,6,1.24)
            posy(pt,.94)
        cottage('Hamlet',q+Z*h,r,r*1.07,V(-s*.61,-.792).normalized(),pick([0,1,2]),True)
    group('Vista_banks')
    for j in range(19):
        x=U(45,58);y=-24.5+j*4.9
        h=U(3,8)+max(0,y*.265)
        p=V(s*x,y,-3)
        mound(p,U(7.5,11),h,[rock,shade,slate,rock,steel])
        mound(p+Z*h*.64,6,h*.41,[moss,ivy,shadeleaf,fern])
        pine_tree(p+Z*(h*.89),U(6,15))
        if j%4==0:tree(p+Z*(h*.58),.87)
    for j in range(36):
        p=V(s*U(53,88),U(-63,86),-5)
        h=U(6,18)+max(0,p.y*.29)
        mound(p,U(9,18),h,[ink,slate,rock])
        pine_tree(p+Z*.91*h,U(9,21))
    for j in range(15):
        p=V(s*U(0,51),U(58,74),-6)
        mound(p,U(12,21),U(18,33),[ink,slate,rock])
        pine_tree(p+Z*19,U(9,24))
    for j in range(16):
        p=V(s*U(0,60),U(-82,-57),-7)
        mound(p,U(6,12),U(8,15),[slate,ink,fir])
        pine_tree(p+Z*5,U(8,15))
    for j in range(18):
        p=V(40*s,U(-21,32),-2)
        mound(p,2.4,U(2.4,4)+max(0,p.y*.16),[ivy,leaf,shadeleaf])
    for j in range(12):
        p=V(s*U(1,38),U(35.9,39.6),2)
        mound(p,2.43,U(3,5),[moss,leaf,shadeleaf])
    for j in range(15):
        p=V(s*U(29,48),U(-50,-37),-1)
        mound(p,U(1.8,5),U(.55,2.39),[slate,shade,rock])
for x,y in [(-40,-31),(39,-19),(-39.5,11.5),(39,10),(-35,39),(33,39),(-18,50),(20,47)]:
    tree(V(x,y,0 if y<15 else 3),U(.67,.97),'Willow')
# A secret passenger in the very bow.
group('Starwater')
duck=boat+N*3.23+Z*.53
cyl(duck,.31,.29,gold,.46,9);cyl(duck+Z*.29,.46,.31,butterscotch,.22,9)
a=duck-N*.22+Z*.45
cyl(a,.18,.27,gold,.311,9);cyl(a+Z*.27,.311,.28,butter,.116,9)
box(a-N*.32+Z*.15,.35,.36,.115,terra)
for s in [-1,1]:
    roundel(a+E*s*.18-N*.218+Z*.31,N,.056,.078,night,7)
    roundel(duck+E*s*.38+Z*.31,E,.219,.082,butter,8)
jewel(a+Z*.64,.168,flame)
for x,y,X,Y in [(-3,-29,0,14),(3,-20,23,4),(-15,-18,-16,-23),(-24.4,-23.1,-26,-33),(-33,-29,-30,-35),(-29,-14,-34,-16),(-27,-2,-17,6),(-24,4,-35,7),(-10,1,0,-2),(-13,-9,-14,-5),(-4,-10,0,-2),(5,-9,0,-2),(9,2,0,-2),(15,-6,20,1),(20,-15,24,-8),(28,-17,33,-29),(26,-31,33,-28),(31,-5,24,0),(18.47,9.21,18,3)]:
    st(V(x,y),V(X,Y))
for x,y,X,Y in [(-31,20,-28,32),(-19,18,-15,25),(-6,19,0,31),(0,26,0,32),(13,19,20,27),(29,21,34,32)]:
    st(V(x,y,4.5),V(X,Y,4.5))
for p,q in [((-7,-56,19),(1,9,5)),((2,-34,6.8),(1,8,6.32)),((6.4,-18,5.6),(3,-1,2.64)),((1.9,-6,4.35),(0,7,3.7)),((-.5,15,8.31),(0,32,9.7))]:
    record('shot',V(*p),V(*q))
# Lower branches frame the arrival. Use the same folded, ribbed leaves as the Elder above.
def leaves(p,r,count):
    vs=[];fs=[];uvs=[];normals=[]
    for j in range(count):
        a=j*2.39996;outward=D(a);side=D(a+pi/2)
        u=sqrt((j+.4)/count)
        base=p+outward*u*r+Z*r*(.4-u*u*.59+U(-.17,.23))
        v=(outward+side*U(-.83,.77)+Z*U(-1.32,.42)).normalized()
        side=Z.cross(v).normalized();up=v.cross(side)
        size=U(.3,.55)*r
        x=.5+(pick([1,2,2,3,3,3,4,5])+.5)/16
        for sign in (-1,1):
            wing=base+(v*.44+side*.31*sign-up*.083)*size
            facepts=[base,base+(v*.44+up*.085)*size,base+v*size-Z*.16*size,wing]
            k=len(vs);fs.append(tuple(range(k,k+4))[::sign])
            vs.extend(tuple(t) for t in facepts)
            uvs.extend([(x,.06),(x,.48),(x,.94),(x+sign*.024,.47)])
            normals.extend([tuple((up*.53+Z*.34+outward*.41+side*.238*sign).normalized())]*4)
    root_meshes.append((vs,fs,uvs,normals))
for s in [-1,1]:
    for rowid,(x,y,z) in enumerate([(31,27,24),(22,18,29),(11,27,30),(38,41,20)]):
        h=z+U(-1.1,2.1)+(4.7 if s<0 else 1.8)
        p=V(s*6,44,27.7+rowid)
        q=V(s*x,y,h)
        mid=p.lerp(q,.51)+Z*U(-1.7,.1)
        r=p.lerp(q,.76)+V(s*1.25,1.66,1)
        rootwood([p,mid,r,q],[2.46,1.72,.91,.095],9)
        for j in range(5):
            a=mid.lerp(r,j*.25)
            b=a+D(j*2.4)*U(2,5.94)+Z*U(2.2,4.38)
            rootwood([a,a.lerp(b,.53)-Z*.74,b],[.55,.33,.06],6)
            leaves(b,U(3.84,5.5),61)
        leaves(q,5.07,73)
    # A shallow planted balcony runs under the west cottage.
    if s<0:
        cyl(V(-13.35,36.98,9.43),3.51,2.38,stone,6.32,16)
        cyl(V(-13.35,36.98,11.81),6.32,.37,pearl,6.48,16)
    for t in range(9):
        if s>0:continue
        a=pi*(1.025+.117*t)
        p=V(-13.35,36.98,12.19)+D(a)*6.37
        posy(p,1.21)
        vine(p+D(a)*.11,9,1.18)
    # Woven leaves and wildflowers across the foot of the giant roots.
    for j in range(11):
        p=V(s*U(7,11.72),U(26.51,30.77),4.5)
        posy(p,U(1.11,1.99))
    for j in range(24):
        p=V(s*U(9,36),U(33.9,35),4.5)
        if p.x<-23 or p.x>29:continue
        posy(p,U(.9,1.61))
# A pearl moon to the east of the telescope and cold stars above the warm valley.
group('Gleam_Vista_sky')
disc=V(93,102,60)
axis=(V(0,-18,6)-disc).normalized()
roundel(disc,axis,6.17,.13,ivory,48)
side=Z.cross(axis).normalized()
up=axis.cross(side).normalized()
for j in range(15):
    p=disc+axis*(.12+.011*j) + (side*cos(j*2.4)+up*sin(j*2.4))*U(1.6,4.5)
    roundel(p,axis,U(.18,.92),.015,pearl,8)
# Insets in the market paving. Small stars show the three ways up to the tree.
group('Starlanes')
for x,y,z,r in [(0,-26,.028,2.48),(-27,-15,.038,1.98),(27,-15,.038,1.98),(-28,3.8,.042,1.93),(28,3.8,.042,1.93),(0,20,4.541,2.41)]:
    p=V(x,y,z)
    star(p,r)
    band(p,r*1.08,.08,copper,40)
    band(p,r*1.14,.06,pearl,40)
    for a in around(8):jewel(p+D(a)*r*.77,.138,ivory,D(a),D(a+pi/2),4)
for s in [-1,1]:
    for j in range(9):
        p=V(s*5.15,-36+j*2,.021)
        ribbon(p-N*.91,p+N*.91,.165,bronze)
        jewel(p+N,.142,ivory,E,N,4)
    for j in range(16):
        p=V(s*5.9,-37+j*1.164)
        posy(p,U(.45,.84),j%3==0)
    for j in range(28):
        p=V(s*37.34,U(-21,14))
        posy(p,U(.77,1.56),j%3==0)
    for j in range(9):
        p=V(s*(5.88+j*1.93),16.68,4.5)
        posy(p,U(.7,1.14))
    for j in range(15):
        p=V(s*U(7.46,14.61),U(7.95,13.78))
        posy(p,U(.68,1.33),j%2==0)
for x,y,z,reach in [(23,1.8,0,7.53),(-19.42,8.2,0,4.92),(-17.6,28.9,4.5,5.21)]:
    for j in range(9):
        p=V(x,y,z)+D(j*2.4)*U(reach,reach+.42)
        if p.y>y:posy(p,U(.78,1.39))
for x,y,r in [(23,1.8,6.64),(-19.42,8.2,4.3),(-17.6,28.9,4.5)]:
    for a in around(28):
        p=V(x,y,4.5 if y>20 else 0)+D(a)*(r*1.092+.18)
        if y>20 and sin(a)<-.46:continue
        if x>0 and sin(a)<-.3 and cos(a)<-.42:continue
        if x<0 and sin(a)<-.46 and cos(a)>.12:continue
        posy(p,U(.71,1.26),True)
# Water-lilies and broken wakes where the hull meets the water.
group('Starwater')
for j in range(3):
    for k in range(24):
        if (j+k)%5==0:continue
        def wake(t):return boat+V((1.45+j*.39)*cos(t),(3.66+j*.71)*sin(t),.037)
        ribbon(wake(k*tau/24),wake((k+.92)*tau/24),.076,spray if j==0 else aqua)
for x,y in [(13,-24),(13,-36),(19,-24),(36,-23),(7,-40),(-29,-40)]:
    for j in range(12):
        p=V(x,y,-.566)+D(j*2.4)*sqrt(j/12)*1.69
        cyl(p,.32,.032,leaf,n=8)
        if j%3==0:
            for a in around(6):
                tube(p+Z*.04,p+D(a)*.316+Z*.21,.119,.021,rose if j%2 else snow,4)
            cyl(p+Z*.128,.097,.079,ivory,n=5)
# The roots flow out around roofs and split into fingers at ground level.
def curl(points,radii):
    pts=[V(*a) for a in points]
    smooth=[];width=[]
    for i in range(len(pts)-1):
        a,b,c,d=pts[max(0,i-1)],pts[i],pts[i+1],pts[min(len(pts)-1,i+2)]
        for t in (0,.333,.667):
            smooth.append(b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*b-3*c+d-a))))
            width.append(radii[i]*(1-t)+radii[i+1]*t)
    rootwood(smooth+[pts[-1]],width+[radii[-1]],10)

curl([(-4,41,20),(-8,34,14),(-12,33,12.7),(-16,34.2,12.9),(-21,32.8,11.9),(-22.64,30,8.75),(-22.98,28.5,5.75),(-22.5,26.4,4.14)],[3.3,2.4,1.58,1.48,1.49,1.25,.78,.24])
curl([(-5,39,24),(-7,33,16.4),(-9.45,30.1,12),(-8.1,29,8),(-9,27.54,6.17),(-11.25,26.6,4.21)],[3.54,2.33,1.74,1.12,.87,.17])
curl([(4,40,22),(8,34.74,16),(10.7,30,11.58),(14,30,9.17),(15.46,30.33,6.78),(14.6,28.32,5.42),(12.69,27.7,4.18)],[3.2,2.7,2.42,1.86,1.26,.84,.18])
curl([(7,33,14.4),(7.23,31,9.2),(8.3,28,6.45),(10.91,26.92,5.16),(11.87,26.81,4.32)],[2.25,1.43,.97,.54,.19])
for s in [-1,1]:
    curl([(s*4,48,32),(s*16,43.85,21.32),(s*24,41,16.2),(s*33,39.6,14.3),(s*41,35.6,10.03),(s*42,29,5.14),(s*40,24,1)],[5.49,4.5,3.55,3.36,2.93,2.41,.4])
    curl([(s*38,36,13),(s*43.3,31.8,10),(s*48,26,9.9),(s*50,17,9.56),(s*46.1,13.4,7.89),(s*41,10,5.12),(s*40,6.41,1.53)],[3.1,2.64,2.15,2.19,2.36,1.71,.41])
    curl([(s*46,14,7.81),(s*51,6,6.51),(s*50,-4,4.98),(s*44,-8,3.14),(s*41,-14,2.8),(s*42,-21,1.59),(s*40,-25,-2.14)],[2.51,2.22,2.47,2.19,1.89,1.14,.28])
    curl([(s*46,-7.2,3.72),(s*41,-5.7,2.64),(s*39.68,-2.12,1.84),(s*40,1.4,-1)],[1.68,1.39,1.23,.29])
    # Small branches dip between larger limbs and carry clusters low enough for the walk-in.
    for j in range(3):
        q=V(s*(19+j*6.2),24.7+j*2.6,[25.87,22.94,21.23][j]+(1.68 if s>0 else 0))
        mid=q+V(-s*4.74,4.12,-.54)
        rootwood([V(s*6,42,27),mid+V(-s*4,4,1.31),mid,q],[1.37,1.04,.56,.07],8)
        leaves(q,3.74,54)
        leaves(mid+Z*1.04,3.31,46)
# The root by Wildthyme stays wholly within the planted strip beside the terrace.
curl([(-14.18,15.77,3.82),(-15.53,13,3.2),(-14.78,10.96,2.7),(-12.31,10.12,1.7),(-11.23,8.76,.86),(-9.12,8.35,.24)],[1.18,1.03,1.19,1.06,.68,.12])
block(V(-14.77,14.42),V(-14.19,10.45),2.27,3.4)
block(V(-14.14,10.46),V(-11.52,9.77),1.81,2.8)
curl([(15.6,15.65,4.13),(15.56,13.4,3.23),(16.87,11.71,2.49),(19.7,11.73,1.3),(21.83,10.84,.4),(22.46,9.18,-.21)],[1.27,1.32,1.21,.96,.53,.17])
block(V(15.56,14.77),V(16.42,11.85),2.29,3.55)
block(V(16.42,11.85),V(22.27,11.38),1.77,2.11)
block(V(22.1,11.46),V(22.44,9.45),1.06,1.1)
block(V(-22.54,32,4.5),V(-22.56,27.21,4.5),1.54,5)
block(V(15.33,31,4.5),V(14.55,28.32,4.5),2.39,4.8)
block(V(14.3,28.57,4.5),V(11.98,27.55,4.5),1.17,3.17)
# Plant only the visible side of the hills. Project onto the real geometry so nothing hangs in space.
from mathutils.bvhtree import BVHTree
def surface_of(name):
    verts=[];polys=[]
    for vs,fs,cs in groups[name]:
        k=len(verts);verts.extend(vs);polys.extend([tuple(i+k for i in f) for f in fs])
    return BVHTree.FromPolygons(verts,polys)
banks=surface_of('Vista_banks')
def thicket(p,r,j):
    # A low crown with a ragged edge, folded leaves, blossom sprays and trailing ivy.
    a=U(0,tau)
    base=p-Z*r*.28
    colors=pick([[fir,shadeleaf,ivy,leaf],[shadeleaf,ivy,fern,grass],[deep,lagoon,leaf,sage],[ivy,leaf,grass,sage]])
    axis=D(a)
    for i in [-1,0,1]:
        q=base+axis*i*.64*r
        w=r*(.83 if i!=0 else 1.06)
        rim=[q+D(b+a)*w*U(.63,.91)+Z*w*U(.21,.42) for b in around(7)]
        c=q+Z*w*U(.67,.96)
        for k,v in enumerate(rim):
            face(colors[0],v,rim[k-1],q-Z*.28*w)
            face(colors[1+k%2],rim[k-1],v,c)
    for k in range(13):
        d=D(j+k*2.4)
        v=base+axis*U(-.84,.84)*r+d*r*.31+Z*r*U(.23,.59)
        s=Z.cross(d)*r*U(.13,.25)
        tip=v+d*r*U(.46,.79)+Z*r*U(-.47,.56)
        mid=(v+tip)*.5+Z*r*.16
        face(colors[2],v,mid-s,tip)
        face(colors[3],v,tip,mid+s)
    for k in range(3):
        q=base+D(a+2.39*k)*r*.61+Z*r*.47
        for t in range(4+k):
            v=q-Z*r*.198*t+axis*sin(2*t)*r*.14
            side=axis*r*(.21-.026*t)
            b=v-Z*.41*r+D(a+2.39*k)*r*.24
            face(colors[1],v-side,b,v+Z*.13*r)
            face(colors[2],v+Z*.13*r,b,v+side)
    if j%3!=0:
        flower=pick([lilac,rose,snow,snow,ivory])
        for k in range(6):
            d=D(k*2.4)
            b=base+axis*r*.59*sin(k)+d*r*.44+Z*r*U(.58,.78)
            w=r*U(.126,.219)
            for t in around(5):
                face(flower,b,b+D(t-.61)*w+Z*w*.38,b+D(t)*w*1.42,b+D(t+.61)*w+Z*w*.42)
            face(gold,b-E*.42*w+Z*.134*w,b-N*.42*w+Z*.134*w,b+E*.42*w+Z*.134*w,b+N*.42*w+Z*.134*w)
group('Vista_banks')
for s in [-1,1]:
    for j in range(69):
        y=U(-38,38)
        p=V(s*35,y,U(.71,8.9)+max(0,y*.265))
        v,n,idx,d=banks.ray_cast(p,E*s,23)
        if v is not None and abs(v.x)>39.54 and all((v-V(x*s,b,v.z)).length>r for x,b,r in [(45,3,6.12),(44,21,6.69),(37,44,6.4)]):
            thicket(v,U(.91,2.19),j)
    for j in range(21):
        p=V(s*U(11,35),34.8,U(6,15))
        v,n,idx,d=banks.ray_cast(p,N,24)
        if v is not None and all((v-V(x*s,b,v.z)).length>6.2 for x,b in [(37,44),(26,48),(15,49)]):thicket(v,U(1.33,2.39),j)
    for j in range(13):
        p=V(s*U(33,50),U(-46,-36.7),13)
        v,n,idx,d=banks.ray_cast(p,-Z,13.28)
        if v is not None and abs(v.x)>37:thicket(v,U(.7,1.22),j)
    for j in range(7):
        p=V(s*U(53,66),U(-22,38),48)
        v,n,idx,d=banks.ray_cast(p,-Z,45)
        if v is not None:thicket(v,U(2,3.34),j)
# Trail of wishes. The brighter stars stand on their sides in the heaps against the curb.
group('Gleam_Starlanes')
def trail(p,q,count,width):
    direction=(q-p).normalized()
    side=Z.cross(direction)
    for j in range(count):
        v=p.lerp(q,U(0,1))+side*U(-width,width)
        a=U(0,tau)
        r=U(.073,.227)
        jewel(v+Z*r*.27,r,pick([amber,flame,flame,flame,ice]),D(a),D(a+pi/2))
def heap(p,r=1):
    for j in range(17):
        a=j*2.399
        t=sqrt(j/17)
        v=p+D(a)*(r*t)+Z*((1-t)*.41+.082)
        u=(Z*U(.34,1)+D(a)).normalized()
        jewel(v,U(.15,.303),pick([amber,flame,flame,ice]),u,D(a+pi/2))
for s in [-1,1]:
    for p,q,n in [((5.64,-36),(5.63,-19),23),((6.4,-18.48),(24.4,-18.46),15),((6,6.32),(16,6.51),14),((9.4,-11.52),(19.42,-11.7),13),((7,16.97),(26.81,16.98),19),((7.35,23.41),(13.74,23.35),12),((32.16,-21),(32.11,.81),21)]:
        h=4.555 if p[1]>=16 else .092
        trail(V(s*p[0],p[1],h),V(s*q[0],q[1],h),n,.59)
    for x,y,z in [(6.33,-31.79,0),(7.31,-23.68,0),(10.43,-11.44,.07),(7.78,7.71,.071),(6.44,24.6,4.5),(24.71,16.93,4.5),(31.48,-18,.03)]:
        heap(V(x*s,y,z),U(.62,1.17))
trail(V(-12.83,-7.87,.096),V(-14.47,-5.81,.11),13,.79)
trail(V(-22.41,23.48,4.56),V(-15,23.44,4.56),32,.47)
heap(V(-12.66,23.42,4.53),.97)
for j in range(24):
    a=U(.22,pi-.22)
    v=well+D(a)*U(4.49,5.43)+Z*.13
    jewel(v,U(.08,.174),flame if j%3 else ice,D(a),D(a+pi/2))
# Broken reflections, fixed to the surface, just two material batches with the other water geometry.
group('Starwater')
def glint(p,w,d,c):
    face(c,p-E*w,p-E*w*.52-N*d,p+E*w*.86-N*d*.48,p+E*w,p+E*w*.43+N*d,p-E*w*.88+N*d*.76)
def shimmer(p,r,moonlight):
    for j in range(10):
        q=p+V(U(-.43,.43),U(-.81,.81),U(.001,.012))*r
        broad=U(.268,.58)*r
        glint(q,broad,U(.061,.155)*r,pick([aqua,lagoon,sapphire]) if moonlight else pick([aqua,teal,lagoon]))
        if j%3==0:
            glint(q+Z*.014,broad*.74,U(.029,.069)*r,pick([ice,spray,spray,azure]) if moonlight else pick([flame,amber,butterscotch]))
for x,y in [(22,-23),(22,-33.5),(30,-34),(30,-22.77)]:
    s=1 if x>25 else -1
    for j in range(5):
        t=j/5
        shimmer(V(x+s*U(.54,1.04+t*1.48),y-t*3.48,-.58+t*.036),U(.72,1.27),False)
for j in range(32):
    t=(j+.3)/32
    v=V(16.68+sin(11*t)*1.12+U(-1.3,1.3)*(1.02+t),-22.66-31.6*t,-.578+t*.039)
    shimmer(v,U(.64,1.6),True)
for j in range(72):
    v=V(U(-35,11),U(-46,-38.06),-.53+j*.00027)
    glint(v,U(.17,.68),U(.032,.104),pick([spray,aqua,azure,water]))
# A few strands drifting down the banks toward the boat.
for x,y,z in [(40,-20,1.83),(41,-15,3.98),(-41,-15,3.92),(-40,-20,2.1),(43,-9,4.7),(-43,-9,4.7)]:
    thicket(V(x,y,z),1.69,5)
for s in [-1,1]:
    for j in range(22):
        p=V(s*U(11,50),U(-74,-61),54)
        v,n,idx,d=banks.ray_cast(p,-Z,54)
        if v is not None:
            thicket(v,U(1.7,3.4),j)
            if j%3==1:pine_tree(v-Z*.41,U(4.6,9.3))
    # Rootlets on the retaining bank connect the square to the main tree.
    for j in range(5):
        v=V(s*(14.9+j*.63),13.11,.48)
        posy(v,U(1.05,1.41))
# The cottages leave a furnished stone base when the camera fades an obstructing roof.
group('Lanes')
for center,r in [(inn,6.64),(hut,4.5),(V(-19.42,8.2),4.3)]:
    cyl(center-Z*.084,r,.25,shade,r,16)
    cyl(center+Z*.166,r*.97,.071,oak,n=16)
    cyl(center+Z*.24,r*.68,.03,wine,n=16)
    band(center+Z*.275,r*.61,.081,butter,16)
    star(center+Z*.28,r*.52)
    for s in [-1,1]:
        a=center+N*r*.54+E*s*r*.57+Z*.24
        box(a,1.08,1.32,.81,chestnut)
        box(a+Z*.79,1.16,1.4,.15,honey)
        jar(a+Z*.94,.81)
        b=center-E*r*.64+N*s*r*.22+Z*.24
        cyl(b,.43,.66,oak,.36,7);cyl(b+Z*.66,.5,.13,honey,n=8)
table=inn+Z*.31
cyl(table,.5,.89,oak,.36,9)
cyl(table+Z*.88,1.54,.18,honey,n=14)
lantern(table+Z*1.065,.81)
for a in around(4):
    p=table+D(a)*1.06+Z*1.06
    cyl(p,.181,.22,pearl,.336,8)
    cyl(p+Z*.22,.31,.016,apricot,n=8)
    cyl(p+D(a+pi/2)*.49,.129,.31,teal,n=8)
export()

