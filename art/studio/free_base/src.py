# reads the free CC0 packs by Quaternius (base character and peasant outfit)
import json,struct,numpy as np,os
L=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+"/"; O=L+"packs/outfits/Modular Character Outfits - Fantasy[Standard]/Exports/glTF (Godot-Unreal)/Outfits/"; BASE=L+"packs/base/Exports/Godot - UE/Male.glb"; PEAS=O+"Male_Peasant.gltf"
def load(f):
    b=open(f,"rb").read()
    if b[:4]==b"glTF": n=struct.unpack("<I",b[12:16])[0]; g=json.loads(b[20:20+n]); B=b[28+n:]
    else: g=json.loads(b); B=open(os.path.join(os.path.dirname(f),g["buffers"][0]["uri"].replace("%20"," ")),"rb").read()
    def acc(i,a=None):
        a=a or g["accessors"][i]
        if "sparse" in a or "bufferView" not in a:
            k=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4)[a["type"]]; x=np.zeros((a["count"],k)) if "bufferView" not in a else acc(None,{q:z for q,z in a.items() if q!="sparse"}).copy(); q=a.get("sparse")
            if q:
                mk=lambda d,n,ty,c: acc(None,dict(bufferView=d["bufferView"],byteOffset=d.get("byteOffset",0),componentType=c,count=n,type=ty)); x[mk(q["indices"],q["count"],"SCALAR",q["indices"]["componentType"])[:,0].astype(int)]=mk(q["values"],q["count"],a["type"],a["componentType"])
            return x
        v=g["bufferViews"][a["bufferView"]]; t={5126:"<f4",5123:"<u2",5125:"<u4",5121:"u1"}[a["componentType"]]; k=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4,MAT4=16)[a["type"]]; assert "byteStride" not in v
        x=np.frombuffer(B,t,a["count"]*k,v.get("byteOffset",0)+a.get("byteOffset",0)).reshape(a["count"],k); return x.astype(float)/np.iinfo(x.dtype).max if a.get("normalized") else x
    jn=g["skins"][0]["joints"]; names=[g["nodes"][j]["name"] for j in jn]; P={}
    for m in g["meshes"]:
        p=m["primitives"][0]; A=p["attributes"]; W=np.zeros((len(acc(A["POSITION"])),len(jn))); J=acc(A["JOINTS_0"]).astype(int); w=acc(A["WEIGHTS_0"]).astype(float); np.add.at(W,(np.arange(len(W))[:,None],J),w)
        P[m["name"]]=dict(v=acc(A["POSITION"]).astype(float),n=acc(A["NORMAL"]).astype(float),uv=acc(A["TEXCOORD_0"]).astype(float),t=acc(p["indices"]).reshape(-1,3).astype(int),W=W,sh=[(acc(t["POSITION"]).astype(float),acc(t["NORMAL"]).astype(float) if "NORMAL" in t else 0) for t in p.get("targets",[])])
    par=np.full(len(jn),-1)
    for i,n in enumerate(g["nodes"]):
        for c in n.get("children",[]):
            if c in jn and i in jn: par[jn.index(c)]=jn.index(i)
    N=[g["nodes"][j] for j in jn]; fl=lambda k,d:np.array([n.get(k,d) for n in N],float)
    img={}
    for q in g["images"]: img[q["name"]]=B[g["bufferViews"][q["bufferView"]]["byteOffset"]:][:g["bufferViews"][q["bufferView"]]["byteLength"]] if "bufferView" in q else open(os.path.join(os.path.dirname(f),q["uri"]),"rb").read()
    return dict(names=names,par=par,T=fl("translation",[0,0,0]),R=fl("rotation",[0,0,0,1]),S=fl("scale",[1,1,1]),inv=acc(g["skins"][0]["inverseBindMatrices"]).reshape(-1,4,4).transpose(0,2,1).astype(float),parts=P,img=img,mats=g["materials"])
if __name__=="__main__":
    a=load(BASE); b=load(PEAS); print([n for n in a["names"]]==[n for n in b["names"]], "bind gap",np.abs(a["inv"]-b["inv"]).max(),"rest",[np.abs(a[k]-b[k]).max().round(4) for k in "TRS"],(a["par"]==b["par"]).all()); print(json.dumps(a["mats"])[:900]); print(json.dumps(b["mats"])[:500])
    for n,i in zip(a["names"],np.linalg.inv(a["inv"])): 
        if "0" not in n or "1" in n: print(n,i[:3,3].round(3).tolist(),end="; ")
    for k,p in b["parts"].items(): print(k,"size shape biggest",[np.linalg.norm(d,axis=1).max().round(3) for d,_ in p["sh"]])
