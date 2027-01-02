# fits the new body (shape, sizes and pose) to a friend's own bare body. fit_body.py ajay -> <who>_shape.npz
import sys; from core import *; from scipy.spatial import cKDTree
who=sys.argv[1]; d=np.load(f"../{who}_bare.npz"); B=torch.tensor(down(d["v"])).float(); jn=[str(x) for x in d["jn"]]; J=torch.tensor(down(d["jh"])).float(); f=torch.tensor(d["f"])
def normals(v,f): a=v[f]; q=torch.cross(a[:,2]-a[:,0],a[:,3]-a[:,1],dim=1) if f.shape[1]==4 else torch.cross(a[:,1]-a[:,0],a[:,2]-a[:,0],dim=1); n=torch.zeros_like(v); [n.index_add_(0,f[:,k],q) for k in range(f.shape[1])]; return n/n.norm(dim=1,keepdim=True).clamp(min=1e-9)
NB_=normals(B,f); F=m.faces.long()
pair=[("upleg","thigh"),("lowleg","calf"),("foot","foot"),("ball","ball"),("uparm","upperarm"),("lowarm","lowerarm"),("wrist","hand")]+[(a+str(k),f"{a}_0{k}") for a in("index","middle","ring","pinky") for k in(1,2,3)]+[("thumb1","thumb_01"),("thumb2","thumb_02"),("thumb3","thumb_03")]
JP=[(ix[s+"_"+a],jn.index(b+"_"+s)) for s in "lr" for a,b in pair]+[(ix["c_neck"],jn.index("neck_01"))]; ja=[a for a,_ in JP]; jb=[b for _,b in JP]
use=[i for n,i in px.items() if "flexible" not in n and (hi[i]-lo[i]>1e-3)]; l_=torch.tensor(lo[use]).float(); h_=torch.tensor(hi[use]).float(); sc=torch.tensor([1. if "scale" in PN[i] else 0. for i in use]); mir=[(use.index(px["l"+PN[i][1:]]),c) for c,i in enumerate(use) if PN[i].startswith("r_") and "l"+PN[i][1:] in px and px["l"+PN[i][1:]] in use]
x=torch.zeros(1,len(use)); x[0,use.index(1)]=0; x.requires_grad_(True); s=torch.zeros(1,45,requires_grad=True); full=lambda: torch.zeros(1,204).index_copy(1,torch.tensor(use),x); opt=torch.optim.Adam([dict(params=[x],lr=.05),dict(params=[s],lr=.0)])
neck=float(J[jn.index("neck_01"),1]); keep=torch.where(B[:,1]<neck+3)[0]
for it in range(900):
    if it==350: opt.param_groups[1]["lr"]=.06; opt.param_groups[0]["lr"]=.02
    if it==750: opt.param_groups[1]["lr"]=.015; opt.param_groups[0]["lr"]=.005
    p=full(); L=20*(torch.relu(x-h_)**2+torch.relu(l_-x)**2).sum()+.02*(x[0,3:]**2).sum()+.2*((x*sc)**2).sum()+5*sum((x[0,a]-x[0,b])**2 for a,b in mir)/10
    if it<350: P=sk(p)[0][:,:3]; L=L+((P[ja]-J[jb])**2).sum(1).mean()/4
    else:
        v,S=m(s,p,None); v=v[0]; P=S[0][:,:3]; w=.15 if it<550 else .03
        if it%10==0: n=normals(v,F).detach(); vn=v.detach().numpy(); t=cKDTree(np.c_[vn,n.numpy()*4]); i1=torch.tensor(t.query(np.c_[B[keep].numpy(),NB_[keep].numpy()*4])[1]); t2=cKDTree(np.c_[B.numpy(),NB_.numpy()*4]); far=torch.where(v[:,1].detach()<neck)[0]; far=far[::3]; i2=torch.tensor(t2.query(np.c_[vn[far],n[far].numpy()*4])[1])
        a=((v[i1]-B[keep])*NB_[keep]).sum(1); b=((v[far]-B[i2])*NB_[i2]).sum(1); L=L+w*((P[ja]-J[jb])**2).sum(1).mean()+4*(torch.nn.functional.huber_loss(a,0*a,delta=1.5)+torch.nn.functional.huber_loss(b,0*b,delta=1.5))+.1*((v[i1]-B[keep])**2).sum(1).mean()+.02*(s**2).sum()
    opt.zero_grad(); L.backward(); opt.step()
    if it in(349,549,749,899): print(it,round(float(L.detach()),3),"joints cm",round(float((P[ja]-J[jb]).norm(dim=1).mean()),2), "" if it<350 else ("surface mm mean",round(float(a.abs().mean())*10,1),"95%",round(float(a.abs().quantile(.95))*10,1)),flush=True)
print("shape",s.detach().numpy().round(1)); print({PN[i]:round(float(x[0,c]),2) for c,i in enumerate(use) if "scale" in PN[i] and "r_" not in PN[i] and "l_" not in PN[i]})
np.savez(f"{who}_shape.npz",s=s.detach().numpy(),p=full().detach().numpy(),v=up(v.detach().numpy()))
