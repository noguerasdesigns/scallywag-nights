import bpy,sys,math,json
from pathlib import Path
from mathutils import Vector,Matrix
root=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.read_factory_settings(use_empty=True)
files=['outlander 1.glb','outlander 2.glb','outlander 3.glb','outlander 4.glb'];records=[]
for i,name in enumerate(files):
 before=set(bpy.data.objects);bpy.ops.import_scene.gltf(filepath=str(root/'models/source-upload'/(['outlander1','outlander2','outlander3','outlander4'][i]+'.glb')));obj=next(o for o in set(bpy.data.objects)-before if o.type=='MESH');obj.matrix_world=(Matrix.Rotation(-math.pi/2,4,'Z')@obj.matrix_world)if i==2 else obj.matrix_world;coords=[obj.matrix_world@v.co for v in obj.data.vertices];low=Vector([min(p[k] for p in coords)for k in range(3)]);high=Vector([max(p[k] for p in coords)for k in range(3)]);sc=1.78/(high.z-low.z)
 for v in obj.data.vertices:v.co=(obj.matrix_world@v.co-Vector(((low.x+high.x)/2,(low.y+high.y)/2,low.z)))*sc
 obj.matrix_world.identity();obj.location.x=i*1.3;records.append({'file':name,'vertices':len(obj.data.vertices),'triangles':len(obj.data.polygons),'images':[(im.name,list(im.size)) for im in bpy.data.images if im.type=='IMAGE']})
world=bpy.context.scene.world or bpy.data.worlds.new('World');bpy.context.scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.25,.25,.25,1);world.node_tree.nodes['Background'].inputs[1].default_value=.7
for name,loc,power,size in [('key',(0,-4,5),1800,6),('fill',(5,-2,3),1300,5)]:
 data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size;o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((2,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
data=bpy.data.cameras.new('camera');camera=bpy.data.objects.new('camera',data);bpy.context.collection.objects.link(camera);camera.location=(1.95,-9,1.05);camera.rotation_euler=(Vector((1.95,0,.9))-camera.location).to_track_quat('-Z','Y').to_euler();data.type='ORTHO';data.ortho_scale=5.4
scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=8;scene.cycles.use_denoising=True;scene.render.resolution_x=1600;scene.render.resolution_y=700;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.filepath=str(root/'docs/validation/the-outlanders/corrected-facing.png');bpy.ops.render.render(write_still=True)
(root/'docs/validation/the-outlanders/corrected-facing-metadata.json').write_text(json.dumps(records,indent=2)+'\n')
