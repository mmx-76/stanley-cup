# carries our key-pose attacks over to the artist's own skeleton: same turns, legs re-solved so planted feet stay planted
import numpy as np; from scipy.spatial.transform import Rotation as Ro; import os
H=os.path.dirname(os.path.abspath(__file__))+"/"
def unit(a): return a/np.linalg.norm(a,axis=-1,keepdims=True)
def frame(a,b): a=unit(a); b=unit(b-a*(b*a).sum(-1,keepdims=True)); return np.stack([a,b,np.cross(a,b)],-1)
def turn(a,b):      # smallest turn taking a to b
    a=unit(a);b=unit(b); c=np.cross(a,b); w=1+(a*b).sum(-1,keepdims=True); return Ro.from_quat(np.concatenate([c,w],-1)).as_matrix()
def motion(src):
    d=np.load(H+"mhr_motion.npz"); JN=[str(x) for x in d["names"]]; mi={n:i for i,n in enumerate(JN)}; s=d["s"].astype(float); pos=lambda q,n:q[...,mi[n],:3]/100; rm=lambda q,n:Ro.from_quat(q[...,mi[n],3:7]).as_matrix(); ref=d["ref"].astype(float); flat=d["flat"].astype(float)
    N=src["names"]; U={n:i for i,n in enumerate(N)}; B=np.linalg.inv(src["inv"]); P0=B[:,:3,3]; R0=np.array([Ro.from_matrix(b[:3,:3]/np.cbrt(np.linalg.det(b[:3,:3]))).as_matrix() for b in B]); up=lambda n:P0[U[n]]; n=len(s); G=np.repeat(R0[None],n,0); par=src["par"]
    M=dict(pelvis="root",spine_01="c_spine1",spine_02="c_spine2",spine_03="c_spine3",neck_01="c_neck",Head="c_head"); A={k:np.eye(3) for k in M}
    for d_,m in (("_l","l_"),("_r","r_")):
        lat_m=pos(ref,m+"index1")-pos(ref,m+"pinky1"); lat_u=up("index_01"+d_)-up("pinky_01"+d_)
        for a,b,c,e in (("clavicle","clavicle","uparm","upperarm"),("upperarm","uparm","lowarm","lowerarm"),("thigh","upleg","lowleg","calf"),("calf","lowleg","foot","foot")): M[a+d_]=m+b; A[a+d_]=turn(pos(ref,m+c)-pos(ref,m+b),up(e+d_)-up(a+d_))
        for a,b,c,e in (("lowerarm","lowarm","wrist","hand"),("hand","wrist","middle1","middle_01")): M[a+d_]=m+b; A[a+d_]=frame(up(e+d_)-up(a+d_),lat_u)@frame(pos(ref,m+c)-pos(ref,m+b),lat_m).T
        for f in ("index","middle","ring","pinky","thumb"):
            for k in (1,2,3):
                a=f"{f}_0{k}{d_}"; M[a]=f"{m}{f}{k}"; j=min(k,2); X=A["hand"+d_]@unit(pos(ref,f"{m}{f}{j+1}")-pos(ref,f"{m}{f}{j}")); A[a]=turn(X,up(f"{f}_0{j+1}{d_}")-up(f"{f}_0{j}{d_}"))@A["hand"+d_]
        h=np.array([1,0,1.]); u=np.array([0,1.,0]); A_=frame((up("ball"+d_)-up("foot"+d_))*h,u)@frame((pos(flat,m+"ball")-pos(flat,m+"foot"))*h,u).T
        for a,b in (("foot","subtalar"),("ball","ball")): M[a+d_]=m+b; A[a+d_]=A_
    for a,b in M.items():
        r=flat if a[:4] in("foot","ball") else ref; G[:,U[a]]=rm(s,b)@rm(r,b).T@A[a].T@R0[U[a]]
    L=np.zeros((len(N),3)); [L.__setitem__(i,R0[par[i]].T@(P0[i]-P0[par[i]]) if par[i]>=0 else P0[i]) for i in range(len(N))]
    kids=[i for i,q in enumerate(N) if q not in M and par[i]>=0]; order=[]; 
    while len(order)<len(N): order+=[i for i in range(len(N)) if i not in order and (par[i]<0 or par[i] in order)]
    lu=np.linalg.norm(up("calf_l")-up("thigh_l"))+np.linalg.norm(up("foot_l")-up("calf_l")); lm=np.linalg.norm(pos(ref,"l_lowleg")-pos(ref,"l_upleg"))+np.linalg.norm(pos(ref,"l_foot")-pos(ref,"l_lowleg")); k=lu/lm; fl=min(pos(s,"l_ball")[:,1].min(),pos(s,"r_ball")[:,1].min()); print("leg size against the other body",round(k,3))
    def fk():
        X=np.zeros((n,len(N),3))
        for i in order:
            if par[i]<0: X[:,i]=P0[i]; continue
            if i in kids and N[i]!="root": G[:,i]=G[:,par[i]]@(R0[par[i]].T@R0[i])
            X[:,i]=X[:,par[i]]+np.einsum("nab,b->na",G[:,par[i]],L[i])
        return X
    Y=lambda q: np.stack([q[:,0]*k,(q[:,1]-fl)*k+up("ball_l")[1],q[:,2]*k],1)
    hip=Y((pos(s,"l_upleg")+pos(s,"r_upleg"))/2); X=fk(); pel=X[:,U["pelvis"]]+hip-(X[:,U["thigh_l"]]+X[:,U["thigh_r"]])/2; short=0
    T=np.repeat(L[None],n,0); T[:,U["pelvis"]]=np.einsum("ab,nb->na",R0[0].T,pel-P0[0]); X=X+(pel-X[:,U["pelvis"]])[:,None]
    for d_,m in (("_l","l_"),("_r","r_")):
        a,b,c=U["thigh"+d_],U["calf"+d_],U["foot"+d_]; ball=Y(pos(s,m+"ball")); goal=ball-np.einsum("nab,b->na",G[:,c],R0[c].T@(up("ball"+d_)-up("foot"+d_))); h=X[:,a]; l1,l2=np.linalg.norm(L[b]),np.linalg.norm(L[c]); v=goal-h; q=np.linalg.norm(v,axis=1); short=max(short,(q-(l1+l2)*.999).max()); q=np.minimum(q,(l1+l2)*.999); v=unit(v); kn=X[:,b]-h; side=kn-v*(kn*v).sum(1,keepdims=True); side=unit(side+1e-9); ca=(l1*l1+q*q-l2*l2)/(2*l1*q); K=h+v*(l1*ca)[:,None]+side*(l1*np.sqrt(np.clip(1-ca*ca,0,1)))[:,None]; E=h+v*q[:,None]
        d1=X[:,c]-X[:,b]; G[:,a]=turn(X[:,b]-h,K-h)@G[:,a]; G[:,b]=turn(d1,E-K)@G[:,b]
    print("longest a leg falls short, cm",round(short*100,1)); Rl=np.zeros((n,len(N),4))
    for i in order: q=Ro.from_matrix(G[:,i] if par[i]<0 else G[:,par[i]].transpose(0,2,1)@G[:,i]).as_quat(); Rl[:,i]=q
    for c in range(1,n): f=(Rl[c]*Rl[c-1]).sum(-1)<0; Rl[c,f]*=-1
    tags=d["tags"]; return T,Rl,tags,order
