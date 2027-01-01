# waist.py <person>: a plan that looks at the waist in every move; then a sheet
import json,sys
L=dict(idle=1.6,run=.66,walk=1.3,combo=3.0,smash_side=2.0,jab1=.43,jab2=.53,punch=1.0,hook=.46,hurt=.33,jump=1.3,fall=2.4,roll=1.4,dance=1.0,block=1.2,lose=2.3)
S=[]
for c,l in L.items():
    for k in range(3 if c not in("combo","smash_side") else 6):
        n=3 if c not in("combo","smash_side") else 6; S.append(dict(clip=c,at=l*(k+.5)/n,look=[0,1.0,0],far=3.0,yaw=35 if k%2==0 else 140,pitch=5,waist=True))
json.dump(dict(size=[420,420],fps=60,shots=S),open('show/waist.json','w')); print(len(S))
