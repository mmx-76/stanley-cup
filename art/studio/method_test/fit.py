import torch,numpy as np,time
from mhr import MHR
m=MHR.from_files(device=torch.device("cpu"),lod=1,folder="mhr/assets"); r=np.load("mhr/assets/rig.npz"); JN=[str(x) for x in r["joint_names"]]; PN=[str(x) for x in r["parameter_names"]][:204]; ix={n:i for i,n in enumerate(JN)}; px={n:i for i,n in enumerate(PN)}
z=np.load("t_old.npz"); N=[str(x) for x in z["names"]]; n_={n:i for i,n in enumerate(N)}; cv=lambda v: np.stack([v[...,0],v[...,2],-v[...,1]],-1); J=cv(z["J"]); C=np.array([[1,0,0],[0,0,1],[0,-1,0.]]); R=np.einsum("ij,abjk,lk->abil",C,z["R"],C)
use=[i for i,p in enumerate(PN) if 3<=i<68 and "flexible" not in p]; lo=np.full(204,-9.);hi=np.full(204,9.); lo[r["limit_parameter_index"]]=r["limit_min"]; hi[r["limit_parameter_index"]]=r["limit_max"]
P=[("l_uparm","l_lowarm","upperarm_l","lowerarm_l",3),("l_lowarm","l_wrist","lowerarm_l","hand_l",3),("l_wrist","l_middle1","hand_l","middle_01_l",1),("l_pinky1","l_index1","pinky_01_l","index_01_l",1),("l_upleg","l_lowleg","thigh_l","calf_l",3),("l_lowleg","l_foot","calf_l","foot_l",3),("l_foot","l_ball","foot_l","ball_l",1),("l_clavicle","l_uparm","clavicle_l","upperarm_l",1)]
P+=[tuple((q.replace("l_","r_",1) if k<2 else q[:-1]+"r") if k<4 else q for k,q in enumerate(p)) for p in P]; P+=[("r_upleg","l_upleg","thigh_r","calf_l",0),("r_uparm","l_uparm","upperarm_r","upperarm_l",2)]
P=[p for p in P if p[4]]; A=torch.tensor([ix[p[0]] for p in P]);B=torch.tensor([ix[p[1]] for p in P]); W=torch.tensor([p[4] for p in P]).float(); a_=[n_[p[2]] for p in P]; b_=[n_[p[3]] for p in P]
T=J[:,b_]-J[:,a_]; T=torch.tensor(T/np.linalg.norm(T,axis=-1,keepdims=True)).float()
def sk(pose):
    jp=m.character_torch.model_parameters_to_joint_parameters(torch.cat([pose,torch.zeros(len(pose),117)],1)); return m.character_torch.joint_parameters_to_skeleton_state(jp)
s0=sk(torch.zeros(1,204))[0]; pos0=s0[:,:3].detach().numpy(); 
body=[("c_head",(pos0[ix["l_eye"]]+pos0[ix["r_eye"]])/2-pos0[ix["c_head"]],"head"),("c_spine3",np.array([0,0,1.]),"spine_03"),("c_spine3",np.array([0,1.,0]),"spine_03"),("root",np.array([0,0,1.]),"pelvis"),("root",np.array([0,1.,0]),"pelvis"),("c_spine1",np.array([0,1.,0]),"spine_02"),("c_spine1",np.array([0,0,1.]),"spine_02")]
def rot(q,v): u=q[...,:3]; w=q[...,3:]; t=2*torch.cross(u,v.expand_as(u),dim=-1); return v+w*t+torch.cross(u,t,dim=-1)
q0=s0[:,3:7].detach()
def qinv(q): return torch.cat([-q[...,:3],q[...,3:]],-1)
L0=[rot(qinv(q0[ix[j]]),torch.tensor(v/np.linalg.norm(v)).float()) for j,v,_ in body]; BT=[torch.tensor(np.einsum("aij,j->ai",R[:,n_[b]],v/np.linalg.norm(v))).float() for j,v,b in body]
K=len(T); x=torch.zeros(K,len(use),requires_grad=True); opt=torch.optim.Adam([x],lr=.06); t0=time.time(); l_=torch.tensor(lo[use]).float(); h_=torch.tensor(hi[use]).float()
tags=[str(t) for t in z["tags"]]; same=torch.tensor([float(tags[i]==tags[i+1]) for i in range(K-1)])[:,None]
def full(): p=torch.zeros(K,204); return p.index_copy(1,torch.tensor(use),x)
for it in range(700):
    s=sk(full()); d=s[:,B,:3]-s[:,A,:3]; d=d/d.norm(dim=-1,keepdim=True); e=((d-T)**2).sum(-1)*W; loss=e.sum(1).mean()+sum(((rot(s[:,ix[j],3:7],L0[k])-BT[k])**2).sum(-1).mean()*1.0 for k,(j,_,_) in enumerate(body))+.002*(x**2).sum(1).mean()+2*(torch.relu(x-h_)**2+torch.relu(l_-x)**2).sum(1).mean()+.05*(((x[1:]-x[:-1])*same)**2).sum(1).mean()
    opt.zero_grad();loss.backward();opt.step()
    if it==450: opt.param_groups[0]["lr"]=.015
ang=torch.rad2deg(torch.acos((d*T).sum(-1).clamp(-1,1))); print("loss",float(loss),"sec",time.time()-t0)
for i in (0,1,2,3,4,20,80): print(tags[i],[(P[k][0],round(float(ang[i,k]))) for k in range(len(P)) if ang[i,k]>8])
p=full().detach()
for i,nm in enumerate(PN):
    if nm.endswith("_rz") and any(f in nm for f in("index","middle","ring","pinky")): p[5:,i]=1.2
def wrist(vv,ss,f=1.0):
    from scipy.spatial import ConvexHull
    g=[]
    e0,w0=ss[0][ix["l_lowarm"]],ss[0][ix["l_wrist"]]; d0=w0-e0; L=np.linalg.norm(d0); d0/=L; q=vv[0]-e0; t=q@d0/L; rr=np.linalg.norm(q-np.outer(q@d0,d0),axis=1); i=np.where((abs(t-f)<.035)&(rr<9))[0]
    for a,b in ((0,0),(1,3)):
        d=ss[a][ix["l_wrist"]]-ss[a][ix["l_lowarm"]]; d/=np.linalg.norm(d); u=np.cross(d,[0,1.,0]); u/=np.linalg.norm(u); w=np.cross(d,u); g.append(ConvexHull(np.stack([vv[a][i]@u,vv[a][i]@w],1)).volume)
    return round(g[1]/g[0]*100)
with torch.no_grad():
    vv=[];ss=[]
    for i in (0,3): a,b=m(torch.zeros(1,45),p[i:i+1],torch.zeros(1,72)); vv.append(a[0].numpy()); ss.append(b[0,:,:3].numpy())
    print("new wrist keeps %",[wrist(vv,ss,f) for f in (.8,.9,.97,1.0)])
# ---- the same punch, with the animator's layer on top: held wind-up, three-frame strike, hit pause, bigger pose, body leading, hand trailing
i0=tags.index("punch"); n=tags.count("punch"); q=p[i0:i0+n].numpy(); sj=sk(p[i0:i0+n]).detach().numpy()[:,:,:3]
reach={sd:sj[:,ix[sd+"_wrist"],2]-sj[:,ix[sd+"_uparm"],2] for sd in "lr"}; sd=max("lr",key=lambda k:np.ptp(reach[k])); hit=int(reach[sd].argmax()); wind=int(reach[sd][:hit].argmin()) if hit>1 else 0; print("punch hand",sd,"wind-up",wind,"hit",hit,"of",n)
neutral=q[0]; end=n-1
keys=[(0,0),(9,wind),(17,wind),(20,hit),(26,hit),(36,hit+(end-hit)*.25),(60,end)]
def at(a,u): u=np.clip(u,0,n-1); k=int(u); g=u-k; return a[k]*(1-g)+a[min(k+1,n-1)]*g
def src(t): return float(np.interp(t,[k[0] for k in keys],[k[1] for k in keys]))
def amp(t): return float(np.interp(t,[0,9,17,20,26,40,60],[1,1.35,1.45,1.35,1.30,1.1,1]))
def lag(nm):
    if nm.startswith("root") or "spine" in nm: return -2
    if "wrist" in nm or "lowarm" in nm: return 1
    return 0
up=[i for i,nm in enumerate(PN) if any(k in nm for k in ("spine","root_r","clavicle","uparm","elbow","lowarm","wrist","neck","head"))]; W2=[]
base=q[0].copy()
for t in range(70):
    f=np.zeros(204)
    for i in range(204):
        tt=np.clip(t-lag(PN[i]),0,60); v=at(q[:,i],src(tt)); f[i]=base[i]+(v-base[i])*amp(tt) if i in up else v
    f=np.minimum(np.maximum(f,np.where(lo>-8,lo,-9)),np.where(hi<8,hi,9)); W2.append(f)
W2=np.array(W2); k=np.array([.2,.6,.2])
# a small overshoot when he settles
set_=np.zeros(70); set_[36:]=np.exp(-np.arange(34)/7)*np.sin(np.arange(34)/3.2)*.06
for nm in ("spine_bend0","spine_bend1","spine_twist0","spine_twist1"): W2[:,px[nm]]+=set_
W2=torch.tensor(W2).float(); V2=[]
def plant(vs,js):      # the front foot stays where it is
    g=js[:,ix["l_ball"]] if sj[0,ix["l_ball"],2]>sj[0,ix["r_ball"],2] else js[:,ix["r_ball"]]; o=g-g[:1]; return vs-np.stack([o[:,0],0*o[:,0],o[:,2]],1)[:,None]
with torch.no_grad():
    r_=[m(torch.zeros(1,45),W2[i:i+1],torch.zeros(1,72)) for i in range(70)]; V2=plant(np.array([a[0].numpy() for a,_ in r_]),np.array([b[0,:,:3].numpy() for _,b in r_]))
V=[];U=[]
with torch.no_grad():
    for i in range(K):
        a,_=m(torch.zeros(1,45),p[i:i+1],torch.zeros(1,72)); b,_=m(torch.zeros(1,45),p[i:i+1],torch.zeros(1,72),apply_correctives=False); V.append(a[0].numpy());U.append(b[0].numpy())
V=np.array(V);U=np.array(U); V[i0:i0+n]=plant(V[i0:i0+n],sj); un=lambda v:np.stack([v[...,0],-v[...,2],v[...,1]],-1)/100
print("largest correction mm",[ (tags[i],round(float(np.linalg.norm(V[i]-U[i],axis=-1).max()*10))) for i in range(5)])
np.savez("t_new.npz",V=un(V).astype(np.float32),U=un(U).astype(np.float32),V2=un(V2).astype(np.float32),faces=m.faces.numpy(),tags=tags)
