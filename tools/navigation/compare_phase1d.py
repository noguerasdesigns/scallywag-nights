"""Read-only comparison of source-verified, matched Phase 1D browser evidence."""
import json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
before=json.loads((ROOT/'docs/validation/phase-1d-before.json').read_text())
after=json.loads((ROOT/'docs/validation/phase-1d-after.json').read_text())
assert before['sourceMetadata']['sourceSHA256']==after['sourceMetadata']['sourceSHA256']
assert before['sourceMetadata']['cacheEnabled'] is False and after['sourceMetadata']['cacheEnabled'] is True
for run in [before,after]:
    assert run['completed'] and run['guard'] is None and run['actorsUnchanged']
    assert run['storageIsolation']=={'isolated':True,'persistentWritesForwarded':0}
    assert len(run['rows'])==24
    assert all(r['canvasPixels']==[1280,720] and r['pixelRatio']==1 and r['effectScale']==1 and r['missingVisibleSurfaceMeshes']==0 for r in run['rows'])
for a,b in zip(before['rows'],after['rows']):
    for key in ['lap','stop','worldXZ','userAgent','hardwareConcurrency','visibleGeometryBufferBytes','fullFrameDrawCalls','fullFrameTriangles']:assert a[key]==b[key],key
for a,b in zip(before['physical'],after['physical']):
    assert a['id']==b['id']
    for key in ['blocked','unsupported','lowHeadroom','stepDiscontinuities','samples']:assert a[key]==b[key],(a['id'],key)
assert after['surfaceRoundTrip']['pass']
assert after['rows'][-1]['surfaceGeometryBytes']<before['rows'][-1]['surfaceGeometryBytes']
for key in ['surfaceGeometryBytes','uniqueGeometryBufferBytes','chunks','floorTiles','mappedChunks','floorTriangleReferences','mappedColliderRecords']:
    assert after['rows'][15][key]==after['rows'][23][key],('repeated-lap retention growth',key)
def metrics(run):
    rows=run['rows'];end=rows[-1]
    result={k:end[k] for k in ['surfaceGeometryBytes','surfaceMeshes','uniqueGeometryBufferBytes','geometries','textures','programs','chunks','floorTiles','mappedChunks','floorTriangleReferences','mappedColliderRecords']}
    for key in ['streamMs','streamMaxFrameMs','medianFrameMs','p95FrameMs','heapUsedBytes']:
        values=[r[key] for r in rows if r[key] is not None];result[key]={'min':min(values),'max':max(values)}
    result['coldLapStreamSumMs']=round(sum(r['streamMs'] for r in rows[:8]),1)
    result['repeatLapStreamMaxMs']=max(r['streamMs'] for r in rows[8:])
    result['lapEndpoints']=[{k:rows[i][k] for k in ['lap','surfaceGeometryBytes','surfaceMeshes','geometries','uniqueGeometryBufferBytes','heapUsedBytes']} for i in [7,15,23]]
    return result
print(json.dumps({'pass':True,'sourceSHA256':before['sourceMetadata']['sourceSHA256'],'before':metrics(before),'after':metrics(after),'roundTrip':after['surfaceRoundTrip']},indent=2))
