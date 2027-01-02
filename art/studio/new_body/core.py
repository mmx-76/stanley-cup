# the new body: poses, shapes and frames in one place. Metres, x left, y back (people face -y), z up, like our other Blender files.
import torch,numpy as np
from mhr import MHR
import os; HERE=os.path.dirname(os.path.abspath(__file__))
m=MHR.from_files(device=torch.device("cpu"),lod=1,folder=HERE+"/assets"); r=np.load(HERE+"/assets/rig.npz"); C=m.character_torch
JN=[str(x) for x in r["joint_names"]]; PN=[str(x) for x in r["parameter_names"]][:204]; ix={n:i for i,n in enumerate(JN)}; px={n:i for i,n in enumerate(PN)}
lo=np.full(204,-9.);hi=np.full(204,9.); lo[r["limit_parameter_index"]]=r["limit_min"]; hi[r["limit_parameter_index"]]=r["limit_max"]; lo[:3]=-999;hi[:3]=999
def sk(p): return C.joint_parameters_to_skeleton_state(C.model_parameters_to_joint_parameters(torch.cat([p,torch.zeros(len(p),117)],1)))
def rot(q,v): u=q[...,:3]; w=q[...,3:]; v=v.expand_as(u); t=2*torch.cross(u,v,dim=-1); return v+w*t+torch.cross(u,t,dim=-1)
def up(v): return np.stack([v[...,0],-v[...,2],v[...,1]],-1)/100
def down(v): v=np.asarray(v); return np.stack([v[...,0],v[...,2],-v[...,1]],-1)*100
