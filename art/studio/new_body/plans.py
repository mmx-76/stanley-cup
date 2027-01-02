import json,sys
H=lambda yaw,at=0,face=None,clip="idle":dict(clip=clip,at=at,look=[0,0,0],head=True,up=.10,far=1.05,yaw=yaw,pitch=2,face=face or {})
B=lambda yaw,at=0,clip="idle":dict(clip=clip,at=at,look=[0,.95,0],far=4.3,yaw=yaw,pitch=3)
json.dump(dict(size=[620,720],fps=60,light=True,shots=[H(90),H(50),H(5),H(230),H(60,face=dict(shout=1)),H(60,face=dict(grin=1)),H(60,face=dict(hurt=1)),H(60,face=dict(strain=1)),B(90),B(50),B(0),B(250),B(60,.6),B(200,.6)]),open("show/look.json","w"))

C=lambda c,f,yaw=40:dict(clip=c,at=f/60,look=[0,.95,0],far=5.0,yaw=yaw,pitch=4,follow=True)
json.dump(dict(size=[620,620],fps=60,light=True,own_face=True,shots=[C(c,f) for c,f in [("idle",0),("punch",17),("punch",25),("punch",33),("kick",15),("kick",21),("kick",25),("slam",11),("slam",28),("slam",36),("uppercut",17),("uppercut",24),("uppercut",34),("uppercut",55)]]+[dict(C("kick",21),yaw=90),dict(C("slam",36),yaw=0)]),open("show/keys.json","w"))

Z=lambda c,f,yaw,look,far=1.6,pitch=6:dict(clip=c,at=f/60,look=look,far=far,yaw=yaw,pitch=pitch,follow=True)
json.dump(dict(size=[700,700],fps=60,light=True,own_face=True,shots=[Z("punch",26,40,[.1,1.25,0],2.0),Z("punch",26,220,[.1,1.25,0],2.0),Z("slam",28,40,[0,1.5,0],2.0),Z("kick",21,40,[.2,1.0,0],2.0),Z("kick",15,60,[0,.9,0],2.0),Z("uppercut",30,20,[0,1.1,0],2.4),Z("slam",45,0,[.3,.9,0],2.4),Z("idle",0,70,[0,1.3,0],1.5)]),open("show/near.json","w"))

L=dict(punch=77,kick=71,slam=97,uppercut=93); S=[dict(clip="idle",cut=True,frames=110,look=[0,0,0],head=True,up=.06,far=1.15,far2=1.0,yaw=125,yaw2=50,pitch=2),dict(clip="idle",cut=True,frames=100,look=[0,.95,0],far=4.2,yaw=95,yaw2=35,pitch=4)]
for c,y in (("punch",20),("kick",15),("slam",25),("uppercut",15)): S.append(dict(clip=c,cut=True,frames=L[c],look=[.15,1.0 if c!="uppercut" else 1.2,0],far=4.6 if c!="uppercut" else 5.4,yaw=y,yaw2=y+8,pitch=5,follow=True))
for c,y,a,n,lk in (("punch",48,.15,110,[.15,1.25,0]),("kick",50,.12,120,[.15,1.05,0]),("slam",40,.3,130,[.1,1.05,0]),("uppercut",45,.2,130,[0,1.3,0])): S.append(dict(clip=c,cut=True,**{"from":a},speed=.25,frames=n,look=lk,far=3.0,far2=2.7,yaw=y,yaw2=y-14,pitch=3,follow=True))
json.dump(dict(size=[1280,720],fps=60,light=True,own_face=True,shots=S),open("show/newfilm.json","w"))

B=lambda y,far=4.4,**k:dict(clip="idle",at=0,look=[0,.95,0],far=far,yaw=y,pitch=4,**k); H=lambda y:dict(clip="idle",at=0,look=[0,0,0],head=True,up=.06,far=1.15,yaw=y,pitch=2)
json.dump(dict(size=[600,700],fps=60,light=True,own_face=True,shots=[H(90),H(55),H(10),H(240),B(70),B(20),B(200)]+[dict(C(c,f),far=4.6) for c,f in [("punch",25),("kick",21),("slam",28),("slam",38),("uppercut",34)]]),open("show/q.json","w"))

Q=json.load(open("show/newfilm.json")); Q["size"]=[800,720]
for s_ in Q["shots"]:
    if s_.get("head"): s_.update(far=1.35,far2=1.2,up=.05)
json.dump(Q,open("show/qfilm.json","w"))
