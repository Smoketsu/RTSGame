from build import *
from itertools import permutations
factions={'earth':('titan','quarrier'),'fire':('caldera','stoker'),'water':('grand_shell','tender'),'skai':('great_aerie','fledgling')}
def side(f,i,ai=False):
 d=dict(id=i,team=i,faction=f,name=f.title())
 if ai:d['ai']='aggressive_s5'
 return d
def make(tag,fs,ai=False,ticks=600):
 global c
 c=[]
 global script
 script={'$schema_version':1,'$doc':tag,'seed':7614,'ticks':ticks,'map':'sunderstep','players':[side(f,i,ai) for i,f in enumerate(fs)],'commands':c}
def spawn(i,name,u,v):
 assert play[int(v),int(u)],(u,v)
 c.append(dict(tick=0,issuer=255,type='spawn_unit',definition=name,x=str(round(u,3)),y=str(round(v,3)),owner=i,sequence=len(c)))
 return len(c)
def go(i,id,u,v,t=10):
 assert play[int(v),int(u)],(u,v)
 c.append(dict(tick=t,issuer=i,type='attack_move',unit=id,x=str(round(u,3)),y=str(round(v,3)),sequence=len(c)))
def hq(i,f):
 spawn(i,f+'.'+factions[f][0],14.5 if not i else 81.5,15.5 if not i else 80.5)
for a,b in permutations(factions,2):
 make('Paired AI skirmish with mirrored starts.',[a,b],True,6000)
 for i,f in enumerate([a,b]):
  hq(i,f)
  for u,v in [(12,16),(15,13),(17,15),(14,18)]:
   spawn(i,f+'.'+factions[f][1],(95-u if i else u)+.5,(95-v if i else v)+.5)
 write(f'scripts/sunderstep_{a}_{b}.json',script)
make('The Wash. Earth and Fire converge on the Core from opposite ends of the valley.',['earth','fire'],False,540)
hq(0,'earth');hq(1,'fire')
orders=[]
for i in (0,1):
 for j in range(8):
  u,v=40.5+j%4*1.42,37.5-(j//4)*1.6+.4*(j%4)
  name=('earth.bruiser' if j<6 else 'earth.lancer') if not i else ('fire.slagfist' if j<6 else 'fire.magma_mortar')
  id=spawn(i,name,round(96-u if i else u,2),round(96-v if i else v,2))
  orders.append((i,id,round(u if i else 96-u,2),round(v if i else 96-v,2)))
for order in orders:go(*order)
write('scripts/sunderstep_wash.json',script)
make('Bench patrol. Follow the Earth column up the western bench and down the eastern landing.',['earth','fire'],False,1000)
hq(0,'earth');hq(1,'fire')
for j in range(6):spawn(0,'earth.bruiser',13+1.3*(j%3),30+1.4*(j//3))
for t,u,v in [(5,14,47),(205,23,65),(430,43,74),(665,59,68)]:
 for j in range(6):go(0,3+j,round(u+(j%3-1)*1.3,2),round(v+1.4*(j//3),2),t)
write('scripts/sunderstep_patrol.json',script)
make('At the spillway. Water defends the north ledge and Fire enters the wash from the east.',['water','fire'],False,720)
hq(0,'water');hq(1,'fire')
for x0,y0 in [(42.5,57.5),(46.5,58.5)]:spawn(0,'water.tidepool',x0,y0)
for x0,y0 in [(41.5,56.5),(49.5,56.5),(47.5,55.5)]:spawn(0,'water.tidecaller',x0,y0)
def wave(t,caster,u,v):c.append(dict(type='cast_wave',tick=t,issuer=0,unit=caster,x=str(round(u,3)),y=str(round(v,3)),sequence=len(c)))
orders=[]
for j in range(5):
 id=spawn(0,'water.shellback',42.5+1.42*j,52.5)
 orders.append((0,id,45+j*1.27,47.2,139))
for j in range(3):
 id=spawn(0,'water.ink_lobber' if j==1 else 'water.spoutling',44+1.8*j,53.6)
 orders.append((0,id,46+j*1.46,48.2,185))
for j in range(6):
 id=spawn(1,'fire.slagfist',52.4+1.48*(j//3),42.8+1.43*(j%3))
 orders.append((1,id,44+j,52,46))
for j in range(4):
 id=spawn(1,'fire.magma_mortar' if j%2 else 'fire.ember_slinger',55.6+1.35*(j//2),43.7+1.67*(j%2))
 orders.append((1,id,45+j,50,72))
wave(51,5,49,56)
wave(136,6,40,56)
wave(235,7,47.5,47.5)
for order in orders:go(*order)
c.sort(key=lambda o:o["tick"])
for i,o in enumerate(c):o["sequence"]=i
write('scripts/sunderstep_spillway.json',script)
# Two identical starts. Only the mortar orders differ.
for focus in (False, True):
 make('South spillway. Fire '+('attacks the Tidepools' if focus else 'contests the Core')+' while Water holds the riverbed.', ['water','fire'],False,1000)
 hq(0,'water');hq(1,'fire')
 for x,y in [(48.5,38.5),(53.5,38.5)]:spawn(0,'water.tidepool',x,y)
 spawn(0,'water.tidecaller',46.5,39.5)
 spawn(0,'water.tidecaller',54.5,40.5)
 spawn(0,'water.tidecaller',50.5,40.5)
 for j in range(4):spawn(0,'water.shellback',46.5+j*1.45,44.8)
 for j in range(2):spawn(0,'water.spoutling',47+j*2.8,43.3)
 for j in range(4):spawn(1,'fire.slagfist',46.5+j*1.45,52.8)
 for j in range(2):
  for m in range(5):spawn(1,'fire.magma_mortar',44.5+8*j+1.25*m,48.5+1.35*(m%2))
 wave(51,5,54,39.5)
 wave(136,6,46,40.5)
 wave(235,7,50.5,50.5)
 for j in range(4):go(1,14+j,46.5+j*1.45,45,130)
 for j in range(10):
  if focus:
   c.append(dict(type='attack_unit',tick=145,issuer=1,unit=18+j,target=3+j//5,sequence=len(c)))
  else:go(1,18+j,44.5+8*(j//5)+1.25*(j%5),46,145)
 c.sort(key=lambda o:o["tick"])
 for i,o in enumerate(c):o["sequence"]=i
 write('scripts/sunderstep_south_'+('pools' if focus else 'core')+'.json',script)
