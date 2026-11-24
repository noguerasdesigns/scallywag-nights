"""Original upholstered beds and sanitary fittings for the Brickell showcase.
Metres, UV-mapped cloth folds, manufactured joinery, individually designed silhouettes.
No third-party model or trademark content. Run in Blender, SCALLYWAG_HOUSING_OUT sets destination.
"""
import bpy, math, os, random
from mathutils import Vector
OUT=os.environ.get('SCALLYWAG_HOUSING_OUT','/tmp/sn-ref/housing-assets')
os.makedirs(OUT,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def material(name,c,metal=0,rough=.5):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough;return m
ivory=material('Woven ivory linen',(.73,.70,.64),rough=.91);charcoal=material('Graphite twill',(.055,.071,.087),rough=.82);velvet=material('Deep petrol velvet',(.025,.105,.11),rough=.77);cotton=material('Warm white cotton',(.86,.85,.80),rough=.92);goldcloth=material('Champagne woven runner',(.44,.30,.12),rough=.82);oak=material('Warm oak joinery',(.32,.18,.085),rough=.41);dark=material('Blackened ash',(.028,.032,.034),rough=.38);gold=material('Brushed champagne brass',(.60,.39,.12),.88,.27);chrome=material('Polished sanitary steel',(.58,.64,.68),1,.15);porcelain=material('Glazed porcelain',(.84,.86,.84),0,.18);cane=material('Natural woven cane',(.42,.29,.13),rough=.64)
def mesh(name,v,f,mat):
 me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);o.data.materials.append(mat)
 uv=me.uv_layers.new(name='Furniture UV')
 for p in me.polygons:
  p.use_smooth=True
  for loop in p.loop_indices:
   q=me.vertices[me.loops[loop].vertex_index].co;uv.data[loop].uv=((q.x,q.y) if abs(p.normal.z)>.5 else(q.x,q.z)if abs(p.normal.y)>.5 else(q.y,q.z))
 return o
def frame(name,at,size,mat,radius=.04):
 # Construct finished joinery; bevelled manufacturing profiles are applied at export.
 x,y,z=[s*.5 for s in size];v=[(a*x,b*y,c*z)for a,b,c in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
 o=mesh(name,v,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],mat);o.location=at
 m=o.modifiers.new('Finished edge radius','BEVEL');m.width=radius;m.segments=5;o.modifiers.new('Joinery normals','WEIGHTED_NORMAL');return o
def rod(name,a,b,r,mat):
 a,b=Vector(a),Vector(b);axis=(b-a).normalized();u=axis.cross(Vector((0,0,1)));u=u.normalized()if u.length>.01 else Vector((1,0,0));w=axis.cross(u);v=[]
 for p in (a,b):
  for i in range(12):v.append(tuple(p+r*(u*math.cos(i*math.tau/12)+w*math.sin(i*math.tau/12))))
 return mesh(name,v,[(i,(i+1)%12,(i+1)%12+12,i+12)for i in range(12)]+[tuple(range(11,-1,-1)),tuple(range(12,24))],mat)
def cloth(name,at,width,length,mat,seed=1,pillow=False):
 # Actual drape and compression folds, rather than a rectangular bedding block.
 rng=random.Random(seed);phase=rng.random()*math.tau;nx,ny=(44,30)if pillow else(72,84);v=[];f=[]
 for j in range(ny+1):
  y=j/ny;yy=(y-.5)*length
  for i in range(nx+1):
   x=i/nx;xx=(x-.5)*width;edge=min(x,1-x,y,1-y)
   if pillow:
    h=.025+.13*math.sin(math.pi*x)**.55*math.sin(math.pi*y)**.55
    h+=.012*math.sin(y*34+x*9+phase)*math.exp(-min(x,1-x)*14)
   else:
    h=.006*math.sin(xx*20+yy*7+phase)+.004*math.sin(yy*36+xx*11)
    h+=.025*math.exp(-((yy-.6)*8)**2)*math.sin(xx*12+phase)
    edge_x=min(x,1-x)
    if edge_x<.045:
     xx=(-1 if x<.5 else 1)*(width*.5+.012+(.045-edge_x)*.6)
     h-=max(0,.045-edge_x)*2.6
    if y<.04:
     yy=-length*.5-.045+(.04-y)*-.5
     h-=max(0,.04-y)*2.5
   v.append((xx,yy,h))
   if i and j:
    k=j*(nx+1)+i;f.append((k-nx-2,k-nx-1,k,k-1))
 o=mesh(name,v,f,mat);o.location=at;m=o.modifiers.new('Sewn textile thickness','SOLIDIFY');m.thickness=.025 if pillow else .018
 # Piping follows the draped border rather than floating on an undeformed plane.
 for col in(0,nx):
  for row in range(0,ny,2):
   a=Vector(v[row*(nx+1)+col])+Vector(at);b=Vector(v[min(ny,row+2)*(nx+1)+col])+Vector(at)
   rod('Sewn edge piping',a,b,.002,mat)
 return o
def save(name):
 bpy.ops.object.select_all(action='SELECT')
 for o in list(bpy.context.selected_objects):
  if o.type!='MESH':continue
  bpy.context.view_layer.objects.active=o
  for m in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=m.name)
 # Static collection is a single mesh with shared material slots, efficient in Unity.
 meshes=[o for o in bpy.context.selected_objects if o.type=='MESH'];bpy.context.view_layer.objects.active=meshes[0];bpy.ops.object.join();o=bpy.context.object;o.name=name
 bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
 bpy.ops.export_scene.gltf(filepath=os.path.join(OUT,name+'.glb'),export_format='GLB',use_selection=True,export_yup=True)
 bpy.ops.object.delete(use_global=False)
for style in range(4):
 wood=[oak,dark,gold,oak][style];fabric=[ivory,charcoal,velvet,cotton][style]
 # Open slatted bed foundation with individually shaped rails, legs, and sprung mattress.
 for side in(-1,1):
  frame('Side rail',(side*1.04,0,.24),(.105,2.22,.25),wood,.025)
  for y in(-.90,.90):rod('Tapered bed leg',(side*.96,y,.04),(side*.93,y,.28),.045,wood)
 for y in(-1.08,1.08):frame('End rail',(0,y,.24),(2.13,.10,.25),wood,.025)
 for n in range(17):frame('Bent laminated support slat',(0,-.99+n*.122,.32),(1.98,.085,.035),oak,.012)
 frame('Piped sprung mattress',(0,0,.46),(2.03,2.10,.25),cotton,.12)
 cloth('Draped duvet',(0,-.16,.62),2.09,1.82,fabric,style+2099)
 cloth('Folded runner',(0,-.76,.65),2.1,.35,[charcoal,ivory,goldcloth,velvet][style],style+88)
 for side in(-1,1):cloth('Lofted linen pillow',(side*.49,.69,.63),.87,.54,cotton,style*2+side+40,True)
 if style==0:
  frame('Floating upholstered headboard',(0,1.16,.73),(2.45,.16,1.02),fabric,.08)
  for side in(-1,1):frame('Oak headboard edge',(side*1.25,1.16,.73),(.06,.18,1.08),oak,.018)
 elif style==1:
  for i in range(13):frame('Vertical channel headboard',(-1.18+i*.196,1.16,.83),(.186,.18,1.35),fabric,.07)
  frame('Graphite plinth',(0,0,.11),(2.18,2.29,.14),dark,.055)
 elif style==2:
  for i in range(9):
   x=(i-4)*.27;h=1.15+.32*math.cos(x*1.1);frame('Deco scalloped upholstered panel',(x,1.16,h*.5+.12),(.26,.16,h),fabric,.11)
   rod('Brass fan reveal',(x-.137,1.05,.25),(x-.137,1.05,h+.1),.012,gold)
  for side in(-1,1):rod('Deco round foot post',(side*1.07,-1.1,.04),(side*1.07,-1.1,.45),.035,gold)
 else:
  for side in(-1,1):rod('Cane headboard post',(side*1.18,1.18,.15),(side*1.18,1.18,1.3),.05,oak)
  for z in(.44,1.26):rod('Cane frame rail',(-1.18,1.18,z),(1.18,1.18,z),.05,oak)
  for i in range(36):rod('Woven cane warp',(-1.12+i*.064,1.18,.47),(-1.12+i*.064,1.18,1.23),.008,cane)
  for i in range(14):rod('Woven cane weft',(-1.12,1.165,.48+i*.055),(1.12,1.165,.48+i*.055),.009,cane)
 save(['BedMinimal','BedCyber','BedDeco','BedMiami'][style])
# Freestanding double-walled porcelain bath, continuous rim and shaped inner bowl.
profiles=[(.72,.31,.08),(.92,.43,.12),(1.07,.51,.52),(1.08,.52,.60),(1.04,.49,.64),(.97,.43,.60),(.91,.38,.24),(.76,.27,.15),(0,0,.15)]
v=[];f=[];N=96
for row,(rx,ry,z)in enumerate(profiles):
 for i in range(N):
  a=i*math.tau/N;v.append((rx*math.cos(a),ry*math.sin(a),z))
  if row:f.append(((row-1)*N+i,(row-1)*N+(i+1)%N,row*N+(i+1)%N,row*N+i))
mesh('Continuous porcelain bath shell',v,f,porcelain)
rod('Bath filler riser',(1.15,0,.03),(1.15,0,.85),.035,chrome);rod('Bath filler spout',(1.15,0,.85),(.87,0,.85),.035,chrome)
rod('Chrome waste',(0,0,.151),(.01,0,.151),.045,chrome)
save('BathTub')
print('Residential original collection ready',OUT)
# Sculpted, dimensioned fitness equipment for the penthouse mezzanine.
steel=material('Fitness powder-coated steel',(.055,.065,.075),.62,.36);rubber=material('Fitness grip elastomer',(.025,.027,.03),rough=.80)
for side in(-1,1):
 rod('Bike stabilizer',(side*.35,-.52,.07),(side*.35,.55,.07),.035,steel)
 rod('Exercise bike triangle',(side*.07,-.40,.12),(side*.07,.25,.57),.035,steel)
 rod('Exercise bike triangle',(side*.07,.25,.57),(side*.07,.48,.12),.035,steel)
 rod('Exercise bike diagonal',(side*.07,-.40,.12),(side*.07,.48,.12),.035,steel)
rod('Bike seat mast',(0,.16,.47),(0,.10,1.02),.032,chrome)
cloth('Contoured exercise saddle',(0,.10,1.02),.32,.40,rubber,144,True)
rod('Flywheel bearing',(-.15,-.28,.40),(.15,-.28,.40),.245,steel)
rod('Flywheel polished rim',(-.17,-.28,.40),(-.15,-.28,.40),.248,chrome)
rod('Crank axle',(-.23,-.07,.40),(.23,-.07,.40),.025,chrome)
for side in(-1,1):
 rod('Opposed pedal crank',(side*.22,-.07,.40),(side*.22,-.07+side*.16,.40),.018,chrome)
 frame('Caged exercise pedal',(side*.30,-.07+side*.16,.40),(.16,.13,.035),rubber,.018)
rod('Handlebar mast',(0,-.45,.16),(0,-.60,1.05),.035,steel)
rod('Handlebar cross tube',(-.28,-.64,1.10),(.28,-.64,1.10),.025,chrome)
for side in(-1,1):rod('Rubber handlebar grip',(side*.28,-.64,1.10),(side*.28,-.82,1.12),.035,rubber)
frame('Exercise telemetry console',(0,-.65,1.22),(.27,.07,.18),dark,.025)
save('ExerciseBike')
for side in(-1,1):
 rod('Bench chassis',(side*.28,-.85,.07),(side*.28,.85,.07),.045,steel)
 for y in(-.65,.65):rod('Bench support',(side*.28,y,.07),(side*.22,y,.40),.04,steel)
frame('Upholstered bench pad',(0,0,.49),(.55,1.78,.16),rubber,.075)
for y in(-.65,0,.65):
 for side in(-1,1):
  centre=(side*.62,y,.13)
  rod('Knurled dumbbell handle',(centre[0]-.15,y,.13),(centre[0]+.15,y,.13),.022,chrome)
  for end in(-1,1):rod('Calibrated dumbbell plate',(centre[0]+end*.10,y,.13),(centre[0]+end*.20,y,.13),.105,rubber)
save('WeightBench')
