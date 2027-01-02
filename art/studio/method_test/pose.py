# an attack made the animator's way: a few strong key poses, then timing, then parts that lead and trail
import torch,numpy as np
from mhr import MHR
from scipy.interpolate import PchipInterpolator
m=MHR.from_files(device=torch.device("cpu"),lod=1,folder="mhr/assets"); r=np.load("mhr/assets/rig.npz"); JN=[str(x) for x in r["joint_names"]]; PN=[str(x) for x in r["parameter_names"]][:204]; ix={n:i for i,n in enumerate(JN)}
lo=np.full(204,-9.);hi=np.full(204,9.); lo[r["limit_parameter_index"]]=r["limit_min"]; hi[r["limit_parameter_index"]]=r["limit_max"]; lo[:3]=-999;hi[:3]=999
use=[i for i,p in enumerate(PN) if i<68 and "flexible" not in p]; l_=torch.tensor(lo[use]).float();h_=torch.tensor(hi[use]).float()
def sk(p): return m.character_torch.joint_parameters_to_skeleton_state(m.character_torch.model_parameters_to_joint_parameters(torch.cat([p,torch.zeros(len(p),117)],1)))
def rot(q,v): u=q[...,:3]; w=q[...,3:]; v=v.expand_as(u); t=2*torch.cross(u,v,dim=-1); return v+w*t+torch.cross(u,t,dim=-1)
s0=sk(torch.zeros(1,204))[0].detach(); inv=lambda q: torch.cat([-q[:3],q[3:]]); ax=lambda j,v: rot(inv(s0[ix[j],3:7]),torch.tensor(v).float())
FR={j:(ax(j,[0,0,1.]),ax(j,[0,1.,0])) for j in ("root","c_spine3","c_head","l_foot","r_foot")}; print({j:s0[ix[j],:3].numpy().round(1).tolist() for j in ("root","l_uparm","l_lowarm","l_wrist","l_ball","c_head")})
def fu(yaw,lean,side=0):      # forward and up, after leaning forward and turning
    y,a,b=np.radians([yaw,lean,side]); Y=np.array([[np.cos(y),0,np.sin(y)],[0,1,0],[-np.sin(y),0,np.cos(y)]]); X=np.array([[1,0,0],[0,np.cos(a),-np.sin(a)],[0,np.sin(a),np.cos(a)]]); Z=np.array([[np.cos(b),-np.sin(b),0],[np.sin(b),np.cos(b),0],[0,0,1]]); M=Z@X@Y; return M@[0,0,1],M@[0,1,0]
K=dict(   # hips at, hips turn/lean, chest turn/lean, right wrist, left wrist, right elbow, left elbow, left ball, right ball, head turn/lean, which way the right foot points
 guard=dict(hip=(0,84,-4),hp=(-38,4),ch=(-38,10),rw=(-16,128,14),lw=(8,131,33),re=(-30,108,0),le=(20,108,22),lb=(10,2,26),rb=(-12,2,-26),hd=(-8,6),rf=-55),
 wind=dict(hip=(-3,74,-20),hp=(-72,6),ch=(-100,2),rw=(-30,118,-58),lw=(10,130,34),re=(-34,126,-34),le=(22,118,14),lb=(10,2,28),rb=(-12,2,-28),hd=(-22,2),rf=-70),
 hit=dict(hip=(0,70,26),hp=(28,10),ch=(52,24),rw=(2,122,112),lw=(26,104,4),re=(-4,124,86),le=(34,104,-16),lb=(12,2,62),rb=(-12,4,-28),hd=(4,14),rf=-10),
 push=dict(hip=(1,69,31),hp=(36,12),ch=(62,28),rw=(6,119,118),lw=(28,100,-4),re=(0,120,92),le=(36,100,-24),lb=(12,2,62),rb=(-12,5,-26),hd=(6,16),rf=0),
 back=dict(hip=(0,77,14),hp=(-10,6),ch=(4,14),rw=(-12,118,62),lw=(18,120,30),re=(-26,104,36),le=(28,106,8),lb=(12,2,56),rb=(-12,2,-26),hd=(0,8),rf=-35),
 end=dict(hip=(0,83,10),hp=(-38,4),ch=(-38,10),rw=(-16,127,28),lw=(8,130,47),re=(-30,107,14),le=(20,107,36),lb=(10,2,40),rb=(-12,2,-12),hd=(-8,6),rf=-55))
T=lambda a: torch.tensor(np.array(a)).float()
def solve(tg,x,its,lr,smooth=0,legs=False):
    x=x.clone().requires_grad_(True); opt=torch.optim.Adam([x],lr=lr); G={k:T([t[k] for t in tg]) for k in ("hip","rw","lw","re","le","lb","rb")}; O={}
    for j,k in (("root","hp"),("c_spine3","ch"),("c_head","hd")): q=[fu(*t[k]) for t in tg]; O[j]=(T([a for a,_ in q]),T([b for _,b in q]))
    O["l_foot"]=(T([fu(0,0)[0]]*len(tg)),None); O["r_foot"]=(T([fu(t["rf"],0)[0] for t in tg]),None); start=x.detach().clone()
    for it in range(its):
        p=torch.zeros(len(tg),204).index_copy(1,torch.tensor(use),x); s=sk(p); P=lambda j:s[:,ix[j],:3]; L=0
        for j,k,w in (("root","hip",2),("l_ball","lb",6),("r_ball","rb",6),*(() if legs else (("r_wrist","rw",3),("l_wrist","lw",2),("r_lowarm","re",.5),("l_lowarm","le",.5)))): L=L+w*((P(j)-G[k])**2).sum(1).mean()/100
        for j,(f,u) in O.items():
            L=L+6*((rot(s[:,ix[j],3:7],FR[j][0])-f)**2).sum(1).mean()
            if u is not None: L=L+6*((rot(s[:,ix[j],3:7],FR[j][1])-u)**2).sum(1).mean()
        for sd in "lr": a=P(sd+"_wrist")-P(sd+"_lowarm"); b=P(sd+"_middle1")-P(sd+"_wrist"); L=L+2*(1-torch.nn.functional.cosine_similarity(a,b,dim=1)).mean()
        a=P("r_index1")-P("r_pinky1"); L=L+1.0*((a[:,1]/a.norm(dim=1))**2).mean()*(0 if legs else 1)
        L=L+20*(torch.relu(x-h_)**2+torch.relu(l_-x)**2).sum(1).mean()+.01*(x[:,3:]**2).sum(1).mean()
        if legs: L=L+3*((x-start)[:,3:]**2).sum(1).mean()
        if smooth: L=L+smooth*((x[2:]-2*x[1:-1]+x[:-2])[:,3:]**2).sum(1).mean()
        opt.zero_grad();L.backward();opt.step()
        if it==int(its*.7): opt.param_groups[0]["lr"]=lr/5
    print("left over",round(float(L.detach()),3),"wrist off by cm",(P("r_wrist")-G["rw"]).detach().norm(dim=1).numpy().round(1)[:8],"ball",(P("l_ball")-G["lb"]).detach().norm(dim=1).numpy().round(1)[:8]); return x.detach()
names=list(K); X=torch.zeros(len(K),len(use)); X=solve([K[n] for n in names],X,1500,.05).numpy()
# timing, 60 a second: ease into the wind-up, hang, three frames to the hit, hold, sink in, come back
tk=[0,13,21,24,32,44,62]; ids=["guard","wind","wind","hit","push","back","end"]; Y=np.array([X[names.index(n)] for n in ids]); Y[2]=Y[1]+(Y[1]-Y[0])*.10      # keeps creeping back while it hangs
f=PchipInterpolator(np.array(tk),Y); g=[PchipInterpolator(np.array(tk),np.array([K[n][k] for n in ids],float)) for k in ("hip","lb","rb")]
def lag(n):
    if n.startswith("root") or "upleg" in n or "knee" in n: return -1.5
    if "spine" in n: return -.8
    if "wrist" in n or "lowarm" in n: return .8
    if n[2:]in("elbow_bend",): return .5
    return 0
N=78; out=np.stack([f(np.clip(np.arange(N)-lag(PN[i]),0,62))[:,c] for c,i in enumerate(use)],1); tg=[]
for t in range(N):
    u=np.clip(t+1,0,62); d=dict(K["guard"]); d["hip"],d["lb"],d["rb"]=[q(u) for q in g]
    w=next((j for j in range(len(tk)-1) if tk[j]<=u<=tk[j+1])); z=(u-tk[w])/(tk[w+1]-tk[w]); a,b=K[ids[w]],K[ids[w+1]]
    for s in ("lb","rb"): d[s]=np.array(d[s])+[0,0.12*np.linalg.norm(np.subtract(b[s],a[s]))*4*z*(1-z),0]
    for k in ("hp","ch","hd"): d[k]=tuple(np.array(a[k])*(1-z)+np.array(b[k])*z)
    d["rf"]=a["rf"]*(1-z)+b["rf"]*z; tg.append(d)
# the feet must not slide: solve the legs again on every frame, and leave the upper body as posed
idx=[c for c,i in enumerate(use) if i<6 or "leg" in PN[i] or "knee" in PN[i] or "foot" in PN[i] or "ball" in PN[i]]
start=torch.tensor(out).float(); res=solve(tg,start,260,.01,smooth=0,legs=True); res2=start.clone(); res2[:,idx]=res[:,idx]; res2=res
p=torch.zeros(N,204).index_copy(1,torch.tensor(use),res2)
for i,nm in enumerate(PN):
    if nm.endswith("_rz") and any(q in nm for q in("index","middle","ring","pinky")): p[:,i]=1.25
with torch.no_grad(): V=np.array([m(torch.zeros(1,45),p[i:i+1],torch.zeros(1,72))[0][0].numpy() for i in range(N)])
np.savez("t_pose.npz",V=(np.stack([V[...,0],-V[...,2],V[...,1]],-1)/100).astype(np.float32))
