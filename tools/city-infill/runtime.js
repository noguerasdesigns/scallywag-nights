// Begin bounded city infill pilot.
const INFILL_PILOT = {
  enabled: new URLSearchParams(location.search).get('infillPilot') === 'on' && geographicLayoutRequested(),
  data: null,
  cells: new Map(),
  loads: 0,
  releases: 0,
  held: new Set(),
  assets: null
};

function infillPilotAssets() {
  if (INFILL_PILOT.assets) return INFILL_PILOT.assets;
  const palette = mappedCityMaterials();
  const glass = new THREE.MeshStandardMaterial({
    color: 0x305869, emissive: 0x143341, roughness: 0.35, metalness: 0.45
  });
  const light = new THREE.MeshBasicMaterial({color: 0x91e6e8});
  const warm = new THREE.MeshBasicMaterial({color: 0xe8ba91});
  INFILL_PILOT.assets = {
    geometry: new THREE.BoxGeometry(1, 1, 1),
    walls: palette.facades, roof: palette.roof, glass, light, warm
  };
  return INFILL_PILOT.assets;
}

function buildInfillPilotCell(buildings, parent) {
  const assets = infillPilotAssets();
  const root = new THREE.Group();
  root.name = 'Vacant parcel infill';
  const batches = new Map();
  const shields = [];
  function part(material, x, bottom, z, width, height, depth, detail = false) {
    const key = material.uuid + ':' + detail;
    if (!batches.has(key)) batches.set(key, {material, detail, matrices: []});
    const matrix = new THREE.Matrix4().makeScale(width, height, depth);
    matrix.setPosition(x, bottom + height / 2, z);
    batches.get(key).matrices.push(matrix);
  }
  for (const building of buildings) {
    const [x,z] = building.center;
    const [left,back,right,front] = building.bounds;
    const width = right - left, depth = front - back;
    const variant = building.style;
    const wall = assets.walls[variant % assets.walls.length];
    const podium = [5.2,7.4,6,5.6][variant];
    const base = 0.02;
    function volume(material, cx, bottom, cz, w, h, d) {
      part(material, cx, bottom, cz, w, h, d);
      shields.push({x0:cx-w/2,x1:cx+w/2,z0:cz-d/2,z1:cz+d/2,y0:bottom,h:bottom+h,infillPilot:true});
    }
    volume(assets.roof,x,base,z,width,podium,depth);
    const trim = variant % 2 ? assets.warm : assets.light;
    for (const side of [-1,1]) {
      const facadeZ = z + side*(depth/2-.13);
      const facadeX = x + side*(width/2-.13);
      for (const offset of [-.26,0,.26]) {
        part(assets.glass,x+width*offset,base+.65,facadeZ,width*.22,podium*.64,.30,true);
        part(assets.glass,facadeX,base+.65,z+depth*offset,.30,podium*.64,depth*.22,true);
      }
      part(trim,x,base+podium-.48,facadeZ,width*.79,.13,.30,true);
      part(trim,facadeX,base+podium-.48,z,.30,.13,depth*.79,true);
    }
    const towerW = width - [4.2,7.4,3.2,5.5][variant];
    const towerD = depth - [4.6,4.2,5.8,3.4][variant];
    const tx = x + (variant % 2 ? .8 : -.65);
    const tz = z + (variant % 2 ? -.55 : .75);
    const crown = [9,3.2,6.8,2.4][variant];
    const floors = building.height - podium - crown;
    volume(wall,tx,base+podium,tz,towerW,floors,towerD);
    const crownBase = base+podium+floors;
    if (variant === 0) {
      volume(wall,tx,crownBase,tz,towerW*.85,5,towerD*.82);
      volume(assets.roof,tx-.7,crownBase+5,tz,towerW*.62,4,towerD*.63);
    } else {
      volume(assets.roof,tx,crownBase,tz,towerW*[.8,.56,.91,.67][variant],crown,towerD*.76);
    }
    const interval = [3.35,3.85,4.1,3.5][variant];
    for (let y = base+podium+1; y < base+podium+floors-1; y += interval) {
      for (const side of [-1,1]) {
        const panel = Math.round(y/interval + variant) % 4 ? assets.glass : (variant%2 ? assets.warm : assets.light);
        const offset = side*towerD/2;
        part(panel,tx,y,tz+offset,towerW*(variant%2?.82:.66),[1.12,1.5,1.06,1.3][variant],.10,true);
        part(assets.glass,tx+side*towerW/2,y,tz,.10,1.0,towerD*.67,true);
      }
    }
    const fins = 2 + variant % 4;
    for (let i = 1; i <= fins; i++) {
      const fx = tx + towerW*(i/(fins+1)-.5);
      part(assets.roof,fx,base+podium+.2,tz+towerD/2,.24,floors-.4,.28,true);
    }
  }
  for (const {material,detail,matrices} of batches.values()) {
    const mesh = new THREE.InstancedMesh(assets.geometry,material,matrices.length);
    matrices.forEach((matrix,i) => mesh.setMatrixAt(i,matrix));
    mesh.instanceMatrix.needsUpdate = true;
    mesh.frustumCulled = false;
    mesh.receiveShadow = true;
    mesh.userData.infillDetail = detail;
    root.add(mesh);
  }
  parent.add(root);
  return {root,shields};
}

function releaseInfillPilotCell(key, cell) {
  cell.root.parent?.remove(cell.root);
  for (const child of cell.root.children) child.dispose();
  const owned = new Set(cell.shields);
  for (let i = solids.length - 1; i >= 0; i--) {
    if (owned.has(solids[i])) solids.splice(i, 1);
  }
  INFILL_PILOT.cells.delete(key);
  INFILL_PILOT.releases++;
}

async function syncInfillPilot() {
  if (!INFILL_PILOT.enabled || !geographicWorldActive()) return;
  INFILL_PILOT.data ||= geographicJSON('geodata/infill-pilot/phase-1.json').then(data => {
    const byCell = new Map();
    for (const building of data.buildings) {
      if (!byCell.has(building.cell)) byCell.set(building.cell, []);
      byCell.get(building.cell).push(building);
    }
    return byCell;
  });
  const byCell = await INFILL_PILOT.data;
  for (const [key,cell] of INFILL_PILOT.cells) {
    if (!geographicNearCell(key,P.x,P.z,850)) releaseInfillPilotCell(key,cell);
  }
  for (const [key,buildings] of byCell) {
    if (!geographicNearCell(key,P.x,P.z,650)) continue;
    const source = BRICKELL_GEOGRAPHY.chunks.get(key);
    if (!source) continue;
    const parent = await source;
    if (!parent.userData.surfacesReady || !geographicNearCell(key,P.x,P.z,650)) continue;
    if (INFILL_PILOT.cells.has(key) || INFILL_PILOT.held.has(key)) continue;
    const points = Object.values(CHARACTER_PLACEMENT.records).filter(record => !record.deleted);
    const contains = (building,point) => {
      const [x0,z0,x1,z1] = building.bounds;
      return point.x > x0-2 && point.x < x1+2 && point.z > z0-2 && point.z < z1+2;
    };
    if (buildings.some(building => contains(building,P))) continue;
    if (buildings.some(building => points.some(point => contains(building,point)))) {
      INFILL_PILOT.held.add(key);
      continue;
    }
    const existing = [...solids,...(MAPPED_CITY.colliders.get(key) || [])];
    if (buildings.some(b => existing.some(w => {
      const [x0,z0,x1,z1] = b.bounds;
      return w.h > .31 && w.x0 < x1+.3 && w.x1 > x0-.3 && w.z0 < z1+.3 && w.z1 > z0-.3;
    }))) {
      INFILL_PILOT.held.add(key);
      continue;
    }
    const cell = buildInfillPilotCell(buildings,parent);
    INFILL_PILOT.cells.set(key,cell);
    solids.push(...cell.shields);
    INFILL_PILOT.loads++;
  }
  for (const [key,cell] of INFILL_PILOT.cells) {
    const detailed = geographicNearCell(key,P.x,P.z,260);
    for (const child of cell.root.children) child.visible = !child.userData.infillDetail || detailed;
  }
}

const streamBeforeInfillPilot = streamBrickell;
streamBrickell = async function(...args) {
  await streamBeforeInfillPilot(...args);
  try {
    await syncInfillPilot();
  } catch (error) {
    console.warn('Vacant parcel infill held:',error);
  }
};
CC_GAME.infillPilotStats = () => ({
  enabled: INFILL_PILOT.enabled,
  cells: [...INFILL_PILOT.cells.keys()],
  held: [...INFILL_PILOT.held],
  loads: INFILL_PILOT.loads,
  releases: INFILL_PILOT.releases,
  shields: solids.filter(box => box.infillPilot).length
});
// End bounded city infill pilot.
