# lineup.py [frames]: everyone finished so far, side by side
import json,sys,os
L=os.path.dirname(os.path.abspath(__file__)).replace("\\","/")
C=[("cal","idle",-1.75,18,.4),("tom","idle",-.45,8,.5),("luc","idle",.72,-6,.9),("ajay","idle",1.75,-16,1.4)]
json.dump(dict(size=[1920,1080],frames=int(sys.argv[1]),fov=24,look=[0,.98,0],far=6.6,yaw=-9 if int(sys.argv[1])>3 else 0,yaw2=9 if int(sys.argv[1])>3 else 0,cast=[dict(file=f"{L}/out/{w}/{w}_human.glb",clip=c,at=[x,0,0],turn=r,**{"from":t},face=dict(smile=.7)) for w,c,x,r,t in C]),open(L+"/show/lineup.json","w"))
