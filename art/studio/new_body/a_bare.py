src=open("build.py",encoding="utf8").read().split("\nbefore = set(")[0]; exec(src)
f=[list(p.vertices) for p in o.data.polygons if max(p.vertices)<13380]; f=[q if len(q)==4 else q+[q[-1]] for q in f]
np.savez("ajay_bare.npz",v=base[:13380],f=np.array(f),jn=[b.name for b in arm.data.bones],jh=np.array([list(b.head_local) for b in arm.data.bones])); print("OUT",base[:13380].min(0),base[:13380].max(0))
