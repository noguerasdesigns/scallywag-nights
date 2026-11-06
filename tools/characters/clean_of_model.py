import bpy,bmesh
import argparse,sys
parser=argparse.ArgumentParser();parser.add_argument("input");parser.add_argument("output");args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=args.input)
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
lo=Vector(tuple(min(v.co[i] for v in mesh.data.vertices) for i in range(3)));hi=Vector(tuple(max(v.co[i] for v in mesh.data.vertices) for i in range(3)));scale=1.7/(hi.z-lo.z)
for v in mesh.data.vertices:v.co=(v.co-Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z)))*scale
bm=bmesh.new();bm.from_mesh(mesh.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00001)
remove=[]
for v in bm.verts:
 x,y,z=v.co
 limit=.225 if z<.84 else .16
 if .68<z<1.12 and x < -limit:remove.append(v)
print('Removing extra lowered arm vertices',len(remove))
bmesh.ops.delete(bm,geom=remove,context='VERTS')
# Remove disconnected fragments left by the extra limb, preserving substantial parts.
seen=set();islands=[]
for start in bm.verts:
 if start in seen:continue
 stack=[start];seen.add(start);group=[]
 while stack:
  v=stack.pop();group.append(v)
  for edge in v.link_edges:
   other=edge.other_vert(v)
   if other not in seen:seen.add(other);stack.append(other)
 islands.append(group)
small=[v for group in islands if len(group)<80 and all(v.co.x<-.13 and .62<v.co.z<1.16 for v in group) for v in group]
print('Removing residual fragments',len(small),'component sizes',sorted([len(group) for group in islands],reverse=True)[:8])
if small:bmesh.ops.delete(bm,geom=small,context='VERTS')
boundary=[e for e in bm.edges if e.is_boundary and all(v.co.x<-.12 and .62<v.co.z<1.18 for v in e.verts)]
if boundary:bmesh.ops.holes_fill(bm,edges=boundary,sides=0)
bm.normal_update();bm.to_mesh(mesh.data);bm.free()
bpy.ops.export_scene.gltf(filepath=args.output,export_format='GLB',export_image_format='AUTO',export_yup=True,export_animations=False)
