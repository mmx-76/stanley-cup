# body.py: a plan for whole-body looks; the same for everyone but Tom
import json
S=[dict(rest=True,look=[0,.95,0],far=4.0,yaw=y,pitch=3,face={}) for y in (90,50,0,-90)]+[dict(clip=c,at=t,look=[0,.95,0],far=4.0,yaw=y,pitch=3,face=f) for c,t,y,f in (("idle",.5,55,{}),("idle",.5,-125,{}),("punch",.45,35,{"strain":1}),("run",.3,40,{}),)]
json.dump(dict(size=[720,900],fps=60,shots=S),open('show/body.json','w'))
