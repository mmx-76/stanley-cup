# films the plain head. t_head.py <out> <size a|b> views...
from mh import *; import head as H; from mathutils import Vector as V
clear(); FACES=dict(calm=({},{}),smile=(dict(smile=1,wide=.5),dict(brow=(.006,-.006))),shout=(dict(open=1,up=.5,wide=.45),dict(brow=(-.016,.040))),grit=(dict(open=.16,up=.5,wide=.75),dict(brow=(-.018,.046))),hurt=(dict(open=.38,up=.3,wide=.5,smile=-.5),dict(brow=(-.002,-.036),blink=1.)),grin=(dict(open=.34,up=.35,smile=1.1,wide=.6),dict(brow=(.012,-.004)))); ex=args[2]; args[:]=args[:2]+args[3:]; S=H.finish(H.prepare(ex=FACES[ex][0])); COL=dict(skin=(.60,.60,.60),white=(.93,.93,.92),iris=(.10,.06,.04),pupil=(.01,.01,.01),glint=(1,1,1),lash=(.015,.013,.013),brow=(.03,.025,.022),mouth=(.16,.035,.035),teeth=(.86,.85,.82)); M={}
for n,c in COL.items(): m=bpy.data.materials.new(n); m.use_nodes=True; q=m.node_tree.nodes["Principled BSDF"]; q.inputs["Base Color"].default_value=(*c,1); q.inputs["Roughness"].default_value=.6 if n!="glint" else 1; q.inputs["Specular IOR Level"].default_value=.25; M[n]=m
M["glint"].node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value=(1,1,1,1); M["glint"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value=.8
def add(n,P,F,mat): me=bpy.data.meshes.new(n); me.from_pydata(P.tolist(),[],F); me.polygons.foreach_set("use_smooth",[True]*len(F)); me.materials.append(M[mat]); o=bpy.data.objects.new(n,me); bpy.context.collection.objects.link(o); o.scale.y=-1; return o
P,F,info=H.build(S); hd=add("head",P,F,"skin"); print("OUT last loop",P[-14*192:-13*192].min(0).round(2),P[-14*192:-13*192].max(0).round(2)); print("OUT verts",len(P),"bounds",P[info["bag"]:].min(0).round(3),P.max(0).round(3)); hd.data.materials.append(M["mouth"]); [setattr(hd.data.polygons[i],"material_index",1) for i in range(info["bag"]+1)]; [add("ear",*H.ear(S,sd),"skin") for sd in (1,-1)]
if S["ex"].get("open",0)>.1: add("teeth",*H.teeth(S),"teeth")
KIT=dict(a=dict(),b=dict(w=.066,h=.060,iris=.045,tall=1.50))
for n,p,f in H.eyes(S,**KIT[args[1]],**FACES[ex][1]): o=add(n,p,f,n)
for o in bpy.data.objects:      # mirrored in y because Blender people face -y
    if o.type=="MESH": bpy.context.view_layer.objects.active=o; o.select_set(True)
bpy.ops.object.transform_apply(scale=True); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode="OBJECT")
sky((.30,.31,.33),.9); sun((-.5,.7,-.6),2.6,(1,1,1),12); sun((.9,.3,-.2),.7,(1,1,1),20); sun((.2,-1,-.5),1.2,(1,1,1),10); cam=camera((0,0,0),np.eye(3),2440,900,900)
VW=dict(ref=(28,14),front=(0,0),side=(90,0),q=(40,2),q2=(-40,2))
for v in args[2:]:
    a,b=[math.radians(t) for t in VW[v]]; d=V((math.sin(a)*math.cos(b),-math.cos(a)*math.cos(b),math.sin(b))); at=V((0,0,-.08)); cam.location=at+d*3.3; cam.rotation_euler=(-d).to_track_quat("-Z","Y").to_euler(); shoot(f"{LAB}/t_out/h_{args[0]}_{v}.png",48)
