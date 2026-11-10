import bpy,math,bmesh
import argparse,sys
parser=argparse.ArgumentParser();parser.add_argument("input");parser.add_argument("output");parser.add_argument("--height",type=float,default=1.78);parser.add_argument("--yaw-degrees",type=float,default=0);args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
from mathutils import Vector,Matrix
from pathlib import Path
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=args.input)
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH');mesh.name=Path(args.output).stem
mesh.matrix_world=Matrix.Rotation(math.radians(args.yaw_degrees),4,'Z')@mesh.matrix_world
# Normalize the authored pose, preserving all clothing, textures, and held cans.
coords=[mesh.matrix_world@v.co for v in mesh.data.vertices];lo=Vector(tuple(min(v[i] for v in coords) for i in range(3)));hi=Vector(tuple(max(v[i] for v in coords) for i in range(3)));scale=args.height/(hi.z-lo.z)
for v in mesh.data.vertices:v.co=(mesh.matrix_world@v.co-Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z)))*scale
mesh.matrix_world.identity()
bm=bmesh.new();bm.from_mesh(mesh.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00001);bm.to_mesh(mesh.data);bm.free()
data=bpy.data.armatures.new('ArtistAnimationRig');arm=bpy.data.objects.new('ArtistAnimationRig',data);bpy.context.collection.objects.link(arm);bpy.context.view_layer.objects.active=arm;arm.select_set(True);mesh.select_set(False);bpy.ops.object.mode_set(mode='EDIT')
created={}
def bone(name,head,tail,parent=None):
 b=data.edit_bones.new('mixamorig:'+name);b.head=Vector(head)*(args.height/1.78);b.tail=Vector(tail)*(args.height/1.78)
 if parent:b.parent=created[parent]
 created[name]=b
bone('Hips',(0,0,.88),(0,0,1.0))
bone('Spine',(0,0,1.0),(0,0,1.15),'Hips');bone('Spine1',(0,0,1.15),(0,0,1.28),'Spine');bone('Spine2',(0,0,1.28),(0,0,1.40),'Spine1');bone('Neck',(0,0,1.40),(0,0,1.53),'Spine2');bone('Head',(0,0,1.53),(0,0,1.76),'Neck')
for side,sign in [('Left',1),('Right',-1)]:
 def p(x,y,z):return (x*sign,y,z)
 bone(side+'Shoulder',p(.07,0,1.35),p(.225,0,1.35),'Spine2')
 bone(side+'Arm',p(.225,0,1.35),p(.30,-.005,1.11),side+'Shoulder')
 bone(side+'ForeArm',p(.30,-.005,1.11),p(.325,-.025,.85),side+'Arm')
 bone(side+'Hand',p(.325,-.025,.85),p(.34,-.04,.72),side+'ForeArm')
 bone(side+'UpLeg',p(.115,0,.85),p(.14,0,.45),'Hips')
 bone(side+'Leg',p(.14,0,.45),p(.15,-.015,.10),side+'UpLeg')
 bone(side+'Foot',p(.15,-.015,.10),p(.15,-.17,.055),side+'Leg')
 bone(side+'ToeBase',p(.15,-.17,.055),p(.15,-.24,.055),side+'Foot')
bone('HeadTop_End',(0,0,1.74),(0,0,1.76),'Head')
for side,sign in [('Left',1),('Right',-1)]:bone(side+'FootGround_End',(.15*sign,-.015,.02),(.15*sign,-.015,.03),side+'Foot')
bpy.ops.object.mode_set(mode='OBJECT');bpy.ops.object.select_all(action='DESELECT');mesh.select_set(True);arm.select_set(True);bpy.context.view_layer.objects.active=arm
try:bpy.ops.object.parent_set(type='ARMATURE_AUTO')
except Exception as e:print('Automatic skinning fallback:',e)
if not any(m.type=='ARMATURE' for m in mesh.modifiers):mod=mesh.modifiers.new('Artist skin','ARMATURE');mod.object=arm
# Disconnected accessories can evade heat weighting; bind those to the nearest limb.
bones=[b for b in arm.data.bones if b.use_deform]
for b in bones:
 if b.name not in mesh.vertex_groups:mesh.vertex_groups.new(name=b.name)
def dist(p,a,b):
 v=b-a;t=max(0,min(1,(p-a).dot(v)/max(v.length_squared,1e-8)));return (p-a-v*t).length
missing=0
for v in mesh.data.vertices:
 if sum(g.weight for g in v.groups)>.001:continue
 missing+=1
 x,y,z=v.co*(1.78/args.height);side='Left' if x>=0 else 'Right';ax=abs(x)
 if ax>.26 and .5<z<1.4:candidates=[b for b in bones if b.name.startswith('mixamorig:'+side) and any(part in b.name for part in ['Shoulder','Arm','Hand'])]
 elif z<.80:candidates=[b for b in bones if b.name.startswith('mixamorig:'+side) and any(part in b.name for part in ['UpLeg','Leg','Foot','Toe'])]+([b for b in bones if b.name.endswith(':Hips')] if z>.65 and ax<.12 else [])
 elif z>1.48:candidates=[b for b in bones if any(b.name.endswith(':'+part) for part in ['Head','Neck'])]
 else:candidates=[b for b in bones if any(b.name.endswith(':'+part) for part in ['Hips','Spine','Spine1','Spine2','Neck'])]
 ranks=sorted((dist(v.co,b.head_local,b.tail_local),b.name) for b in candidates)[:2]
 weights=[1/max(d,.01)**4 for d,n in ranks];total=sum(weights)
 for (d,n),w in zip(ranks,weights):mesh.vertex_groups[n].add([v.index],w/total,'REPLACE')
bpy.context.view_layer.objects.active=mesh;bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL',limit=4);bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL',lock_active=False)
print('Rigged vertices',len(mesh.data.vertices),'fallback vertices',missing,'bones',len(bones))
# Check that the skin responds to limb movement without non-finite vertices.
arm.pose.bones['mixamorig:LeftArm'].rotation_mode='XYZ';arm.pose.bones['mixamorig:LeftArm'].rotation_euler.x=.4;bpy.context.view_layer.update();evaluated=mesh.evaluated_get(bpy.context.evaluated_depsgraph_get());assert all(math.isfinite(c) for v in evaluated.data.vertices for c in v.co)
arm.pose.bones['mixamorig:LeftArm'].rotation_euler.x=0;bpy.context.view_layer.update()
bpy.ops.export_scene.gltf(filepath=args.output,export_format='GLB',export_image_format='AUTO',export_yup=True,export_animations=False,export_skins=True,export_materials='EXPORT')
