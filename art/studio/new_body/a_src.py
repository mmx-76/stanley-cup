# Ajay's bare body and garments in the rest pose, taken from our own earlier build -> ajay_src.npz
from mh import *
bpy.ops.wm.open_mainfile(filepath=LAB+"/out/ajay/ajay.blend"); D={}
for o in bpy.data.objects:
    print("OUT",o.type,o.name,len(o.data.vertices) if o.type=="MESH" else "",[m.type for m in o.modifiers],tuple(round(x,3) for x in o.matrix_world.translation),o.hide_render)
arm=[o for o in bpy.data.objects if o.type=="ARMATURE"][0]; D["jn"]=[b.name for b in arm.data.bones]; D["jh"]=np.array([list(arm.matrix_world@b.head_local) for b in arm.data.bones])
for o in bpy.data.objects:
    if o.type!="MESH": continue
    me=o.data; n=o.name.split(".")[0]; v=np.empty(len(me.vertices)*3); me.vertices.foreach_get("co",v); v=v.reshape(-1,3); M=np.array(o.matrix_world); D[n+"_v"]=v@M[:3,:3].T+M[:3,3]
    me.calc_loop_triangles(); t=np.empty(len(me.loop_triangles)*3,int); me.loop_triangles.foreach_get("vertices",t); l=np.empty_like(t); me.loop_triangles.foreach_get("loops",l); D[n+"_t"]=t.reshape(-1,3)
    if me.uv_layers: u=np.empty(len(me.loops)*2); me.uv_layers.active.data.foreach_get("uv",u); D[n+"_uv"]=u.reshape(-1,2)[l].reshape(-1,3,2)
    if me.color_attributes: c=me.color_attributes[0]; a=np.empty(len(c.data)*4); c.data.foreach_get("color",a); print("OUT",n,c.domain); D[n+"_c"]=a.reshape(-1,4)[:,:3]
np.savez("ajay_src.npz",**D)
