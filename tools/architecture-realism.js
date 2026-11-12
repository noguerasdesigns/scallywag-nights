// Architecture realism pass: physically based cyberpunk facades, weathered concrete, storefronts and signage.
// Source of the block inlined in index.html between ARCH:BEGIN and ARCH:END. Building geometry, UVs,
// collisions and the source model files are untouched; only materials are upgraded and signage is added.
const ARCH = (function () {
  const time = { value: 0 };
  const SIZE = HIGH_QUALITY ? 2048 : 1024;
  const rng = seed => () => { seed |= 0; seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
  const texture = (cv, repeatX) => { const t = new THREE.CanvasTexture(cv); t.flipY = false; t.wrapS = t.wrapT = THREE.RepeatWrapping; t.anisotropy = Math.min(8, renderer.capabilities.getMaxAnisotropy()); if (repeatX) t.repeat.set(repeatX, 1); return t; };
  const rgb = (r, g, b) => 'rgb(' + (r | 0) + ',' + (g | 0) + ',' + (b | 0) + ')';

  // Four aligned layers: colour, emissive, roughness (G) + metalness (B), and height (for the normal map).
  function layers(w, h) {
    const mk = fill => { const x = canvas(w, h).getContext('2d'); x.fillStyle = fill; x.fillRect(0, 0, w, h); return x; };
    return { w, h, col: mk('#777'), emi: mk('#000'), orm: mk(rgb(0, 210, 0)), hgt: mk('#808080') };
  }
  function rect(L, x, y, w, h, o) {
    if (o.c) { L.col.fillStyle = o.c; L.col.fillRect(x, y, w, h); }
    if (o.e) { L.emi.fillStyle = o.e; L.emi.fillRect(x, y, w, h); }
    if (o.r != null) { L.orm.fillStyle = rgb(0, o.r * 255, (o.m || 0) * 255); L.orm.fillRect(x, y, w, h); }
    if (o.z != null) { L.hgt.fillStyle = rgb(o.z * 255, o.z * 255, o.z * 255); L.hgt.fillRect(x, y, w, h); }
  }
  // Soft stains and patches so walls stop reading as one flat colour.
  function blotch(x, w, h, R, count, dark, light) {
    for (let i = 0; i < count; i++) {
      const cx = R() * w, cy = R() * h, r = (0.02 + R() * 0.09) * w, a = 0.05 + R() * 0.1, lightPatch = R() < 0.35;
      for (const ox of [-w, 0, w]) for (const oy of [-h, 0, h]) {
        if (cx + ox + r < 0 || cx + ox - r > w || cy + oy + r < 0 || cy + oy - r > h) continue;
        const g = x.createRadialGradient(cx + ox, cy + oy, 0, cx + ox, cy + oy, r);
        g.addColorStop(0, (lightPatch ? light : dark) + a + ')'); g.addColorStop(1, (lightPatch ? light : dark) + '0)');
        x.fillStyle = g; x.fillRect(cx + ox - r, cy + oy - r, r * 2, r * 2);
      }
    }
  }
  // Rain streaks running down from sills, ledges and units.
  function streak(L, x, y, w, len, strength) {
    const g = L.col.createLinearGradient(0, y, 0, y + len); g.addColorStop(0, 'rgba(12,11,10,' + strength + ')'); g.addColorStop(1, 'rgba(12,11,10,0)');
    L.col.fillStyle = g; L.col.fillRect(x, y, w, len);
    const o = L.orm.createLinearGradient(0, y, 0, y + len); o.addColorStop(0, 'rgba(0,70,0,' + strength * 0.9 + ')'); o.addColorStop(1, 'rgba(0,70,0,0)');
    L.orm.fillStyle = o; L.orm.fillRect(x, y, w, len);
  }
  // A window: reflective glass in the colour layer and a furnished, lit room in the emissive layer.
  function pane(L, x, y, w, h, R, kind, glass) {
    rect(L, x, y, w, h, { c: glass, r: 0.07, m: 0.85, z: 0.34 });
    const sheen = L.col.createLinearGradient(x, y, x + w, y + h); sheen.addColorStop(0, 'rgba(255,255,255,0.10)'); sheen.addColorStop(0.45, 'rgba(255,255,255,0)'); sheen.addColorStop(1, 'rgba(0,0,0,0.25)');
    L.col.fillStyle = sheen; L.col.fillRect(x, y, w, h);
    const E = L.emi, room = E.createLinearGradient(0, y, 0, y + h);
    room.addColorStop(0, '#fff6e6'); room.addColorStop(0.3, '#d9cdb8'); room.addColorStop(1, '#6f665a');
    E.fillStyle = room; E.fillRect(x, y, w, h);
    if (kind === 'office') {
      E.fillStyle = '#ffffff'; E.fillRect(x + w * 0.1, y + h * 0.05, w * 0.8, h * 0.035);                          // ceiling light strip
      E.fillStyle = 'rgba(20,18,16,0.75)'; E.fillRect(x, y + h * (0.7 + R() * 0.08), w, h * 0.3);                  // desks and partitions
      if (R() < 0.4) { E.fillStyle = 'rgba(120,170,255,0.9)'; E.fillRect(x + w * (0.2 + R() * 0.4), y + h * 0.62, w * 0.25, h * 0.07); }   // a monitor
    } else {
      const feature = R();
      if (feature < 0.3) { E.fillStyle = 'rgba(30,26,22,0.5)'; const slats = 14; for (let i = 0; i < slats; i++) E.fillRect(x, y + h * (i / slats) * (0.5 + R() * 0.02 + 0.45), w, h * 0.022); }   // blinds
      else if (feature < 0.55) { E.fillStyle = 'rgba(40,30,26,0.72)'; const side = R() < 0.5; E.fillRect(side ? x : x + w * 0.62, y, w * 0.38, h); }                                             // drawn curtain
      else if (feature < 0.65) { E.fillStyle = 'rgba(24,20,18,0.85)'; E.fillRect(x, y, w, h * (0.35 + R() * 0.4)); }                                                                            // roller blind
      E.fillStyle = 'rgba(18,15,13,0.8)'; E.fillRect(x + w * R() * 0.5, y + h * (0.74 + R() * 0.1), w * (0.3 + R() * 0.4), h * 0.3);                                                             // furniture
      if (R() < 0.12) { E.fillStyle = 'rgba(14,12,11,0.9)'; const px = x + w * (0.25 + R() * 0.5), ph = h * 0.5; E.beginPath(); E.ellipse(px, y + h - ph, w * 0.07, w * 0.07, 0, 0, 7); E.fill(); E.fillRect(px - w * 0.1, y + h - ph + w * 0.06, w * 0.2, ph); } // someone at the window
      if (R() < 0.3) { E.fillStyle = 'rgba(255,255,255,0.85)'; E.beginPath(); E.ellipse(x + w * (0.3 + R() * 0.4), y + h * 0.16, w * 0.09, h * 0.035, 0, 0, 7); E.fill(); }                    // pendant lamp
    }
  }
  function normalFromHeight(L, strength) {
    const w = L.w, h = L.h, src = L.hgt.getImageData(0, 0, w, h).data, out = canvas(w, h), o = out.getContext('2d'), img = o.createImageData(w, h), d = img.data;
    for (let y = 0; y < h; y++) {
      const yu = ((y - 1 + h) % h) * w, yd = ((y + 1) % h) * w, yc = y * w;
      for (let x = 0; x < w; x++) {
        const xl = (x - 1 + w) % w, xr = (x + 1) % w, i = (yc + x) << 2;
        const dx = (src[(yc + xl) << 2] - src[(yc + xr) << 2]) / 255 * strength, dy = (src[(yu + x) << 2] - src[(yd + x) << 2]) / 255 * strength, n = 1 / Math.sqrt(dx * dx + dy * dy + 1);
        d[i] = (dx * n * 0.5 + 0.5) * 255; d[i + 1] = (dy * n * 0.5 + 0.5) * 255; d[i + 2] = (n * 0.5 + 0.5) * 255; d[i + 3] = 255;
      }
    }
    o.putImageData(img, 0, 0); return out;
  }
  const METAL = { r: 0.38, m: 0.85 };
  const STYLES = {
    // weathered concrete walk-ups: paired sash windows, sills, ledges, window units and conduit
    stucco: { cols: 4, grid: [4, 4], lit: 0.58, wall: '#8f8a80', seed: 11, cell(L, x, y, cw, rh, R, col) {
      const py = y + rh * 0.22, ph = rh * 0.56;
      rect(L, x + cw * 0.115, py - rh * 0.02, cw * 0.77, ph + rh * 0.04, { c: '#2a2d31', z: 0.6, ...METAL });
      pane(L, x + cw * 0.14, py, cw * 0.34, ph, R, 'home', '#34424c'); pane(L, x + cw * 0.52, py, cw * 0.34, ph, R, 'home', '#34424c');
      for (const px of [0.14, 0.52]) rect(L, x + cw * px, py + ph * 0.48, cw * 0.34, rh * 0.012, { c: '#2a2d31', e: '#000', z: 0.6, ...METAL });
      rect(L, x + cw * 0.09, py + ph + rh * 0.02, cw * 0.82, rh * 0.03, { c: '#a9a59b', r: 0.7, z: 0.74 });
      streak(L, x + cw * (0.12 + R() * 0.6), py + ph + rh * 0.05, cw * (0.03 + R() * 0.05), rh * (0.1 + R() * 0.1), 0.4);
      rect(L, x, y + rh * 0.9, cw, rh * 0.07, { c: '#5d6368', r: 0.5, m: 0.4, z: 0.82 });
      if (R() < 0.4) { const ax = x + cw * 0.58, ay = y + rh * 0.795; rect(L, ax, ay, cw * 0.22, rh * 0.095, { c: '#7d8388', r: 0.5, m: 0.6, z: 0.92 }); for (let i = 1; i < 6; i++) rect(L, ax + cw * 0.015, ay + rh * 0.014 * i, cw * 0.19, rh * 0.005, { c: '#3d4145', z: 0.84 }); streak(L, ax + cw * 0.04, ay + rh * 0.095, cw * 0.05, rh * 0.12, 0.5); }
      if (col % 2 === 0) { rect(L, x + cw * 0.02, y, cw * 0.028, rh, { c: '#3a3d40', r: 0.45, m: 0.7, z: 0.86 }); rect(L, x + cw * 0.012, y + rh * 0.5, cw * 0.044, rh * 0.02, { c: '#26282a', z: 0.9, ...METAL }); }
    } },
    // teal curtain wall with opaque spandrel panels
    aqua: { cols: 6, grid: [6, 4], lit: 0.62, wall: '#17383d', seed: 23, cell(L, x, y, cw, rh, R) {
      rect(L, x, y + rh * 0.04, cw, rh * 0.18, { c: '#1c474d', r: 0.28, m: 0.55, z: 0.5 });
      pane(L, x + cw * 0.035, y + rh * 0.225, cw * 0.93, rh * 0.775, R, 'home', '#2c5a60');
      rect(L, x, y, cw, rh * 0.04, { c: '#8fa3a6', z: 0.72, ...METAL }); rect(L, x, y, cw * 0.035, rh, { c: '#718f94', z: 0.68, ...METAL });
      rect(L, x, y + rh * 0.215, cw, rh * 0.012, { c: '#4c686c', e: '#000', z: 0.62, ...METAL });
      if (R() < 0.3) streak(L, x + cw * R() * 0.8, y + rh * 0.04, cw * 0.06, rh * 0.18, 0.3);
    } },
    // dark office glass with fine mullions; lit by floor zone
    office: { cols: 12, grid: [6, 4], lit: 0.66, wall: '#0c1626', seed: 37, cell(L, x, y, cw, rh, R) {
      rect(L, x, y, cw, rh * 0.15, { c: '#101c30', r: 0.2, m: 0.75, z: 0.5 });
      pane(L, x + cw * 0.06, y + rh * 0.16, cw * 0.94, rh * 0.84, R, 'office', '#2b3d5c');
      rect(L, x, y, cw * 0.06, rh, { c: '#8496b0', z: 0.68, ...METAL }); rect(L, x, y + rh * 0.148, cw, rh * 0.012, { c: '#8496b0', e: '#000', z: 0.66, ...METAL });
    } },
    // condo towers: exposed slab edges and full-height glazing
    condo: { cols: 8, grid: [8, 4], lit: 0.6, wall: '#8e8d87', seed: 53, cell(L, x, y, cw, rh, R) {
      pane(L, x + cw * 0.05, y + rh * 0.11, cw * 0.95, rh * 0.89, R, 'home', '#2f4c62');
      rect(L, x, y + rh * 0.1, cw * 0.05, rh * 0.9, { c: '#54707f', e: '#000', z: 0.66, ...METAL });
      rect(L, x, y, cw, rh * 0.1, { c: '#9c9b95', r: 0.82, z: 0.85 });
      if (R() < 0.6) streak(L, x + cw * R() * 0.85, y + rh * 0.015, cw * (0.04 + R() * 0.06), rh * 0.085, 0.45);
      rect(L, x + cw * 0.05, y + rh * 0.72, cw * 0.95, rh * 0.012, { c: '#6f8794', e: 'rgba(0,0,0,0.6)', z: 0.6, ...METAL });   // balcony rail
    } }
  };
  function facade(name) {
    const S = STYLES[name], L = layers(SIZE, SIZE), R = rng(S.seed), cw = SIZE / S.cols, rh = SIZE / 4;
    rect(L, 0, 0, SIZE, SIZE, { c: S.wall, r: 0.86, m: 0, z: 0.5 });
    blotch(L.col, SIZE, SIZE, R, 150, 'rgba(20,18,16,', 'rgba(215,208,196,');
    for (let row = 0; row < 4; row++) for (let col = 0; col < S.cols; col++) S.cell(L, col * cw, row * rh, cw, rh, R, col);
    const orm = texture(L.orm.canvas);
    return { map: texture(L.col.canvas), emissiveMap: texture(L.emi.canvas), roughnessMap: orm, metalnessMap: orm, normalMap: texture(normalFromHeight(L, 3.2)), grid: S.grid, lit: S.lit };
  }
  // Six different shops share one strip; the storefront UVs repeat it every six bays.
  function storefronts() {
    const W = 4096, H = 512, L = layers(W, H), R = rng(71), bw = W / 6;
    const shops = [['NOODLE BAR', '#27e8ff', '#ffd9a0'], ['FARMACIA 24H', '#3dff8e', '#e8fff4'], ['CAFECITO', '#ffb347', '#ffe2b8'], ['PAWN + LOANS', '#ff3a6e', '#ffe9c9'], ['SYNTH ARCADE', '#b76bff', '#c9b8ff'], ['TATTOO', '#ff4fd8', '#ffd0ea']];
    rect(L, 0, 0, W, H, { c: '#6b6862', r: 0.82, m: 0, z: 0.55 });
    blotch(L.col, W, H, R, 120, 'rgba(15,14,13,', 'rgba(200,195,185,');
    shops.forEach(([name, neon, warm], i) => {
      const x = i * bw, gx = x + bw * 0.035, gw = bw * 0.93, gy = H * 0.27, gh = H * 0.69;
      rect(L, x + bw * 0.02, H * 0.09, bw * 0.96, H * 0.155, { c: '#101216', e: '#07080a', r: 0.35, m: 0.6, z: 0.75 });            // fascia
      for (const c of [L.col, L.emi]) { c.font = '700 ' + Math.round(H * 0.105) + 'px "Arial Narrow", "Helvetica Neue", Arial, sans-serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = neon; c.shadowColor = neon; c.shadowBlur = c === L.emi ? 14 : 0; c.fillText(name, x + bw / 2, H * 0.172, bw * 0.86); c.shadowBlur = 0; }
      rect(L, x + bw * 0.02, H * 0.235, bw * 0.96, H * 0.012, { c: neon, e: neon, r: 0.4, z: 0.8 });                                // LED strip under the sign
      rect(L, gx - bw * 0.012, gy - H * 0.012, gw + bw * 0.024, gh + H * 0.024, { c: '#1b1d20', z: 0.62, ...METAL });
      rect(L, gx, gy, gw, gh, { c: '#3b4650', r: 0.06, m: 0.85, z: 0.36 });
      const E = L.emi, room = E.createLinearGradient(0, gy, 0, gy + gh); room.addColorStop(0, warm); room.addColorStop(0.1, 'rgba(112,98,84,1)'); room.addColorStop(0.6, 'rgba(58,51,44,1)'); room.addColorStop(1, '#1c1815');
      E.fillStyle = room; E.fillRect(gx, gy, gw, gh);
      for (let s = 0; s < 3; s++) {                                                                                                  // shelves of stock on the back wall
        const sy = gy + gh * (0.2 + s * 0.17); E.fillStyle = 'rgba(20,17,15,0.85)'; E.fillRect(gx + gw * 0.05, sy, gw * 0.55, gh * 0.012);
        for (let p = 0; p < 16; p++) { const ph = gh * (0.05 + R() * 0.07); E.fillStyle = 'hsl(' + (R() * 360 | 0) + ',' + (30 + R() * 50 | 0) + '%,' + (30 + R() * 35 | 0) + '%)'; E.fillRect(gx + gw * (0.06 + p * 0.033), sy - ph, gw * 0.024, ph); }
      }
      E.fillStyle = 'rgba(16,14,12,0.92)'; E.fillRect(gx + gw * 0.04, gy + gh * 0.72, gw * 0.5, gh * 0.28);                         // counter
      for (let p = 0; p < 3; p++) { E.fillStyle = '#fff'; E.beginPath(); E.ellipse(gx + gw * (0.14 + p * 0.19), gy + gh * 0.07, gw * 0.03, gh * 0.022, 0, 0, 7); E.fill(); }
      const dx = gx + gw * 0.66, dw = gw * 0.3;                                                                                      // door
      for (const o of [[dx, gy, gw * 0.014, gh], [dx + dw, gy, gw * 0.014, gh], [dx + dw / 2, gy, gw * 0.008, gh]]) rect(L, o[0], o[1], o[2], o[3], { c: '#1b1d20', e: '#000', z: 0.62, ...METAL });
      rect(L, dx + dw * 0.4, gy + gh * 0.5, dw * 0.04, gh * 0.14, { c: '#b9bdc2', e: '#000', r: 0.25, m: 1, z: 0.7 });
      for (const o of [gx + gw * 0.22, gx + gw * 0.44]) rect(L, o, gy, gw * 0.01, gh, { c: '#1b1d20', e: '#000', z: 0.62, ...METAL });
      const word = ['OPEN', 'ABIERTO', '24H', 'CASH', 'PLAY', 'INK'][i];                                                             // neon in the window
      E.font = '700 ' + Math.round(H * 0.07) + 'px Arial, sans-serif'; E.textAlign = 'center'; E.textBaseline = 'middle'; E.strokeStyle = neon; E.lineWidth = 3; E.shadowColor = neon; E.shadowBlur = 16; E.strokeText(word, gx + gw * 0.33, gy + gh * 0.55); E.shadowBlur = 0;
      for (let p = 0; p < 2; p++) { const px = gx + gw * (0.03 + R() * 0.12 + p * 0.45), py = gy + gh * (0.6 + R() * 0.15), pw = gw * 0.09, ph = gh * 0.2, hue = R() * 360 | 0; rect(L, px, py, pw, ph, { c: 'hsl(' + hue + ',45%,38%)', e: 'hsl(' + hue + ',40%,9%)', r: 0.6, m: 0, z: 0.4 }); }   // posters
      if (i === 3) { const sh = gh * 0.42; rect(L, gx, gy, gw * 0.64, sh, { c: '#5a5f64', e: '#000', r: 0.45, m: 0.8, z: 0.58 }); for (let s = 0; s < 12; s++) rect(L, gx, gy + sh * s / 12, gw * 0.64, sh * 0.02, { c: '#2c2f33', z: 0.5 }); }   // half-lowered shutter
      rect(L, x, H * 0.965, bw, H * 0.035, { c: '#2a2b2d', e: '#000', r: 0.6, m: 0.2, z: 0.7 });
      streak(L, x + bw * R() * 0.9, H * 0.245, bw * 0.03, H * 0.1, 0.35);
    });
    const orm = texture(L.orm.canvas, 0.5);
    return { map: texture(L.col.canvas, 0.5), emissiveMap: texture(L.emi.canvas, 0.5), roughnessMap: orm, metalnessMap: orm, normalMap: texture(normalFromHeight(L, 3.2), 0.5) };
  }
  // Every window decides for itself whether anyone is home, and in what light. No two floors repeat.
  function litWindows(material, grid, lit) {
    material.onBeforeCompile = shader => {
      shader.uniforms.uArchTime = time; shader.uniforms.uArchGrid = { value: new THREE.Vector3(grid[0], grid[1], lit) };
      shader.vertexShader = 'varying vec3 vArchWorld;\n' + shader.vertexShader.replace('#include <project_vertex>', '#include <project_vertex>\n vArchWorld = (modelMatrix * vec4(transformed, 1.0)).xyz;');
      shader.fragmentShader = `uniform float uArchTime; uniform vec3 uArchGrid; varying vec3 vArchWorld;
        float archHash(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5453); }
        float archNoise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(archHash(i), archHash(i + vec2(1.0, 0.0)), f.x), mix(archHash(i + vec2(0.0, 1.0)), archHash(i + vec2(1.0, 1.0)), f.x), f.y); }\n` + shader.fragmentShader.replace('#include <color_fragment>', `#include <color_fragment>
        { vec3 archFn = normalize(cross(dFdx(vArchWorld), dFdy(vArchWorld))); vec2 archAlong = abs(archFn.x) > abs(archFn.z) ? vArchWorld.zy : vArchWorld.xy;
          float archBlock = archNoise(vArchWorld.xz * 0.03 + 7.0), archRun = smoothstep(0.5, 0.95, archNoise(vec2(archAlong.x * 1.7, archAlong.y * 0.09)));
          diffuseColor.rgb *= (0.8 + 0.4 * archBlock) * (1.0 - 0.28 * archRun) * mix(0.66, 1.0, smoothstep(0.3, 5.5, vArchWorld.y));                  // each block ages differently; runs of dirt; splash zone at street level
          diffuseColor.rgb = mix(diffuseColor.rgb, diffuseColor.rgb * vec3(1.08, 1.0, 0.9), archNoise(vArchWorld.xz * 0.011 + 31.0)); }`).replace('#include <emissivemap_fragment>', `#include <emissivemap_fragment>
        #ifdef USE_EMISSIVEMAP
        { vec2 archG = vUv * uArchGrid.xy, archCell = floor(archG), archP = fract(archG);
          float a1 = fract(sin(dot(archCell, vec2(127.1, 311.7))) * 43758.5453), a2 = fract(a1 * 57.31), a3 = fract(a1 * 113.97);
          vec3 archTint = a3 < 0.62 ? vec3(1.0, 0.76, 0.48) : a3 < 0.87 ? vec3(0.8, 0.92, 1.1) : a3 < 0.95 ? vec3(0.35, 0.6, 1.25) * (0.75 + 0.25 * sin(uArchTime * (5.0 + a2 * 9.0) + a1 * 40.0)) : a3 < 0.975 ? vec3(1.1, 0.3, 0.8) : vec3(0.25, 1.0, 0.95);
          float archOn = step(uArchGrid.z, a1) * mix(0.4, 1.2, a2), archShade = 1.0;
          // Interior mapping: each lit window opens onto a room with real depth. The view ray is traced to the
          // room's side walls, floor, ceiling or back wall, so the interior shifts correctly as the camera moves.
          vec3 archD1 = dFdx(vViewPosition), archD2 = dFdy(vViewPosition); vec2 archU1 = dFdx(archG), archU2 = dFdy(archG);
          float archDet = archU1.x * archU2.y - archU1.y * archU2.x;
          if (abs(archDet) > 1e-10) {
            vec3 archT = (archD2 * archU1.y - archD1 * archU2.y) / archDet, archB = (archD1 * archU2.x - archD2 * archU1.x) / archDet;   // one cell across, one cell down
            vec3 archV = normalize(vViewPosition), archN = normalize(cross(archT, archB)); if (dot(archN, archV) < 0.0) archN = -archN;
            float archW = max(length(archT), 1e-4), archH = max(length(archB), 1e-4), archDepth = 1.1 + a2 * 0.7;
            vec3 archRay = vec3(-dot(archV, archT) / (archW * archW), -dot(archV, archB) / (archH * archH), max(dot(archV, archN), 1e-3) / (0.5 * (archW + archH)));
            vec3 archStep = vec3(archRay.x > 0.0 ? (1.0 - archP.x) / archRay.x : -archP.x / min(archRay.x, -1e-5), archRay.y > 0.0 ? (1.0 - archP.y) / archRay.y : -archP.y / min(archRay.y, -1e-5), archDepth / archRay.z);
            float archHitT = min(archStep.x, min(archStep.y, archStep.z)); vec3 archHit = vec3(archP, 0.0) + archRay * archHitT;
            if (archHitT == archStep.z) { archShade = 0.78 - 0.22 * archHit.y; float archF = fract(a2 * 7.0) * 0.5; archShade *= 1.0 - 0.5 * step(0.6, archHit.y) * step(archF, archHit.x) * step(archHit.x, archF + 0.38); archShade += 0.16 * step(0.2, archHit.y) * step(archHit.y, 0.5) * step(1.0 - archF - 0.22, archHit.x) * step(archHit.x, 1.0 - archF); }   // back wall, furniture, a picture
            else if (archHitT == archStep.y) archShade = archRay.y > 0.0 ? 0.3 : 0.85 + 0.6 * smoothstep(0.3, 0.0, length(vec2(archHit.x - 0.5, archHit.z / archDepth - 0.45)));   // floor, or ceiling with its light
            else archShade = 0.52;                                                                                                                              // side walls
            archShade *= 1.0 - 0.3 * archHit.z / archDepth;
          }
          float archPane = dot(emissiveColor.rgb, vec3(0.3333));      // blinds, curtains and mullions stay on the glass plane
          totalEmissiveRadiance = emissive * archOn * archTint * archShade * smoothstep(0.02, 0.18, archPane) * mix(0.6, 1.0, archPane) * 1.45; }
        #endif`);
    };
    material.customProgramCacheKey = () => 'arch-lit-windows';
  }
  // Flat-coloured concrete, panels and roofs get world-space stains, rain streaks and uneven wetness.
  function weather(material, amount) {
    material.onBeforeCompile = shader => {
      shader.uniforms.uArchWear = { value: amount };
      shader.vertexShader = 'varying vec3 vArchWorld;\n' + shader.vertexShader.replace('#include <project_vertex>', '#include <project_vertex>\n vArchWorld = (modelMatrix * vec4(transformed, 1.0)).xyz;');
      shader.fragmentShader = `varying vec3 vArchWorld; uniform float uArchWear;
        float archHash(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5453); }
        float archNoise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(archHash(i), archHash(i + vec2(1.0, 0.0)), f.x), mix(archHash(i + vec2(0.0, 1.0)), archHash(i + vec2(1.0, 1.0)), f.x), f.y); }
        float archStain, archStreak;\n` + shader.fragmentShader
        .replace('#include <color_fragment>', `#include <color_fragment>
          { vec3 archN = normalize(cross(dFdx(vArchWorld), dFdy(vArchWorld))); float archWall = 1.0 - abs(archN.y);
            vec2 archAlong = abs(archN.x) > abs(archN.z) ? vArchWorld.zy : vArchWorld.xy;
            archStain = mix(archNoise(vArchWorld.xz * 0.45), archNoise(archAlong * vec2(0.5, 0.35)), archWall) * 0.65 + archNoise(vArchWorld.xz * 2.3 + vArchWorld.y * 1.7) * 0.35;
            archStreak = archWall * smoothstep(0.55, 0.95, archNoise(vec2(archAlong.x * 2.6, archAlong.y * 0.16)));
            vec2 archJoint = abs(fract(archAlong * vec2(0.4167, 0.3125)) - 0.5); float archSeam = archWall * smoothstep(0.487, 0.497, max(archJoint.x, archJoint.y));   // formwork joints, 2.4 m by 3.2 m
            diffuseColor.rgb *= (1.0 - uArchWear * 0.5) + uArchWear * 0.62 * archStain; diffuseColor.rgb *= (1.0 - uArchWear * 0.45 * archStreak) * (1.0 - 0.3 * archSeam); }`)
        .replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\n roughnessFactor = clamp(roughnessFactor + (archStain - 0.55) * 0.5 * uArchWear - archStreak * 0.3 * uArchWear, 0.06, 1.0);');
    };
    material.customProgramCacheKey = () => 'arch-weather';
  }
  // The building recipe registry. Any material named here is restyled when its model loads. A facade name that is
  // not listed but starts with FAC_ or SKY_ still gets one of the four styles, so new buildings pick up the look
  // without further work; call ARCH.upgrade(root) on a new model, or ARCH.finish / ARCH.style on a new material.
  const FACADES = { FAC_stucco: 'stucco', FAC_aqua: 'aqua', FAC_office: 'office', FAC_glass: 'condo', SKY_condo: 'condo', SKY_aqua: 'aqua', SKY_office: 'office', TW_GLASS: 'office' };
  const TILE = { TW_GLASS: [3.7 / 12, 3.26 / 12] };                     // facade tiles are 12 m square; models mapped at another scale say so here
  const WEATHERED = { SLAB: 0.8, PANEL: 0.8, LEDGE: 0.7, ROOF: 0.9, DECK: 0.5, TRIM: 0.4, AC: 0.5, TW_BAND: 0.5, TW_STONE: 0.5, TW_QUAY: 0.8, TW_PAD: 0.6, JX_CONC: 0.9, JX_FLOOR: 0.7, PLANTER: 0.6, KERB: 0.6 };
  const STYLE_KEYS = ['stucco', 'aqua', 'office', 'condo'];
  const styleFor = name => FACADES[name] || (/^(FAC_|SKY_)/.test(name) ? STYLE_KEYS[[...name].reduce((n, c) => n + c.charCodeAt(0), 0) % 4] : null);
  const scaled = new Map();
  function tiled(key, set, tile) {                                      // the same images at another tile size
    if (!tile) return set; const id = key + tile.join(','); let out = scaled.get(id);
    if (!out) { out = { grid: set.grid, lit: set.lit }; for (const k of ['map', 'emissiveMap', 'roughnessMap', 'normalMap']) { const t = set[k].clone(); t.repeat.set(tile[0], tile[1]); t.needsUpdate = true; out[k] = t; ours.add(t); } out.metalnessMap = out.roughnessMap; scaled.set(id, out); }
    return out;
  }
  function finish(material, amount = 0.7) { if (!material || !material.isMeshStandardMaterial || upgraded.has(material)) return material; upgraded.add(material); weather(material, amount); material.needsUpdate = true; return material; }
  function style(material, key, tile) { if (material && material.isMeshStandardMaterial && !upgraded.has(material) && STYLE_KEYS.includes(key)) { jobs.push([material, key, tile || null, 'FAC_']); pump(); } return material; }
  const sets = {}, upgraded = new Set(), ours = new Set();
  const jobs = []; let pumping = false;
  // One texture set per frame so the work never shows up as a hitch.
  function pump() {
    if (pumping) return; pumping = true;
    const next = () => {
      const job = jobs.shift(); if (!job) { pumping = false; return; }
      const [m, key, tile, name] = job, fresh = !sets[key], base = sets[key] || (sets[key] = key === 'shop' ? storefronts() : facade(key));
      if (fresh) for (const k of ['map', 'emissiveMap', 'roughnessMap', 'normalMap']) ours.add(base[k]);
      const set = tiled(key, base, tile);
      for (const k of ['map', 'emissiveMap', 'roughnessMap', 'metalnessMap', 'normalMap']) { const old = m[k]; m[k] = set[k]; if (old && !ours.has(old)) old.dispose(); }
      m.roughness = 1; m.metalness = 1; m.normalScale.set(1, 1); m.color.setRGB(1, 1, 1); m.emissive.setRGB(1, 1, 1);
      if (key === 'shop') m.emissiveIntensity = 1.0; else { m.emissiveIntensity = name.startsWith('SKY_') ? 1.5 : 1.1; litWindows(m, set.grid, set.lit); }
      if (CYBER.probeEnv) { m.envMap = CYBER.probeEnv; m.envMapIntensity = 0.55; }
      upgraded.add(m); m.needsUpdate = true; setTimeout(next, 0);
    };
    setTimeout(next, 0);
  }
  function upgrade(root) {
    const materials = new Map(); root.traverse(o => { if (o.isMesh) for (const m of [].concat(o.material)) if (m.userData && m.userData.cyber && !upgraded.has(m)) materials.set(m, m.userData.cyber); });
    for (const [m, name] of materials) {
      if (m.isMeshBasicMaterial && name.startsWith('NEON_')) { upgraded.add(m); m.color.multiplyScalar(name === 'NEON_ffe7c2' || name === 'NEON_dff6ff' || name === 'NEON_ffffff' ? 0.36 : 0.82); continue; }   // white soffit bands were brighter than any real fitting
      if (!m.isMeshStandardMaterial) continue;
      if (WEATHERED[name] != null) finish(m, WEATHERED[name]);
      else if (name === 'SHOP') jobs.push([m, 'shop', null, name]);
      else if (styleFor(name)) jobs.push([m, styleFor(name), TILE[name] || null, name]);
    }
    pump();
  }

  /* ---- signage: blade signs over the pavement, podium billboards, rooftop beacons ---- */
  let dressing = null, beaconMaterial = null;
  function quad(out, p, right, up, w, h, uv, both) {
    // p = centre; right/up = unit vectors. Emits a front face, and a second un-mirrored face for the back when asked.
    const faces = both ? [1, -1] : [1];
    for (const f of faces) {
      const rx = right[0] * f, rz = right[2] * f, c = [[-1, -1, uv[0], uv[3]], [1, -1, uv[2], uv[3]], [1, 1, uv[2], uv[1]], [-1, 1, uv[0], uv[1]]].map(([a, b, u, v]) => [p[0] + rx * a * w / 2 + up[0] * b * h / 2, p[1] + up[1] * b * h / 2, p[2] + rz * a * w / 2 + up[2] * b * h / 2, u, v]);
      for (const i of [0, 1, 2, 0, 2, 3]) { out.position.push(c[i][0], c[i][1], c[i][2]); out.uv.push(c[i][3], c[i][4]); }
    }
  }
  function box(out, cx, cy, cz, sx, sy, sz) { const g = new THREE.BoxGeometry(sx, sy, sz).toNonIndexed(); g.translate(cx, cy, cz); out.position.push(...g.attributes.position.array); g.dispose(); }
  function mesh(out, material) { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(out.position, 3)); if (out.uv) g.setAttribute('uv', new THREE.Float32BufferAttribute(out.uv, 2)); g.computeBoundingSphere(); const m = new THREE.Mesh(g, material); m.matrixAutoUpdate = false; return m; }
  function dress() {
    if (dressing || !STREET_DATA || geographicLayoutRequested()) return;
    dressing = new THREE.Group(); dressing.name = 'Architecture signage'; scene.add(dressing);
    const R = rng(97), lamps = STREET_DATA.lamps;
    const words = ['HOTEL', 'RAMEN', 'CLUB ONDA', 'BODEGA', 'KARAOKE', 'CLINICA', 'MOTEL', 'VAPOR BAR'], neon = ['#ff2bd6', '#27e8ff', '#ffb347', '#3dff8e', '#ff3a55', '#b76bff', '#27e8ff', '#ffe7c2'];
    const blade = textCanvas(1024, 1024, (x, w, h) => {
      x.fillStyle = '#060709'; x.fillRect(0, 0, w, h); x.textAlign = 'center'; x.textBaseline = 'middle';
      words.forEach((word, i) => {
        const cx = (i + 0.5) * w / 8, letters = word.replace(/ /g, ''), step = Math.min(h * 0.9 / letters.length, w / 8 * 0.95);
        x.strokeStyle = neon[i]; x.lineWidth = 5; x.strokeRect(i * w / 8 + 8, 8, w / 8 - 16, h - 16);
        x.font = '700 ' + Math.round(step * 0.82) + 'px "Arial Narrow", Arial, sans-serif'; x.fillStyle = neon[i]; x.shadowColor = neon[i]; x.shadowBlur = 18;
        [...letters].forEach((ch, k) => x.fillText(ch, cx, h / 2 + (k - (letters.length - 1) / 2) * step));
        x.shadowBlur = 0;
      });
    });
    const ads = textCanvas(2048, 1024, (x, w, h) => {
      const list = [['NOVA', 'NEURAL UPGRADES · TONIGHT', '#1a0633', '#ff2bd6', '#27e8ff'], ['MAR AZUL', 'RESORT + CASINO', '#02202b', '#27e8ff', '#ffe7c2'], ['ONDA 99.9', 'LA RADIO DE LA NOCHE', '#2b0a05', '#ffb347', '#ff3a55'], ['KAIRO', 'SYNTHETIC SPIRITS', '#06140c', '#3dff8e', '#e8fff4']];
      list.forEach(([title, tag, bg, a, b], i) => {
        const ox = (i % 2) * w / 2, oy = (i >> 1) * h / 2, W = w / 2, H = h / 2, g = x.createLinearGradient(ox, oy, ox + W, oy + H);
        g.addColorStop(0, bg); g.addColorStop(1, '#000'); x.fillStyle = g; x.fillRect(ox, oy, W, H);
        x.save(); x.beginPath(); x.rect(ox, oy, W, H); x.clip();
        const sun = x.createRadialGradient(ox + W * 0.78, oy + H * 0.55, 0, ox + W * 0.78, oy + H * 0.55, H * 0.55); sun.addColorStop(0, a); sun.addColorStop(0.6, b + '55'); sun.addColorStop(1, 'rgba(0,0,0,0)'); x.fillStyle = sun; x.fillRect(ox, oy, W, H);
        x.strokeStyle = b; x.lineWidth = 3; x.globalAlpha = 0.5; for (let k = 0; k < 9; k++) { x.beginPath(); x.moveTo(ox, oy + H * (0.62 + k * k * 0.006)); x.lineTo(ox + W, oy + H * (0.62 + k * k * 0.006)); x.stroke(); } x.globalAlpha = 1;
        x.textAlign = 'left'; x.textBaseline = 'alphabetic'; x.fillStyle = '#fff'; x.shadowColor = a; x.shadowBlur = 24; x.font = '800 ' + Math.round(H * 0.3) + 'px "Arial Narrow", "Helvetica Neue", Arial, sans-serif'; x.fillText(title, ox + W * 0.06, oy + H * 0.5, W * 0.62);
        x.shadowBlur = 0; x.fillStyle = b; x.font = '600 ' + Math.round(H * 0.075) + 'px Arial, sans-serif'; x.fillText(tag, ox + W * 0.065, oy + H * 0.63, W * 0.6);
        x.restore(); x.strokeStyle = '#0a0a0c'; x.lineWidth = 14; x.strokeRect(ox + 7, oy + 7, W - 14, H - 14);
      });
    });
    for (const t of [blade, ads]) t.anisotropy = Math.min(8, renderer.capabilities.getMaxAnisotropy());
    const signs = { position: [], uv: [] }, boards = { position: [], uv: [] }, frames = { position: [] }, beacons = { position: [] };
    let index = 0;
    for (const B of BUILDINGS) {
      if (B.n === 1 || !B.sol) continue;
      const tiers = solids.slice(B.sol[0], B.sol[1]); if (!tiers.length) continue;
      const base = tiers[0], top = tiers[tiers.length - 1], cx = (base.x0 + base.x1) / 2, cz = (base.z0 + base.z1) / 2;
      // The face nearest a street lamp is the one that fronts a street.
      const faces = [{ p: [base.x1, cz], n: [1, 0], len: base.z1 - base.z0 }, { p: [base.x0, cz], n: [-1, 0], len: base.z1 - base.z0 }, { p: [cx, base.z1], n: [0, 1], len: base.x1 - base.x0 }, { p: [cx, base.z0], n: [0, -1], len: base.x1 - base.x0 }];
      for (const f of faces) { f.d = Infinity; for (const l of lamps) f.d = Math.min(f.d, Math.hypot(l[0] - (f.p[0] + f.n[0] * 4), l[2] - (f.p[1] + f.n[1] * 4))); }
      faces.sort((a, b) => a.d - b.d);
      const f = faces[0], along = [-f.n[1], 0, f.n[0]], k = index++;
      if (base.h >= 14 && f.len >= 8) {                                         // blade sign, perpendicular to the wall, clear of the shopfronts
        const side = (k % 2 ? 1 : -1) * (f.len / 2 - 2.2), h = Math.min(7.5, base.h - 8), w = 1.15, px = f.p[0] + along[0] * side + f.n[0] * (0.25 + w / 2), pz = f.p[1] + along[2] * side + f.n[1] * (0.25 + w / 2), u = (k % 8) / 8;
        quad(signs, [px, 6.2 + h / 2, pz], [f.n[0], 0, f.n[1]], [0, 1, 0], w, h, [u, 0, u + 1 / 8, 1], true);
        box(frames, f.p[0] + along[0] * side + f.n[0] * 0.14, 6.2 + h - 0.4, f.p[1] + along[2] * side + f.n[1] * 0.14, Math.abs(f.n[0]) * 0.3 + 0.06, 0.06, Math.abs(f.n[1]) * 0.3 + 0.06);
        box(frames, f.p[0] + along[0] * side + f.n[0] * 0.14, 6.6, f.p[1] + along[2] * side + f.n[1] * 0.14, Math.abs(f.n[0]) * 0.3 + 0.06, 0.06, Math.abs(f.n[1]) * 0.3 + 0.06);
      }
      if (tiers.length > 1 && base.h >= 20 && f.len >= 14 && k % 2 === 0) {     // billboard standing on the podium edge
        const w = Math.min(13, f.len - 5), h = w / 2, y = base.h + 1.3 + h / 2, px = f.p[0] - f.n[0] * 0.5, pz = f.p[1] - f.n[1] * 0.5, a = (k >> 1) % 4, u0 = (a % 2) / 2, v0 = (a >> 1) / 2;
        quad(boards, [px + f.n[0] * 0.08, y, pz + f.n[1] * 0.08], [-along[0], 0, -along[2]], [0, 1, 0], w, h, [u0, v0, u0 + 0.5, v0 + 0.5], false);
        box(frames, px - f.n[0] * 0.08, y, pz - f.n[1] * 0.08, Math.abs(along[0]) * (w + 0.2) + 0.1, h + 0.3, Math.abs(along[2]) * (w + 0.2) + 0.1);
        for (const s of [-0.35, 0.35]) box(frames, px + along[0] * w * s - f.n[0] * 0.1, base.h + 0.65, pz + along[2] * w * s - f.n[1] * 0.1, 0.22, 1.3, 0.22);
      }
      if (top.h >= 36) {                                                        // aviation beacon on a short mast
        const bx = top.x0 + 1.2, bz = top.z0 + 1.2; box(frames, bx, top.h + 1.6, bz, 0.09, 3.2, 0.09);
        const g = new THREE.OctahedronGeometry(0.28, 1).toNonIndexed(); g.translate(bx, top.h + 3.3, bz); beacons.position.push(...g.attributes.position.array); g.dispose();
      }
    }
    // uvs above are written top-down, so flip V once to match the canvas orientation
    for (const out of [signs, boards]) for (let i = 1; i < out.uv.length; i += 2) out.uv[i] = 1 - out.uv[i];
    const signMaterial = new THREE.MeshBasicMaterial({ map: blade }); signMaterial.color.setScalar(1.15);
    const boardMaterial = new THREE.MeshBasicMaterial({ map: ads }); boardMaterial.color.setScalar(1.3);
    boardMaterial.onBeforeCompile = shader => { shader.uniforms.uArchTime = time; shader.fragmentShader = 'uniform float uArchTime;\n' + shader.fragmentShader.replace('#include <map_fragment>', '#include <map_fragment>\n diffuseColor.rgb *= (0.84 + 0.16 * sin(vUv.y * 900.0 + uArchTime * 7.0)) * (0.93 + 0.07 * sin(uArchTime * 2.3 + floor(vUv.x * 2.0) * 1.7 + floor(vUv.y * 2.0) * 2.9));'); };
    boardMaterial.customProgramCacheKey = () => 'arch-billboard';
    beaconMaterial = new THREE.MeshBasicMaterial({ color: 0xff2010 });
    if (signs.position.length) dressing.add(mesh(signs, signMaterial));
    if (boards.position.length) dressing.add(mesh(boards, boardMaterial));
    if (frames.position.length) dressing.add(mesh(frames, new THREE.MeshBasicMaterial({ color: 0x08090b })));
    if (beacons.position.length) dressing.add(mesh(beacons, beaconMaterial));
  }
  function update(t) {
    time.value = t % 3600;
    if (dressing) { dressing.visible = !!(CYBER.city && CYBER.city.visible); if (beaconMaterial) { const p = Math.pow(Math.max(0, Math.sin(t * 2.1)), 6); beaconMaterial.color.setRGB(0.25 + 2.4 * p, 0.03 + 0.2 * p, 0.02 + 0.12 * p); } }
  }
  return { upgrade, finish, style, dress, update, time, FACADES, WEATHERED, TILE };
})();
