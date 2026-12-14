# rts/docs/art/models/earth_fire_v2/Source/build.py: Blender 4.3 generator of the 31 Earth and Fire models, as delivered with revision 2 (third-party art source, kept unedited below this line; exempt from the per-variable documentation standard).
"""RTSGame: Earth and Fire. Run with Blender 4.3 in background mode. Z up, -Y forward."""
import bpy, math, mathutils, os, sys, random, csv, struct,zlib
from mathutils import Vector as V,Quaternion as Q
from math import pi,cos,sin,tau
from pathlib import Path
out=Path(__file__).resolve().parent.parent
fb=out/'Assets/Resources/Models'
gl=out/'Exchange'
for p in (fb,gl,out/'Previews'):p.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
# One padded UV swatch per color. Slight hue shifts give the facets their planes.
pal='fff3cf f1d59f d2aa72 a77a54 112757 14397d 2052bd 3377ed 64bcff ff9d06 ffca39 fff5a4 523e39 362c3e 6b82a1 221e29 211c2b 342f43 484059 645575 161321 571d2b 8b2630 bd3226 ea4214 ff7317 ffac22 ffe063 fff6bc c17136 f0a54b 907288'.split()
W,M,S,H,N,D,B,L,C,G,A,Y,J,K,VV,I=range(16)
O,U,R,T,X,F,E,Z,RED,OR,AM,FL,HOT,CU,BR,ASH=range(16,32)
def png(path):
    def chunk(k,s):return struct.pack('>I',len(s))+k+s+struct.pack('>I',zlib.crc32(k+s))
    pix=b''.join((bytes([0])+b''.join(bytes.fromhex(c)*32 for c in pal[i*8:i*8+8]))*32 for i in range(3,-1,-1))
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',256,128,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(pix))+chunk(b'IEND',b''))
png(out/'Source/Strata.png')
im=bpy.data.images.load(str(out/'Source/Strata.png'))
def material(name):
    m=bpy.data.materials.new(name);m.use_nodes=True
    nd=m.node_tree.nodes;p=nd.get('Principled BSDF')
    p.inputs['Roughness'].default_value=1
    p.inputs['Specular IOR Level'].default_value=.05
    tx=nd.new('ShaderNodeTexImage');tx.image=im;tx.location=(-400,350)
    m.node_tree.links.new(tx.outputs[0],p.inputs['Base Color'])
    return m
objects={};rows=[]
def begin(id):
    global vs,fs,cs,name,rng
    vs=[];fs=[];cs=[];name=id;rng=random.Random(id)
def face(ids,c):
    fs.append(ids);cs.append(c)
def tip(a,b,t):
    return V(a).lerp(V(b),t)
def unit(a,b):return (V(b)-V(a)).normalized()
def loft(a,b,r,profile,n=6,phase=0,aspect=1,drift=0):
    # Stations (axial position, radius multiplier, color of band ending here)
    a,b=V(a),V(b);axis=unit(a,b)
    x=V((1,0,0)) if abs(axis.x)<.94 else V((0,1,0))
    v=axis.cross(x).normalized();u=v.cross(axis)
    start=len(vs)
    for j,(t,f,c) in enumerate(profile):
        ctr=a.lerp(b,t)+u*(drift*t*t)
        k=len(vs)
        for i in range(n):
            ang=phase+i*tau/n
            vs.append(ctr+(u*cos(ang)+v*(sin(ang)*aspect))*(r*f))
        if not j:face(list(reversed(range(k,k+n))),c)
        else:
            for i in range(n):
                p=k+i;q=k+(i+1)%n
                face([p-n,q-n,q,p],c if type(c)==int else c[i%len(c)])
    face(list(range(k,k+n)),c if type(c)==int else c[0])
def rod(a,b,r,c,n=6,t=1,p=0,asp=1,edge=.095):
    loft(a,b,r,[(0,.86,c),(edge,1,c),(1-edge,t,c),(1,t*.86,c)],n,p,asp)
def col(x,y,z,h,r,c,n=6,t=1,p=0,asp=1):
    rod((x,y,z),(x,y,z+h),r,c,n,t,p,asp)
def rock(x,y,z,r,c,n=6,asp=1,h=1):
    loft((x,y,z-r*h),(x,y,z+r*h),r,[(0,.44,c),(.28,.93,c),(.62,1,c),(.87,.74,c),(1,.39,c)],n,0,asp)
def plate(a,b,r,c,n=6,p=0,asp=1):
    rod(a,b,r,c,n,1,p,asp,.16)
def ring(ctr,axis,r,w,c,n=24):
    axis=V(axis).normalized();ctr=V(ctr)
    u=axis.orthogonal().normalized();v=axis.cross(u)
    start=len(vs)
    for i in range(n):
        d=u*cos(tau*i/n)+v*sin(tau*i/n)
        for j in range(4):
            ang=pi/4+j*pi/2
            vs.append(ctr+d*(r+w*cos(ang))+axis*(w*sin(ang)))
    for i in range(n):
        for j in range(4):
            k=start+4*i;l=start+4*((i+1)%n);s=(j+1)%4
            face([k+j,l+j,l+s,k+s],c)
def gem(a,b,r,fire=False,n=6):
    c=(Z,RED,OR,OR,AM,RED) if fire else (D,B,L,B,D,B)
    d=(OR,AM,FL,AM,OR,RED) if fire else (L,C,L,B,B,L)
    loft(a,b,r,[(0,.52,c[0]),(.17,1,c),(.72,.84,c),(1,.022,d)],n,0,1,r*.32 if fire else 0)
def med(x,y,z,r,fire=False,asp=1):
    for j,(f,c) in enumerate(zip((1,.8,.63,.49),(X,CU,RED,FL) if fire else (M,D,G,A))):
        plate((x,y-r*.12*j,z),(x,y-r*.12*(j+1),z),r*f,c,4 if fire else 6,0,asp)
def hexarm(a,b,r,fire=False):
    c,d,e,h=(U,R,RED,O) if fire else (M,W,B,S)
    loft(a,b,r,[(0,.65,h),(.13,.9,h),(.25,1,c),(.66,1.05,c),(.7,1.075,d),(.82,1.075,e),(.87,1,c),(1,.76,c)],6,pi/6)
def stack(x,y,z,r,h,fire=False):
    colors=[U,R,E,OR,X] if fire else [S,M,W,B,D]
    a,b,c,d,e=colors
    loft((x,y,z),(x,y,z+h),r,[(0,.92,a),(.08,1,a),(.17,.94,b),(.76,.8,b),(.8,.9,c),(.91,.9,d),(.96,.91,e),(1,.76,b)],6)
def hand(x,y,z,r,fire=False):
    c,d,e=(R,O,OR) if fire else (M,D,G)
    rock(x,y,z,r,c,6,.83,.84)
    for i in [-1,0,1]:
        a=(x+i*r*.54,y-r*.44,z+r*.22);b=(a[0],y-r*.84,z-r*.52)
        rod(a,b,r*.37,c,5);rod(b,(a[0],y-r*.45,z-r*.8),r*.31,d,5)
    rod((x-math.copysign(.85*r,x),y,z+.1*r),(x-math.copysign(.86*r,x),y-r*.94,z),r*.37,c)
def coil(a,b,r,fire=False):
    # faceted fantasy emitter
    c,d,e,f,g=(R,X,CU,OR,HOT) if fire else (M,D,B,G,Y)
    loft(a,b,r,[(0,.78,d),(.12,1.15,c),(.26,1.15,c),(.3,1,d),(.37,.98,f),(.43,1,d),(.72,.93,c),(.78,1.08,e),(.91,1.08,e),(.96,1,f),(1,.88,c)],6,0)
    rod(b,V(b)+unit(a,b)*(.018*r),r*.71,d,6)
    rod(V(b)+unit(a,b)*(.02*r),V(b)+unit(a,b)*(.04*r),r*.43,f if fire else N,6)
def foot(x,y,z,r,fire=False):
    c,b,d,e=(U,E,OR,R) if fire else (M,B,G,W)
    col(x,y,z,.77*r,.91*r,c,7,.77,0,1.08)
    for i in [-1,0,1]:
        a=(x+i*r*.56,y-r*(.86-.22*abs(i)),z)
        rod(a,(a[0],a[1]+.12*r,z+r*(.53-.09*abs(i))),r*.415,b if i==0 else e,5,.76,pi/2,1.38)
    rod((x,y-.46*r,z+r*.45),(x,y-.64*r,z+r*.95),r*.47,b)
def leg(hip,knee,ankle,r,fire=False):
    c,d,e=(O,OR,R) if fire else (N,G,M)
    for pt in (hip,knee,ankle):rock(*pt,r*.8,c)
    hexarm(hip,knee,r*.93,fire);hexarm(ankle,knee,r*1.04,fire)
    x,y,z=knee;plate((x,y-.4*r,z),(x,y-r,z),r*.71,d,6)
    a=V(ankle)+V((0,-r*.86,0));b=V(knee)+V((0,-r*.88,0))
    rod(a,a.lerp(b,.72),r*.44,E if fire else B,5,1.3)
    foot(*ankle[:2],0,r*1.09,fire)
def head(x,y,z,r,fire=False,horn=False):
    c,d,e,h=(R,X,HOT,E) if fire else (M,N,Y,B)
    rock(x,y,z,r,c,6,.94,1.13)
    loft((x,y-r*.58,z),(x,y-r*1.045,z),r,[(0,.94,c),(.58,.84,h),(1,.69,d)],6,pi/2,1.05)
    for s in [-1,1]:
        rod((x+s*r*.08,y-r*1.062,z+r*.04),(x+s*r*.56,y-r*1.056,z+r*.20),r*.102,e,5,.82)
        rod((x+s*r*.69,y-r*.61,z+r*.02),(x+s*r*.55,y-.83*r,z-.79*r),r*.25,c)
        if horn:
            a=(x+s*.72*r,y,z+.36*r);b=(x+s*1.33*r,y+.1*r,z+r*1.35)
            rod(a,b,r*.38,h,6,.48)
            rod(b,(b[0]+s*.03*r,y-.08*r,z+r*1.91),r*.19,BR if fire else G,5,.08)
    rod((x,y-.83*r,z-.29*r),(x,y-.9*r,z-.83*r),r*.38,h,5,.62)
    if not fire:gem((x,y-.63*r,z+r*.46),(x,y-.48*r,z+1.84*r),r*.285)
    else:rod((x,y-.83*r,z+.28*r),(x,y+.25*r,z+1.25*r),r*.28,E,5,.76)
def shoulder(x,y,z,r,fire=False,hero=False):
    if not fire:
        loft((x,y,z-.5*r),(x,y,z+.64*r),r,[(0,.71,S),(.18,.99,M),(.3,1.12,D),(.49,1.14,B),(.56,1.1,G),(.65,1,M),(.94,.8,M),(1,.65,W)],6,0,.94)
        col(x,y,z+.63*r,.13*r,.52*r,B)
        for i in range(6):
            a=i*pi/3
            col(x+.56*r*cos(a),y+.56*r*sin(a),z+r*.42,r*(.44 if i%2 else .32),.31*r,W)
        if hero:gem((x,y,z+.56*r),(x,y,z+1.6*r),r*.26)
    else:
        rock(x,y,z,r,U,5,.96,.81)
        side=1 if x>0 else -1
        for i in [-1,0,1]:
            a=(x-side*r*.45,y+i*r*.43,z+r*.17)
            b=(x+side*r*(.85-.22*abs(i)),y+i*r*.53,z+r*(.77+.32*i))
            loft(a,b,r,[(0,.39,O),(.23,.5,E),(.34,.53,OR),(.4,.56,R),(.8,.42,U),(1,.09,R)],5)
        med(x,y-r*.7,z,.42*r,True)
def chest(z,w,fire=False):
    c,d,e,f=(U,R,OR,E) if fire else (M,W,G,B)
    loft((0,0,z-w*.88),(0,0,z+w*.57),w,[(0,.42,f),(.22,.65,c),(.35,.67,f),(.43,.67,e),(.63,.99,c),(.84,1.06,c),(1,.78,d)],6,0,.69)
    for s in [-1,1]:
        rod((0,-.48*w,z-.08*w),(s*.84*w,-.25*w,z+.39*w),.32*w,f,6,.89)
        rod((s*.32*w,-.49*w,z-.1*w),(s*.7*w,-.49*w,z+.15*w),.25*w,c)
    med(0,-w*.62,z,w*.48,fire)
def body(w,z,fire=False,stance=1):
    rock(0,0,z,w*.58,O if fire else D,6,.92,.59)
    for s in [-1,1]:
        leg((s*.32*w,0,z),(s*w*.68*stance,-.21*w,z*.64),(s*w*.8*stance,.17*w*s,w*.24),.43*w,fire)
    chest(z+.78*w,w,fire)
    head(0,-.22*w,z+1.5*w,w*.37,fire,fire)
def normalarm(sh,el,wr,r,fire=False):
    rock(*el,r*.86,OR if fire else G)
    hexarm(sh,el,r*.85,fire);hexarm(el,wr,r,fire)
    hand(*wr,r*.84,fire)
def finish():
    lo=V(tuple(min(v[k] for v in vs) for k in range(3)));hi=V(tuple(max(v[k] for v in vs) for k in range(3)))
    origin=(hi+lo)*.5;origin.z=lo.z;scale=1/max((hi-lo)[:2])
    me=bpy.data.meshes.new(name);me.from_pydata([(v-origin)*scale for v in vs],[],fs)
    assert not me.validate(),name
    me.update()
    uv=me.uv_layers.new(name='Palette')
    for f,c in zip(me.polygons,cs):
        for j,idx in enumerate(f.loop_indices):
            a=j*tau/len(f.loop_indices)
            uv.data[idx].uv=((c%8+.5+.16*cos(a))/8,(c//8+.5+.16*sin(a))/4)
    me.materials.append(material(name+'_matte'))
    obj=bpy.data.objects.new(name,me);scene.collection.objects.link(obj);objects[name]=obj
    me.calc_loop_triangles()
    rows.append([name,len(me.vertices),len(me.loop_triangles),*[round(v*scale,5) for v in hi-lo]])
    print('Model',rows[-1],flush=True)
# EARTH
def earthunits():
    begin('earth.quarrier')
    rock(0,0,1.16,.65,M,6,1,.68)
    col(0,0,.77,.31,.54,B,6,1.39)
    col(0,0,1.12,.22,.79,M,6,.89)
    col(0,0,1.32,.21,.62,B)
    for i in range(6):
        a=i*pi/3
        col(.36*cos(a),.36*sin(a),1.49,.23,.2,W)
    col(0,0,1.49,.36,.23,M);med(0,-.64,1.16,.245)
    gem((0,0,.67),(0,0,.12),.24)
    for s in [-1,1]:
        a=(s*.67,0,1.25);b=(s*1.03,-.15,.76);d=(s*.86,-.56,.31)
        hexarm(a,b,.18);hexarm(b,d,.16)
        rock(*d,.205,B)
        for j in [-1,1]:
            o=(s*.86,-.56+j*.16,.31);p=(s*.62,-.71+j*.17,.13)
            rod(o,p,.135,M);rod(p,(s*.43,-.78+j*.13,.21),.105,D,5,.62)
    finish()
    begin('earth.sentinel')
    for i in range(4):
        r=.24-i*.039;z=1.35-.31*i
        rock(0,0,z,r,B if i%2==0 else M,6,1,1.22)
    gem((0,0,.32),(0,0,0),.098)
    rock(0,0,1.94,.54,M,6,.89,1.33);med(0,-.44,1.99,.52)
    gem((0,0,2.3),(0,0,3.61),.225)
    for s in [-1,1]:
        for i in range(3):
            x=(.35+.195*i)*s
            col(x,0,1.23+i*.26,.86-i*.05,.16,B if i==0 else M)
            col(x,0,2.09+i*.21,.095,.17,G)
        gem((s*.74,0,2.55),(s*.82,0,3.06),.134)
        col(s*.34,0,.88,.51,.135,M)
        plate((s*.57,0,2.1),(s*.29,0,2.47),.145,D)
    finish()
    begin('earth.bruiser')
    body(1,1.53)
    for s in [-1,1]:
        shoulder(s*1.08,.03,2.64,.69)
        elbow=(s*1.42,.04,1.88)
        hexarm((s*1.1,0,2.68),elbow,.37)
        if s<0:
            rock(*elbow,.61,D)
            for i in range(4):
                angle=i*pi/2
                x=-1.42+.335*cos(angle);z=1.76+.335*sin(angle)
                coil((x,.02,z),(x,-1.24,z-.22),.318)
        else:
            hexarm(elbow,(1.48,-.65,1.42),.44);hand(1.46,-.85,1.34,.43)
    finish()
    begin('earth.lancer')
    body(.69,1.94,False,1.31)
    rod((0,-.15,3.15),(0,.16,3.85),.13,M,6,.7)
    for s in [-1,1]:
        shoulder(s*.71,0,2.93,.45)
        normalarm((s*.71,0,2.85),(s*.93,-.18,2.26+s*.19),(s*.34,-.77,2.23+s*.48),.245)
    a=V((-.97,-.78,.86));b=V((1.05,-.78,3.72))
    rod(a,b,.071,G);rod(a,a.lerp(b,.14),.13,D)
    for t in [.26,.74,.82,.92]:
        plate(a.lerp(b,t),a.lerp(b,t+.044),.116,B if t<.8 else M)
    rod(b-.24*unit(a,b),b,.25,M,6,1.16)
    gem(b,b+unit(a,b)*1.4,.265)
    for s in [-1,1]:rod(b+V((.18*s,0,-.13*s)),b+V((.30*s+.12,0,-.2*s+.27)),.10,G,5,.5)
    finish()
    begin('earth.guardian')
    body(1.03,1.32,False,1.23)
    for s in [-1,1]:
        shoulder(s*1.16,0,2.64,.64,False,True)
        normalarm((s*1.1,0,2.64),(s*1.68,-.1,2.06),(s*1.23,-1,1.96),.31)
        normalarm((s*.97,.32,2.67),(s*1.72,.08,3.12),(s*1.32,-.79,3.86),.30)
    for i in range(6):
        a=i*pi/3;b=(i+1)*pi/3
        def point(a):return V((1.51*cos(a),-1.18,3.07+1.51*sin(a)))
        rod(point(a),point(b),.061,A)
        rod(point(a),point(a).lerp(point(b),.26),.111,G)
        rod(point(a),point(a).lerp(point(a-pi/3),.26),.111,G)
        rock(*point(a),.144,Y,5)
    finish()
    begin('earth.siege_beast')
    rock(0,.14,1.89,1.62,S,8,1.32,.65)
    for s in [-1,1]:
        for j in [-1,1]:
            hip=(s*1.04,j*1.06,1.88)
            knee=(s*1.57,j*1.46,1.1)
            leg(hip,knee,(s*1.63,j*1.59,.32),.55)
            shoulder(*hip,.76)
        med(s*1.67,-1.40,1.96,.36)
    rock(0,-1.59,1.58,.79,D,6,1.37,.72)
    rock(0,-1.78,1.88,.78,M,6,1.24,.66)
    for s in [-1,1]:
        rod((s*.27,-2.55,1.73),(s*.61,-2.22,1.87),.099,A)
        rod((s*.16,-2.6,1.8),(s*.51,-2.05,2.12),.18,B)
        rod((s*.32,-2.23,1.49),(s*.4,-2.58,1.2),.15,M,6,.19)
    col(0,.23,2.26,.34,1.53,B,10);col(0,.23,2.54,.18,1.43,G,10)
    col(0,.23,2.68,.16,1.23,N,10)
    rock(0,.32,3.10,1.14,M,8,1.12,.6);col(0,.32,3.53,.23,.84,B,8)
    for s in [-1,0,1]:coil((s*.55,-.49,3.13),(s*.55,-2.39,3.17),.245)
    finish()
def halo(z,r,count=14):
    ring((0,0,z),(0,0,1),r,.027*r,G,48)
    for i in range(count):
        a=tau*i/count;x,y=r*cos(a),r*sin(a)
        gem((x,y,z-.09*r),(x,y,z+.145*r),r*(.065 if i%2 else .09))
        col(x,y,z-.08*r,.039*r,.085*r,M)
def titan(root):
    begin('earth.titan'+('' if root else '.uprooted'))
    z=3.54 if root else 3.07
    if root:
        col(0,0,0,1.19,3.62,S,16);col(0,0,1.09,.38,3.36,M,16)
        for i in range(26):
            a=tau*i/26
            if sin(a)<-.91:continue
            col(3.26*cos(a),3.26*sin(a),0,1.05+.95*rng.random(),.496,M)
        ring((0,0,.71),(0,0,1),3.74,.072,G,40)
        portal(0,-3.54,1.52,1.03)
        col(0,0,1.39,.52,2.54,W,12)
        for s in [-1,1]:
            rod((s*.52,0,z-.75),(s*1.6,-1.14,2.35),.62,M)
            hexarm((s*1.6,-1.14,2.35),(s*.09,-1.76,2.14),.49)
            col(s*2.65,0,1.28,1.38,.7,M)
            med(s*2.65,-.5,2.72,.49)
    else:
        for s in [-1,1]:leg((s*.6,0,2.39),(s*1,-.33,1.46),(s*1.13,s*.29,.4),.66)
    rock(0,0,z-.81,.78,B);chest(z+.25,1.59)
    gem((0,-.4,z+1.14),(0,-.4,z+2.22),.31)
    gem((0,0,z+2.37),(0,0,z+3.69),.34)
    for s in [-1,1]:
        shoulder(s*1.61,0,z+.7,1.08,False,True)
        for j in range(3):col(s*(.56+j*.3),.54,z+.7,1.23-j*.18,.26,M)
        el=(s*2.01,0,z-.47)
        hexarm((s*1.63,0,z+.61),el,.51)
        if s==1:
            wr=(1.43,-1.32,z-1.04) if root else (2.16,-.72,z-1.5)
            hexarm(el,wr,.52);hand(*wr,.51)
        else:
            for i in range(4):
                a=pi*i/2;dx=.42*cos(a);dz=.42*sin(a)
                coil((-2+dx,0,z-.56+dz),(-2+dx,-1.76,z-1.02+dz),.39)
    halo(z+2.41,2.41,18);finish()
def portal(x,y,h,r):
    for i in range(5):
        def pt(t):return V((x+r*cos(t),y,h*.47+r*sin(t)))
        a=pt(i*pi/5);b=pt((i+1)*pi/5)
        rod(a,b,r*.34,M);rod(a+V((0,-.18*r,0)),b+V((0,-.18*r,0)),r*.31,B)
    for s in [-1,1]:col(x+r*s,y,0,h*.57,.34*r,B)
    # Flush arched recess, stepped amber edge, broad paved threshold
    for k,(f,c) in enumerate([(.89,G),(.75,J),(.60,H)]):
        cy=y-r*(.206+.016*k)
        pts=[(x+.98*f*r,cy,0)]+[(x+f*r*cos(i*pi/5),cy,h*.47+f*r*sin(i*pi/5)) for i in range(6)]+[(x-.98*f*r,cy,0)]
        b=len(vs);vs.extend(V(v) for v in pts)
        vs.extend(V(v)+V((0,.04*r,0)) for v in pts)
        face(list(range(b,b+8)),c);face(list(reversed(range(b+8,b+16))),c)
        for i in range(8):
            a=b+i;d=b+(i+1)%8;face([a,a+8,d+8,d],c)
    for i in [-1,0,1]:
        rod((x+i*r*.47,y-r*.19,r*.39),(x+i*r*.47,y-r*1.28,.076*r),r*.29,A if i==0 else W,6,1,0,.24)
def ground(r=1):
    col(0,0,0,.13*r,r,M,12)
    for i in range(12):
        a=tau*i/12
        col(.9*r*cos(a),.9*r*sin(a),0,.1*r,.265*r,W)
def ebuild():
    for id in ['quarry_hub','column_cluster','forge_ring','shaping_structure','resonance_vault','gravity_spire','stone_wall','stone_gate']:
        begin('earth.'+id)
        if id in ['stone_wall','stone_gate']:
            for i in [-2,-1,0,1,2]:
                gate=id=='stone_gate'
                h=1.64 if gate and abs(i)==2 else (1.09 if gate else 1.42)
                col(i*.39,0,0,.13,.37,M)
                col(i*.39,0,.08,h-.116,.26,B if gate and abs(i)<2 else M)
                col(i*.39,0,h-.16,.16,.223,W,6,1,pi/6)
                gem((i*.39,0,h),(i*.39,0,h+.18),.077)
            if gate:med(0,-.24,.55,.28)
            finish();continue
        ground()
        if id=='quarry_hub':
            col(0,0,.08,.52,.83,M,8);col(0,0,.5,.16,.75,B,8);col(0,0,.65,.04,.54,G,8)
            portal(0,-.73,.52,.36)
            for s in [-1,1]:
                stack(.75*s,.02,0,.18,.78);gem((.75*s,.02,.78),(.75*s,.02,1.06),.113)
            rock(0,0,1.21,.32,M,6);rod((-.19,0,1.04),(.19,0,1.4),.29,B,6,.87,0,1.01)
            halo(1.16,.71,10)
        if id=='column_cluster':
            for row in range(3):
                for i in range(3-row):
                    x=(i-(2-row)/2)*.51;y=row*.42-.4;h=.66+row*.27
                    col(x,y,.12,h,.30,M);col(x,y,h-.17,.235,.31,B);col(x,y,h+.04,.1,.319,W)
                    gem((x,y,h+.14),(x,y,h+.49),.145)
            rod((-.51,-.72,.48),(.51,-.72,.48),.171,B);rod((-.43,-.76,.48),(.43,-.76,.48),.133,A)
        if id=='forge_ring':
            col(0,.09,.04,1.17,.81,M,8);col(0,.09,1.09,.22,.77,B,8);col(0,.09,1.27,.16,.65,W)
            gem((0,.09,1.4),(0,.09,1.93),.2)
            portal(0,-.748,1.33,.48)
            for s in [-1,1]:
                stack(s*.74,-.24,.085,.211,1.22);gem((s*.74,-.24,1.27),(s*.74,-.24,1.66),.128)
                med(s*.77,-.42,.68,.139,False,1.87)
        if id=='shaping_structure':
            col(0,0,.11,.14,.61,B);col(0,0,.245,.04,.49,A)
            for s in [-1,1]:
                col(.76*s,0,.1,1.53,.196,M);col(.76*s,0,.46,.63,.218,B)
                med(s*.76,-.15,.97,.28,False,1.45)
                rod((.76*s,0,1.4),(.52*s,0,1.72),.14,B)
            gem((0,0,.64),(0,0,1.77),.246);halo(1.27,.46,8)
        if id=='resonance_vault':
            col(0,0,.1,1.14,.79,M,8,.73)
            for i in range(6):
                a=tau*i/6
                col(.59*cos(a),.59*sin(a),.09,.94,.3,B,6,.64)
                gem((.59*cos(a),.59*sin(a),1),(.59*cos(a),.59*sin(a),1.29),.094)
            med(0,-.71,.72,.579,False,1.09);col(0,0,1.22,.2,.45,M)
            gem((0,0,1.4),(0,0,2.08),.251)
        if id=='gravity_spire':
            col(0,0,.1,.34,.68,M);col(0,0,.38,.14,.59,B);col(0,0,.5,.04,.48,A)
            for s in [-1,1]:
                stack(.73*s,0,0,.21,1.52)
                rod((s*.73,0,1.48),(s*.39,0,1.89),.188,M)
            col(0,0,1.52,.2,.57,B);col(0,0,1.72,.21,.48,M);col(0,0,1.47,.06,.45,A)
            gem((0,0,1.86),(0,0,2.46),.21)
            for i in range(3):ring((0,0,.69+.3*i),(0,0,1),.4-.046*i,.023,G)
            rock(0,0,.98,.219,B)
        finish()
# FIRE 02. Swept molten ribbons and split volcanic glass.
def stream(pts,radii,colors=(RED,OR,AM,FL,AM,OR,RED,Z),aspect=1,steps=3):
    pts=list(map(V,pts));path=[]
    for i in range(len(pts)-1):
        a,b,c,d=pts[max(i-1,0)],pts[i],pts[i+1],pts[min(len(pts)-1,i+2)]
        for j in range(steps):
            t=j/steps
            path.append((.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3),radii[i]*(1-t)+radii[i+1]*t))
    path.append((pts[-1],radii[-1]))
    u=V((1,0,0));n=len(colors)
    for i,(p,r) in enumerate(path):
        w=unit(path[max(0,i-1)][0],path[min(i+1,len(path)-1)][0])
        if abs(w.dot(u))>.985:u=w.orthogonal()
        v=w.cross(u).normalized();u=v.cross(w)
        k=len(vs)
        for j in range(n):
            a=tau*j/n
            vs.append(p+r*(cos(a)*u+sin(a)*aspect*v))
        if not i:face(list(reversed(range(k,k+n))),colors[0])
        else:
            for j in range(n):
                q=k+(j+1)%n;l=k+j
                face([l-n,q-n,q,l],colors[j])
    face(list(range(k,k+n)),colors[0])
def blade(a,b,r,thin=.62):
    a,b=V(a),V(b);w=unit(a,b);u=w.cross(V((0,-1,0))).normalized()
    if u.length<.2:u=w.orthogonal().normalized()
    v=w.cross(u)
    k=len(vs)
    for t,f,dx in [(0,.6,0),(.29,1,.09),(.67,.62,.19)]:
        ctr=a.lerp(b,t)+u*dx*r
        for i in range(5):
            ang=i*tau/5+.36
            vs.append(ctr+r*f*(cos(ang)*u+sin(ang)*thin*v))
    vs.append(b);face(list(reversed(range(k,k+5))),X)
    for i in range(5):
        q=k+(i+1)%5;l=k+i
        c=[U,O,R,X,U][i]
        face([l,q,q+5,l+5],c)
        face([l+5,q+5,q+10],c)
        face([l+5,q+10,l+10],[R,U,T,O,R][i])
        face([l+10,q+10,k+15],[U,R,U,O,T][i])
def drip(x,y,z,r,h):
    stream([(x,y,z),(x+r*.33,y-r*.45,z-.21*h),(x+r*.13,y-r*.65,z-.68*h),(x,y-r*.68,z-h)], [r,r*.79,r*.34,r*.55])
    rock(x,y-r*.68,z-h,r*.57,OR,7,1,1.23)
def flame(x,y,z,r):
    for i in [-1,0,1]:
        h=r*(2.58 if i==0 else 1.64+i*.26)
        stream([(x+i*.22*r,y,z),(x+i*r*.51,y-.13*r,z+h*.35),(x+(i*.74-.23)*r,y+.06*r,z+h*.67),(x+(.38+i*.8)*r,y+.39*r,z+h)], [r*.46,r*.53,r*.29,.004],(OR,AM,FL,HOT,FL,AM,OR,RED))
    for s in [-1,1]:rock(x+s*r*1.06,y,z+r*(2+s*.22),r*.127,AM,5,1,1.64)
def pool(x,y,r):
    for i in range(9):
        a=tau*i/9;d=r*rng.uniform(.54,.81)
        rock(x+d*cos(a),y+d*sin(a),r*.055,r*.34,RED,8,1,.15)
    rock(x,y,.08*r,r*.93,OR,12,.91,.074)
    rock(x,y,.125*r,r*.74,AM,10,.87,.074)
def tail(x,y,z,r):
    pool(x,y,r*1.21)
    for i in range(3):
        def pos(t):
            a=i*tau/3+4.1*t
            d=r*(.26+.39*(1-t)**3)
            return (x+d*cos(a)+.23*r*sin(t*tau),y+d*sin(a),r*.15+t*(z-.15*r))
        stream([pos(j/7) for j in range(8)],[r*f for f in [.36,.32,.22,.22,.27,.31,.4,.45]])
    for s in [-1,1]:blade((x+.49*s*r,y,.17*r),(x+s*.84*r,y+.29*r,z*.41),.22*r)
def mask(x,y,z,r):
    rock(x,y,z,r,X,5,.85,.85)
    for s in [-1,1]:
        blade((x,y-.36*r,z+.07*r),(x+s*1.25*r,y+.18*r,z+1.82*r),r*.68)
        blade((x+s*.62*r,y-.2*r,z+.05*r),(x+s*.17*r,y-r*.84,z-r*1.03),r*.403)
        rod((x+s*r*.03,y-.82*r,z-.03*r),(x+s*.67*r,y-.71*r,z+.24*r),.113*r,HOT,5,.54)
    flame(x,y+.11*r,z+.43*r,.5*r)
def mantle(x,y,z,r):
    rock(x,y,z,r,RED,7,.74,.74)
    for s in [-1,1]:
        for i in range(3):
            blade((x+s*r*.09,y-.54*r,z+r*(.09-.25*i)),(x+s*r*(1.62-i*.29),y+.24*r,z+r*(1.01-.52*i)),(.38-i*.046)*r)
        stream([(x+s*r*.85,y-.31*r,z+.6*r),(x+s*r*.56,y-.74*r,z+.19*r),(x,y-.8*r,z-.32*r)], [.068*r,.093*r,.033*r])
    mask(x,y-.58*r,z+.54*r,.46*r)
def legs(x,y,h,r):
    s=1 if x>0 else -1
    p=(x,y,h);q=(x+s*r*1.64,y*1.26,h*1.16);a=(x+s*r*2.13,y*1.63,.02)
    stream([p,q,a],[r*.74,r*.68,r*.14])
    blade(p,(q[0]+s*r*.95,q[1],q[2]+1.34*r),r*.98)
    blade(q,(a[0],a[1],0),r*.89,.95)
    blade((q[0],q[1]-r*.36,q[2]),(a[0]+s*r*.52,a[1]-.44*r,h*.38),.46*r)
def plume(a,b,r):
    a,b=V(a),V(b);w=unit(a,b)
    loft(a,b,r,[(0,.54,X),(.36,.91,RED),(.63,.84,OR),(.84,1.04,Z),(1,.85,OR)],7)
    rod(b,b+w*r*.054,r*.72,AM,8)
    rod(b+w*r*.053,b+w*r*.072,r*.44,HOT,8)
    u=w.orthogonal().normalized();v=w.cross(u)
    for i in range(7):
        d=u*cos(tau*i/7)+v*sin(tau*i/7)
        blade(a+r*.47*d,b+d*r*(1.23+.21*(i%2))+w*r*(.19+.63*(i%3)),r*.47,.84)
def fireunits():
    begin('fire.stoker')
    tail(0,0,1.03,.63)
    rock(0,0,1.12,.66,U,7,1,.72);mask(0,-.53,1.13,.423)
    plume((0,.2,1.12),(0,.38,1.63),.454)
    for s in [-1,1]:
        stream([(s*.45,0,1.14),(s*.83,-.25,.97),(s*.86,-.56,.61)],[.2,.14,.18])
        for j in [-1,1]:blade((s*.86,-.5,.75),(s*.86+j*.23,-.96,.25),.143)
    finish()
    begin('fire.ember_slinger')
    tail(0,0,2.01,.91);mantle(0,0,2.05,.76)
    stream([(0,.06,2.21),(-.91,0,1.76),(-1.48,-.3,1.64),(-1.69,-.56,2.46)], [.31,.24,.16,.28])
    for i in [-1,0,1]:blade((-1.63,-.46,2.05),(-1.71+i*.48,-.5+i*.26,2.94),.16)
    flame(-1.71,-.52,2.71,.46)
    stream([(.53,0,2.27),(1.08,-.02,1.96),(1.14,-.48,1.44),(.82,-.63,1.05)],[.24,.251,.15,.035])
    for i in range(3):blade((.97,0,2.05-i*.08),(1.64-.28*i,-.34,1.13-.18*i),.2)
    for i in range(3):blade((.27,.18,2.37),(.46+i*.55,.43,4.02-i*.39),.22)
    finish()
    begin('fire.slagfist')
    mantle(0,0,2.09,1.15)
    for s in [-1,1]:
        legs(.38*s,.42,1.31,.39)
        stream([(s*.32,.12,1.33),(s*.72,.05,1.81),(s*1.47,-.15,2.2),(s*1.72,-.71,1.48),(s*1.65,-1,.64)],[.41,.38,.4,.54,.53])
        rock(s*1.65,-1,.7,.703,OR,7,1,.93)
        for i in range(4):
            x=s*(1.02+.32*i)
            blade((x,-.82,1.03),(x+s*.85,-.22,2.46+i*.18),.345,.96)
            blade((x,-1.22,1.1),(x+s*.056,-1.57,.02),.291,.96)
            if i<3:drip(x+s*.15,-1.52,1.08,.089,.56+i*.107)
        pool(s*1.62,-1,.63)
    finish()
    begin('fire.skyburner')
    tail(0,0,1.45,.62);mask(0,-.27,1.58,.43)
    for s in [-1,1]:
        for i in range(4):
            a=(s*.15,.16,1.35+i*.13);b=(s*(2.05-.21*i),.39+i*.18,1.08+i*.68)
            blade(a,b,.399)
            stream([a,(s*1,.05,1.01+i*.46),b],[.13,.08,.008])
        plume((s*.44,.04,1.48),(s*.96,-.59,2.51),.247)
    finish()
    begin('fire.magma_mortar')
    rock(0,0,1.14,.931,U,8,1.13,.7)
    for s in [-1,1]:
        for j in [-1,1]:legs(s*.55,j*.58,1.03,.349)
        drip(s*.55,-.66,1.57,.135,.86)
    mask(0,-.85,1.05,.32)
    plume((0,.23,1.12),(0,-.47,2.49),.71)
    finish()
    begin('fire.pyroclast')
    rock(0,.28,1.71,1.31,RED,8,1.09,.78)
    for s in [-1,1]:
        for j in [-1,1]:legs(s*.81,.89*j,1.46,.57)
        for i in range(3):
            blade((s*.58,.53,1.56),(s*(1.15+i*.62),1.23,4.32-.59*i),.527,.88)
        plume((s*1.12,.5,1.85),(s*1.68,-1.41,1.7),.555)
        stream([(s*.71,.28,3.23),(s*1.24,.18,2.64),(s*1.41,-.6,2.35),(s*1.7,-1.37,2.13)],[.082,.158,.128,.05])
        drip(s*1.72,-1.43,1.32,.129,.65)
    mantle(0,-.79,1.96,1.08)
    flame(0,.43,2.23,.78)
    finish()
def volcano(z,r,h):
    loft((0,0,z),(0,0,z+h),r,[(0,1,O),(.17,.91,RED),(.62,.54,Z),(.91,.45,OR),(1,.42,AM)],11)
    for i in range(11):
        a=tau*i/11;u,v=cos(a),sin(a)
        def p(f,t):return (f*r*u,f*r*v,z+t*h)
        blade(p(.78,0),p(.53+rng.random()*.21,.78+rng.random()*.45),r*.29,.84)
        if i%2:continue
        def q(f,t,d):return (f*r*cos(a+d),f*r*sin(a+d),z+t*h)
        stream([q(.21,1.01,.05),q(.49,.94,.14),q(.74,.63,.24),q(.87,.39,.12),q(1.08,.08,.2)],[r*i for i in [.078,.114,.084,.058,.124]])
    flame(0,0,z+h,.32*r)
def caldera(root):
    begin('fire.caldera'+('' if root else '.uprooted'))
    z=.16 if root else 1.49
    if root:
        pool(0,0,3.1)
        for i in range(13):
            a=i*tau/13
            blade((2.26*cos(a),2.26*sin(a),.06),(3.05*cos(a),3.05*sin(a),1.3+.84*sin(a)+rng.random()),.55)
    else:
        for s in [-1,1]:
            for j in [-1,0,1]:legs(s*(1.58-.41*abs(j)),j*1.21,1.45,.62)
    rock(0,0,z+.36,2.22,U,9,1,.32)
    volcano(z+.19,2.31,2.71)
    for s in [-1,1]:
        plume((s*1.41,0,z+.64),(s*1.92,-1.18,z+1.29),.389)
        drip(s*1.24,-1.84,z+.77,.15,.63 if root else 1.39)
    mask(0,-1.96,z+.64,.59)
    finish()
def fbuild():
    for id in ['slag_pit','vent_stack','plasma_forge','magma_crucible','brazier','obsidian_wall','obsidian_gate']:
        begin('fire.'+id)
        if 'obsidian' in id:
            for i in range(-3,4):
                x=i*.308;g='gate' in id;h=(1.94 if abs(i)>1 else .63) if g else 1.2+rng.random()*.53
                col(x,0,0,.41,.248,O)
                blade((x,0,0),(x+.15,0,h),.316,1)
                stream([(x,-.17,.19),(x+.071,-.26,h*.42),(x+.15,-.03,h*.86)],[.07,.025,.01])
            if g:
                for s in [-1,1]:blade((s*.73,0,.47),(s*.03,0,1.54),.22)
                flame(0,0,1.15,.21)
            finish();continue
        pool(0,0,1.11)
        if id=='slag_pit':
            for i in range(10):
                a=i*tau/10
                if sin(a)<-.65:continue
                blade((.73*cos(a),.73*sin(a),.05),(1.12*cos(a),1.12*sin(a),.49+.62*(sin(a)+.5)),.34,.91)
            for s in [-1,1]:
                stream([(s*.46,.66,1.04),(s*.49,.4,.93),(s*.38,.13,.31),(s*.19,-.15,.16)],[.119,.16,.096,.19])
                blade((s*.46,-.33,.06),(s*.47,-1.21,.24),.24)
            for i in range(4):rock(.31*cos(i*2),.23*sin(i*2),.19,.154,U,5)
        if id=='vent_stack':
            for i in range(4):
                a=tau*i/4+.5
                plume((.46*cos(a),.46*sin(a),.08),(.65*cos(a),.65*sin(a),1.14+.39*sin(a)),.245)
            plume((0,0,.04),(0,0,2.03),.32);flame(0,0,2.06,.29)
        if id=='plasma_forge':
            volcano(.13,.88,1.38)
            for s in [-1,1]:
                blade((s*.55,-.32,.055),(s*.83,-.53,1.71),.253)
                stream([(s*.66,-.51,1.23),(s*.53,-.74,.71),(s*.58,-.8,.25),(s*.34,-1,.093)],[.038,.115,.076,.092])
            mask(0,-.72,.86,.32)
        if id=='magma_crucible':
            for s in [-1,1]:
                blade((s*.47,0,.06),(s*.83,0,2.24),.36)
                stream([(s*.69,0,1.77),(s*.46,-.2,1.37),(s*.18,-.08,.97),(s*.34,.05,.46),(s*.65,0,.11)],[.056,.14,.089,.14,.22])
            fireorb=(0,-.07,1.51)
            rock(*fireorb,.344,AM,8,1,1.08);flame(0,-.08,1.64,.253)
        if id=='brazier':
            plume((0,0,.11),(0,0,1.27),.58)
            flame(0,0,1.32,.532)
            for s in [-1,1]:
                stream([(s*.31,-.33,1.3),(s*.46,-.41,1.04),(s*.28,-.52,.48),(s*.48,-.67,.12)],[.074,.111,.069,.12])
        finish()
# MAIN
earthunits();titan(True);titan(False);ebuild()
fireunits();caldera(True);caldera(False);fbuild()
with (out/'inventory.csv').open('w') as file:
    writer=csv.writer(file);writer.writerow(['asset','vertices','triangles','width','depth','height']);writer.writerows(rows)
if '--studio' in sys.argv:
    exec((out/'Source/studio.py').read_text())
    for o in objects.values():o.hide_render=True
    studio({k:o for k,o in objects.items() if k.startswith("fire.")})
else:
    for id,o in objects.items():
        bpy.context.view_layer.objects.active=o;o.select_set(True)
        bpy.ops.export_scene.fbx(filepath=str(fb/(id+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,bake_anim=False,mesh_smooth_type='FACE',add_leaf_bones=False)
        bpy.ops.export_scene.gltf(filepath=str(gl/(id+'.glb')),export_format='GLB',use_selection=True,export_yup=True,export_animations=False)
        o.select_set(False)
    im.pack()
    for f,y in [('earth',2.2),('fire',-2.2)]:
        group=bpy.data.collections.new(f.title());scene.collection.children.link(group)
        for i,o in enumerate(o for n,o in objects.items() if n.startswith(f+'.')):
            scene.collection.objects.unlink(o);group.objects.link(o)
            o.location=((i%8-3.5)*1.53,y-(i//8)*1.82,0)
    for s in bpy.data.screens:
        for area in s.areas:
            if area.type=='VIEW_3D':
                v=area.spaces.active;v.shading.type='SOLID';v.shading.color_type='TEXTURE';v.shading.light='STUDIO'
                v.overlay.show_overlays=False;v.region_3d.view_distance=13;v.region_3d.view_perspective='ORTHO'
                v.region_3d.view_rotation=Q((1,0,0),math.radians(54))
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Earth-Fire.blend'),compress=True)
