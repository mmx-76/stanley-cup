# the same poses on both bodies, side by side in plain clay. t_show.py stills|film
from mh import *; from mathutils import Vector as V
clear(); a=np.load("t_old.npz"); b=np.load("t_new.npz"); tags=[str(t) for t in a["tags"]]; mat=bpy.data.materials.new("clay"); mat.use_nodes=True; q=mat.node_tree.nodes["Principled BSDF"]; q.inputs["Base Color"].default_value=(.42,.47,.55,1); q.inputs["Roughness"].default_value=.55
def mesh(n,v,f):
    me=bpy.data.meshes.new(n); f=[list(dict.fromkeys(x.tolist())) for x in f]; me.from_pydata(v.tolist(),[],f); me.polygons.foreach_set("use_smooth",[True]*len(f)); me.materials.append(mat); o=bpy.data.objects.new(n,me); bpy.context.collection.objects.link(o); return o
A=a["F"].copy(); B=b["V"].copy(); U=b["U"].copy()
k=(A[0][:,2].max()-A[0][:,2].min())/(B[0][:,2].max()-B[0][:,2].min()); B*=k; U*=k
for X in (A,):
    X[...,0]-=0
def ground(X,ref):
    for i in range(len(X)): X[i,:,2]-=X[i,:,2].min()
ground(A,0);U[...,2]-=B[...,2].min(1,keepdims=True);ground(B,0)
oA,oB=mesh("old",A[0],a["faces"]),mesh("new",B[0],b["faces"])
sky((.35,.38,.45),.8); sun((-.5,.75,-.7),3.2,(1,.95,.88),6); sun((.9,.2,-.3),1.2,(.6,.75,1),10); sun((.1,-1,-.35),2.5,(1,1,1),5)
pl=bpy.data.meshes.new("p"); pl.from_pydata([(-20,-20,0),(20,-20,0),(20,20,0),(-20,20,0)],[],[(0,1,2,3)]); g=bpy.data.objects.new("p",pl); bpy.context.collection.objects.link(g); pm=bpy.data.materials.new("g"); pm.use_nodes=True; pm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value=(.10,.11,.14,1); pm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value=1; pm.node_tree.nodes["Principled BSDF"].inputs["Specular IOR Level"].default_value=0; pl.materials.append(pm)
def put(o,v): o.data.vertices.foreach_set("co",v.ravel().astype(np.float32)); o.data.update()
cam=camera((0,0,0),np.eye(3),1400,700,700)
def look(at,frm): cam.location=V(frm); cam.rotation_euler=(V(at)-V(frm)).to_track_quat("-Z","Y").to_euler()
os.makedirs("t_out",exist_ok=True)
if args[0]=="stills":
    Z=dict(elbow=((.50,0,1.50),(0,-1.9,.25)),overhead=((.20,0,1.58),(.1,-2.3,.15)),twist=((.55,-.05,1.45),(0,-1.9,.5)),squat=((.18,-.2,.62),(1.9,-1.5,.3)))
    for i in range(1,5):
        at,fr=Z[tags[i]]
        for n,o,X in (("old",oA,A),("plain",oB,U),("new",oB,B)):
            oA.hide_render=o is not oA; oB.hide_render=o is not oB; put(o,X[i]); look(at,V(at)+V(fr)); shoot(f"{LAB}/t_out/{tags[i]}_{n}.png",32)
else:
    B2=np.load("t_pose.npz")["V"]*k; S=bpy.context.scene; S.render.resolution_x=640;S.render.resolution_y=640; S.render.resolution_percentage=100; oC=mesh("worked",B2[0],b["faces"]); i0=tags.index("punch"); n=tags.count("punch"); cam.data.lens=50
    only=[int(x) for x in args[1:]] or range(78)
    for o in (oA,oB,oC): o.rotation_euler.z=math.radians(70)
    for nm,o,X in (("a",oA,A[i0:i0+n]),("b",oB,B[i0:i0+n]),("c",oC,B2)):
        for q in (oA,oB,oC): q.hide_render=q is not o
        look((.28,0,.93),(.28,-4.1,1.15))
        for t in only: put(o,X[min(t,len(X)-1)]); shoot(f"{LAB}/t_out/{nm}{t:04d}.png",16)
