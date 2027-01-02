# build.py : the artist's character untouched (out/baseq) and turned into Tom (out/tomq), both with our attacks
import sys,io,os; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H,H+"/../mhr"]
import numpy as np; from PIL import Image,ImageFilter; from glb import Glb; from src import *; from motion import motion
a=load(BASE); b=load(PEAS); T,R,tags,order=motion(a); png=lambda im:(lambda f:(im.save(f,"PNG"),f.getvalue())[1])(io.BytesIO()); I=lambda q,s=2048:Image.open(io.BytesIO(q)).convert("RGB").resize((s,s),Image.LANCZOS); F=lambda im:np.asarray(im).astype(float)/255
lum=lambda x:x@[.3,.59,.11]; blur=lambda x,r:F(Image.fromarray((np.clip(x,0,1)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))); im8=lambda x:Image.fromarray((np.clip(x,0,1)*255).astype(np.uint8)); hx=lambda h:np.array([int(h[i:i+2],16) for i in(0,2,4)])/255
def raster(ps,s=2048):
    """Where on the body each dot of the texture lies."""
    O=np.full((s,s,3),np.nan); K=np.full((s,s),-1)
    for k,p in enumerate(ps):
        for t in p["t"]:
            q=p["uv"][t]%1.0000001*s; lo=np.maximum(np.floor(q.min(0)).astype(int)-2,0); hi=np.minimum(np.ceil(q.max(0)).astype(int)+2,s); x,y=np.meshgrid(np.arange(lo[0],hi[0])+.5,np.arange(lo[1],hi[1])+.5); d=np.array([q[1]-q[0],q[2]-q[0]]).T; e=np.linalg.det(d)
            if abs(e)<1e-9: continue
            uv=np.einsum("ab,b...->a...",np.linalg.inv(d),np.array([x-q[0,0],y-q[0,1]])); w=np.array([1-uv[0]-uv[1],uv[0],uv[1]]); m=(w>-.15).all(0); O[lo[1]:hi[1],lo[0]:hi[0]][m]=np.einsum("k...,kc->...c",w,p["v"][t])[m]; K[lo[1]:hi[1],lo[0]:hi[0]][m]=k
    return O,K
def write(path,parts):
    g=Glb(); nm=[n.lower() if n=="Head" else n for n in a["names"]]; B=np.linalg.inv(a["inv"]); S1=np.ones_like(a["S"]); par=a["par"]; from scipy.spatial.transform import Rotation as Ro
    R0=[Ro.from_matrix(q[:3,:3]/np.cbrt(np.linalg.det(q[:3,:3]))) for q in B]; Rr=np.array([(R0[i] if par[i]<0 else R0[par[i]].inv()*R0[i]).as_quat() for i in range(len(par))]); Tr=np.array([B[i,:3,3] if par[i]<0 else R0[par[i]].inv().apply(B[i,:3,3]-B[par[i],:3,3]) for i in range(len(par))]); iv=np.array([np.block([[r.as_matrix().T,(-r.as_matrix().T@q[:3,3])[:,None]],[np.array([[0,0,0,1.]])]]) for r,q in zip(R0,B)])
    g.skeleton(nm,par,Tr,Rr,S1,iv); g.def_=dict(translation=Tr,rotation=Rr,scale=S1); tx={}
    def tex(raw): 
        if id(raw) not in tx: tx[id(raw)]=(g.image(raw=raw),raw)
        return tx[id(raw)][0]
    for name,p,col,nrm,orm,rough in parts:
        m=g.material(name,rough=rough,tex=tex(col),normal=tex(nrm) if nrm else None)
        if orm: g.g["materials"][m]["pbrMetallicRoughness"]["metallicRoughnessTexture"]=dict(index=tex(orm)); g.g["materials"][m]["pbrMetallicRoughness"]["metallicFactor"]=1
        g.mesh("q_"+name,p["v"],p["n"],p["t"],np.arange(len(nm)),p["W"],m,uv=p["uv"])
    for c in dict.fromkeys(tags.tolist()): i=np.where(tags==c)[0]; g.clip(c,np.arange(len(i))/60,T[i],R[i],np.ones((len(i),len(nm),3)),{})
    g.save(path); print(path,round(os.path.getsize(path)/1e6,1),"MB")
pa=a["parts"]; key=lambda s:[v for k,v in pa.items() if s in k][0]; body,lash,eyes,brow,hair=[key(s) for s in("Body","Eyelashes","Eyes.","Eyebrows","Hair")]; im=a["img"]; im={k:png(I(v,2048 if "Human" in k else 1024)) for k,v in im.items()}
sk_n,hr_n,hr_c,ey_n,ey_c,sk_c=im["T_Human_Male_Normal"],im["T_Hair_1_Normal.png"],im["T_Hair_1_BaseColor.png"],im["T_Eye_Normal"],im["T_Eye_Brown"],im["T_Human_Male_BaseColor"]
write(H+"/../out/baseq/baseq_new.glb",[("skin",body,sk_c,sk_n,None,.6),("eyes",eyes,ey_c,None,None,.1),("lash",lash,hr_c,None,None,.9),("brow",brow,hr_c,hr_n,None,.8),("hair",hair,hr_c,hr_n,None,.6)])
# --- Tom ---
SIZE=.38; cp=lambda p:dict(p,v=p["v"].copy(),n=p["n"].copy())
W={k.split("_")[-1]:cp(p) for k,p in b["parts"].items()}
for p in W.values(): p["v"]+=p["sh"][0][0]*SIZE
sb=cp(body); vx=np.abs(sb["v"][:,0]); ln=lambda *n:sb["W"][:,[a["names"].index(q) for q in n]].sum(1); fa=ln("lowerarm_l","lowerarm_r"); z0=np.array([0,1.425,-.055]); c=np.clip((.76-vx)/.12,0,1)*np.clip((vx-.40)/.05,0,1); sb["v"][:,1:]+=(sb["v"][:,1:]-z0[1:])*(.16*c)[:,None]
keep=((vx>.49)|((sb["v"][:,1]>1.445)&(vx<.15))|((sb["v"][:,1]>1.38)&(vx<.09)&(sb["v"][:,2]>0))); sb["t"]=sb["t"][keep[sb["t"]].all(1)]
brow=cp(brow); brow['v'][:,1]+=.0045*(1-np.abs(brow['v'][:,0])/.057); brow['v'][:,2]+=.0006
s=F(I(im["T_Human_Male_BaseColor"])); s=s*[1.07,1.06,1.10]+[.02,.02,.025]; yy,xx=np.mgrid[:2048,:2048]/2048.
for cx in(.068,.272): s+=(np.exp(-(((xx-cx)/.042)**2+((yy-.222)/.034)**2))*.32)[...,None]*([.84,.42,.36]-s)
tc=png(im8(s)); h=F(I(im["T_Hair_1_BaseColor.png"],1024)); l=lum(h); l=np.clip((l-.10)/.16,0,1)[...,None]; hc=png(im8(hx("8a5a22")*(1-l)+hx("edc878")*l)); bc=png(im8(hx("4a2f14")*(1-l)+hx("80572a")*l))
t=F(I(b["img"]["T_Peasant_BaseColor"])); L_=lum(t); O,K=raster([W["Arms"],W["Body"],W["Legs"],W["Feet"]]); new=t.copy(); near=lambda d:np.clip(L_/np.maximum(lum(blur(t,d)),.03),.45,1.5)
def plaid(u,v,p):
    st=lambda a,w:np.clip(.5-a/w,0,1); f=lambda x:st(np.abs((x/p)%1-.5)-.25,.02); th=lambda x:st(np.abs((x/p+.5)%1-.5)-.02,.02); d=(f(u)+f(v))/2; c=hx("8f1a14")*(1-d)[...,None]+hx("1d0c10")*d[...,None]; w=np.maximum(th(u),th(v))[...,None]*.28; return c*(1-w)+hx("e8cfa6")*w
x,y,z=np.nan_to_num(O).transpose(2,0,1); m=K==0; ang=np.arctan2(y-1.425,z+.06)*.075; new[m]=(plaid(np.abs(x),ang,.055)*near(40)[...,None])[m]
m=K==1; arm=np.abs(x)>.21; tor=np.arctan2(np.abs(x),z+.02)*.17; new[m]=(plaid(np.where(arm,np.abs(x),tor),np.where(arm,ang,y),.065)*near(40)[...,None])[m]
m=(K==1)&(y>.99)&(y<1.1)&(L_<.3); new[m]=(t*[1.5,1.25,1.1])[m]
m=K==2; wash=.82+.25*np.exp(-((y-.68)/.2)**2)*(z>0); wv=1+.05*np.sin((np.abs(x)+y)*2600); new[m]=(hx("35507e")*(near(60)**.7*wash*wv)[...,None])[m]
m=K==3; mud=np.clip((.10-y)/.08,0,1)[...,None]*.45; new[m]=(t*[.95,.80,.72]*(1-mud)+hx("5b4632")*mud*near(40)[...,None])[m]
im8(new).save(H+"/tom_cloth.png"); im8(np.where((K<0)[...,None],0,t)).save(H+"/cloth_used.png"); cc=png(im8(new)); cn=png(I(b["img"]["T_Peasant_Normal"])); co=png(I(b["img"]["T_Peasant_ORM"]))
write(H+"/../out/tomq/tomq_new.glb",[("skin",sb,tc,sk_n,None,.6),("eyes",eyes,ey_c,None,None,.1),("lash",lash,hr_c,None,None,.9),("brow",brow,bc,hr_n,None,.8),("hair",hair,hc,hr_n,None,.55)]+[("cloth"+k,p,cc,cn,co,1) for k,p in W.items()])
