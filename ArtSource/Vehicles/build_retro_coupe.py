"""Original Scallywag Motors coupe. Metres, articulated GLB. No external model or trademark assets."""
import bpy, math, random, os
from mathutils import Vector
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
OUT=os.environ.get('SCALLYWAG_COUPE_OUT',os.path.abspath('Assets/ScallywagNights/Resources/Vehicles/retro-coupe.glb'))
def mat(name,color,metal=0,rough=.4,alpha=1,emission=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,alpha);p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough;p.inputs['Alpha'].default_value=alpha
 if emission:p.inputs['Emission Color'].default_value=(*color,1);p.inputs['Emission Strength'].default_value=emission
 if alpha<1:m.surface_render_method='DITHERED';m.use_transparency_overlap=False
 return m
steel=mat('Brushed stainless exterior',(.49,.53,.56),.92,.27);chrome=mat('Polished alloy',(.65,.69,.72),1,.16);black=mat('Graphite bumper elastomer',(.018,.022,.028),.05,.48);rubber=mat('Road tyre rubber',(.019,.021,.023),0,.68);leather=mat('Charcoal stitched leather',(.032,.041,.049),0,.47);glass=mat('Smoked panoramic glazing',(.08,.17,.22),.05,.13,.29);cyan=mat('Hover propulsion cyan',(.025,.6,1),.2,.2,1,3);white=mat('Headlight optics',(.8,.94,1),.2,.15,1,3);red=mat('Horizontal brake lamp',(.7,.008,.01),.1,.24,1,1.2);amber=mat('Amber signal optics',(1,.27,.015),.1,.3,1,1.1);display=mat('Digital instruments',(.01,.42,.58),.05,.25,1,2)
def empty(name,parent=None,at=(0,0,0)):
 o=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(o);o.parent=parent;o.location=at;return o
root=empty('RetroCoupe')
# Original brushed-metal roughness texture, packed into the glTF metallic/roughness image.
random.seed(2099)
image=bpy.data.images.new('Original brushed stainless roughness',width=512,height=512)
stripes=[random.random()*.10+.20 for _ in range(512)]
pixels=[]
for y in range(512):
 for x in range(512):
  v=stripes[y]+random.random()*.025;pixels.extend((v,v,v,1))
image.pixels[:]=pixels;image.pack()
texture=steel.node_tree.nodes.new('ShaderNodeTexImage');texture.image=image
steel.node_tree.links.new(texture.outputs['Color'],steel.node_tree.nodes.get('Principled BSDF').inputs['Roughness'])
def mesh(name,verts,faces,material,parent=root,bevel=0):
 me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
 uv=me.uv_layers.new(name='Manufacturing UV')
 for polygon in me.polygons:
  normal=polygon.normal
  for loop in polygon.loop_indices:
   q=me.vertices[me.loops[loop].vertex_index].co
   uv.data[loop].uv=((q.x,q.y) if abs(normal.z)>.5 else (q.y,q.z) if abs(normal.x)>.5 else (q.x,q.z))
 o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);o.parent=parent;o.data.materials.append(material)
 if bevel:
  mod=o.modifiers.new('Manufactured edge radii','BEVEL');mod.width=bevel;mod.segments=3
  norm=o.modifiers.new('Weighted panel normals','WEIGHTED_NORMAL')
 return o
def slab(name,at,size,material,parent=root,r=.02):
 x,y,z=(v/2 for v in size);v=[(sx*x,sy*y,sz*z)for sx,sy,sz in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
 o=mesh(name,v,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],material,parent,r);o.location=at;return o
def bar(name,a,b,r,material,parent=root):
 a,b=Vector(a),Vector(b);axis=(b-a).normalized();u=axis.cross(Vector((0,0,1)));u=u.normalized() if u.length>.01 else Vector((1,0,0));v=axis.cross(u);verts=[]
 for p in(a,b):
  for i in range(12):verts.append(tuple(p+r*(u*math.cos(i*math.tau/12)+v*math.sin(i*math.tau/12))))
 return mesh(name,verts,[(i,(i+1)%12,(i+1)%12+12,i+12)for i in range(12)]+[tuple(range(11,-1,-1)),tuple(range(12,24))],material,parent)
def torus(name,at,major,minor,material,parent=root,axis='X'):
 verts=[];faces=[]
 for i in range(64):
  a=i*math.tau/64
  for j in range(10):
   b=j*math.tau/10;q=((major+minor*math.cos(b))*math.cos(a),(major+minor*math.cos(b))*math.sin(a),minor*math.sin(b));q=(q[2],q[0],q[1])if axis=='X'else q;verts.append(q)
 for i in range(64):
  for j in range(10):faces.append((i*10+j,((i+1)%64)*10+j,((i+1)%64)*10+(j+1)%10,i*10+(j+1)%10))
 o=mesh(name,verts,faces,material,parent);o.location=at
 for p in o.data.polygons:p.use_smooth=True
 return o
# Carefully lofted wedge body and actual wheel-arch openings.
stations=[(-2.27,.77,.57),(-2.08,.90,.65),(-1.42,.94,.72),(-.88,.94,.77),(.45,.94,.81),(1.42,.93,.84),(2.18,.88,.81),(2.27,.82,.75)]
verts=[]
for y,w,h in stations:verts.extend([(-w*.84,y,.18),(-w,y,.36),(-w*.99,y,h),(w*.99,y,h),(w,y,.36),(w*.84,y,.18)])
faces=[]
for i in range(len(stations)-1):
 for k in range(6):faces.append((i*6+k,i*6+(k+1)%6,(i+1)*6+(k+1)%6,(i+1)*6+k))
faces += [tuple(range(5,-1,-1)),tuple(range((len(stations)-1)*6,len(stations)*6))]
body=mesh('Lofted wedge monocoque',verts,faces,steel,bevel=.015)
# Arch cuts are real openings, not painted wheel wells.
for y in(-1.4,1.4):
 for side in(-1,1):
  bpy.ops.mesh.primitive_cylinder_add(vertices=64,radius=.405,depth=.59,location=(side*.97,y,.36),rotation=(0,math.pi/2,0));cut=bpy.context.object
  mod=body.modifiers.new('Machined wheel arch','BOOLEAN');mod.operation='DIFFERENCE';mod.object=cut;bpy.context.view_layer.objects.active=body;bpy.ops.object.modifier_apply(modifier=mod.name);bpy.data.objects.remove(cut,do_unlink=True)
slab('Belly aerodynamic pan',(0,0,.18),(1.55,3.8,.10),black,r=.05)
slab('Front impact bumper',(0,-2.25,.38),(1.72,.13,.18),black,r=.025);slab('Rear impact bumper',(0,2.23,.40),(1.75,.16,.20),black,r=.025)
for side in(-1,1):
 for lamp in range(2):slab('Rectangular headlight',(side*(.52+lamp*.19),-2.322,.56),(.17,.018,.11),white,r=.008)
 slab('Front amber indicator',(side*.78,-2.32,.44),(.15,.025,.065),amber,r=.008)
 slab('Horizontal rear lamp',(side*.48,2.315,.65),(.70,.025,.10),red,r=.008)
 slab('Rear amber indicator',(side*.82,2.315,.65),(.14,.026,.10),amber,r=.008)
 for line in range(5):slab('Hood recessed cooling louvre',(side*.36,-1.32+line*.065,.742),(.39,.027,.012),black,r=.005)
# Cabin glazing and roof, using separate panels and pillars.
mesh('Front windscreen',[(-.78,-.81,.79),(.78,-.81,.79),(.65,-.13,1.21),(-.65,-.13,1.21)],[(0,1,2,3)],glass)
mesh('Rear windscreen',[(-.65,.83,1.21),(.65,.83,1.21),(.79,1.32,.85),(-.79,1.32,.85)],[(0,1,2,3)],glass)
slab('Roof brushed stainless panel',(0,.34,1.235),(1.31,.97,.055),steel,r=.025)
for side in(-1,1):
 bar('A pillar',(side*.79,-.83,.78),(side*.66,-.13,1.24),.027,steel);bar('Rear roof pillar',(side*.66,.83,1.24),(side*.80,1.34,.83),.035,steel)
 # Hinged gullwing assembly contains glazing, lower panel, frame, inner trim and handle.
 pivot=empty('Gullwing_'+('L'if side<0 else'R'),root,(side*.63,.35,1.23))
 def door_mesh(name,points,material):return mesh(name,[(x-side*.63,y-.35,z-1.23)for x,y,z in points],[(0,1,2,3)],material,pivot,.007)
 door_mesh('Gullwing side glazing',[(side*.80,-.75,.82),(side*.80,1.20,.85),(side*.66,.79,1.20),(side*.66,-.10,1.20)],glass)
 door_mesh('Gullwing stainless lower door',[(side*.945,-.78,.43),(side*.945,1.15,.43),(side*.945,1.15,.80),(side*.945,-.78,.76)],steel)
 for a,b in [((side*.81,-.77,.80),(side*.81,1.21,.83)),((side*.66,-.11,1.22),(side*.66,.81,1.22))]:bar('Door stainless frame',Vector(a)-pivot.location,Vector(b)-pivot.location,.022,steel,pivot)
 slab('Recessed gullwing handle',(side*.325,.36,-.50),(.035,.24,.045),black,pivot,.01)
 slab('Inner door armrest',(side*.23,.03,-.56),(.09,1.45,.09),leather,pivot,.025)
 bar('Door gas strut',(side*.83,.65,.72),(side*.63,.55,1.18),.014,chrome)
 mirror=slab('Door mirror shell',(side*1.02,-.55,.87),(.23,.18,.11),steel,r=.025);slab('Rearview mirror glass',(side*1.02,-.46,.87),(.19,.012,.07),glass,r=.01)
 # Seats, bolsters, piping and shoulder belts.
 for row,y in enumerate((-.25,.92)):
  seat=slab('Sculpted leather seat',(side*.40,y,.40),(.61,.56,.16),leather,r=.075)
  back=slab('Ergonomic seat back',(side*.40,y+.22,.65),(.60,.12,.54),leather,r=.06);back.rotation_euler.x=-.10
  slab('Seat head restraint',(side*.40,y+.25,.96),(.30,.11,.17),leather,r=.045)
  for edge in(-1,1):bar('Seat double stitched piping',(side*.40+edge*.25,y-.24,.48),(side*.40+edge*.25,y+.22,.48),.006,chrome)
  bar('Three point seat belt',(side*.71,y+.25,.96),(side*.20,y-.23,.43),.014,black)
slab('Moulded dashboard',(0,-.68,.74),(1.52,.32,.18),black,r=.055);slab('Digital instrument display',(-.39,-.488,.82),(.52,.018,.12),display,r=.015)
slab('Centre console',(0,-.03,.49),(.20,.85,.22),black,r=.035);slab('Console touchscreen',(0,-.20,.61),(.15,.25,.012),display,r=.012)
steering=torus('Steering wheel',(-.40,-.46,.80),.15,.018,leather,axis='Z');steering.rotation_euler.x=math.pi/2
bar('Steering column',(-.4,-.70,.70),(-.4,-.45,.80),.025,black)
slab('Interior rearview mirror',(0,-.36,1.14),(.23,.06,.07),chrome,r=.015)
for i in range(6):slab('Rear heat exchanger louvre',(0,1.5+i*.09,.862),(1.42,.045,.045),black,r=.009)
# Four independent, labelled folding wheel assemblies; tyre/rim geometry rotates together.
for side in(-1,1):
 for y,axle in[(-1.4,'F'),(1.4,'R')]:
  p=empty('WheelPivot_'+axle+('L'if side<0 else'R'),root,(side*.96,y,.36))
  torus('Detailed road tyre',(0,0,0),.277,.072,rubber,p)
  torus('Brushed alloy rim',(side*.068,0,0),.218,.021,chrome,p)
  torus('Brake rotor',(side*.045,0,0),.165,.010,steel,p)
  torus('Hover propulsion ring',(side*.085,0,0),.183,.012,cyan,p)
  for spoke in range(5):
   a=spoke*math.tau/5;bar('Five spoke alloy wheel',(side*.075,0,0),(side*.075,.205*math.cos(a),.205*math.sin(a)),.022,chrome,p)
  for tread in range(48):
   a=tread*math.tau/48;bar('Moulded tyre tread',( -.055,.345*math.cos(a),.345*math.sin(a)),(.055,.345*math.cos(a+.025),.345*math.sin(a+.025)),.004,black,p)
  bar('Independent suspension',(side*.68,y,.40),(side*.94,y,.36),.037,steel)
# Shared UVs and triangulated, bevelled meshes export as original PBR geometry.
for o in list(bpy.context.scene.objects):
 if o.type=='MESH':
  bpy.context.view_layer.objects.active=o;o.select_set(True)
  for modifier in list(o.modifiers):
   try:bpy.ops.object.modifier_apply(modifier=modifier.name)
   except:pass
  o.select_set(False)
os.makedirs(os.path.dirname(OUT),exist_ok=True)
from pathlib import Path
exec(compile(Path(__file__).with_name('mesh_optimization.py').read_text(), 'mesh_optimization.py', 'exec'))
merge_static_vehicle_geometry(root)
bpy.ops.export_scene.gltf(filepath=OUT,export_format='GLB',export_yup=True,export_cameras=False,export_lights=False)
print('EXPORTED',OUT)

if os.environ.get('SCALLYWAG_COUPE_PREVIEW'):
 bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.03));bpy.context.object.data.materials.append(mat('Studio floor',(.07,.09,.11),.15,.3))
 world=bpy.context.scene.world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.18,.23,.30,1);world.node_tree.nodes['Background'].inputs[1].default_value=.5
 for at,power,size in [((3,-4,6),1800,5),((-4,-1,3),1300,4),((1,5,5),2200,4)]:
  bpy.ops.object.light_add(type='AREA',location=at);lamp=bpy.context.object;lamp.data.energy=power;lamp.data.shape='DISK';lamp.data.size=size;lamp.rotation_euler=(Vector((0,0,.5))-lamp.location).to_track_quat('-Z','Y').to_euler()
 bpy.ops.object.camera_add(location=(5,-6,2.7));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,.55))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.lens=50;bpy.context.scene.camera=cam
 scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=32;scene.render.resolution_x=1100;scene.render.resolution_y=700;scene.render.resolution_percentage=100;scene.render.filepath=os.environ['SCALLYWAG_COUPE_PREVIEW'];bpy.ops.render.render(write_still=True)
