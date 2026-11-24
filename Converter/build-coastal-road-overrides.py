#!/usr/bin/env python3
"""Clip superseded flat causeway pavement from native city cells over mapped water.

The source City files are read-only. Skyline hashes and Mirror City's source cells remain
unchanged. This writes guarded native-only SNC overlays under StreamingAssets/Coastal.
Requires Python 3.10+, Shapely 2.1+ (constrained triangulation).
"""
from __future__ import annotations
import argparse, collections, hashlib, json, math, struct
from dataclasses import dataclass
from pathlib import Path
from shapely import constrained_delaunay_triangles, union_all, transform
from shapely.geometry import LineString, Polygon, box, shape

ROOT=Path(__file__).resolve().parents[1]
ELIGIBLE={3,4,5}  # road surfaces, sidewalks/kerbs, paint; no land or buildings
SHORE_PROTECTION=.20
PAVEMENT_MARGIN=3.0
MAX_SOURCE_HEIGHT=.25
MIN_SOURCE_HEIGHT=-.10

def sha(raw): return hashlib.sha256(raw).hexdigest()
def polygons(geometry):
    if geometry.geom_type=='Polygon' and not geometry.is_empty: yield geometry
    elif hasattr(geometry,'geoms'):
        for child in geometry.geoms: yield from polygons(child)
def lines(geometry):
    if geometry.geom_type=='LineString' and geometry.length>1e-8: yield geometry
    elif hasattr(geometry,'geoms'):
        for child in geometry.geoms: yield from lines(child)

def cross2(a,b,c): return (b[0]-a[0])*(c[2]-a[2])-(b[2]-a[2])*(c[0]-a[0])
def magnitude3(a,b,c):
    u=[b[i]-a[i]for i in range(3)];v=[c[i]-a[i]for i in range(3)]
    return math.sqrt(sum(q*q for q in [u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]]))
def mix(a,b,t): return tuple(x+(y-x)*t for x,y in zip(a,b))
def barycentric(point,triangle):
    a,b,c=triangle;den=cross2(a,b,c);x,z=point
    u=((b[0]-x)*(c[2]-z)-(b[2]-z)*(c[0]-x))/den
    v=((c[0]-x)*(a[2]-z)-(c[2]-z)*(a[0]-x))/den
    w=1-u-v
    return tuple(u*a[i]+v*b[i]+w*c[i] for i in range(7))

def clip_scalar(records,scalar,threshold,greater):
    if not records:return []
    output=[];prior=records[-1];pv=scalar(prior)-threshold;pin=pv>=-1e-9 if greater else pv<=1e-9
    for current in records:
        cv=scalar(current)-threshold;cin=cv>=-1e-9 if greater else cv<=1e-9
        if cin!=pin:
            t=pv/(pv-cv);output.append(mix(prior,current,t))
        if cin:output.append(current)
        prior,pv,pin=current,cv,cin
    return output

@dataclass
class Layer:
    kind:int;sub:int;segments:bool;records:list;indices:list;raw:bytes

def read_cell(raw):
    if raw[:4]!=b'SNC1':raise ValueError('Invalid SNC header')
    count=struct.unpack_from('<H',raw,4)[0];offset=6;layers=[]
    for _ in range(count):
        start=offset;kind,sub,segments,nv,ni=struct.unpack_from('<BBBII',raw,offset);offset+=11
        positions=[struct.unpack_from('<fff',raw,offset+i*12)for i in range(nv)];offset+=nv*12
        uv=[struct.unpack_from('<ff',raw,offset+i*8)for i in range(nv)];offset+=nv*8
        uv2=[struct.unpack_from('<ff',raw,offset+i*8)for i in range(nv)];offset+=nv*8
        ids=list(struct.unpack_from('<'+'I'*ni,raw,offset));offset+=ni*4
        layers.append(Layer(kind,sub,bool(segments),[p+u+v for p,u,v in zip(positions,uv,uv2)],ids,raw[start:offset]))
    if offset!=len(raw):raise ValueError('Unexpected trailing SNC bytes')
    return layers

def serialize(layer,records,indices):
    chunks=[struct.pack('<BBBII',layer.kind,layer.sub,int(layer.segments),len(records),len(indices))]
    for low,high,fmt in [(0,3,'<fff'),(3,5,'<ff'),(5,7,'<ff')]:chunks.append(b''.join(struct.pack(fmt,*r[low:high])for r in records))
    chunks.append(struct.pack('<'+'I'*len(indices),*indices));return b''.join(chunks)

def clip_layer(layer,mask):
    if layer.kind not in ELIGIBLE or layer.segments:return layer.raw,None
    records=list(layer.records);indices=[];stats=collections.Counter();bounds=mask.bounds
    def append_triangle(triangle):
        if magnitude3(*triangle)<1e-8:return
        first=len(records);records.extend(triangle);indices.extend([first,first+1,first+2])
    for ia,ib,ic in zip(layer.indices[::3],layer.indices[1::3],layer.indices[2::3]):
        tri=[layer.records[i]for i in[ia,ib,ic]]
        if max(v[1]for v in tri)>MAX_SOURCE_HEIGHT or min(v[1]for v in tri)<MIN_SOURCE_HEIGHT:
            indices.extend([ia,ib,ic]);continue
        if max(v[0]for v in tri)<bounds[0]or min(v[0]for v in tri)>bounds[2]or max(v[2]for v in tri)<bounds[1]or min(v[2]for v in tri)>bounds[3]:
            indices.extend([ia,ib,ic]);continue
        signed=cross2(*tri)
        if abs(signed)>1e-8:
            projected=Polygon([(v[0],v[2])for v in tri])
            intersection=projected.intersection(mask)
            if intersection.area<1e-8:indices.extend([ia,ib,ic]);continue
            stats['sourceTrianglesClipped']+=1;stats['planAreaRemoved']+=intersection.area
            remaining=projected.difference(mask)
            for polygon in polygons(remaining):
                for face in constrained_delaunay_triangles(polygon).geoms:
                    values=[barycentric(p,tri)for p in list(face.exterior.coords)[:3]]
                    if cross2(*values)*signed<0:values[1],values[2]=values[2],values[1]
                    append_triangle(values)
        else:
            # Kerb triangles collapse to an edge in plan. Clip their 3-D attributes
            # against retained along-edge intervals, preserving their real height.
            a,b=max(((a,b)for a in tri for b in tri),key=lambda p:(p[0][0]-p[1][0])**2+(p[0][2]-p[1][2])**2)
            length=math.hypot(b[0]-a[0],b[2]-a[2])
            if length<1e-8:indices.extend([ia,ib,ic]);continue
            dx,dz=(b[0]-a[0])/length,(b[2]-a[2])/length
            source_line=LineString([(a[0],a[2]),(b[0],b[2])]);retained=source_line.difference(mask)
            if abs(retained.length-length)<1e-8:indices.extend([ia,ib,ic]);continue
            stats['sourceVerticalTrianglesClipped']+=1
            scalar=lambda record:(record[0]-a[0])*dx+(record[2]-a[2])*dz
            kept_faces=[]
            for part in lines(retained):
                along=[(x-a[0])*dx+(z-a[2])*dz for x,z in part.coords]
                kept=clip_scalar(clip_scalar(tri,scalar,min(along),True),scalar,max(along),False)
                for i in range(1,len(kept)-1):
                    values=[kept[0],kept[i],kept[i+1]];append_triangle(values);kept_faces.append(Polygon([(scalar(v),v[1])for v in values]))
            source_face=Polygon([(scalar(v),v[1])for v in tri]);blocked=[]
            for part in lines(source_line.intersection(mask)):
                along=[(x-a[0])*dx+(z-a[2])*dz for x,z in part.coords];blocked.append(box(min(along),MIN_SOURCE_HEIGHT-.01,max(along),MAX_SOURCE_HEIGHT+.01))
            assert source_face.difference(union_all(kept_faces)).difference(union_all(blocked).buffer(1e-6)).area<1e-7,'Kerb clipped outside water interval'
    if not stats:return layer.raw,None
    stats['beforeTriangles']=len(layer.indices)//3;stats['afterTriangles']=len(indices)//3
    return serialize(layer,records,indices),dict(stats)

def pavement_geometry(layer):
    geometry=[]
    if layer.kind not in ELIGIBLE or layer.segments:return None
    for ids in zip(layer.indices[::3],layer.indices[1::3],layer.indices[2::3]):
        tri=[layer.records[i]for i in ids]
        if min(v[1]for v in tri)<MIN_SOURCE_HEIGHT or max(v[1]for v in tri)>MAX_SOURCE_HEIGHT:continue
        if abs(cross2(*tri))>1e-8:geometry.append(Polygon([(v[0],v[2])for v in tri]))
    return union_all(geometry) if geometry else Polygon()

def audit_pair(original,override,mask,land):
    before=read_cell(original);after=read_cell(override);assert len(before)==len(after)
    removed=[];max_outside=0;unchanged=0
    for a,b in zip(before,after):
        assert (a.kind,a.sub,a.segments)==(b.kind,b.sub,b.segments)
        if a.kind not in ELIGIBLE or a.segments:
            assert a.raw==b.raw,'Non-pavement source layer changed';unchanged+=1;continue
        if a.raw==b.raw:unchanged+=1;continue
        assert b.records[:len(a.records)]==a.records,'Original vertex attributes changed'
        old=pavement_geometry(a);new=pavement_geometry(b);loss=old.difference(new)
        # Float32 serialization may move cut points by fractions of a millimetre.
        core_loss=old.buffer(-.002).difference(new.buffer(.002))
        assert core_loss.difference(mask.buffer(.002)).area<.0001,'Removed outside permitted water corridor'
        assert core_loss.intersection(land.buffer(.19)).area<.0001,'Protected mapped land was removed'
        assert new.difference(old.buffer(.002)).area<.0001,'New pavement appeared outside source geometry'
        assert new.intersection(mask.buffer(-.003)).area<.0001,'Residual cap inside clearance mask'
        max_outside=max(max_outside,loss.difference(mask).area);removed.append(loss)
    return {'unchangedLayers':unchanged,'removedPavementArea':union_all(removed).area,'float32BoundaryAreaOutsideExactMask':max_outside}

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--shoreline',type=Path,default=ROOT/'Converter/data/coastal-native-shoreline.json');parser.add_argument('--output',type=Path,default=ROOT/'Assets/StreamingAssets/Coastal/RoadOverrides');args=parser.parse_args()
    city=ROOT/'Assets/StreamingAssets/City';world_raw=(city/'world.json').read_bytes();world=json.loads(world_raw)
    network_raw=(ROOT/'Assets/StreamingAssets/Coastal/network.json').read_bytes();network=json.loads(network_raw)
    assert network['sourceWorldSha256']==sha(world_raw),'Coastal network is stale'
    shoreline_raw=args.shoreline.read_bytes();shoreline=json.loads(shoreline_raw);assert shoreline['crs']==network['crs']
    land=transform(shape(shoreline['land']),lambda x,z:(x,-z),interleaved=False)
    new_widths={r['sourceId']:r['width']for r in network['roads']};replaced=set(network['replaceIds'])
    corridors=[LineString(list(zip(r['pts'][::2],r['pts'][1::2]))).buffer(max(r['width'],new_widths.get(r['id'],0))*.5+PAVEMENT_MARGIN,join_style='mitre')for r in world['roads']if r['id']in replaced and len(r['pts'])>=4]
    # Only superseded original roads form the removal mask, never newly built streets.
    mask=union_all(corridors).difference(land.buffer(SHORE_PROTECTION))
    args.output.mkdir(parents=True,exist_ok=True);cells=[];totals=collections.Counter();source_hashes={}
    for cell in world['cells']:
        tile=box(cell['x']*250,-(cell['z']+1)*250,(cell['x']+1)*250,-cell['z']*250)
        if not tile.intersects(mask):continue
        clipped=mask.intersection(tile.buffer(.01))
        if clipped.is_empty:continue
        path=city/'cells'/(cell['key']+'.bin');original=path.read_bytes();source_hashes[path]=sha(original);layers=read_cell(original);parts=[];changes=[]
        for index,layer in enumerate(layers):
            binary,stats=clip_layer(layer,clipped);parts.append(binary)
            if stats:
                changes.append(dict(layer=index,kind=layer.kind,sub=layer.sub,**stats))
                for key,value in stats.items():totals[key]+=value
        if not changes:continue
        override=b'SNC1'+struct.pack('<H',len(parts))+b''.join(parts);audit=audit_pair(original,override,mask,land)
        filename=cell['key']+'.bin';(args.output/filename).write_bytes(override)
        cells.append({'key':cell['key'],'sourceSha256':sha(original),'overrideSha256':sha(override),'changes':changes,'audit':audit})
    # Representative centreline sites had a source cap and now have open water below
    # the rebuilt span. Kept for independent Unity raycasts, not vessel certification.
    samples=[];geometry={}
    for cell in cells:
        original=read_cell((city/'cells'/(cell['key']+'.bin')).read_bytes())
        replacement=read_cell((args.output/(cell['key']+'.bin')).read_bytes())
        geometry[cell['key']]=(union_all([pavement_geometry(l)for l in original if l.kind in{3,4}]),union_all([pavement_geometry(l)for l in replacement if l.kind in{3,4}]))
    from shapely.geometry import Point
    for road in network['roads']:
        if road['name']!='MacArthur Causeway':continue
        for i in range(len(road['elevations'])-1):
            x=(road['pts'][i*2]+road['pts'][i*2+2])*.5;z=(road['pts'][i*2+1]+road['pts'][i*2+3])*.5;point=Point(x,z)
            key=f'{math.floor(x/250)}_{math.floor(-z/250)}'
            if key not in geometry or land.distance(point)<2 or not mask.buffer(-1).covers(point):continue
            old,new=geometry[key]
            if not old.covers(point)or new.distance(point)<.03:continue
            if any(math.hypot(x-p['x'],z-p['z'])<25 for p in samples):continue
            samples.append({'key':key,'x':round(x,3),'z':round(z,3),'deck':round((road['elevations'][i]+road['elevations'][i+1])*.5,4)})
    assert len(samples)>=8,'Insufficient independently probeable span samples'
    valid={c['key']+'.bin'for c in cells}
    for stale in args.output.glob('*.bin'):
        if stale.name not in valid:stale.unlink()
    assert all(sha(path.read_bytes())==digest for path,digest in source_hashes.items()),'Source city bytes changed'
    assert sha((city/'world.json').read_bytes())==sha(world_raw)
    manifest={'version':1,'sourceWorldSha256':sha(world_raw),'networkSha256':sha(network_raw),'shorelineSha256':sha(shoreline_raw),'shorelineSource':'Converter/data/coastal-native-shoreline.json','attribution':shoreline['attribution'],'sourceAxes':'Canonical source shoreline x east/z south; z is negated to the existing Unity north frame.','scope':'Native city only. Exact clipping of superseded low pavement in mapped water; source City files and Mirror inputs are unchanged. Not a vessel-clearance certification.','landProtectionMetres':SHORE_PROTECTION,'associatedPavementMarginMetres':PAVEMENT_MARGIN,'maximumSourceHeight':MAX_SOURCE_HEIGHT,'cells':cells,'clearanceSamples':samples,'stats':dict(totals)}
    (args.output.parent/'road-overrides.json').write_text(json.dumps(manifest,separators=(',',':'))+'\n')
    print(json.dumps({'cells':len(cells),'clearanceSamples':len(samples),'stats':dict(totals),'audits':[dict(key=c['key'],**c['audit'])for c in cells]}))
if __name__=='__main__':main()
