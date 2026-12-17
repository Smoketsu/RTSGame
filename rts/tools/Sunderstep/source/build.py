"""Rebuild Sunderstep from the approved north-up concept grid."""
from pathlib import Path
import json, numpy as np
from scipy.ndimage import distance_transform_edt as edt,gaussian_filter as blur, maximum_filter,minimum_filter
root=Path(__file__).resolve().parents[1]
def write(f,data):(root/f).write_text(json.dumps(data,indent=2)+'\n')
grid=np.loadtxt(root/'source/layout.csv',dtype=int,delimiter=',')[::-1]
y,x=np.mgrid[:96,:96]+.5
r=np.random.default_rng(33)
noise=blur(r.normal(size=x.shape),2)*6
noise=(noise+noise[::-1,::-1])*.6
play=(edt(grid==0)<(1.52+.54*noise).clip(.9,2.6)) & (x>=2)&(x<94)&(y>=2)&(y<94)
# Softly round the corners, preserving the paths in the sketch.
play=(blur(play.astype(float),.95)>.46)|(grid>0)
# Layer 2 is reserved for the benches. Home aprons and lower landing at each end on 1.
shelf=(edt(grid!=3)<=edt(grid!=1)) & play
# Confine runoff to a sinuous wash. Both lips are part of the simulation.
def axis(v):return 48+.49*(v-48)+1.68*np.sin((v-48)*.34)
width=5.45+.64*np.cos(.56*(y-48))+1.3*np.exp(-((y-48)/6)**2)
basin=(abs(x-axis(y))<width)&(abs(y-48)<19)&(edt(~shelf)>3)
def shoulder(u,v):
 return (u>=39)&(u<51)&(v>=55+np.floor(.017*(u-45)**2+.41*np.sin(u)))&(v<62)
lip=(shoulder(x,y)|shoulder(96-x,96-y))&play
basin|=(abs(y-48)<7)&(abs(x-48)<7.5)
basin|=(abs(y-48)<6)&(abs(x-48)<9.5)
basin&=play&(~shelf)&(~lip)
basin&=~(((abs(x-33.5)<=1)&(abs(y-30.5)<=1))|((abs(x-62.5)<=1)&(abs(y-65.5)<=1)))
shelf|=lip
terrain=np.where(shelf,2,np.where(basin,0,1))
terrain[~play]=np.clip(4+np.floor(.57*edt(~play)+.47*noise)[~play],4,7)
ramp=np.zeros_like(play)
for level in (0,1):
 for a,b in [(level,level+1),(level+1,level)]:
  ramp|=(terrain==a)&maximum_filter(terrain==b,3)
# Flat rims and steep drops must not borrow corner heights from across a cliff.
assert (terrain==terrain[::-1,::-1]).all() and (ramp==ramp[::-1,::-1]).all()
fields=[]
for a,b,k in [(9,12,0),(12,10,0),(23,16,0),(22,21,0),(20,65,0),(38,74,0),(33,30,0),(29,23,1),(23,62,1),(41,32,1),(44,76,1)]:
 for u,v in [(a,b),(95-a,95-b)]:
  fields.append(dict(x=u,y=v,kind=['common','rare'][k],amount=[3000,600][k]))
  if not(play[v,u] and not ramp[v,u]):print('bad field',u,v,terrain[v,u],ramp[v,u])
data=dict(id='sunderstep',display_name='Sunderstep',width_tiles=96,height_tiles=96,spawns=[dict(x=14.5,y=15.5),dict(x=81.5,y=80.5)],height_rows=[''.join(map(str,row)) for row in terrain],ramp_rows=[''.join('R' if v else '.' for v in row) for row in ramp],resource_fields=fields,core=dict(x=48,y=48,radius_tiles=6))
map_document=({'$schema_version':1,'$doc':'Sunderstep. Mirrored canyon approaches, two raised sandstone benches, central dry wash. Row zero is south.',**data})
if __name__=='__main__':
 print(np.bincount(terrain.ravel()),ramp.sum())
 for j in range(94,-1,-2):
  print('%2d'%j,''.join('R' if ramp[j,i] else '._H #####'[terrain[j,i]] if play[j,i] else ' ' for i in range(0,96,2)))
