# Blender --background --factory-startup --python silverwood.py -- <project>
# Bent saplings and great silverwood. Hand built branches, continuous bark UVs and folded sprays.
import bpy, sys, pathlib, random, struct, zlib
from math import sin, cos, pi, tau, sqrt
from mathutils import Vector
out=pathlib.Path(sys.argv[-1])/'Assets/World/Tower/Astra/Own'
out.mkdir(parents=True,exist_ok=True)
V=lambda x,y,h=0: Vector((x,y,h))
Z=V(0,0,1)
def D(a): return V(cos(a),sin(a))
def atlas():
    # Wavy silver grain and deeper splits on one side. Five two-tone leaf ramps on the other.
    def chunk(t,v): return struct.pack('>I',len(v))+t+v+struct.pack('>I',zlib.crc32(t+v))
    data=bytearray()
    for j in range(256):
        data.append(0)
        t=j*tau/256
        for i in range(256):
            x=i/256*tau
            q=x+.054*sin(t*2+2*x)+.031*sin(t+6*x)+.013*sin(4*t+9*x)
            v=146+14*sin(9*q)+7*sin(21*q+sin(t))+5*sin(46*q)+2*sin(84*q)
            v+=15*max(0,sin(12*q+.3))**6-37*max(0,sin(12*q))**18
            v-=18*max(0,sin(28*q+sin(t*3)))**9
            data.extend([int(v),int(v+1),int(v+18)])
        for k,rgb in enumerate([(82,104,144),(114,143,179),(146,171,210),(175,201,232),(211,229,249),(238,246,255),(98,136,155),(155,198,214)]):
            for i in range(32):
                l=1-.31*(j/256)**1.5-.06*abs(i-16)/16+.08*(abs(i-16)<2)
                data.extend([min(255,int(c*l)) for c in rgb])
    (out/'Heartwood.png').write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',512,256,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(data))+chunk(b'IEND',b''))
def branch(path,radii,m,repeats=1):
    ring=[]
    for j,(p,r) in enumerate(zip(path,radii)):
        tangent=(path[min(len(path)-1,j+1)]-path[max(0,j-1)]).normalized()
        if j==0: u=tangent.orthogonal().normalized()
        u=(u-tangent*tangent.dot(u)).normalized()
        v=tangent.cross(u)
        line=[]
        for i in range(m):
            a=i*tau/m+.092*j
            radial=u*cos(a)+v*sin(a)
            normal=(radial+tangent*.08).normalized()
            point=p+radial*r*(1+.095*sin(a*5+j*.35)+.055*cos(a*3-j*.2))
            line.append((point,normal))
        if ring:
            for i in range(m):
                x=.012+.476*i/m; y=.012+.476*(i+1)/m
                b=repeats*(j-1)/(len(path)-1); t=repeats*j/(len(path)-1)
                quad([ring[i],ring[(i+1)%m],line[(i+1)%m],line[i]],[(x,b),(y,b),(y,t),(x,t)])
        ring=line
def quad(pts,uv):
    k=len(vs); vs.extend([p[:] for p,n in pts]); ns.extend([n[:] for p,n in pts])
    fs.append(tuple(range(k,k+len(pts))))
    uvs.extend(uv)
def spray(p,w,number,s,shade):
    for j in range(number):
        a=j*2.39996+U(-.24,.24)
        radial=D(a);side=D(a+pi/2)
        r=sqrt((j+.4)/number)
        at=p+radial*r*w+Z*(.42-r*r*.5+U(-.18,.18))*w
        along=(radial+side*U(-.72,.72)+Z*(U(-.56,.66)-r*.46)).normalized()
        side=Z.cross(along).normalized()
        up=along.cross(side).normalized()
        normal=(up*.47+Z*.38+radial*.37).normalized()
        span=s*U(.76,1.3)
        mid=at+along*span*.44
        tip=at+along*span-Z*.12*span
        rib=mid+up*.085*span
        c=max(0,min(5,round(shade+U(-1.25,1.25)-r*r*1.6)))
        x=.5+(c+.5)/16
        for sign in (-1,1):
            wing=mid+side*sign*.31*span-up*.076*span
            n=(normal+side*.27*sign).normalized()
            pts=[(at,n),(rib,n),(tip,n),(wing,n)]
            uv=[(x,.06),(x,.48),(x,.94),(x+sign*.024,.47)]
            quad(pts[::sign],uv[::sign])
def model(name,seed,big,lod):
    global vs,ns,fs,uvs,U
    vs=[];ns=[];fs=[];uvs=[]
    U=random.Random(seed).uniform
    rng=random.Random(seed*3).uniform
    if big:
        path=[V(.95*sin(h*.11),1.3*sin(h*.086),h) for h in [-76,-39,-16,-6,0,5,11,18,24,29,34]]
        branch(path,[14,12,11,11.4,11.5,10,8.75,7.8,7.2,6.9,5],18 if lod else 32,4)
        for i in range(11):
            a=i*tau/11
            branch([D(a+t)*r+Z*h for t,r,h in [(0,13,-13),(.02,11.6,-2),(.14,10.6,4),(.38,8.85,9),(.68,7.35,15),(1,6.6,22),(1.2,5,28)]],[2.65,2.4,2.1,1.84,1.61,1.18,.24],6 if lod else 10,2)
        fork=path[-2];n=11;spread=32;rise=23;girth=3.1
    else:
        fork=V(rng(-.55,.55),rng(-.5,.5),3.2)
        branch([V(0,0,-.55),V(0,0,.2),fork*.44+D(seed)*.35,fork*.72+D(seed)*.18,fork,fork+Z*1.6],[.81,.59,.48,.41,.32,.11],7 if lod else 10)
        n=6;spread=3.45;rise=3.3;girth=.29
    for i in range(n):
        a=i*2.39996+rng(-.16,.16)
        reach=spread*(.17 if i==n-1 else rng(.65,1.03))
        top=rise*(1.59 if i==n-1 else rng(.58,1.27))
        start=fork-Z*rng(0,.29)*rise
        limb=[start+D(a+t)*reach*v+Z*top*h for v,h,t in [(0,0,0),(.18,.22,.21),(.49,.39,.11),(.73,.65,-.08),(.93,.73,0),(1,1,0)]]
        branch(limb,[girth*f for f in [1.35,1,.76,.53,.27,.09]],5 if lod else 8)
        for k in range(4 if big else 3):
            c=limb[-1] if k==0 else limb[k+1]+D(a+(-1)**k*1.12)*spread*rng(.22,.38)+Z*rise*rng(.15,.43)
            if k>0: branch([limb[k+1],limb[k+1].lerp(c,.53)-Z*.08*rise,c],[.46*girth,.26*girth,.06*girth],4 if lod else 5)
            spray(c,spread*(.32 if k==0 else .24),(29 if lod else 76) if big else (14 if lod else 32),spread*(.117 if big else .22)*(1.55 if lod else 1),4.6 if k==0 else 3.6)
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs)
    layer=me.uv_layers.new(name='WoodAndLeaves')
    for loop in me.loops: layer.data[loop.index].uv=uvs[loop.vertex_index]
    me.polygons.foreach_set('use_smooth',[True]*len(fs))
    me.normals_split_custom_set(ns)
    obj=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(obj)
    print(name,len(fs)*2)
    return obj
atlas()
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
for name,seed,big in [('Elder',7,True),('Willow',3,False),('Linden',19,False),('Aspen',11,False)]:
    objs=[model(name+'_LOD'+str(l),seed,big,l) for l in (0,1)]
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objs: obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,mesh_smooth_type='OFF',add_leaf_bones=False,bake_anim=False,object_types={'MESH'})