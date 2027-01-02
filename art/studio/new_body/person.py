# puts a friend together on the new body and writes out/<who>/<who>_new.glb. person.py <who> <poses.npz>
import sys; from core import *; from glb import Glb; from scipy.spatial import cKDTree; from scipy.sparse import csr_matrix,diags,vstack
sys.path.insert(0,".."); import head as H; from faces import LOOK,lin
who=sys.argv[1]; L=LOOK[who]; d=np.load(f"{who}_shape.npz"); a=np.load(f"../{who}_src.npz"); bare=np.load(f"../{who}_bare.npz"); pz=np.load(sys.argv[2] if len(sys.argv)>2 else f"{who}_moves.npz"); nj=len(JN); K=32
unit=lambda v:v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9)
def normals(v,t): q=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]); n=np.zeros_like(v); [np.add.at(n,t[:,k],q) for k in range(3)]; return unit(n)
# ---- the body where it was fitted, and how every joint sits there
pf=torch.tensor(d["p"]); lb=C.linear_blend_skinning; l1=np.load(HERE+"/assets/lod1.npz"); W=np.zeros((len(l1["base_shape"]),nj)); [np.add.at(W,(np.arange(len(W)),l1["skin_indices"][:,k]),l1["skin_weights"][:,k]) for k in range(8)]
def corr(p):
    with torch.no_grad(): return np.concatenate([m.pose_correctives_model.forward(joint_parameters=C.model_parameters_to_joint_parameters(torch.cat([q,torch.zeros(len(q),117)],1))).numpy() for q in torch.split(p,16)])
U=np.array([[1,0,0],[0,0,-1],[0,1,0.]])      # the body's own axes to ours
def mats(s): q=s[...,3:7]; x,y,z,w=np.moveaxis(q,-1,0); R=np.stack([1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w),2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w),2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)],-1).reshape(*q.shape[:-1],3,3); M=np.zeros((*q.shape[:-1],4,4)); M[...,:3,:3]=R*s[...,7][...,None,None]; M[...,:3,3]=s[...,:3]; M[...,3,3]=1; return M
with torch.no_grad(): Sf=sk(pf)[0].numpy()
inv=mats(r["inverse_bind_pose"].astype(float)[None])[0]; Mf=mats(Sf.astype(float)[None])[0]@inv
with torch.no_grad(): X0=C.blend_shape.forward(torch.cat([torch.tensor(d["s"]),torch.zeros(1,72)],1))[0].numpy()
tri=m.faces.numpy(); Cf=corr(pf)[0]; V=up((np.einsum("vj,jab->vab",W,Mf)@np.c_[X0+Cf,np.ones(len(X0))][...,None])[:,:3,0]); print("body rebuilt, off by mm",np.abs(V-d["v"]).max()*1000); N=normals(V,tri)
# ---- corrections for every frame, boiled down to a few shapes
P=torch.tensor(pz["p"]).float(); Q=corr(P); mean=Q.mean(0); q=(Q-mean).reshape(len(Q),-1); G=q@q.T; ev,eV=np.linalg.eigh(G); o=np.argsort(-ev)[:K]; co=eV[:,o]*np.sqrt(np.maximum(ev[o],1e-9)); ba=np.linalg.lstsq(co,q,rcond=None)[0]; z_=np.abs(co).max(0); co=co/z_; ba=(ba*z_[:,None]).reshape(K,-1,3); err=np.linalg.norm((q-co@ba.reshape(K,-1)).reshape(len(Q),-1,3),axis=-1); print("correction mm: largest",np.linalg.norm(Q,axis=-1).max().round(1)*10,"left out, worst",(err.max()*10).round(1),"mean",(err.mean()*10).round(2))
# ---- anything worn or added: where it hangs on the body
def hang(v,t,near=10,it=12,only=None,n=None):
    src=np.arange(len(V)) if only is None else np.where(only)[0]; n=normals(v,t) if n is None else n; dd,i=cKDTree(np.c_[V[src],N[src]*.03]).query(np.c_[v,n*.03],near); w=1/(dd+.002)**2; w/=w.sum(1,keepdims=True); T=csr_matrix((w.ravel(),(np.repeat(np.arange(len(v)),near),src[i].ravel())),(len(v),len(V)))
    key,uq,back=np.unique(np.round(v,5),axis=0,return_index=True,return_inverse=True); back=back.ravel(); e=back[np.r_[t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]]]; A=csr_matrix((np.ones(len(e)*2),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),(len(uq),len(uq))); A.data[:]=1; A=diags(1/np.maximum(np.asarray(A.sum(1)).ravel(),1))@A; T=T[uq]
    for _ in range(it): T=T*.5+(A@T)*.5
    T.data[T.data<1e-4]=0; T.eliminate_zeros(); T=diags(1/np.asarray(T.sum(1)).ravel())@T; return T[back]
def unpose(v,w,c): MM=np.einsum("vj,jab->vab",w,Mf); return np.linalg.solve(MM,np.c_[down(v),np.ones(len(v))][...,None])[:,:3,0]-c
g=Glb(); MW=Mf@np.linalg.inv(inv); CONV=np.eye(4); CONV[:3,:3]*=.01      # glTF: y up, metres
par=r["joint_parents"]; names=[{"root":"pelvis","c_head":"head"}.get(n,n) for n in JN]; nodes={}
def quat(R):
    from scipy.spatial.transform import Rotation as Ro; return Ro.from_matrix(R.reshape(-1,3,3)).as_quat().reshape(*R.shape[:-2],4)
def local(M):      # M: frames x joints x 4 x 4, world, already in metres
    Z=M.copy(); k=np.where(par>=0)[0]; Z[:,k]=np.linalg.inv(M[:,par[k]])@M[:,k]; s=np.linalg.norm(Z[...,:3,:3],axis=-2); R=quat(Z[...,:3,:3]/s[...,None,:])
    for i in range(1,len(R)): R[i]*=np.where((R[i]*R[i-1]).sum(-1,keepdims=True)<0,-1,1)
    return Z[...,:3,3],R,s
met=lambda M:(lambda X:(X.__setitem__((...,slice(0,3),3),X[...,:3,3]/100),X)[1])(M.copy())
with torch.no_grad(): SP=np.concatenate([sk(q).numpy() for q in torch.split(P,64)]).astype(float)
T_,R_,S_=local(met(mats(SP))); ib=met(inv); g.skeleton(names,par.tolist(),T_[0],R_[0],S_[0],ib); g.def_=dict(translation=T_[0],rotation=R_[0],scale=S_[0])
EX=["blink","shout","hurt","strain","smile","grin"]; pc=[f"pc{i}" for i in range(K)]
def put(name,v,t,Tr,mat,uv=None,col=None,shapes=None,n=None,rigid=None):
    """v in our fitted place. Tr: hangs on the body. shapes: list of moved v. rigid: one joint"""
    w=np.asarray(Tr@W) if rigid is None else np.eye(nj)[np.full(len(v),ix[rigid])]; c=Tr@Cf if rigid is None else np.zeros_like(v); x=unpose(v,w,c); q=x+(Tr@mean if rigid is None else 0); n0=normals(q,t) if n is None else unit(np.linalg.solve(np.einsum("vj,jab->vab",w,Mf)[:,:3,:3],(n@U)[...,None])[...,0])      # directions back to the body's axes
    sh,nm=[],[]
    if shapes: 
        for k,s in zip(EX,shapes): y=unpose(s,w,c)-x; sh.append((y/100,normals(q+y,t)-normals(q,t))); nm.append(k)
    if rigid is None and name!="hair":
        for k in range(K): y=Tr@ba[k].reshape(-1,3); sh.append((y/100,normals(q+y,t)-normals(q,t))); nm.append(pc[k])
    i=g.mesh(name,q/100,n0,t,np.arange(nj),w,mat,uv,col,sh,nm); nodes[i]=nm; return i
# ---- skin: the body without what clothes cover and without the old head
zc=1.562; near=cKDTree(bare["v"]); kept=np.zeros(len(bare["v"]),bool); kept[near.query(a["skin_v"])[1]]=True; kept&=bare["v"][:,2]<1.50; hide=~kept[near.query(V)[1]]&(V[:,2]<1.47); hands=W[:,[i for i,n in enumerate(JN) if any(q in n for q in("wrist","thumb","index","middle","ring","pinky","lowarm"))]].sum(1); hide|=(V[:,2]<1.02)&(V[:,2]>.25)&(hands<.05); import trimesh
cand=np.where((np.abs(V[:,0])<.42)&(V[:,2]>1.0)&(V[:,2]<1.60))[0]; o_=V[cand]-N[cand]*.012; loc,ri,_=trimesh.Trimesh(a["gilet_v"],a["gilet_t"],process=False).ray.intersects_location(o_,N[cand],multiple_hits=False); hide[cand[ri[np.linalg.norm(loc-o_[ri],axis=1)<.07]]]=True; 
for _ in range(3): sh0=hide.copy(); e_=tri[(~sh0[tri]).any(1)].ravel(); e_=e_[(V[e_][:,2]>1.42)&(np.abs(V[e_][:,0])<.13)]; hide[e_]=False
neckm=(V[:,2]>zc)&(np.abs(V[:,0])<.14); ft=tri[~(hide|neckm)[tri].all(1)]; ft=ft[~neckm[ft].any(1)]; us=np.unique(ft); at=-np.ones(len(V),int); at[us]=np.arange(len(us)); I=csr_matrix((np.ones(len(us)),(np.arange(len(us)),us)),(len(us),len(V)))
skin=g.material("skin",rough=.62); put("skin",V[us],at[ft],I,skin,col=np.tile(L["skin"],(len(us),1)))
# ---- our own head
FX=dict(blink=({},dict(blink=1.)),shout=(dict(open=1,up=.5,wide=.45),dict(brow=(-.016,.040))),hurt=(dict(open=.38,up=.3,wide=.5,smile=-.5),dict(brow=(-.002,-.036),blink=1.)),strain=(dict(open=.16,up=.5,wide=.75),dict(brow=(-.018,.046))),smile=(dict(smile=1,wide=.5),dict(brow=(.006,-.006))),grin=(dict(open=.34,up=.35,smile=1.1,wide=.6),dict(brow=(.012,-.004))))
k=L["size"]; axis=V[(V[:,2]>1.56)&(V[:,2]<1.60)&(np.abs(V[:,0])<.1)]; ny=(axis[:,1].min()+axis[:,1].max())/2; ny=np.median(axis[:,1]); print("neck middle",ny); O=np.array([0,L.get("y",-.066),L.get("z",1.720)]); place=lambda P:P*[k,-k,k]+O
tr=lambda F:np.array([q for f in F for q in ([(f[0],f[i+1],f[i]) for i in range(1,len(f)-1)])])      # y is mirrored, so turn the faces round
base=dict(L["head"]); S=H.finish(H.prepare(**base)); RG,SG=100,112; hp,hf,info=H.build(S,rings=RG,seg=SG); hv=place(hp); ht=tr(hf); hx=[place(H.build(dict(S,ex=FX[e][0]),rings=RG,seg=SG)[0]) for e in EX]
# the bottom rings slide onto the body's own neck
import trimesh
bm=trimesh.Trimesh(V,tri,process=False); nr=9; lo_=len(hv)-nr*SG; c=np.array([0,-.032,0])
for i in range(nr):
    s=slice(lo_+i*SG,lo_+(i+1)*SG); z=hv[s][:,2].mean(); zz=1.578-(i*.0030); t=np.clip((i+1)/6,0,1); t=t*t*(3-2*t); dr=hv[s]-hv[s].mean(0); dr[:,2]=0; dr=unit(dr); o_=np.repeat([[0,-.030,zz]],SG,0); loc,ri,_=bm.ray.intersects_location(o_,dr,multiple_hits=False); hit=hv[s].copy(); hit[ri]=loc; new=hit+dr*(.0016-.0026*(i==nr-1)); old=hv[s].copy(); old[:,2]=zz; hv[s]=old*(1-t)+new*t
def calm(x,it=14):
    a_=info["bag"]//SG; Z=x[info["bag"]:].reshape(-1,SG,3).copy(); n=len(Z); w_=np.zeros(n); w_[n-nr-9:n-3]=1; w_[n-nr-9:n-nr-6]=[.25,.5,.75]; w_=w_[:,None,None]*.6
    for _ in range(it): A_=(np.roll(Z,1,1)+np.roll(Z,-1,1)+np.concatenate([Z[:1],Z[:-1]])+np.concatenate([Z[1:],Z[-1:]]))/4; Z=Z*(1-w_)+A_*w_
    x[info["bag"]:]=Z.reshape(-1,3)
for x in hx: x[lo_:]=hv[lo_:]
for x in [hv,*hx]: calm(x)
Th=hang(hv,ht,it=4,only=(V[:,2]>1.40)&(np.abs(V[:,0])<.14)); hw=np.asarray(Th@W)
def headput(name,v,t,mat,col=None,shapes=None,uv=None,n=None): return put(name,v,t,None,mat,uv,col,shapes,n,rigid="c_head")
# skin of the head: rigid above, handing over to the neck below
mix=np.clip((hv[:,2]-1.530)/.055,0,1); mix=mix*mix*(3-2*mix); mix[:lo_]=np.maximum(mix[:lo_],np.clip((-hv[:lo_,1]-.02)/.05,0,1)); E=np.eye(nj)[ix["c_head"]]; w=hw*(1-mix[:,None])+E*mix[:,None]; x=unpose(hv,w,0); nn=normals(x,ht); u=hp
skinC=np.array(L["skin"]); bl=np.array(L["blush"]); lipc=np.array(L["lip"]); gs=lambda c,r_:np.exp(-(((np.abs(u[:,0])-c[0])/r_[0])**2+((u[:,2]-c[1])/r_[1])**2))*(u[:,1]>.05); cb=np.clip(.40*gs((.17,-.20),(.07,.05))+.35*gs((0,-.215),(.035,.03)),0,1)[:,None]; col=skinC*(1-cb)+bl*cb
rr=np.maximum(0,np.arange(len(u))-info["bag"])//SG; lz=np.clip(1-np.abs(rr-4)/7.,0,1)*(rr<12)*.60; lz=lz[:,None]; col=col*(1-lz)+lipc*lz; ins=np.arange(len(u))<info["bag"]; col[ins]=(.045,.008,.008); rim=(rr<=1)&~ins; col[rim]=(.030,.008,.006)
from people_hair import line; az=np.degrees(np.arctan2(np.abs(u[:,0]),u[:,1]+.06)); up_=(u[:,2]-S["eye"][1])*k-.012-np.interp(az,*zip(*line(who)))-.006; sc=np.clip(up_/.010,0,1)*(u[:,2]>-.45); sc[:info["bag"]]=0; col=col*(1-sc[:,None])+np.array(lin("1a1413"))*sc[:,None]
sh=[((unpose(e,w,0)-x)/100,normals(unpose(e,w,0),ht)-nn) for e in hx]; i=g.mesh("headskin",x/100,nn,ht,np.arange(nj),w,skin,None,col,sh,EX); nodes[i]=EX
for sd in(1,-1): p_,f_=H.ear(S,sd); p_=place(p_); cc=np.tile(skinC*.97+bl*.03,(len(p_),1)); headput("ear",p_,tr(f_),skin,cc)
teeth=lambda e:place(H.teeth(dict(S,ex=e))[0]+[0,0,0]); tp,tf=H.teeth(S); tp=place(tp); tp=tp*[.80,1,1]+[0,.0028,.0012]; tp0=(tp-tp.mean(0))*[.7,.3,.4]+tp.mean(0)+[0,.045,.006]; headput("teeth",tp0,tr(tf),g.material("teeth",(.86,.85,.82),.4),None,[tp if FX[e][0].get("open") else tp0 for e in EX])
mt=dict(white=g.material("white",(.90,.90,.89),.35),iris=g.material("iris",L["iris"],.3),pupil=g.material("pupil",(.008,.007,.007),.2),glint=g.material("glint",(1,1,1),.3),lash=g.material("lash",L["lash"],.8),brow=g.material("brow",L["brow"],.8)); kit=dict(L["eyes"],whole=True,lift=2.); R0=H.eyes(S,**kit); RX=[H.eyes(S,**kit,**FX[e][1]) for e in EX]
for j,(n,p_,f_) in enumerate(R0):
    f_=tr(f_); f_=f_[:] ; q=place(p_); 
    if (normals(q,f_)[:,1].mean()>0): f_=f_[:,::-1]
    mv=[place(s[j][1]) for s in RX]
    if n in("iris","pupil","glint"): mv=[y+([0,.02,0] if FX[e][1].get("blink") else [0,0,0]) for y,e in zip(mv,EX)]
    headput(n,q,f_,mt[n],None,mv)
h=np.load(f"../{who}_hair.npz"); uq=h["t"].ravel(); hm=g.material("hair_sheets",(1,1,1),.55,g.image("../lock_atlas.png",name="locks"),cut=.35); fl=h["uv"].reshape(-1,2)*[1,-1]+[0,1]; headput("hair",h["v"][uq]+O,np.arange(len(uq)).reshape(-1,3),hm,h["c"][uq],None,fl,h["n"].reshape(-1,3))
# ---- clothes: moved by as much as the new body differs from the old one there, and hung on the new body
bv=bare["v"]; bf=bare["f"]; bt=np.r_[bf[:,:3],bf[:,[0,2,3]]]; bn=normals(bv,bt); hh,ii=cKDTree(np.c_[V,N*.03]).query(np.c_[bv,bn*.03],4); sh_=((V[ii]-bv[:,None])*bn[:,None]).sum(-1).mean(1); tb=cKDTree(bv)
cloth=g.material("cloth",(1,1,1),.85,g.image(f"../out/{who}/{who}_cloth.png",name="cloth")); badge=g.material("badge",(1,1,1),.75,g.image(f"../out/{who}/badge.png",name="badge"))
mats_=dict(gilet=g.material("gilet",(1,1,1),.8),boots=g.material("boots",(1,1,1),.7),gold=g.material("gold",(1,1,1),.3,metal=.7),clothes=cloth,badge=badge)
BM=trimesh.Trimesh(V,tri,process=False)
def clear(v,t,gap):
    """No cloth inside the skin: push it out, softly."""
    e=np.r_[t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]]; A=csr_matrix((np.ones(len(e)*2),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),(len(v),)*2); A.data[:]=1; A=diags(1/np.maximum(np.asarray(A.sum(1)).ravel(),1))@A; T_s=cKDTree(V)
    for _ in range(4):
        _,i=T_s.query(v,3); d=((v[:,None]-V[i])*N[i]).sum(-1).mean(1); near_=np.linalg.norm(v-V[i[:,0]],axis=1)<.05; need=np.maximum(gap-d,0)*near_; n_=need.copy()
        for _ in range(6): n_=np.maximum(need,A@n_)
        v=v+N[i[:,0]]*np.minimum(n_,.03)[:,None]
    return v
for n in ("gilet","clothes","boots","gold","badge"):
    v=a[n+"_v"]; t=a[n+"_t"]; dd,i=tb.query(v,24); w_=1/(dd+.01); w_/=w_.sum(1,keepdims=True); v=v+((bn*sh_[:,None])[i]*w_[...,None]).sum(1); v=clear(v,t,.005 if n=="gilet" else .003) if n in("gilet","clothes") else v; Tt=hang(v,t,it=(70 if n=="gilet" else 14 if n=="clothes" else 2),only=(V[:,2]<1.53))
    if n=="badge": v=v+[0,-.004,0]
    if n+"_uv" in a.files: uq=t.ravel(); v=v[uq]; Tt=Tt[uq]; uv=a[n+"_uv"].reshape(-1,2)*[1,-1]+[0,1]; nv=normals(a[n+"_v"]*0+np.array(a[n+"_v"]),t)[uq]; key,f0,back=np.unique(np.round(np.c_[v,uv],5),axis=0,return_index=True,return_inverse=True); v=v[f0]; uv=uv[f0]; Tt=Tt[f0]; nv=nv[f0]; t=back.ravel().reshape(-1,3); put(n,v,t,Tt,mats_[n],uv,None,None,nv)
    else: put(n,v,t,Tt,mats_[n],None,a[n+"_c"] if n+"_c" in a.files else None)
# ---- clips
tags=pz["tags"]; EXW=pz["ex"] if "ex" in pz.files else np.zeros((len(P),6))
for c in dict.fromkeys(tags.tolist()):
    i=np.where(tags==c)[0]; g.clip(c,np.arange(len(i))/60,T_[i],R_[i],S_[i],{n_:np.concatenate([EXW[i][:,[EX.index(q) for q in nm if q in EX]],co[i]] if any(q.startswith("pc") for q in nm) and any(q in EX for q in nm) else [co[i]] if nm and nm[0].startswith("pc") else [EXW[i]],1) for n_,nm in nodes.items() if nm})
import os; os.makedirs(f"../out/{who}",exist_ok=True); g.save(f"../out/{who}/{who}_new.glb"); print("MB",len(g.b)/1e6,"triangles",sum(g.g["accessors"][q["primitives"][0]["indices"]]["count"]//3 for q in g.g["meshes"]))
