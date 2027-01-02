# writes a fighter as one .glb: skeleton, skinned meshes with shapes, textures and clips
import json,struct,numpy as np
class Glb:
    def __init__(s): s.b=bytearray(); s.g=dict(asset=dict(version="2.0"),scene=0,scenes=[dict(nodes=[])],nodes=[],meshes=[],materials=[],accessors=[],bufferViews=[],skins=[],animations=[],images=[],textures=[],samplers=[dict(magFilter=9729,minFilter=9987)])
    def view(s,raw,target=None):
        while len(s.b)%4: s.b.append(0)
        v=dict(buffer=0,byteOffset=len(s.b),byteLength=len(raw)); s.b+=raw
        if target: v["target"]=target
        s.g["bufferViews"].append(v); return len(s.g["bufferViews"])-1
    def acc(s,a,kind,target=None,mm=False):
        a=np.ascontiguousarray(a); t={"float32":5126,"uint32":5125,"uint16":5123,"uint8":5121}[a.dtype.name]; c=dict(bufferView=s.view(a.tobytes(),target),componentType=t,count=len(a),type=kind)
        if mm: c["min"]=np.atleast_1d(a.min(0)).tolist(); c["max"]=np.atleast_1d(a.max(0)).tolist()
        s.g["accessors"].append(c); return len(s.g["accessors"])-1
    def image(s,path=None,raw=None,name="t"): raw=raw or open(path,"rb").read(); s.g["images"].append(dict(bufferView=s.view(raw),mimeType="image/png",name=name)); s.g["textures"].append(dict(source=len(s.g["images"])-1,sampler=0)); return len(s.g["textures"])-1
    def material(s,name,colour=(1,1,1),rough=.8,tex=None,normal=None,cut=None,metal=0,double=True):
        p=dict(baseColorFactor=[*map(float,colour),1.],metallicFactor=metal,roughnessFactor=rough); m=dict(name=name,pbrMetallicRoughness=p,doubleSided=double)
        if tex is not None: p["baseColorTexture"]=dict(index=tex)
        if normal is not None: m["normalTexture"]=dict(index=normal)
        if cut: m.update(alphaMode="MASK",alphaCutoff=cut)
        s.g["materials"].append(m); return len(s.g["materials"])-1
    def mesh(s,name,v,n,t,J,W,mat,uv=None,col=None,shapes=(),names=()):
        f=np.float32; o=np.argsort(-W,1)[:,:8]; w=np.take_along_axis(W,o,1); w=w/w.sum(1,keepdims=True); j=np.where(w>0,np.asarray(J)[o],0).astype(np.uint16); w=w.astype(f); A=dict(POSITION=s.acc(v.astype(f),"VEC3",34962,True),NORMAL=s.acc(n.astype(f),"VEC3",34962),JOINTS_0=s.acc(j[:,:4],"VEC4",34962),WEIGHTS_0=s.acc(w[:,:4],"VEC4",34962))
        if (w[:,4:]>0).any(): A.update(JOINTS_1=s.acc(j[:,4:],"VEC4",34962),WEIGHTS_1=s.acc(w[:,4:],"VEC4",34962))
        if uv is not None: A["TEXCOORD_0"]=s.acc(uv.astype(f),"VEC2",34962)
        if col is not None: A["COLOR_0"]=s.acc(np.c_[col,np.ones(len(col))].astype(f),"VEC4",34962)
        p=dict(attributes=A,indices=s.acc(t.astype(np.uint32).ravel(),"SCALAR",34963),material=mat); m=dict(name=name,primitives=[p])
        if len(shapes): p["targets"]=[dict(POSITION=s.acc(d.astype(f),"VEC3",34962,True),NORMAL=s.acc(e.astype(f),"VEC3",34962)) for d,e in shapes]; m["extras"]=dict(targetNames=list(names)); m["weights"]=[0.]*len(shapes)
        s.g["meshes"].append(m); s.g["nodes"].append(dict(name=name,mesh=len(s.g["meshes"])-1,skin=0)); s.g["scenes"][0]["nodes"].append(len(s.g["nodes"])-1); return len(s.g["nodes"])-1
    def skeleton(s,names,parents,T,R,S,inv):
        b=len(s.g["nodes"]); assert b==0
        for i,n in enumerate(names): s.g["nodes"].append(dict(name=n,translation=T[i].tolist(),rotation=R[i].tolist(),scale=S[i].tolist(),children=[k for k,p in enumerate(parents) if p==i]))
        for q in s.g["nodes"]: q["children"] or q.pop("children")
        s.g["scenes"][0]["nodes"].append(0); s.g["skins"].append(dict(joints=list(range(len(names))),inverseBindMatrices=s.acc(inv.transpose(0,2,1).astype(np.float32).reshape(-1,16),"MAT4")))
    def clip(s,name,times,T,R,S,weights):
        t=s.acc(times.astype(np.float32)[:,None],"SCALAR",None,True); a=dict(name=name,samplers=[],channels=[])
        def put(node,path,v,kind): a["samplers"].append(dict(input=t,output=s.acc(v.astype(np.float32),kind),interpolation="LINEAR")); a["channels"].append(dict(sampler=len(a["samplers"])-1,target=dict(node=node,path=path)))
        for i in range(T.shape[1]):
            for p,X,k in (("translation",T,"VEC3"),("rotation",R,"VEC4"),("scale",S,"VEC3")):
                if np.ptp(X[:,i],0).max()>1e-5 or np.abs(X[0,i]-s.def_[p][i]).max()>1e-5: put(i,p,X[:,i],k)
        for node,w in weights.items(): put(node,"weights",w.reshape(-1,1),"SCALAR")
        s.g["animations"].append(a)
    def save(s,path):
        while len(s.b)%4: s.b.append(0)
        s.g["buffers"]=[dict(byteLength=len(s.b))]; g={k:v for k,v in s.g.items() if v!=[]}; j=json.dumps(g).encode(); j+=b" "*(-len(j)%4); open(path,"wb").write(struct.pack("<4sII",b"glTF",2,28+len(j)+len(s.b))+struct.pack("<I4s",len(j),b"JSON")+j+struct.pack("<I4s",len(s.b),b"BIN\0")+bytes(s.b))
