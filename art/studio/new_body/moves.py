# attacks made the animator's way: strong key poses, then timing, then parts that lead and trail. moves.py <who> -> <who>_moves.npz
import sys,time; from core import *; from scipy.interpolate import PchipInterpolator
t00=time.time(); who=sys.argv[1]; shape=np.load(who+"_shape.npz")["p"][0]; torch.manual_seed(0); EX=["blink","shout","hurt","strain","smile","grin"]
use=[i for i,p in enumerate(PN) if i<68 and "flexible" not in p and not any(f in p for f in("index","middle","ring","pinky","thumb"))]; U_=torch.tensor(use); l_=torch.tensor(lo[use]).float();h_=torch.tensor(hi[use]).float()
size=torch.zeros(204); [size.__setitem__(i,float(shape[i])) for i,p in enumerate(PN) if "scale" in p or "flexible" in p]
for i,nm in enumerate(PN):      # closed fists
    if nm.endswith("_rz") and any(q in nm for q in("index","middle","ring","pinky")): size[i]=1.25
for s in "lr":
    for n,v in (("thumb1_ry",.5),("thumb2_rz",.7),("thumb3_rz",.7)): size[px[f"{s}_{n}"]]=float(np.clip(v,lo[px[f"{s}_{n}"]],hi[px[f"{s}_{n}"]]))
def thumbs():
    """The thumb lies across the first two fingers of a closed fist."""
    i_=[i for i,p in enumerate(PN) if "thumb" in p and "scale" not in p]; l=torch.tensor(lo[i_]).float(); h=torch.tensor(hi[i_]).float(); l=l.clamp(min=-1.5); h=h.clamp(max=1.5); x=torch.zeros(len(i_),requires_grad=True); o=torch.optim.Adam([x],lr=.05)
    for it in range(250):
        s=sk(size.index_copy(0,torch.tensor(i_),x)[None])[0]; L=20*(torch.relu(x-h)**2+torch.relu(l-x)**2).sum()+.02*(x**2).sum()
        for d in "lr": P=lambda n:s[ix[d+"_"+n],:3]; fr=(P("index2")+P("index3")+P("middle2")+P("middle3"))/4; bk=(P("index1")+P("middle1"))/2; u=(P("index3")+P("middle3")-P("index2")-P("middle2")); ou=fr-(bk+P("wrist"))/2; ou=ou-u*(ou@u)/(u@u); ou=ou/ou.norm(); L=L+((P("thumb_null")-(fr+ou*1.9))**2).sum()+.5*((P("thumb3")-((P("index2")+P("index3"))/2+ou*1.9))**2).sum()
        o.zero_grad(); L.backward(); o.step()
    print("thumbs",round(float(L.detach()),2)); size[i_]=x.detach()
thumbs(); full=lambda x: size.repeat(len(x),1).index_copy(1,U_,x)
s0=sk(torch.zeros(1,204))[0].detach(); inv=lambda q: torch.cat([-q[:3],q[3:]]); ax=lambda j,v: rot(inv(s0[ix[j],3:7]),torch.tensor(v).float()); FR={j:(ax(j,[0,0,1.]),ax(j,[0,1.,0])) for j in("root","c_spine3","c_head","l_foot","r_foot")}
q=size.clone()[None]; q[0,[i for i in range(204) if "scale" not in PN[i]]]=0; s1=sk(q)[0].detach(); f=float((s1[ix["root"],1]-s1[ix["l_ball"],1])/(s0[ix["root"],1]-s0[ix["l_ball"],1])); print("size against the plain body",round(f,3))
sf=sk(torch.tensor(np.load(who+"_shape.npz")["p"]))[0].detach(); sole=np.load("../"+who+"_src.npz")["boots_v"][:,2].min()*100; BH=float((sf[ix["l_ball"],1]+sf[ix["r_ball"],1])/2)-sole; print("ball of the foot above the sole, cm",round(BH,1))
for j_,b_,c_ in (("l_subtalar","l_ball","l_foot"),("r_subtalar","r_ball","r_foot"),("l_ball","l_ball","l_foot"),("r_ball","r_ball","r_foot")):      # where the shoe stands flat
    d_=(sf[ix[b_],:3]-sf[ix[c_],:3])*torch.tensor([1,0,1.]); iv=inv(sf[ix[j_],3:7]); FR[j_]=(rot(iv,d_/d_.norm()),rot(iv,torch.tensor([0,1.,0])))
def fu(yaw,lean,side=0):
    y,a,b=np.radians([yaw,lean,side]); Y=np.array([[np.cos(y),0,np.sin(y)],[0,1,0],[-np.sin(y),0,np.cos(y)]]); X=np.array([[1,0,0],[0,np.cos(a),-np.sin(a)],[0,np.sin(a),np.cos(a)]]); Z=np.array([[np.cos(b),-np.sin(b),0],[np.sin(b),np.cos(b),0],[0,0,1]]); M=Z@X@Y; return M@[0,0,1],M@[0,1,0]
G0=dict(hip=(0,82,-2),hp=(-38,5),ch=(-38,12),rw=(-15,127,16),lw=(9,130,35),re=(-29,107,2),le=(20,107,23),lb=(12,2,24),rb=(-13,2,-24),hd=(-8,6),rf=-55,lf=-5,rp=10,lp=0,fist=.9,fx={})
def k(b=G0,**c): return dict(b,**c)
K=dict(guard=G0, breath=k(hip=(0,80.5,-1),ch=(-38,15),rw=(-15,124,17),lw=(9,127,36),re=(-30,104,2),le=(21,104,23)),
 wind=k(hip=(-3,74,-20),hp=(-72,6),ch=(-100,2),rw=(-30,118,-58),lw=(10,130,34),re=(-34,126,-34),le=(22,118,14),lb=(10,2,28),rb=(-12,2,-28),hd=(-22,2),rf=-70,fx=dict(strain=.8)),
 hit=k(hip=(0,70,26),hp=(28,10),ch=(52,24),rw=(2,122,112),lw=(26,104,4),re=(-4,124,86),le=(34,104,-16),lb=(12,2,62),rb=(-12,4,-28),hd=(4,14),rf=-10,lf=5,rp=42,fx=dict(shout=1)),
 push=k(hip=(1,69,31),hp=(36,12),ch=(62,28),rw=(6,119,118),lw=(28,100,-4),re=(0,120,92),le=(36,100,-24),lb=(12,2,62),rb=(-12,5,-26),hd=(6,16),rf=0,lf=5,rp=42,fx=dict(shout=1)),
 back=k(hip=(0,77,14),hp=(-10,6),ch=(4,14),rw=(-12,118,62),lw=(18,120,30),re=(-26,104,36),le=(28,106,8),lb=(12,2,56),rb=(-12,2,-26),hd=(0,8),rf=-35,rp=20,fx=dict(strain=.5)),
 # a turning high kick
 kload=k(hip=(5,84,2),hp=(15,-4),ch=(-20,8),rw=(-16,124,24),lw=(12,128,30),re=(-30,106,10),le=(24,106,20),rk=(-6,92,38),rb=(-22,56,14),lb=(10,2,18),rf=None,lf=35,hd=(0,4),fx=dict(strain=.9)),
 khit=k(hip=(8,90,12),hp=(92,-22),ch=(62,-26),rw=(-30,104,-28),lw=(20,122,22),re=(-26,112,-6),le=(30,104,6),rk=(2,112,52),rb=(-2,126,92),lb=(10,2,16),rf=((.10,.22,1),(.30,1,-.25)),lf=95,hd=(18,-4),fx=dict(shout=1)),
 kthru=k(hip=(8,89,12),hp=(116,-18),ch=(86,-20),rw=(-34,98,-30),lw=(28,118,10),re=(-28,108,-8),le=(34,102,-6),rk=(20,106,48),rb=(36,112,80),lb=(10,2,16),rf=((.55,.10,.9),(.25,1,-.25)),lf=110,hd=(30,-2),fx=dict(shout=.8)),
 kdown=k(hip=(4,82,8),hp=(40,2),ch=(20,10),rw=(-18,116,20),lw=(16,124,32),re=(-32,100,8),le=(28,104,16),rk=(-4,70,36),rb=(-16,26,26),lb=(10,2,18),rf=None,lf=50,hd=(0,6),fx=dict(strain=.3)),
 # both fists overhead, then down through the floor
 sdip=k(hip=(0,68,-6),hp=(0,14),ch=(0,30),rw=(-13,82,22),lw=(13,82,22),re=(-28,94,2),le=(28,94,2),hd=(0,0),rf=-35,fx=dict(strain=.8)),
 sup=k(hip=(0,88,-8),hp=(0,-8),ch=(0,-22),rw=(-5,182,-14),lw=(5,182,-14),re=(-17,166,8),le=(17,166,8),lb=(11,2,24),rb=(-12,4,-24),hd=(0,-10),rf=-30,fx=dict(strain=1)),
 shit=k(hip=(0,57,26),hp=(0,32),ch=(0,64),rw=(-5,48,94),lw=(5,48,94),re=(-15,66,72),le=(15,66,72),lb=(14,2,62),rb=(-13,4,-26),hd=(0,34),rf=-12,lf=6,rp=50,fx=dict(shout=1)),
 ssink=k(hip=(0,53,30),hp=(0,36),ch=(0,70),rw=(-5,40,94),lw=(5,40,94),re=(-16,57,73),le=(16,57,73),lb=(14,2,62),rb=(-13,5,-25),hd=(0,36),rf=-8,lf=6,rp=50,fx=dict(shout=1)),
 srise=k(hip=(0,72,14),hp=(-14,16),ch=(-14,30),rw=(-14,92,54),lw=(14,94,58),re=(-27,88,30),le=(25,90,34),lb=(13,2,54),rb=(-13,2,-25),hd=(0,12),rf=-35,rp=24,fx=dict(strain=.4)),
 # a leaping uppercut
 uload=k(hip=(-3,56,2),hp=(-52,18),ch=(-82,26),rw=(-28,60,-6),lw=(10,108,34),re=(-36,82,-24),le=(24,92,20),lb=(12,2,30),hd=(-20,-6),rp=14,fx=dict(strain=1)),
 uhit=k(hip=(0,100,20),hp=(28,-6),ch=(62,-14),rw=(3,190,36),lw=(28,98,-2),re=(-2,162,34),le=(34,112,-20),lb=(12,14,8),rb=(-8,36,0),rk=(-6,82,42),rf=None,lf=None,hd=(10,-26),fx=dict(shout=1)),
 utop=k(hip=(0,122,26),hp=(44,-8),ch=(80,-16),rw=(6,212,36),lw=(32,118,-4),re=(2,184,36),le=(36,132,-22),lb=(12,38,8),rb=(-8,62,2),rk=(-6,104,46),rf=None,lf=None,hd=(14,-28),fx=dict(shout=1)),
 ufall=k(hip=(0,104,28),hp=(10,2),ch=(20,4),rw=(-22,150,46),lw=(26,128,24),re=(-28,134,22),le=(34,118,4),lb=(13,24,36),rb=(-12,24,4),rf=None,lf=None,hd=(0,10),fx=dict(strain=.3)),
 uland=k(hip=(0,58,24),hp=(-20,20),ch=(-20,34),rw=(-20,88,48),lw=(18,92,54),re=(-32,84,26),le=(30,86,32),lb=(13,2,46),rb=(-13,2,4),hd=(0,6),rf=-45,rp=16,fx=dict(strain=.7)))
ENDZ=lambda z:{n:(G0[n][0],G0[n][1],G0[n][2]+z) for n in("hip","rw","lw","re","le","lb","rb")}
K["end14"]=k(**ENDZ(14)); K["end26"]=k(**ENDZ(26)); K["ghome"]=G0
MV=dict(idle=[(0,"guard"),(40,"breath"),(80,"guard")],
 punch=[(0,"guard"),(13,"wind"),(21,"wind"),(24,"hit"),(32,"push"),(44,"back"),(62,"end14")],
 kick=[(0,"guard"),(12,"kload"),(17,"kload"),(21,"khit"),(28,"kthru"),(40,"kdown"),(56,"guard")],
 slam=[(0,"guard"),(10,"sdip"),(22,"sup"),(31,"sup"),(35,"shit"),(50,"ssink"),(64,"srise"),(82,"end26")],
 uppercut=[(0,"guard"),(13,"uload"),(20,"uload"),(24,"uhit"),(34,"utop"),(46,"ufall"),(54,"uland"),(60,"uland"),(78,"end26")])
JT=dict(hip=("root",2),lb=("l_ball",6),rb=("r_ball",6),rw=("r_wrist",3),lw=("l_wrist",2.5),re=("r_lowarm",.6),le=("l_lowarm",.6),rk=("r_lowleg",1),lk=("l_lowleg",1)); T=lambda a: torch.tensor(np.array(a)).float()
def solve(tg,x,its,lr,legs=False,same=None):
    x=x.clone().requires_grad_(True); opt=torch.optim.Adam([x],lr=lr); Z=torch.zeros(len(tg)); G={}; O={}; lift=lambda n,t: np.array(t[n])*f+(np.array([0,BH-2*f,0]) if n in("lb","rb") else np.array([0,4.,0]))
    for n,(j,w) in JT.items():
        on=T([float(t.get(n) is not None) for t in tg]); G[n]=(ix[j],w*on,T([lift(n,t) if t.get(n) is not None else np.zeros(3) for t in tg]))
    for j,n in (("root","hp"),("c_spine3","ch"),("c_head","hd")): q=[fu(*t[n]) for t in tg]; O[j]=(T([a for a,_ in q]),T([b for _,b in q]),torch.ones(len(tg)))
    for j,n,b in (("l_subtalar","lf","lp"),("r_subtalar","rf","rp"),("l_ball","lf",None),("r_ball","rf",None)):
        on=T([float(t[n] is not None) for t in tg]); q=[fu(t[n],t[b] if b else 0) if t[n] is not None and np.ndim(t[n])==0 else [np.array(w_)/np.linalg.norm(w_) for w_ in t[n]] if t[n] is not None else (np.array([0,0,1.]),np.array([0,1.,0])) for t in tg]; O[j]=(T([a for a,_ in q]),T([b_ for _,b_ in q]),on)
    start=x.detach().clone(); FT=T([t.get("fist",0) or 0 for t in tg]); FW=T([float(t.get("fist") is not None) for t in tg])
    for it in range(its):
        s=sk(full(x)); P=lambda j:s[:,ix[j],:3]; L=0
        for n,(j,w,g) in G.items():
            if legs and n in("rw","lw","re","le"): continue
            L=L+(w*((s[:,j,:3]-g)**2).sum(1)).mean()/100
        for j,(a,b,on) in O.items():
            L=L+6*(on*((rot(s[:,ix[j],3:7],FR[j][0])-a)**2).sum(1)).mean()
            L=L+6*((on if j[1]=="_" and j[0] in "lr" else 1)*((rot(s[:,ix[j],3:7],FR[j][1])-b)**2).sum(1)).mean()
        for sd in "lr": a=P(sd+"_wrist")-P(sd+"_lowarm"); b=P(sd+"_middle1")-P(sd+"_wrist"); L=L+2*(1-torch.nn.functional.cosine_similarity(a,b,dim=1)).mean()
        if not legs:
            for sd in "lr": a=P(sd+"_index1")-P(sd+"_pinky1"); L=L+1.0*(FW*(a[:,1]/a.norm(dim=1)-FT)**2).mean()
        L=L+20*(torch.relu(x-h_)**2+torch.relu(l_-x)**2).sum(1).mean()+.01*(x[:,3:]**2).sum(1).mean()
        if legs: L=L+3*((x-start)[:,3:]**2).sum(1).mean()+4*((((x-start)[1:]-(x-start)[:-1])**2).sum(1)*same).mean()
        opt.zero_grad();L.backward();opt.step()
        if it==int(its*.7): opt.param_groups[0]["lr"]=lr/5
    s=s.detach(); off={n:((s[:,j,:3]-g).norm(dim=1)*(w>0)).numpy() for n,(j,w,g) in G.items()}; return x.detach(),off,float(L.detach())
[K[n].update(fist=0) for n in("wind","hit","push")]; [K[n].update(fist=None) for n in("sup","shit","ssink","uhit","utop","uload")]; names=list(K); X,off,L=solve([K[n] for n in names],torch.zeros(len(K),len(use)),900,.06); print("keys solved",round(L,3),f"{time.time()-t00:.0f}s"); [print(" ",n,{q:round(float(v[i]),1) for q,v in off.items() if v[i]>5}) for i,n in enumerate(names) if any(v[i]>5 for v in off.values())]; X=X.numpy()
def lag(n):
    if n.startswith("root") or "upleg" in n or "knee" in n: return -1.5
    if "spine" in n: return -.8
    if "wrist" in n or "lowarm" in n: return .8
    return .5 if "elbow" in n else 0
OUT,TG,tags,ex=[],[],[],[]
for mv,tl in MV.items():
    tk=np.array([a for a,_ in tl],float); ids=[b for _,b in tl]; Y=np.array([X[names.index(n)] for n in ids]); last=int(tk[-1]); N=last+(1 if mv=="idle" else 15)
    for i in range(1,len(ids)):
        if ids[i]==ids[i-1]: Y[i]=Y[i-1]+(Y[i-1]-Y[i-2])*.10      # keeps creeping while it hangs
    fn=PchipInterpolator(tk,Y); lg=0 if mv=="idle" else 1; OUT.append(np.stack([fn(np.clip(np.arange(N)-lg*lag(PN[i]),0,last))[:,c] for c,i in enumerate(use)],1)); ki=[K[n] for n in ids]; fp={n:PchipInterpolator(tk,np.array([q[n] for q in ki],float)) for n in("hip","lb","rb","hp","ch","hd","rp","lp")}; fe=PchipInterpolator(tk,np.array([[q["fx"].get(e,0) for e in EX] for q in ki]))
    for t in range(N):
        u=min(t+lg,last); w=next(j for j in range(len(tk)-1) if tk[j]<=u<=tk[j+1]); z=(u-tk[w])/(tk[w+1]-tk[w]); a,b=ki[w],ki[w+1]; d={n:g(u) for n,g in fp.items()}
        for n in("lb","rb"):
            if a[n][1]<7 and b[n][1]<7: d[n]=np.array(a[n])*(1-z*z*(3-2*z))+np.array(b[n])*z*z*(3-2*z)+[0,.12*np.linalg.norm(np.subtract(b[n],a[n]))*4*z*(1-z),0]
        for n in("rf","lf"): d[n]=None if a[n] is None or b[n] is None or np.ndim(a[n])!=np.ndim(b[n]) else np.array(a[n])*(1-z)+np.array(b[n])*z if np.ndim(a[n]) else a[n]*(1-z)+b[n]*z
        TG.append(d); ex.append(np.clip(fe(min(t,last)),0,1)); tags.append(mv)
    if mv=="idle": ex[-50]=ex[-50]
O_=np.concatenate(OUT); tg=np.array(tags); same=torch.tensor((tg[1:]==tg[:-1]).astype(float)).float(); R,off,L=solve(TG,torch.tensor(O_).float(),160,.012,legs=True,same=same); print("every frame solved",len(R),round(L,3),f"{time.time()-t00:.0f}s"); print({q:(round(float(v.mean()),2),round(float(v.max()),2)) for q,v in off.items() if q in("lb","rb","hip")})
i=tg=="idle"; a=np.where(i)[0]; R=R.numpy(); R[a[-1]]=R[a[0]]; EXW=np.array(ex); b=a[0]+22; EXW[b:b+7,0]=[.5,1,1,1,.8,.4,.1]
p=full(torch.tensor(R).float()).numpy(); np.savez(who+"_moves.npz",p=p,tags=tg,ex=EXW); s=sk(torch.tensor(p))
for sd in "lr":      # do planted feet stay put?
    B=s[:,ix[sd+"_ball"],:3].numpy(); g=B[:,1]<5; st=np.linalg.norm(np.diff(B[:,[0,2]],axis=0),axis=1)*(tg[1:]==tg[:-1])*g[1:]*g[:-1]; print(sd,"foot, biggest step while down, cm a frame",st.max().round(2))
