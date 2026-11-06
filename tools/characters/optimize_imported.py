import bpy
import argparse,sys
parser=argparse.ArgumentParser();parser.add_argument("input");parser.add_argument("output");parser.add_argument("--triangles",type=int,default=65000);parser.add_argument("--texture-size",type=int,default=4096);args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=args.input)
for obj in list(bpy.context.scene.objects):
 if obj.type!='MESH':continue
 bpy.context.view_layer.objects.active=obj
 mod=obj.modifiers.new('Game mesh','DECIMATE');mod.ratio=min(1,args.triangles/max(1,len(obj.data.polygons)));mod.use_collapse_triangulate=True
 bpy.ops.object.modifier_apply(modifier=mod.name)
 print('Optimized faces',len(obj.data.polygons))
for img in bpy.data.images:
 if img.size[0]>args.texture_size or img.size[1]>args.texture_size:
  scale=args.texture_size/max(img.size);img.scale(max(1,int(img.size[0]*scale)),max(1,int(img.size[1]*scale)))
bpy.ops.export_scene.gltf(filepath=args.output,export_format='GLB',export_image_format='AUTO',export_yup=True,export_animations=False)
