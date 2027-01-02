# the bare body our method makes, posed by our own clips and a few hard poses
from mh import *; from mathutils import Vector as V, Matrix
bpy.ops.wm.open_mainfile(filepath=LAB+"/out/tom/tom_anim.blend"); acts={a.name:a for a in bpy.data.actions}
for o in list(bpy.data.objects): bpy.data.objects.remove(o,do_unlink=True)
o=person(dict(gender=1.0,age=0.5,muscle=0.75,weight=0.5,height=0.55,proportions=0.7)); HS.add_builtin_rig(o,"game_engine"); arm=[x for x in bpy.data.objects if x.type=="ARMATURE"][0]
for m in o.modifiers:
    if m.type!="ARMATURE": m.show_viewport=False; print("off",m.type)
S=bpy.context.scene; S.render.fps=30; names=[b.name for b in arm.data.bones]; F=[]; J=[]; R=[]; tags=[]
faces=[list(p.vertices) for p in o.data.polygons if max(p.vertices)<13380]
def grab(tag):
    bpy.context.view_layer.update(); e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=e.to_mesh(); v=np.empty(len(me.vertices)*3); me.vertices.foreach_get("co",v); v=v.reshape(-1,3)[:13380]; M=np.array(e.matrix_world); F.append(v@M[:3,:3].T+M[:3,3])
    J.append([list(arm.matrix_world@arm.pose.bones[n].head) for n in names]); R.append([np.array((arm.matrix_world@arm.pose.bones[n].matrix).to_3x3()@(arm.matrix_world@arm.data.bones[n].matrix_local).to_3x3().inverted()) for n in names]); tags.append(tag)
grab("rest")
def reset():
    arm.animation_data_clear()
    for b in arm.pose.bones: b.rotation_mode="QUATERNION"; b.matrix_basis=Matrix()
    bpy.context.view_layer.update()
def spin(n,q):
    b=arm.pose.bones[n]; m=b.matrix.copy(); r=(q.to_matrix().to_4x4()@m.to_3x3().to_4x4()); r.translation=m.translation; b.matrix=r; bpy.context.view_layer.update()
def aim(n,nxt,d):
    b=arm.pose.bones; spin(n,(b[nxt].head-b[n].head).rotation_difference(V(d)))
from mathutils import Quaternion
reset(); aim("upperarm_l","lowerarm_l",(1,-.1,-.05)); aim("lowerarm_l","hand_l",(-.55,-.35,.8)); aim("hand_l","middle_01_l",(-.55,-.35,.8)); grab("elbow")
reset(); spin("clavicle_l",Quaternion((0,1,0),math.radians(-28))); aim("upperarm_l","lowerarm_l",(.22,-.05,1)); aim("lowerarm_l","hand_l",(.1,-.1,1)); grab("overhead")
reset(); aim("upperarm_l","lowerarm_l",(1,-.1,-.1)); aim("lowerarm_l","hand_l",(1,-.2,0)); d=(arm.pose.bones["hand_l"].head-arm.pose.bones["lowerarm_l"].head).normalized(); spin("hand_l",Quaternion(d,math.radians(130))); grab("twist")
reset()
for s,x in (("l",.35),("r",-.35)): aim("thigh_"+s,"calf_"+s,(x,-1,.12)); aim("calf_"+s,"foot_"+s,(0,.45,-1)); aim("foot_"+s,"ball_"+s,(x*.6,-1,-.25))
grab("squat"); reset()
for c in ("punch","hook"):
    arm.animation_data_create(); arm.animation_data.action=acts[c]
    if acts[c].slots: arm.animation_data.action_slot=acts[c].slots[0]
    a,b=acts[c].frame_range
    for i in range(int((b-a)*2)+1): S.frame_set(int(a+i//2),subframe=(i%2)/2); grab(c)
np.savez("t_old.npz",F=np.array(F,np.float32),J=np.array(J),R=np.array(R),names=names,tags=tags,faces=np.array([f if len(f)==4 else f+[f[-1]] for f in faces]))
print("OUT",len(F),tags[:6])
