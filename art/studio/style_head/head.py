# Our own stylised head, sculpted from rounded volumes. Sizes are shares of the head's height (chin -0.5, crown 0.5); x left, y forward, z up.
import numpy as np
D=dict(skull=((0,-.055,.105),(.385,.445,.395)), face=((0,.085,-.10),(.305,.265,.30)), cheek=((.132,.140,-.225),.133), chin=((0,.222,-.432),.062), jaw=((.165,-.06,-.19),.105), muzzle=((0,.165,-.315),(.150,.150,.135)),
       eye=(.150,-.075), rec=(.128,.105), deep=.046, brow=.014, bridge=((0,.288,.01),.024), tip=((0,.386,-.196),.019), mouth=-.345, mouth_w=.074, neck=.155)
V=lambda *a: np.array(a,float)
def ell(p,c,r): q=(p-V(*c))/V(*r); k=np.linalg.norm(q,axis=-1); return (k-1)*min(r)
def cone(p,a,b,ra,rb): a,b=V(*a),V(*b); d=b-a; t=np.clip(((p-a)@d)/(d@d),0,1); return np.linalg.norm(p-a-t[...,None]*d,axis=-1)-(ra+(rb-ra)*t)
def smin(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b*(1-h)+a*h-k*h*(1-h)
def smax(a,b,k): return -smin(-a,-b,k)
def sdf(p,S):
    x=np.sqrt(p[...,0]**2+1e-5); q=np.stack([x,p[...,1],p[...,2]],-1); z=q[...,2]
    d=ell(q,*S["skull"]); d=smin(d,ell(q,*S["face"]),.12)
    c,cr=S["cheek"]; h,hr=S["chin"]; j,jr=S["jaw"]; d=smin(d,cone(q,c,h,cr,hr),.10); d=smin(d,cone(q,j,c,jr,cr),.09); d=smin(d,cone(q,j,h,jr*.75,hr),.06); d=smin(d,ell(q,*S["muzzle"]),.08)
    # the eye area: a flat, slightly turned plane let into the face, with a shelf above it that fades out below
    ex,ez=S["eye"]; rx,rz=S["rec"]; base=S["plane"]; n=V(.30,1,.22); n/=np.linalg.norm(n); pl=-((q-V(ex,base,ez))@n)      # negative in front of the plane
    u=(x-ex)/rx; w=(z-ez)/rz; side=np.maximum(np.abs(u)**2.6+np.abs(w)**2.6,1e-9)**(1/2.6)-1; cut=smax(pl,side*.09,.03); top=np.clip((z-ez)/rz,0,1); k=.062-.022*top; d=smax(d,-cut,k)
    a,ra=S["bridge"]; b,rb=S["tip"]; d=smin(d,cone(q,a,b,ra,rb),.045)
    mz=S["mouth"]; d=smin(d,ell(q,(0,S["lip"],mz+.014),(.034,.014,.009)),.022); d=smin(d,ell(q,(0,S["lip"]-.002,mz-.018),(.028,.015,.010)),.022); return d
C=V(0,0,-.06)
def cast(dirs,S,o=C,far=.75,n=90):
    """Where rays from the middle leave the head."""
    t=np.linspace(.02,far,n); f=sdf(o+dirs[...,None,:]*t[:,None],S); last=n-1-np.argmax((f<0)[...,::-1],-1); last=np.minimum(last,n-2); a,b=t[last],t[last+1]
    for _ in range(22): m=(a+b)/2; g=sdf(o+dirs*m[...,None],S)<0; a,b=np.where(g,m,a),np.where(g,b,m)
    return o+dirs*a[...,None]
def front(x,z,S):
    """The face's surface straight behind a point seen from the front."""
    o=np.stack([x,np.full_like(x,.0),z],-1); d=np.zeros_like(o); d[...,1]=1; t=np.linspace(0,.6,80); f=sdf(o[...,None,:]+d[...,None,:]*t[:,None],S); i=np.minimum(79-np.argmax((f<0)[...,::-1],-1),78); a,b=t[i],t[i+1]
    for _ in range(20): m=(a+b)/2; g=sdf(o+d*m[...,None],S)<0; a,b=np.where(g,m,a),np.where(g,b,m)
    return a
def prepare(**k):
    S=dict(D); S.update(k); S["plane"]=9.; S["lip"]=0.; y=front(np.array([S["eye"][0]]),np.array([S["eye"][1]]),S)[0]; S["plane"]=y-S["deep"]; S["lip"]=front(np.array([0.]),np.array([S["mouth"]]),S)[0]-.0115; return S
def unit(v): return v/np.linalg.norm(v,axis=-1,keepdims=True)
def build(S,rings=150,seg=192):
    """Loops run out from the mouth over the whole head and end at the neck."""
    my=front(np.array([0.]),np.array([S["mouth"]]),S)[0]; m=unit(V(0,my,S["mouth"])-C); nk=unit(V(0,-.30,-.62)); X=V(1,0,0)
    # stereographic from the point opposite the mouth, then move the far pole to the neck
    up=np.cross(X,m); up=-up if up[2]<0 else up
    def st(d): w=1+d@m; return (d@X+1j*(d@up))/w
    a=st(nk)      # the neck's place on the plane; the mouth is 0
    ph=np.linspace(0,2*np.pi,seg,endpoint=False); rho=np.geomspace(.0135,S.get("end",4.2),rings); W=rho[:,None]*np.exp(1j*ph)[None]; aa=a/abs(a); Z=W/(1+W/a)      # 0 stays, infinity goes to the neck
    mw=S["mouth_w"]/(2*np.linalg.norm(V(0,my,S["mouth"])-C)); r_=np.abs(W); k=np.clip(1-(rho-rho[0])/.12,0,1)[:,None]**2; slit=mw*np.cos(ph)[None]+1j*0; grow=np.clip((rho-rho[0])/.12,0,1)[:,None]; Z=Z*(1-k)+(slit+W*grow)*k
    dz=2/(1+np.abs(Z)**2); d=dz[...,None]*(Z.real[...,None]*X+Z.imag[...,None]*up)+(dz-1)[...,None]*m; d=unit(d); P=cast(d,S)
    G=P.copy()
    for _ in range(S.get("calm",14)):
        A=(np.roll(G,1,1)+np.roll(G,-1,1)+np.concatenate([G[:1],G[:-1]])+np.concatenate([G[1:],G[-1:]]))/4; w=np.clip((np.arange(rings)-34)/20,0,1)[:,None,None]*.6; w[-2:]=0; G=G*(1-w)+A*w
    P=G
    # neck: the last loops leave the jaw and run down to a ring
    c0=P[-1].mean(0); th=np.arctan2(P[-1,:,0],P[-1,:,1]-c0[1]); ring=lambda z,r,y: np.stack([np.sin(th)*r,np.cos(th)*r*1.05+y,np.full(seg,z)],-1)
    N=[ring(-.44-.032*i,S["neck"]*(1+.0022*i*i),-.095-.004*i) for i in range(9)]; L=[P]; last=P[-1]
    for i in range(1,5): t=i/5; L.append((last*(1-t)+N[0]*t)[None])
    L+= [x[None] for x in N]; P=np.concatenate(L)
    # inside the mouth
    E=S.get("ex",{}); op,sm,up,wd=[E.get(k,0.) for k in ("open","smile","up","wide")]; i_=np.arange(len(P)); q=np.concatenate([rho,np.full(len(P)-rings,9.)]); w=np.exp(-(np.maximum(q-.05,0)/.17)**2)[:,None]; sn,cs=np.sin(ph)[None],np.cos(ph)[None]; gap=S.get("gap",.0032)
    jaw=np.clip((S["mouth"]+.02-P[...,2])/.07,0,1)*np.clip((P[...,1]+.02)/.22,0,1)*np.clip((.56+P[...,2])/.07+.25,0,1); jaw=jaw*jaw*(3-2*jaw); low=np.clip(-sn,0,1)**.92; hi=np.clip(sn,0,1)**.92; c3=np.abs(cs)**4
    P[...,2]+=w*(hi*(gap+up*.030)-low*(gap+op*.088)+c3*sm*.026); P[...,2]-=(1-w)*jaw*op*.052; P[...,0]+=w*np.sign(cs)*np.abs(cs)**1.5*(wd*.022+sm*.012-op*.010); P[...,1]-=w*c3*(sm*.016+wd*.008)+(1-w)*jaw*op*.020+w*low*op*.022
    ck=np.exp(-(((np.abs(P[...,0])-.17)/.07)**2+((P[...,2]+.20)/.06)**2))*(P[...,1]>.1); P[...,1]+=ck*sm*.010; P[...,2]+=ck*sm*.008; lip=P[0]; bag=[np.stack([lip[:,0]*(1+.03*min(i,2)-.06*max(i-3,0)),lip[:,1]-.022*i,lip[:,2]+np.sin(ph)*.026*min(i,3)/3],-1) for i in range(1,7)]; P=np.concatenate([np.array(bag[::-1]),P]); n=len(P)
    F=[(i*seg+j,i*seg+(j+1)%seg,(i+1)*seg+(j+1)%seg,(i+1)*seg+j) for i in range(n-1) for j in range(seg)]; F.insert(0,tuple(range(seg))[::-1]); return P.reshape(-1,3),F,dict(bag=6*seg,seg=seg)
def teeth(S,lo=False):
    """One clean curved row behind the lip."""
    my=front(np.array([0.]),np.array([S["mouth"]]),dict(S,ex={}))[0]; op=S.get("ex",{}).get("open",0); a=np.linspace(-.72,.72,40); k=7; h=np.linspace(0,1,k)[:,None]; x=np.sin(a)*.135*np.ones((k,1)); y=(my-.153+np.cos(a)*.135)*np.ones((k,1)); z=S["mouth"]+(.021-.036*h if not lo else -.010-op*.088*.93+.020*h-.012)+0*x; P=np.stack([x,y,z],-1).reshape(-1,3); n=len(a); return P,[(i*n+j,i*n+j+1,(i+1)*n+j+1,(i+1)*n+j) for i in range(k-1) for j in range(n-1)]
def ear(S,sd,n=20,m=40):
    r=np.linspace(0,1,n)[:,None]; a=np.linspace(0,2*np.pi,m,endpoint=False)[None]; y=r*np.cos(a)*.058*(1+.18*np.sin(a)); z=r*np.sin(a)*.108
    h=.030*np.exp(-((r-.84)/.13)**2)*(1-.55*np.clip(-np.sin(a),0,1))+.016*np.exp(-((r-.50)/.10)**2)*np.clip(np.cos(a-.5),0,1)+.014*(1-r**4)-.020*np.exp(-(r/.33)**2); f=np.stack([h*np.ones_like(y),y,z],-1); b=f.copy(); b[...,0]=-.035*(1-r**3)-.002; b[-1]=f[-1]*[0,1,1]
    c,s=np.cos(-.52),np.sin(-.52); t1,t2=np.cos(.16),np.sin(.16); P=[]
    for q in (f,b): x,y_,z_=q[...,0],q[...,1],q[...,2]; y2,z2=y_*t1+z_*-t2,y_*t2+z_*t1; x3,y3=x*c-y2*s*-1,x*s*1+y2*c; x3=x*c+(-y2)*abs(s); y3=x*s*-1*-1+y2*c; P.append(np.stack([x3,y3,z2],-1))
    P=np.concatenate(P).reshape(-1,3); at=V(S["ear_x"],-.085,-.135); P=P+at; P[:,0]*=sd; F=[]
    for k in (0,1):
        for i in range(n-1):
            for j in range(m): q=(i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j); q=tuple(k*n*m+v for v in q); F.append(q if (k==0)==(sd>0) else q[::-1])
    for j in range(m): a1,b1=(n-1)*m+j,(n-1)*m+(j+1)%m; F.append((a1,b1,b1+n*m,a1+n*m))
    return P,F
def piece(S,outline,lift,sd,n=14,at=None):
    """A flat shape laid on the face. outline: points in x,z measured from the eye's middle."""
    ex,ez=at or S["eye"]; o=np.asarray(outline,float); c=o.mean(0); m=len(o); G=np.concatenate([c+(o-c)*t for t in np.linspace(.02,1,n)]); x=ex+G[:,0]; z=ez+G[:,1]; y=front(x,z,S)+lift; P=np.stack([x*sd,y,z],-1); F=[(i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j) for i in range(n-1) for j in range(m)]; return P,F if sd<0 else [f[::-1] for f in F]
def band(S,top,bot,lift,sd,at=None):
    ex,ez=at or S["eye"]; t,b=np.asarray(top,float),np.asarray(bot,float); k=len(t); n=6; G=np.concatenate([t+(b-t)*u for u in np.linspace(0,1,n)]); x=ex+G[:,0]; z=ez+G[:,1]; P=np.stack([x*sd,front(x,z,S)+lift,z],-1); F=[(i*k+j,i*k+j+1,(i+1)*k+j+1,(i+1)*k+j) for i in range(n-1) for j in range(k-1)]; return P,F if sd>0 else [f[::-1] for f in F]
def eyes(S,w=.058,h=.046,iris=.040,tall=1.15,blink=0.,lash=.011,brow=(0.,0.),browthick=1.,whole=False,lift=1.):
    """White, iris, pupil, glint, upper lash line and brow, each its own piece. w and h are half sizes of the opening."""
    out=[]; u=np.linspace(0,1,41); up=lambda u: h*(1-blink*1.75)*(np.sin(np.pi*u**.92)**.72)*(1-.10*(u-.5)); lo=lambda u: -h*.80*np.sin(np.pi*u)**.70; X=lambda u:(u-.5)*2*w; tilt=lambda u:.010*(u-.45)
    T=np.stack([X(u),up(u)+tilt(u)],1); B=np.stack([X(u),lo(u)+tilt(u)],1); T[:,1]=np.maximum(T[:,1],B[:,1]+1e-4); white=np.concatenate([T,B[::-1][1:-1]])
    def clip(r,rt,cx=0,cz=0):
        a=np.linspace(0,2*np.pi,64,endpoint=False); q=np.stack([cx+r*np.cos(a),cz+rt*np.sin(a)],1); t=np.interp(q[:,0],T[:,0],T[:,1]); b=np.interp(q[:,0],B[:,0],B[:,1]); q[:,1]=np.clip(q[:,1],b+.0008,np.maximum(t-.0008,b+.0009)); return q
    for sd in (1,-1):
        if blink<.9 or whole: cx=-.004; out+= [("white",*piece(S,white,.0025*lift,sd)),("iris",*piece(S,clip(iris,iris*tall,cx),.0045*lift,sd)),("pupil",*piece(S,clip(iris*.55,iris*tall*.58,cx),.0060*lift,sd)),("glint",*piece(S,clip(iris*.24,iris*.26,cx-sd*.0+.013*(1 if sd>0 else -1),iris*tall*.42),.0075*lift,sd))]
        th=lash*(.35+.9*u**.8)*np.clip(np.sin(np.pi*np.clip(u*1.0,0,.93))*2.2,0,1); tip=np.clip((u-.86)/.14,0,1); O=np.stack([X(u)*1.03+.010*tip,T[:,1]+th*.75+.006*tip],1); I=np.stack([X(u)*1.0+.010*tip,T[:,1]-th*.80+.006*tip],1); out.append(("lash",*band(S,O,I,.0105*lift,sd)))
        bu=np.linspace(0,1,30); bx=(bu-.5)*.150; bz=.110+.016*np.sin(np.pi*bu**1.25)-.010*bu+brow[0]-brow[1]*(.5-bu); bt=.0125*browthick*(1-.72*bu)*np.clip(bu*9+.45,0,1); out.append(("brow",*band(dict(S,plane=9.),np.stack([bx,bz+bt],1),np.stack([bx,bz-bt],1),.005,sd)))
    return out
def finish(S): a=cast(unit(V(1,-.10,-.10))[None],S)[0]; S["ear_x"]=a[0]-.004; return S
