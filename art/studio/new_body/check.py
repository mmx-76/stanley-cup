# reads the finished .glb the way a game does (joints, weights, shapes) and compares it with the real body, frame by frame. check.py <who>
import sys,json,struct; from core import *
who=sys.argv[1]; b=open(f"../out/{who}/{who}_new.glb","rb").read(); n=struct.unpack("<I",b[12:16])[0]; g=json.loads(b[20:20+n]); B=b[28+n:]
def acc(i): a=g["accessors"][i]; v=g["bufferViews"][a["bufferView"]]; t={5126:"<f4",5123:"<u2",5125:"<u4"}[a["componentType"]]; k=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4,MAT4=16)[a["type"]]; return np.frombuffer(B,t,a["count"]*k,v["byteOffset"]).reshape(a["count"],k)
me=[q for q in g["meshes"] if q["name"]=="skin"][0]; p=me["primitives"][0]; A=p["attributes"]; X=acc(A["POSITION"]).astype(float); J=np.concatenate([acc(A[k]) for k in("JOINTS_0","JOINTS_1") if k in A],1); W=np.concatenate([acc(A[k]) for k in("WEIGHTS_0","WEIGHTS_1") if k in A],1); D=np.array([acc(t["POSITION"]) for t in p["targets"]]); inv_=acc(g["skins"][0]["inverseBindMatrices"]).reshape(-1,4,4).transpose(0,2,1); nj=len(inv_); par=np.full(nj,-1); [par.__setitem__(c,i) for i in range(nj) for c in g["nodes"][i].get("children",[])]; node=[i for i,q in enumerate(g["nodes"]) if q.get("name")=="skin"][0]
d=np.load(f"{who}_moves.npz"); s=torch.tensor(np.load(f"{who}_shape.npz")["s"]); from scipy.spatial.transform import Rotation as Ro; from scipy.spatial import cKDTree; worst=[]
for a in g["animations"]:
    idx=np.where(d["tags"]==a["name"])[0]; ch={(c["target"]["node"],c["target"]["path"]):acc(a["samplers"][c["sampler"]]["output"]) for c in a["channels"]}
    for f in np.linspace(0,len(idx)-1,8).astype(int):
        M=np.zeros((nj,4,4))
        for i in range(nj):
            q=g["nodes"][i]; t,r_,c=[ch[i,k][f] if (i,k) in ch else q[k] for k in("translation","rotation","scale")]; L=np.eye(4); L[:3,:3]=Ro.from_quat(r_).as_matrix()*np.array(c); L[:3,3]=t; M[i]=L if par[i]<0 else M[par[i]]@L
        w=ch[node,"weights"].reshape(-1,len(D))[f]; x=np.c_[X+np.tensordot(w,D,1),np.ones(len(X))]; S=M@inv_; y=np.einsum("vk,vkab,vb->va",W,S[J],x)[:,:3]
        with torch.no_grad(): v=m(s,torch.tensor(d["p"][idx[f]:idx[f]+1]).float(),None)[0][0].numpy()/100
        e=cKDTree(v).query(y)[0]; worst.append((e.max()*1000,e.mean()*1000,a["name"],int(f)))
worst.sort(reverse=True); print("frames checked",len(worst),"| worst point mm",round(worst[0][0],1),worst[0][2:],"| mean mm",round(float(np.mean([q[1] for q in worst])),2))
