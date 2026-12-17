"""Sunderstep terrain bake. Coordinates in simulation space, Z is height."""
from build import *
from math import sin,cos,pi,atan2,hypot,exp
from random import Random
import struct
rng=Random(713);un=rng.uniform;pick=rng.choice
def rgb(s):return tuple(bytes.fromhex(s))
def mul(c,f):return tuple(min(255,max(0,round(v*f))) for v in c)
def mix(a,b,f):return tuple(round(k+(l-k)*f) for k,l in zip(a,b))
V=[];T=[];shade=[]
def vert(p):
 V.append(p);return len(V)-1
def tri(a,b,c,col,k=1):
 T.append((a,b,c,cell,k,*col))
def quad(a,b,c,d,col,k=1,f=1):
 tri(a,b,c,col,k);tri(c,d,a,mul(col,f) if f!=1 else col,k)
def face(a,b,c,col,k=1):tri(vert(a),vert(b),vert(c),col,k)
def loc(x,y):
 global cell
 i,j=max(0,min(int(x),95)),max(0,min(int(y),95))
 cell=j*96+i
 return terrain[j,i]*.5
def belt(x,y,z,r,s,n,phase,rough=.1,dh=.08):
 return [vert((x+r*cos(phase+2*pi*l/n)*un(1-rough,1+rough),y+s*sin(phase+2*pi*l/n)*un(1-rough,1+rough),z+un(-dh,dh))) for l in range(n)]
def sides(A,B,col,phase,k=1):
 n=len(A)
 for l in range(n):
  t=(l+1)%n;f=cos(phase+2*pi*(l+.5)/n-2.42)
  v=mix(rgb('603f68'),col,min(1,max(.18,.59+.51*f)))
  quad(A[l],A[t],B[t],B[l],mul(v,un(.91,1.07)),k,un(.94,1.08))
def lid(B,x,y,z,col,k=1):
 t=vert((x,y,z))
 for j,i in enumerate(B):tri(i,B[(j+1)%len(B)],t,mul(col,un(.94,1.06)),k)
clrs=list(map(rgb,['e7894c','bc563e','e26f44','f39b5d','bf5040','f78445']))
def mesa(x,y,z,r,h,tall=False):
 ph=un(0,1);n=pick([8,9,10]);w=un(.68,1.07)*r
 A=belt(x,y,z,r,w,n,ph,.14,.07*r)
 layers=[(.25,.93,1),(.39,.89,2),(.44,.86,3),(.49,.76,1),(.54,.80,2),(.78,.71,1),(.90,.74,2),(.96,.71,5),(1,.60,3)] if tall else [(.3,.93,1),(.65,.83,2),(.82,.81,4),(1,.63,3)]
 for d,b,c in layers:
  B=belt(x+.07*r*d,y,z+d*h,r*b,w*b,n,ph,.09,min(h*.06,.13))
  sides(A,B,clrs[c],ph);A=B
 lid(B,x,y,z+h,rgb('fbab64') if tall else rgb('e69260'))
def rock(x,y,z,r):
 ph=un(0,2);n=5;w=un(.55,1)*r
 A=belt(x,y,z-.04,r,w,n,ph,.13,.01)
 h=r*un(.5,1.25);B=belt(x-r*.1,y,z+h,.62*r,.58*w,n,ph,.14,.16*h)
 sides(A,B,pick(clrs),ph,4);lid(B,x,y,z+h*1.08,rgb(pick(['e78e59','ffb874','f9ad73','df8650'])),4)
def yucca(x,y,z,r,dry):
 a,b,c=map(rgb,('ca6538','fec352','ffe79a') if dry else ('275053','499774','acca72'))
 for l in range(12):
  ph=l*2.4;dx,dy=cos(ph),sin(ph)
  rr=r*un(.78,1.2);d=rr*(1-l*.064);h=rr*(.29+l*.09)
  tip=vert((x+d*dx,y+d*dy,z+h))
  base=vert((x,y,z-.018));mid=vert((x+dx*d*.35,y+dy*d*.35,z+h*.68))
  for s in [-1,1]:
   ed=vert((x+dx*d*.48+dy*s*rr*.14,y+dy*d*.48-dx*s*rr*.14,z+h*.41))
   tri(base,ed,mid,a,4);tri(mid,ed,tip,c if s==1 else b,4)
def crystal(x,y,z,rare):
 fam=list(map(rgb,['703eab','a572e5','f7c6ff','8853f1','c884f8'] if rare else ['2363aa','178de9','74e6fa','39bdff','399bf3']))
 for l in range(7):
  a=2.4*l;u,v=cos(a),sin(a);d=0 if l==0 else .46
  h=1.66 if l==0 else un(.53,1.13);r=.34 if l==0 else un(.21,.28)
  A=belt(x+u*d,y+v*d,z-.08,r,r,5,a,.07,.03)
  B=belt(x+u*d*1.32,y+v*d*1.32,z+h*.78,r*.87,r*.87,5,a,.04,.043)
  t=vert((x+u*d*1.53,y+v*d*1.53,z+h))
  for j in range(5):
   b=(j+1)%5;col=fam[(j+l)%5];quad(A[j],A[b],B[b],B[j],col,6,.94)
   tri(B[j],B[b],t,mix(col,(250,250,255),.57),6)
# Ordered four-face fans supply the existing presentation's interpolated ramp height.
# Relax each contour in the horizontal plane. Every adjacent fan shares
# the same corner, so a rounded lip has neither seams nor missing triangles.
from collections import defaultdict
near=defaultdict(set)
for j,i in np.ndindex((96,96)):
 for dx,dy in [(1,0),(0,1)]:
  if i+dx>=96 or j+dy>=96:continue
  t,u=terrain[j,i],terrain[j+dy,i+dx]
  if t==u or (t<=2 and u<=2 and abs(t-u)==1):continue
  a=(i+dx,j+dy);b=(i+1,j+1)
  near[a].add(b);near[b].add(a)
coords={a:np.array(a,dtype=float) for a in near}
for _ in range(3):
 coords={a:np.array(a)+np.clip(.61*(np.mean([coords[b] for b in sorted(near[a])],axis=0)-a),-.33,.33)
         if len(near[a])==2 else np.array(a,dtype=float) for a in coords}
corners={}
for j in range(97):
 for i in range(97):
  around=terrain[max(0,j-1):j+1,max(0,i-1):i+1]
  land=around[around<4]
  rough=.056 if (i,j) in near else 0
  u,v=coords.get((i,j),(i,j))
  corners[i,j]=(u+un(-rough,rough),v+un(-rough,rough),
       land.mean()*.5 if land.size and land.max()-land.min()<=1 else None)
f=[]
for j,i in np.ndindex((96,96)):
 cell=96*j+i;h=terrain[j,i];z=h*.5
 pts=[]
 for a,b in [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]:
  u,v,w=corners[a,b];pts.append((u,v,w if w is not None and h<4 else z))
 f.append(pts)
 A=[vert(p) for p in pts];t=vert((i+.5,j+.5,sum(p[2] for p in pts)/4))
 col=rgb('ecac78') if h<4 else rgb('d97448')
 for l in range(4):tri(A[l],A[(l+1)%4],t,mul(col,un(.983,1.017)),0)
def wall(a,b,c,d,side):
 # Shared strata depths wrap continuously around bends. Dark undercuts,
 # a lighter cap and an asymmetric bevel describe a worn sandstone edge.
 bands=[(0,.0,'764251'),(.12,.03,'93414b'),(.27,.056,'b65442'),(.42,.018,'e97a43'),
        (.47,.008,'ab443d'),(.65,.036,'d45d3a'),(.82,.087,'f78c4e'),(.91,.091,'db653b'),(1,0,'ffb369')]
 P,Q=vert(d),vert(c)
 def shift(start,end,u,w):
  x,y=start[:2]
  return vert((x+w*.9*sin(y*2.9+x*1.1),y+w*.9*cos(x*2.9-y*1.1),start[2]+(end[2]-start[2])*(u+.043*sin(pi*u)*sin(1.81*x+1.19*y))))
 for u,w,hue in bands[1:]:
  L,R=shift(d,a,u,w),shift(c,b,u,w)
  lighting=.63-.25*side[0]+.133*side[1]+.12*u
  col=mix(rgb('62395e'),rgb(hue),lighting)
  quad(P,Q,R,L,mul(col,un(.95,1.04)),1,un(.93,1.03))
  P,Q=L,R
for cell,pts in enumerate(f):
 i=cell%96;j=cell//96
 for l,(dx,dy) in enumerate(((0,-1),(1,0),(0,1),(-1,0))):
  a,b=pts[l],pts[(l+1)%4]
  if 0<=i+dx<96 and 0<=j+dy<96:
   other=f[cell+dx+96*dy];c,d=other[(l+2)%4],other[(l+3)%4]
  else:c,d=(*b[:2],-1),(*a[:2],-1)
  if a[2]+b[2]>c[2]+d[2]+.001:wall(a,b,c,d,(dx,dy))
# Buttes, talus and vegetation. Keep the paths free of silhouettes.
dist=edt(~play);margin=edt(play)
for j,i in np.ndindex((96,96)):
 x=i+un(.13,.87);y=j+un(.13,.87);z=loc(x,y)
 if not play[j,i]:
  if 34<x<51 and 59<y<66:continue
  d=dist[j,i]
  if d>=2 and rng.random()<.089:
   s=min(d*.78,un(1.4,4.05));mesa(x,y,z-1.15,s,1.09+un(.35,1.38)*s*(1 if d<4 else 1.65),s>1.35)
   if s>1.35 and rng.random()<.65:mesa(x+.5*s,y,z-.2,.48*s,un(1.55,2.26)*s,True)
  elif d<2 and rng.random()<.48:mesa(x,y,z-un(.3,1.15),un(.43,.88),un(.99,2.35),False)
  elif rng.random()<.11:yucca(x,y,z,un(.32,.81),True)
 elif not ramp[j,i]:
  d=margin[j,i]
  if d<=2.4 and rng.random()<.43:
   if rng.random()<.44:yucca(x,y,z,un(.29,.72),rng.random()<.4)
   else:rock(x,y,z,un(.16,.51))
   for l in range(rng.randint(2,5)):rock(x+un(-.51,.51),y+un(-.51,.51),z,un(.057,.164))
  if d>2 and rng.random()<.076:
   for l in range(3):rock(x+un(-.28,.3),y+un(-.22,.23),z,un(.04,.13))
# Two hand-shaped windows carved into the ridge above the wash.
for x,y,r,h in [(36.5,62.1,1.5,5.7),(42.6,62,1,5.35),(48.5,62.9,1.24,5.7)]:
 loc(x,y);mesa(x,y,1.72,r,h,True)
for ii in range(2):
 prev=None
 for j in range(23):
  a=pi*(1-j/22);x=36.48+6.05*ii+3.03*(1+cos(a))
  y=62+.7*ii*(1+cos(a))*.5+.16*sin(4*a)
  low=2.98+4.45*sin(a)+.09*sin(6*a);high=8.74+.32*sin(a*2+ii)+un(-.08,.08)
  loc(x,y);w=un(.71,.98)
  ring=[]
  for v,d in [(-.6,0),(-1,.2),(-.93,.48),(-1,.73),(-.68,1),(.5,1),(.9,.78),(.96,.23),(.57,0)]:
   ring.append(vert((x,y+v*w,low+d*(high-low))))
  if prev:
   for k,hx in enumerate(['954953','ca6440','e4854c','faa95e','ffcb83','d88046','b8533f','803a47','6e3c54']):
    n=(k+1)%9;quad(prev[k],ring[k],ring[n],prev[n],mul(rgb(hx),un(.89,1.06)),1,un(.91,1.06))
  prev=ring
# Flared sandstone abutments connect the arch ribs to the rim.
for u,v,radius in [(36.66,62.08,1.20),(42.57,62.2,1.04),(48.23,62.62,1.18)]:
 loc(u,v)
 mesa(u,v,1.52,radius*1.44,2.2)
 mesa(u,v,4.32,radius,4.56,True)
 for j in range(9):
  a=2.4*j;p=u+1.21*radius*cos(a);q=v+1.13*radius*sin(a)
  z=loc(p,q)
  if z>=2:mesa(p,q,z-.67,un(.41,.84),un(1.05,2.12))
for j in range(48):
 u=un(34.6,49.6);v=un(58.5,61.0);z=loc(u,v)
 if z>=2:mesa(u,v,z-1.1,un(.36,.81),un(1.12,2.16))
# Two graduated cairns at the mouths of each ascent.
for u,v in [(10.7,35.8),(18.6,35.7),(49.6,77.3),(50.2,69),(28.9,37.5),(42.2,26.4)]:
 for x,y in [(u,v),(96-u,96-v)]:
  z=loc(x,y)
  if z>=2:continue
  for n in range(4):
   mesa(x+.032*n,y,z+.24*n-.09,.45-.06*n,.38)
  rock(x+.22,y-.41,z,.23)
# Small eroded outcrops and exposed laminae where the channels cut the rim.
for j,i in np.ndindex((96,96)):
 if not play[j,i] or ramp[j,i]:continue
 for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)):
  if terrain[j+dy,i+dx]-terrain[j,i]<2:continue
  x=i+.5+.46*dx;y=j+.5+.46*dy
  z=loc(x,y)
  if rng.random()<.65:
   mesa(x,y,z-.14,un(.26,.50),un(.26,.65))
  for l in range(3):
   rock(x+un(-.25,.25),y+un(-.25,.25),z,un(.06,.16))
# Shingle, drought-tolerant plants and gravel outside the playable line of the river.
for j,i in np.ndindex((96,96)):
 if not play[j,i] or ramp[j,i] or terrain[j,i]>1:continue
 x=i+un(.17,.83);y=j+un(.17,.83)
 if abs(y-48)>18 or abs(x-axis(y))<3.3 or rng.random()>.19:continue
 z=loc(x,y)
 if rng.random()<.2:yucca(x,y,z,un(.14,.34),False)
 for l in range(6):
  rock(x+un(-.31,.31),y+un(-.37,.37),z,un(.035,.108))
for node in fields:
 u=node['x']+.5;v=node['y']+.5
 crystal(u,v,loc(u,v),node['kind']=='rare')
# Bake the texture consumed by SolsticeSurface. The floor tint carries the wash and shadows.
import ctypes as ct, subprocess,tempfile
from scipy.ndimage import zoom
W=2304
V=np.array(V,'<f4');T=np.array(T,'<i4')

print(V.shape,T.shape,flush=True)
def ptr(a):return ct.c_void_p(a.ctypes.data)
def up(s):return np.repeat(np.repeat(s,24,0),24,1)
def texture():
 r=np.random.default_rng(934)
 y,x=np.ogrid[0:W,0:W];x=(x.astype('f')+.5)/24;y=(y.astype('f')+.5)/24
 def smooth(n):
  return zoom(r.standard_normal((n,n)).astype('f'),W/n,order=1)
 z=up(terrain.astype('f')*.5);z=np.where(up(ramp),blur(z,7),z)
 sh=np.zeros_like(z);idx=T[:,:3].copy()
 import sys
 if '--native' in sys.argv:
  with tempfile.TemporaryDirectory() as tmp:
   lib=Path(tmp)/'sun.so'
   subprocess.run(['g++','-O3','-shared','-fPIC',str(root/'source/relief.cpp'),'-o',str(lib)],check=True)
   ct.CDLL(str(lib)).bake(ptr(V),ptr(idx),len(idx),ptr(z),ptr(sh))
 else:
  from relief import bake
  sh=bake(V,idx,z)
 sh=blur(sh,1.4)*(1-.76*blur(up(ramp.astype("f")),9))
 mott=smooth(22)*.56+smooth(91)*.22+smooth(230)*.13+smooth(573)*.06+smooth(W)*.032
 grains=smooth(W)*1.45
 stones=np.clip((smooth(606)-1.4)*3,0,1)
 drift=x-axis(y)+.26*mott+.12*np.sin(2.37*y)
 river=np.abs(drift)
 sand=np.clip(1.15-.16*river,0,1)
 trail=np.maximum(np.clip(1.6-np.abs(drift+.36*np.sin(.94*y))*2.4,0,1),np.clip(1.2-np.abs(drift+.97*np.cos(.8*y)+.4)*4.6,0,1)*.7)
 reef=(np.cos(river*10+mott*2)>0.74)*.22
 width=blur(up(play.astype('f')),16)
 dark=blur(up((~play).astype('f')),36)*width
 drybed=np.clip((1-z)*2,0,1)
 sigil=np.hypot(x-48,y-48);theta=np.arctan2(y-48,x-48)
 mark=((abs(sigil-5.88)<.085)|(abs(sigil-5.59)<.035)|((np.cos(12*theta)>.965)&(abs(sigil-5.77)<.4))) *np.clip(.74+mott,.25,1)
 ledge=np.clip((z-.54)*2.2,0,1)
 hill=blur(ledge,11)
 delta=blur(np.clip((z-.05)*2,0,1),13)
 steps=np.maximum(4*hill*(1-hill),4*delta*(1-delta))
 scarp=np.clip((blur(up(edt(play)).astype('f'),13)-.41)+.36*mott,0,12)
 bands=(np.sin(14*scarp+.8*mott)+.38*np.sin(31*scarp)>.55)*np.exp(-.71*scarp)
 rim=np.exp(-.69*scarp)
 strand=np.sin(mott*1.43+.33*x+.49*y+np.sin(.64*y))
 tracks=np.cos(6.6*drift+4*mott)*.5+.5
 light=1+.071*mott-.24*dark-.18*mark-.129*stones-.059*bands-.145*rim+.032*(strand>.87)
 light+=steps*(-.031+.041*np.sin(21*(hill+delta)+1.2*mott))+.075*np.exp(-((hill-.85)**2)/.015)
 # Parallel gravel bars and a secondary pale braid in the silt.
 wetpath=np.clip(1.28-river*.24,0,1)*drybed
 braid=abs(drift-1.88*np.sin(y*.68+1.7)-.54*np.cos(y*1.45))
 chalk=np.clip(1-braid*2.68,0,1)*drybed
 bar=abs(np.sin(4.7*drift+2.15*mott+1.2*np.sin(y*.58)))
 light+=.033*tracks*wetpath-.094*(bar<.21)*wetpath
 # Dry alluvial crack pattern. Vary joint spacing along the channel.
 from scipy.spatial import cKDTree
 tree=cKDTree(r.random((24500,2))*96)
 cracks=np.zeros_like(z)
 for j in range(0,W,96):
  u,v=np.broadcast_arrays(x,y[j:j+96])
  d=tree.query(np.stack((u,v),axis=-1),k=2)[0]
  cracks[j:j+96]=np.maximum(0,1-18*(d[...,1]-d[...,0]))
 light-=cracks*wetpath*np.clip(mott+1,0,1)*.29
 base=np.zeros((W,W,3),'u1')
 for i,(a,b,c,s,t) in enumerate([(213,210,219,-5,72),(171,179,209,16,76),(172,148,141,47,40)]):
  v=a+(b-a)*np.minimum(1,z)+(c-b)*np.clip(z-1,0,1)+wetpath*(s+reef*28+trail*19)+chalk*28
  v=v*light+grains-rim*[13,24,5][i]-steps*[1,6,7][i]
  v-=sh*(t+.1*(v-192))
  base[:,:,i]=np.clip(v,74,255)
 return base
def export():
 dest=root/'art/Sunderstep.bytes'
 dest.parent.mkdir(parents=True,exist_ok=True)
 with tempfile.NamedTemporaryFile(dir=dest.parent,delete=False) as out:
  out.write(b'SOL2')
  out.write((terrain+8*ramp).astype('u1').tobytes())
  out.write(bytes([len(fields)]))
  for n in fields:out.write(bytes([n['x'],n['y'],n['kind']=='rare']))
  out.write(struct.pack('<iii',W,len(V),len(T)));out.write(texture().tobytes());out.write(V.tobytes())
  rec=np.empty(len(T),np.dtype([('tri','<i4',3),('tile','<u2'),('kind','u1'),('col','u1',3)]))
  rec['tri']=T[:,:3];rec['tile']=T[:,3];rec['kind']=T[:,4];rec['col']=T[:,5:];out.write(rec.tobytes())
 Path(out.name).replace(dest)
if __name__=='__main__':export()
