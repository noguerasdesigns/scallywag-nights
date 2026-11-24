"""Five original, separately proportioned vehicle bodies using the coupe's manufacturing helpers.
Blender 5.x: SCALLYWAG_FLEET_CLASS=sedan|sport|suv|van|executive; outputs stage outside Assets.
"""
from pathlib import Path
import os
helpers=Path(__file__).with_name('build_retro_coupe.py').read_text().split('# Carefully lofted wedge body')[0]
exec(compile(helpers,str(Path(__file__).with_name('build_retro_coupe.py')),'exec'))
kind=os.environ.get('SCALLYWAG_FLEET_CLASS','sedan')
# Length, half width, axle span, shoulder height, roof, cabin front/base, cabin rear/base, rows.
specs={
 'sedan':(5.35,.99,3.18,.84,1.48,-.82,1.38,[-.22,.92]),
 'sport':(4.60,1.08,2.86,.69,1.10,-.68,.85,[-.15]),
 'suv':(5.35,1.11,3.24,1.02,1.94,-.98,2.07,[-.32,.75,1.66]),
 'van':(5.85,1.12,3.62,1.00,2.21,-1.46,2.50,[-.83]),
 'executive':(5.96,1.04,3.75,.89,1.52,-.88,1.82,[-.18,1.30])}
L,W,wb,shoulder,roof,front,rear,rows=specs[kind];root.name='Retro_'+kind.title();OUT=str(Path(os.environ.get('SCALLYWAG_FLEET_OUT','/tmp/scallywag-fleet'))/('retro-'+kind+'.glb'))
coat=steel if kind!='executive' else mat('Obsidian black chrome',(.027,.033,.042),.94,.20)
gold=mat('Satin champagne trim',(.54,.35,.13),.83,.28)
seatmat=mat('Cognac perforated leather',(.18,.072,.035),0,.46)if kind=='executive' else leather
rw=.43 if kind in('suv','van')else .31 if kind=='sport'else .35
wheel_z=rw+.015
# Distinct hood, trunk, wagon and cargo volumes; each loft is authored at its own dimensions.
ys=[-L/2,-L/2+.22,-wb/2,front,.55,wb/2,L/2-.18,L/2]
heights=[shoulder*.72,shoulder*.81,shoulder*.91,shoulder,shoulder,shoulder,shoulder*.95,shoulder*.85]
if kind=='sport':heights=[.42,.50,.62,.69,.67,.76,.80,.71]
if kind=='van':heights=[.65,.80,.91,1.00,1.00,1.00,.99,.97]
# Keep the hood and rear fenders above the full arch cut at each axle.
for index in(2,5):heights[index]=max(heights[index],wheel_z+rw+.145)
verts=[]
for i,(y,h)in enumerate(zip(ys,heights)):
 width=W*(.85 if i in(0,7)else .96 if i in(1,6)else 1)
 verts.extend([(-width*.85,y,.19),(-width,y,.40),(-width*.99,y,h),(width*.99,y,h),(width,y,.40),(width*.85,y,.19)])
faces=[]
for i in range(7):
 for k in range(6):faces.append((i*6+k,i*6+(k+1)%6,(i+1)*6+(k+1)%6,(i+1)*6+k))
faces+=[tuple(range(5,-1,-1)),tuple(range(42,48))]
body=mesh('Coachbuilt '+kind+' monocoque',verts,faces,coat,bevel=.018)
for axle in(-1,1):
 for side in(-1,1):
  bpy.ops.mesh.primitive_cylinder_add(vertices=64,radius=rw+.065,depth=.64,location=(side*W,axle*wb/2,wheel_z),rotation=(0,math.pi/2,0));cut=bpy.context.object
  modifier=body.modifiers.new('Actual wheel arch opening','BOOLEAN');modifier.operation='DIFFERENCE';modifier.object=cut;bpy.context.view_layer.objects.active=body;bpy.ops.object.modifier_apply(modifier=modifier.name);bpy.data.objects.remove(cut,do_unlink=True)
slab('Sealed aerodynamic belly',(0,0,.18),(W*1.65,L*.88,.12),black,r=.045)
for end in(-1,1):
 slab('Impact absorbing bumper',(0,end*(L/2+.025),.43),(W*1.79,.15,.22),black,r=.035)
 slab('Sill stainless bumper blade',(0,end*(L/2+.11),.48),(W*1.62,.025,.033),chrome,r=.008)
for side in(-1,1):
 for lamp in range(2):slab('Rectangular headlight',(side*(W*.56+lamp*.20),-L/2-.11,.61 if kind!='sport'else .49),(.18,.025,.10),white,r=.012)
 slab('Horizontal rear lamp',(side*W*.48,L/2+.105,shoulder*.80),(W*.75,.026,.11),red,r=.012)
 slab('Amber turn signal',(side*W*.86,-L/2-.11,.47),(.12,.03,.065),amber,r=.01)
# Swept windshield and a materially different long-roof wagon or van cab.
fw=W*.80;tw=W*(.82 if kind in('suv','van')else .68)
roof_front=front+(.38 if kind=='van'else .62)
roof_rear=rear-(.15 if kind=='sedan'else .18 if kind in('suv','van','executive')else .42)
mesh('Laminated front windscreen',[(-fw,front,shoulder), (fw,front,shoulder),(tw,roof_front,roof-.04),(-tw,roof_front,roof-.04)],[(0,1,2,3)],glass)
slab('Formed steel roof',(0,(roof_front+roof_rear)/2,roof),(tw*2,roof_rear-roof_front,.065),coat,r=.035)
rearbase=shoulder if kind not in('suv','van')else shoulder+.15
mesh('Rear hatch glazing',[(-tw,roof_rear,roof-.04),(tw,roof_rear,roof-.04),(fw,rear,rearbase),(-fw,rear,rearbase)],[(0,1,2,3)],glass if kind!='van'else coat)
for side in(-1,1):
 bar('A-pillar',(side*fw,front,shoulder),(side*tw,roof_front,roof),.035,coat)
 bar('D-pillar',(side*tw,roof_rear,roof),(side*fw,rear,rearbase),.038,coat)
 bar('Structural sill',(side*W*.99,front,.35),(side*W*.99,rear,.35),.045,chrome)
 if kind=='sport':splits=[(front+.05,rear-.05,'F')]
 elif kind=='van':splits=[(front+.05,-.05,'F'),(.10,rear-.12,'Cargo')]
 else:
  mid=(front+rear)*.5;splits=[(front+.05,mid-.035,'F'),(mid+.035,rear-.05,'R')]
 for ya,yb,row in splits:
  sliding=kind=='van'and row=='Cargo';name=('Sliding_'if sliding else 'Swing_')+row+('L'if side<0 else'R')
  pivot=empty(name,root,(side*W*.98,ya,shoulder*.8))
  def leaf(label,points,material):return mesh(label,[tuple(Vector(p)-pivot.location)for p in points],[(0,1,2,3)],material,pivot,.007)
  leaf('Pressed stainless door panel',[(side*W*.995,ya,.43),(side*W*.995,yb,.43),(side*W*.98,yb,shoulder),(side*W*.98,ya,shoulder)],coat)
  # Window heads follow each class roof rather than stretching one coupe mesh.
  ta=max(roof_front,ya+.08);tb=min(roof_rear,yb-.08)
  if tb>ta:
   leaf('Tinted door glass',[(side*fw,ya,shoulder+.02),(side*fw,yb,shoulder+.02),(side*tw,tb,roof-.08),(side*tw,ta,roof-.08)],coat if sliding else glass)
   for y in(ta,tb):bar('Window divider',Vector((side*fw,y,shoulder))-pivot.location,Vector((side*tw,y,roof-.065))-pivot.location,.022,coat,pivot)
  slab('Inset door handle',Vector((side*W*1.01,yb-.19,shoulder*.84))-pivot.location,(.035,.21,.04),chrome,pivot,.008)
  slab('Stitched inner door card',Vector((side*W*.91,(ya+yb)/2,shoulder*.68))-pivot.location,(.045,(yb-ya)*.82,.23),seatmat,pivot,.02)
  if sliding:bar('Cargo sliding track',(side*W*1.01,ya,shoulder+.045),(side*W*1.01,rear,shoulder+.045),.018,chrome)
 mirror=slab('Aero mirror housing',(side*(W+.10),front+.17,shoulder+.12),(.24,.25,.13),coat,r=.035)
 slab('Mirror reflective lens',(side*(W+.10),front+.30,shoulder+.12),(.18,.015,.09),glass,r=.01)
 # Tailored seats with actual bolsters, perforation details, headrests, and belts.
 for index,y in enumerate(rows):
  x=side*W*.43;seatY=.28 if kind=='sport'else .48 if kind not in('suv','van')else .67
  slab('Sculpted seat cushion',(x,y,seatY),(.65,.60,.18),seatmat,r=.075)
  back=slab('Bolstered seat back',(x,y+.25,seatY+.31),(.63,.15,.63),seatmat,r=.06);back.rotation_euler.x=-.12
  slab('Adjustable head restraint',(x,y+.27,seatY+(.62 if kind=='sport'else .72)),(.32,.13,.19),seatmat,r=.045)
  for edge in(-1,1):
   bar('Double seat stitching',(x+edge*.26,y-.23,seatY+.095),(x+edge*.26,y+.22,seatY+.095),.004,gold if kind=='executive'else chrome)
   bar('Seat side bolster',(x+edge*.28,y+.22,seatY+.12),(x+edge*.28,y+.27,seatY+.56),.025,seatmat)
  bar('Three point shoulder belt',(side*W*.74,y+.28,seatY+(.62 if kind=='sport'else .72)),(side*W*.14,y-.2,seatY+.1),.014,black)
# Detailed cockpit shared functional placement, different dimensions and finish.
dashY=front+.15;dashZ=shoulder+.02
slab('Soft moulded dashboard',(0,dashY,dashZ),(W*1.62,.32,.19),black,r=.055)
slab('Driver digital instrument cluster',(-W*.43,dashY+.18,dashZ+.08),(.52,.025,.13),display,r=.012)
slab('Center touch interface',(0,dashY+.18,dashZ+.10),(.27,.025,.15),display,r=.015)
slab('Center console',(0,rows[0]+.02,.57 if kind not in('suv','van')else .76),(.23,.88,.25),gold if kind=='executive'else black,r=.035)
steering=torus('Steering wheel',(-W*.43,dashY+.35,dashZ+.03),.16,.019,leather,axis='Z');steering.rotation_euler.x=math.pi/2
bar('Steering column',(-W*.43,dashY,dashZ-.12),(-W*.43,dashY+.35,dashZ+.03),.028,black)
slab('Interior rearview mirror',(0,roof_front+.12,roof-.12),(.24,.07,.08),chrome,r=.016)
for side in(-1,1):bar('Cabin ambient light',(side*tw*.96,roof_front+.12,roof-.09),(side*tw*.96,roof_rear-.1,roof-.09),.008,amber if kind=='executive'else cyan)
if kind=='sport':
 for side in(-1,1):
  mesh('Integrated rear haunch intake',[(side*W,.65,.50),(side*W,1.25,.55),(side*(W+.08),1.25,.69),(side*(W+.08),.65,.67)],[(0,1,2,3)],black)
  bar('Rear wing pylon',(side*.68,L/2-.35,.76),(side*.68,L/2-.28,.98),.022,steel)
 slab('Rear aerofoil',(0,L/2-.23,.99),(W*1.92,.29,.055),coat,r=.016)
if kind=='suv':
 for side in(-1,1):bar('Roof luggage rail',(side*tw*.88,roof_front+.2,roof+.08),(side*tw*.88,roof_rear-.15,roof+.08),.03,chrome)
 for z in(.46,.65,.84):slab('Reinforced lower grille',(0,-L/2-.105,z),(W*1.2,.02,.035),black,r=.007)
if kind=='van':
 slab('Cargo bulkhead',(0,-.05,1.23),(W*1.72,.07,1.53),black,r=.02)
 for x in(-.65,0,.65):bar('Cargo tie-down floor rail',(x,.18,.34),(x,L/2-.3,.34),.018,chrome)
 for side in(-1,1):
  slab('Split cargo rear door',(side*W*.43,L/2-.05,1.20),(W*.84,.07,1.65),coat,r=.02)
  bar('Cargo door locking bar',(side*.15,L/2+.01,.55),(side*.15,L/2+.01,1.83),.02,chrome)
  for z in(.6,.9,1.2,1.5):slab('Cargo side reinforcement',(side*W*.92,1.1,z),(.025,1.9,.025),chrome,r=.007)
if kind=='executive':
 for side in(-1,1):bar('Champagne beltline trim',(side*W,front,shoulder*.93),(side*W,rear,shoulder*.93),.012,gold)
 slab('Rear executive console',(0,1.32,.58),(.25,.85,.37),seatmat,r=.04)
 slab('Rear executive display',(0,.96,.86),(.22,.026,.16),display,r=.012)
# Mechanical wheel architecture is authored at the actual axle positions and radius.
for side in(-1,1):
 for y,axle in[(-wb/2,'F'),(wb/2,'R')]:
  pivot=empty('WheelPivot_'+axle+('L'if side<0 else'R'),root,(side*(W+.015),y,wheel_z))
  torus('Detailed road tyre',(0,0,0),rw*.79,rw*.21,rubber,pivot)
  torus('Machined alloy rim',(side*.075,0,0),rw*.64,.022,chrome,pivot)
  torus('Ventilated brake disc',(side*.055,0,0),rw*.48,.012,steel,pivot)
  torus('Hover propulsion ring',(side*.092,0,0),rw*.55,.014,cyan,pivot)
  for spoke in range(7 if kind in('suv','van')else 5):
   a=spoke*math.tau/(7 if kind in('suv','van')else 5);bar('Machined radial wheel spoke',(side*.078,0,0),(side*.078,rw*.59*math.cos(a),rw*.59*math.sin(a)),.022,chrome,pivot)
  for tread in range(48):
   a=tread*math.tau/48;bar('Moulded tyre tread',(-.055,rw*.99*math.cos(a),rw*.99*math.sin(a)),(.055,rw*.99*math.cos(a+.025),rw*.99*math.sin(a+.025)),.004,black,pivot)
  bar('Independent reinforced suspension',(side*W*.75,y,.46),(side*W,y,wheel_z),.045 if kind in('suv','van')else .033,steel)
# Export same units and forward orientation as the verified coupe.
for o in list(bpy.context.scene.objects):
 if o.type=='MESH':
  bpy.context.view_layer.objects.active=o
  for modifier in list(o.modifiers):
   try:bpy.ops.object.modifier_apply(modifier=modifier.name)
   except RuntimeError:pass
Path(OUT).parent.mkdir(parents=True,exist_ok=True)
from pathlib import Path
exec(compile(Path(__file__).with_name('mesh_optimization.py').read_text(), 'mesh_optimization.py', 'exec'))
merge_static_vehicle_geometry(root)
bpy.ops.export_scene.gltf(filepath=OUT,export_format='GLB',export_yup=True,export_cameras=False,export_lights=False)
print('EXPORTED',kind,OUT)
if os.environ.get('SCALLYWAG_FLEET_PREVIEW'):
 bpy.ops.mesh.primitive_plane_add(size=100,location=(0,0,-.03));bpy.context.object.data.materials.append(mat('Studio floor',(.07,.09,.11),.1,.32))
 world=bpy.context.scene.world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.18,.23,.3,1);world.node_tree.nodes['Background'].inputs[1].default_value=.5
 for at,power,size in[((3,-5,6),1800,5),((-4,-1,4),1300,4),((1,6,6),2200,4)]:
  bpy.ops.object.light_add(type='AREA',location=at);light=bpy.context.object;light.data.energy=power;light.data.shape='DISK';light.data.size=size;light.rotation_euler=(Vector((0,0,.8))-light.location).to_track_quat('-Z','Y').to_euler()
 bpy.ops.object.camera_add(location=(6,-8,3.6));camera=bpy.context.object;camera.rotation_euler=(Vector((0,0,.85))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.lens=52;bpy.context.scene.camera=camera
 scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=20;scene.render.resolution_x=1100;scene.render.resolution_y=700;scene.render.resolution_percentage=100;scene.render.filepath=os.environ['SCALLYWAG_FLEET_PREVIEW'];bpy.ops.render.render(write_still=True)
