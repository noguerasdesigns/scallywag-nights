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
    const ROWS = 5, CH = 512, W = 4096, H = CH * ROWS, L = layers(W, H), R = rng(71), bw = W / 6;   // 24 different shops; the shader picks one per bay
    const shops = [['NOODLE BAR', '#27e8ff', '#ffd9a0', 'OPEN'], ['FARMACIA 24H', '#3dff8e', '#e8fff4', 'ABIERTO'], ['CAFECITO', '#ffb347', '#ffe2b8', '24H'], ['PAWN + LOANS', '#ff3a6e', '#ffe9c9', 'CASH'], ['SYNTH ARCADE', '#b76bff', '#c9b8ff', 'PLAY'], ['TATTOO', '#ff4fd8', '#ffd0ea', 'INK'],
      ['BODEGA', '#ffe14a', '#fff1c4', 'FRESH'], ['BARBER', '#ff5a4a', '#f4f7ff', 'CUTS'], ['LAUNDROMAT', '#6ad1ff', '#e6f6ff', 'WASH'], ['RAMEN-YA', '#ff7a2e', '#ffd9a8', 'HOT'], ['VINYL', '#c8ff4a', '#f1e3c0', 'LP'], ['CIGARS', '#e0a04a', '#ffd9a0', 'HUMO'],
      ['BOTANICA', '#7dffb0', '#e9ffd8', 'VELAS'], ['PHONE FIX', '#4a9bff', '#eaf2ff', 'FIX'], ['TAQUERIA', '#ff4a8a', '#ffe0b0', 'TACOS'], ['LIQUOR', '#ff3030', '#ffe9c9', 'COLD'], ['CHROME CLINIC', '#4affea', '#dcfffb', 'MODS'], ['NAILS', '#ff8ad8', '#ffe6f6', 'GEL'],
      ['PIZZA', '#ff6a3a', '#ffe2b8', 'SLICE'], ['BOOKS', '#e8d7a0', '#ffe9c9', 'READ'], ['HOTEL', '#ff2bd6', '#ffd0ea', 'ROOMS'], ['DINER', '#4ae0ff', '#fff1c4', 'EAT'], ['KARAOKE', '#b04aff', '#e2c8ff', 'SING'], ['CYBER CAFE', '#39ff88', '#d8ffe6', 'NET']];
    const FASCIA = ['#101216', '#1c1210', '#0e1a1c', '#1a1022', '#22201a', '#0d1420'];
    rect(L, 0, 0, W, H, { c: '#6b6862', r: 0.82, m: 0, z: 0.55 });
    blotch(L.col, W, H, R, 120, 'rgba(15,14,13,', 'rgba(200,195,185,');
    shops.forEach(([name, neon, warm, word], i) => {
      const x = (i % 6) * bw, oy = Math.floor(i / 6) * CH, kind = i % 4, shut = i === 8 || i === 17, gx = x + bw * 0.035, gw = bw * 0.93, gy = oy + CH * 0.27, gh = CH * 0.69;
      rect(L, x + bw * 0.02, oy + CH * 0.09, bw * 0.96, CH * 0.155, { c: FASCIA[(i * 5 + 1) % 6], e: '#07080a', r: 0.35, m: 0.6, z: 0.75 });            // fascia
      for (const c of [L.col, L.emi]) { c.font = '700 ' + Math.round(CH * 0.105) + 'px "Arial Narrow", "Helvetica Neue", Arial, sans-serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = neon; c.shadowColor = neon; c.shadowBlur = c === L.emi ? 14 : 0; c.fillText(name, x + bw / 2, oy + CH * 0.172, bw * 0.86); c.shadowBlur = 0; }
      rect(L, x + bw * 0.02, oy + CH * 0.235, bw * 0.96, CH * 0.012, { c: neon, e: neon, r: 0.4, z: 0.8 });                                // LED strip under the sign
      rect(L, gx - bw * 0.012, gy - CH * 0.012, gw + bw * 0.024, gh + CH * 0.024, { c: '#1b1d20', z: 0.62, ...METAL });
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
      E.font = '700 ' + Math.round(CH * 0.07) + 'px Arial, sans-serif'; E.textAlign = 'center'; E.textBaseline = 'middle'; E.strokeStyle = neon; E.lineWidth = 3; E.shadowColor = neon; E.shadowBlur = 16; E.strokeText(word, gx + gw * 0.33, gy + gh * 0.55); E.shadowBlur = 0;
      for (let p = 0; p < 2; p++) { const px = gx + gw * (0.03 + R() * 0.12 + p * 0.45), py = gy + gh * (0.6 + R() * 0.15), pw = gw * 0.09, ph = gh * 0.2, hue = R() * 360 | 0; rect(L, px, py, pw, ph, { c: 'hsl(' + hue + ',45%,38%)', e: 'hsl(' + hue + ',40%,9%)', r: 0.6, m: 0, z: 0.4 }); }   // posters
      if (kind === 1 && !shut) for (let t = 0; t < 3; t++) { E.fillStyle = 'rgba(24,20,17,0.95)'; E.beginPath(); E.ellipse(gx + gw * (0.12 + t * 0.19), gy + gh * 0.74, gw * 0.06, gh * 0.03, 0, 0, 7); E.fill(); E.fillRect(gx + gw * (0.115 + t * 0.19), gy + gh * 0.74, gw * 0.01, gh * 0.2); }   // cafe tables instead of a counter
      if (kind === 2 && !shut) for (let t = 0; t < 3; t++) { E.fillStyle = 'hsl(' + (R() * 360 | 0) + ',35%,55%)'; E.fillRect(gx + gw * (0.07 + t * 0.19), gy + gh * 0.36, gw * 0.07, gh * 0.34); E.beginPath(); E.ellipse(gx + gw * (0.105 + t * 0.19), gy + gh * 0.31, gw * 0.022, gh * 0.045, 0, 0, 7); E.fill(); }   // window display
      if (i % 6 === 3 || shut) { const sh = gh * (shut ? 1 : 0.42); rect(L, gx, gy, gw * (shut ? 1 : 0.64), sh, { c: '#5a5f64', e: '#000', r: 0.45, m: 0.8, z: 0.58 }); for (let s = 0; s < 12; s++) rect(L, gx, gy + sh * s / 12, gw * (shut ? 1 : 0.64), sh * 0.02, { c: '#2c2f33', z: 0.5 }); }   // half-lowered shutter
      rect(L, x, oy + CH * 0.965, bw, CH * 0.035, { c: '#2a2b2d', e: '#000', r: 0.6, m: 0.2, z: 0.7 });
      streak(L, x + bw * R() * 0.9, oy + CH * 0.245, bw * 0.03, CH * 0.1, 0.35);
    });
    // Row five is plain ground floor: most bays of a building are wall, glazing, a shutter or an entrance, not a shop.
    for (let k = 0; k < 6; k++) {
      const x = k * bw, oy = 4 * CH, tone = ['#5d5a55', '#4a4c50', '#57534d', '#3f4246', '#605c56', '#4c4a47'][k];
      rect(L, x, oy, bw, CH, { c: tone, e: '#000', r: 0.8, m: 0, z: 0.55 });
      rect(L, x, oy + CH * 0.2, bw, CH * 0.02, { c: '#2a2b2d', r: 0.5, m: 0.3, z: 0.7 });                                              // string course in line with the shop fascias
      if (k === 0 || k === 4) { for (let j = 1; j < 3; j++) rect(L, x + bw * j / 3, oy + CH * 0.22, bw * 0.006, CH * 0.74, { c: '#26272a', z: 0.4 }); for (let j = 1; j < 3; j++) rect(L, x, oy + CH * (0.22 + j * 0.25), bw, CH * 0.008, { c: '#26272a', z: 0.4 }); }   // stone panels
      if (k === 1) { rect(L, x + bw * 0.06, oy + CH * 0.27, bw * 0.88, CH * 0.66, { c: '#161b20', e: '#06080a', r: 0.07, m: 0.85, z: 0.36 }); for (let j = 0; j <= 4; j++) rect(L, x + bw * (0.06 + j * 0.22) - bw * 0.006, oy + CH * 0.27, bw * 0.012, CH * 0.66, { c: '#1b1d20', e: '#000', z: 0.62, ...METAL }); }   // dark office glazing
      if (k === 2) { rect(L, x + bw * 0.12, oy + CH * 0.3, bw * 0.76, CH * 0.665, { c: '#55595e', e: '#000', r: 0.45, m: 0.8, z: 0.5 }); for (let j = 0; j < 22; j++) rect(L, x + bw * 0.12, oy + CH * (0.3 + j * 0.0302), bw * 0.76, CH * 0.006, { c: '#2c2f33', z: 0.42 }); }   // roller shutter
      if (k === 3) { rect(L, x + bw * 0.36, oy + CH * 0.36, bw * 0.28, CH * 0.605, { c: '#141518', e: '#000', r: 0.4, m: 0.6, z: 0.3 }); rect(L, x + bw * 0.39, oy + CH * 0.4, bw * 0.22, CH * 0.565, { c: '#2b2f35', e: '#050607', r: 0.3, m: 0.7, z: 0.4 });
        rect(L, x + bw * 0.42, oy + CH * 0.31, bw * 0.16, CH * 0.025, { c: '#ffe2b0', e: '#ffd9a0', r: 0.4, z: 0.7 }); rect(L, x + bw * 0.67, oy + CH * 0.58, bw * 0.025, CH * 0.07, { c: '#9aa0a6', e: '#0a2a14', r: 0.3, m: 0.9, z: 0.65 }); }   // residents' entrance with a lamp and an intercom
      if (k === 4) { rect(L, x + bw * 0.62, oy + CH * 0.5, bw * 0.24, CH * 0.2, { c: '#3a3d41', e: '#000', r: 0.5, m: 0.7, z: 0.45 }); for (let j = 0; j < 9; j++) rect(L, x + bw * 0.62, oy + CH * (0.5 + j * 0.022), bw * 0.24, CH * 0.007, { c: '#17181a', z: 0.35 }); }   // louvre
      if (k === 5) { rect(L, x + bw * 0.1, oy + CH * 0.3, bw * 0.8, CH * 0.3, { c: '#1a2026', e: '#07090b', r: 0.1, m: 0.8, z: 0.4 }); rect(L, x + bw * 0.495, oy + CH * 0.3, bw * 0.01, CH * 0.3, { c: '#1b1d20', e: '#000', z: 0.62, ...METAL }); }   // high clerestory window
      rect(L, x, oy + CH * 0.965, bw, CH * 0.035, { c: '#2a2b2d', e: '#000', r: 0.6, m: 0.2, z: 0.7 }); streak(L, x + bw * R() * 0.9, oy + CH * 0.22, bw * 0.03, CH * 0.14, 0.35);
    }
    const orm = texture(L.orm.canvas);
    return { map: texture(L.col.canvas), emissiveMap: texture(L.emi.canvas), roughnessMap: orm, metalnessMap: orm, normalMap: texture(normalFromHeight(L, 3.2)) };
  }
  // Every window decides for itself whether anyone is home, and in what light. No two floors repeat.
  /* ---- war zones: a territory polygon becomes a soft mask that every world-space shader reads. Inside it facades are
     shelled, sooted and mostly dark with a few rooms on fire, concrete is pocked and the streets are cratered.
     Overtown (the OT Boys' territory in config/playtest-territories.json) is the first; ARCH.warZone(polygon) adds more. ---- */
  const WAR_ON = typeof geographicLayoutRequested === 'function' && geographicLayoutRequested();
  const warCanvas = document.createElement('canvas'); warCanvas.width = warCanvas.height = 256;
  const warTex = new THREE.CanvasTexture(warCanvas); warTex.minFilter = warTex.magFilter = THREE.LinearFilter; warTex.generateMipmaps = false;
  const WAR = { map: { value: warTex }, box: { value: new THREE.Vector4(0, 0, 0, 0) }, zones: [] };
  function warZone(polygon) {                                             // polygon: [[x, z], ...] in world metres
    WAR.zones.push(polygon); let x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9; for (const z of WAR.zones) for (const [x, y] of z) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); z0 = Math.min(z0, y); z1 = Math.max(z1, y); }
    const pad = 60; x0 -= pad; z0 -= pad; x1 += pad; z1 += pad; const c = warCanvas.getContext('2d'), sx = 256 / (x1 - x0), sz = 256 / (z1 - z0);
    c.filter = 'none'; c.fillStyle = '#000'; c.fillRect(0, 0, 256, 256); c.filter = 'blur(' + Math.max(2, 25 * sx) + 'px)'; c.fillStyle = '#fff';
    for (const z of WAR.zones) { c.beginPath(); z.forEach(([x, y], i) => c[i ? 'lineTo' : 'moveTo']((x - x0) * sx, (y - z0) * sz)); c.closePath(); c.fill(); }
    warTex.flipY = false; warTex.needsUpdate = true; WAR.box.value.set(x0, z0, 1 / (x1 - x0), 1 / (z1 - z0));
  }
  const WAR_GLSL = WAR_ON ? `uniform sampler2D uWarMap; uniform vec4 uWarBox;
        float warAt(vec2 xz) { vec2 u = (xz - uWarBox.xy) * uWarBox.zw; return (u.x < 0.0 || u.x > 1.0 || u.y < 0.0 || u.y > 1.0) ? 0.0 : texture2D(uWarMap, u).r; }\n` : 'float warAt(vec2 xz) { return 0.0; }\n';
  const warUniforms = shader => { if (WAR_ON) { shader.uniforms.uWarMap = WAR.map; shader.uniforms.uWarBox = WAR.box; } };
  if (WAR_ON) fetch('config/playtest-territories.json').then(r => r.json()).then(d => { const t = (d.territories || []).find(t => t.id === 'ot-boys'); if (t) warZone(t.geometry.coordinates[0]); }).catch(() => {});
  function litWindows(material, grid, lit) {
    material.onBeforeCompile = shader => {
      shader.uniforms.uArchTime = time; shader.uniforms.uArchGrid = { value: new THREE.Vector3(grid[0], grid[1], lit) }; warUniforms(shader);
      shader.vertexShader = 'attribute float aBld; varying float vBld; varying vec3 vArchWorld;\n' + shader.vertexShader.replace('#include <project_vertex>', '#include <project_vertex>\n vBld = aBld; vArchWorld = (modelMatrix * vec4(transformed, 1.0)).xyz;');
      shader.fragmentShader = WAR_GLSL + `uniform float uArchTime; uniform vec3 uArchGrid; varying vec3 vArchWorld; varying float vBld; float archWar, archWarHole;
        float archHash(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5453); }
        float archNoise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(archHash(i), archHash(i + vec2(1.0, 0.0)), f.x), mix(archHash(i + vec2(0.0, 1.0)), archHash(i + vec2(1.0, 1.0)), f.x), f.y); }\n` + shader.fragmentShader.replace('#include <color_fragment>', `#include <color_fragment>
        { vec3 archFn = normalize(cross(dFdx(vArchWorld), dFdy(vArchWorld))); vec2 archAlong = abs(archFn.x) > abs(archFn.z) ? vArchWorld.zy : vArchWorld.xy;
          float archBlock = archNoise(vArchWorld.xz * 0.03 + 7.0), archRun = smoothstep(0.5, 0.95, archNoise(vec2(archAlong.x * 1.7, archAlong.y * 0.09)));
          diffuseColor.rgb *= (0.8 + 0.4 * archBlock) * (1.0 - 0.28 * archRun) * mix(0.66, 1.0, smoothstep(0.3, 5.5, vArchWorld.y));                  // each block ages differently; runs of dirt; splash zone at street level
          diffuseColor.rgb = mix(diffuseColor.rgb, diffuseColor.rgb * vec3(1.08, 1.0, 0.9), archNoise(vArchWorld.xz * 0.011 + 31.0));
          #ifdef USE_EMISSIVEMAP
          if (vBld > 0.0) {                                                   // every building has its own cladding, colour and glass
            float b1 = fract(vBld * 91.7), b2 = fract(vBld * 37.3), b3 = fract(vBld * 57.9), archNear = 1.0 - smoothstep(30.0, 95.0, length(vViewPosition));
            float archGlassHere = smoothstep(0.02, 0.18, dot(texture2D(emissiveMap, vUv).rgb, vec3(0.3333)));
            vec3 archWallTint = b1 < 0.125 ? vec3(1.0) : b1 < 0.25 ? vec3(1.14, 0.98, 0.78) : b1 < 0.375 ? vec3(1.1, 0.6, 0.46) : b1 < 0.5 ? vec3(0.4, 0.42, 0.47) : b1 < 0.625 ? vec3(0.55, 0.9, 0.88) : b1 < 0.75 ? vec3(1.15, 0.72, 0.78) : b1 < 0.875 ? vec3(1.3, 1.3, 1.27) : vec3(0.42, 0.52, 0.82);
            vec3 archGlassTint = b2 < 0.3 ? vec3(1.15, 0.85, 0.58) : b2 < 0.6 ? vec3(0.6, 0.8, 1.2) : b2 < 0.8 ? vec3(0.65, 1.05, 0.85) : vec3(1.0);
            float archClad = 1.0;
            if (b3 < 0.27) { vec2 bk = archAlong / vec2(0.24, 0.08); bk.x += 0.5 * mod(floor(bk.y), 2.0); vec2 bl = abs(fract(bk) - 0.5); archClad = (0.72 + 0.5 * archHash(floor(bk))) * (1.0 - 0.45 * smoothstep(0.4, 0.48, max(bl.x, bl.y))); archWallTint *= vec3(1.0, 0.72, 0.6); }   // brick
            else if (b3 < 0.52) { vec2 pl = abs(fract(archAlong / vec2(1.2, 0.6)) - 0.5); archClad = (0.88 + 0.2 * archHash(floor(archAlong / vec2(1.2, 0.6)))) * (1.0 - 0.5 * smoothstep(0.47, 0.495, max(pl.x, pl.y))); }                                         // metal panels
            else if (b3 < 0.72) archClad = 0.72 + 0.36 * smoothstep(0.2, 0.3, abs(fract(archAlong.x * 3.3) - 0.5));                                                                                                                                              // vertical fins
            else if (b3 < 0.86) archClad = 0.8 + 0.25 * smoothstep(0.42, 0.47, abs(fract(archAlong.y / 0.4) - 0.5));                                                                                                                                             // board-marked concrete
            diffuseColor.rgb *= mix(archWallTint * mix(0.92, archClad, archNear), archGlassTint, archGlassHere);
          }
          #endif
          archWar = warAt(vArchWorld.xz); archWarHole = 0.0;
          if (archWar > 0.01) {                                               // shelled, burnt and boarded up
            float wSoot = smoothstep(0.3, 0.8, archNoise(archAlong * vec2(0.35, 0.12) + 3.0)), wPock = step(0.8, archHash(floor(archAlong / 0.35))) * (1.0 - smoothstep(0.04, 0.11, length(fract(archAlong / 0.35) - 0.5)));
            archWarHole = archWar * smoothstep(0.6, 0.68, archNoise(archAlong * 0.13 + 17.0) * 0.72 + archNoise(archAlong * 0.9) * 0.28);
            float wEdge = archWar * smoothstep(0.52, 0.6, archNoise(archAlong * 0.13 + 17.0) * 0.72 + archNoise(archAlong * 0.9) * 0.28) - archWarHole;
            #ifdef USE_EMISSIVEMAP
              vec2 wCell = floor(vUv * uArchGrid.xy); float wc = fract(sin(dot(wCell, vec2(127.1, 311.7))) * 43758.5453);
              float wBoard = archWar * step(fract(wc * 311.3), 0.4) * smoothstep(0.02, 0.18, dot(texture2D(emissiveMap, vUv).rgb, vec3(0.3333)));
              diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.26, 0.18, 0.1) * (0.6 + 0.6 * archNoise(archAlong * vec2(3.0, 40.0))), wBoard);   // plywood over the openings
            #endif
            diffuseColor.rgb = mix(diffuseColor.rgb, diffuseColor.rgb * vec3(0.3, 0.28, 0.27), archWar * (0.45 + 0.55 * wSoot)); diffuseColor.rgb *= 1.0 - archWar * 0.75 * wPock;
            diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.2, 0.12, 0.09) * (0.5 + archHash(floor(archAlong / vec2(0.24, 0.08)))), max(wEdge, 0.0));   // brick laid bare round each breach
            diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.015, 0.013, 0.012), archWarHole);
          }
        }`).replace('#include <emissivemap_fragment>', `#include <emissivemap_fragment>
        #ifdef USE_EMISSIVEMAP
        { vec2 archG = vUv * uArchGrid.xy, archCell = floor(archG), archP = fract(archG);
          float a1 = fract(sin(dot(archCell, vec2(127.1, 311.7))) * 43758.5453), a2 = fract(a1 * 57.31), a3 = fract(a1 * 113.97);
          vec3 archTint = a3 < 0.62 ? vec3(1.0, 0.76, 0.48) : a3 < 0.87 ? vec3(0.8, 0.92, 1.1) : a3 < 0.95 ? vec3(0.35, 0.6, 1.25) * (0.75 + 0.25 * sin(uArchTime * (5.0 + a2 * 9.0) + a1 * 40.0)) : a3 < 0.975 ? vec3(1.1, 0.3, 0.8) : vec3(0.25, 1.0, 0.95);
          float b4 = fract(vBld * 13.7), b5 = fract(vBld * 71.1);
          if (vBld > 0.0) { if (b5 > 0.78) archTint = vec3(0.85, 0.95, 1.1); else archTint *= mix(vec3(1.12, 0.9, 0.7), vec3(0.9, 1.0, 1.15), b4); }      // offices burn one cool white; homes lean warm or cool by building
          float archOn = step(clamp(uArchGrid.z + (vBld > 0.0 ? (b4 - 0.5) * 0.5 : 0.0), 0.05, 0.95), a1) * mix(0.4, 1.2, a2), archShade = 1.0;
          float archFire = archWar * step(fract(a1 * 511.7), 0.05);                                                                        // the power is out; a few rooms burn
          archOn *= mix(1.0, step(0.94, fract(a1 * 17.3)), archWar);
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
          float archPane = dot(emissiveColor.rgb, vec3(0.3333)), archGlass = smoothstep(0.02, 0.18, archPane);
          // What sits on the glass plane: slatted blinds part-drawn, curtains gathered at the sides, someone at the window, the frame.
          float a4 = fract(a1 * 271.3), a5 = fract(a1 * 419.7), a6 = fract(a1 * 733.1);
          float archBlind = step(a4, 0.3) * step(archP.y, 0.2 + 0.75 * fract(a4 * 31.0));
          archShade = mix(archShade, mix(0.34 + 0.4 * smoothstep(0.25, 0.6, abs(fract(archP.y * 24.0) - 0.5) * 2.0), 0.5, smoothstep(0.12, 0.45, fwidth(archP.y) * 24.0)), archBlind * 0.92);   // slats blend to an even tone before they can shimmer
          float archCw = 0.1 + 0.2 * fract(a5 * 17.0), archCurt = step(a5, 0.24) * (1.0 - archBlind) * max(step(archP.x, archCw), step(1.0 - archCw, archP.x));
          archShade = mix(archShade, 0.3 + 0.2 * sin(archP.x * 95.0) * (1.0 - smoothstep(0.02, 0.07, fwidth(archP.x))), archCurt);
          vec2 archWho = vec2(0.28 + 0.44 * fract(a6 * 91.0), 0.5); float archBody = step(a6, 0.06) * (1.0 - archBlind) * max(1.0 - smoothstep(0.045, 0.055, length((archP - archWho) * vec2(1.0, 0.75))), (1.0 - smoothstep(0.075, 0.09, abs(archP.x - archWho.x))) * step(archWho.y + 0.07, archP.y));
          archShade *= 1.0 - 0.88 * archBody;
          float archFrame = smoothstep(0.0, 0.03, min(min(archP.x, 1.0 - archP.x), min(archP.y, 1.0 - archP.y))) * (1.0 - 0.75 * (1.0 - smoothstep(0.004, 0.012, abs(archP.x - 0.5))));
          archShade *= mix(0.72, 1.0, smoothstep(0.0, 0.5, archP.x + (a4 - 0.5)));                                                        // light falls off across the room from its lamp
          totalEmissiveRadiance = emissive * archOn * archTint * archShade * archFrame * archGlass * mix(0.6, 1.0, archPane) * 1.5;
          totalEmissiveRadiance = mix(totalEmissiveRadiance, vec3(1.0, 0.36, 0.07) * (0.35 + 0.9 * archNoise(vec2(uArchTime * 5.0 + a1 * 30.0, archP.y * 3.0 - uArchTime * 2.0))) * archGlass * smoothstep(0.0, 0.7, archP.y), archFire) * (1.0 - archWarHole);
          totalEmissiveRadiance += vec3(0.02, 0.03, 0.05) * (1.0 - archWar) * archGlass * archFrame * pow(1.0 - abs(dot(normalize(vViewPosition), normal)), 3.0) * (1.0 - 0.6 * step(uArchGrid.z, a1)); }   // dark panes still catch the night sky
        #endif`);
    };
    material.customProgramCacheKey = () => 'arch-lit-windows';
  }
  // Flat-coloured concrete, panels and roofs get world-space stains, rain streaks and uneven wetness.
  function weather(material, amount) {
    material.onBeforeCompile = shader => {
      shader.uniforms.uArchWear = { value: amount }; warUniforms(shader);
      shader.vertexShader = 'varying vec3 vArchWorld;\n' + shader.vertexShader.replace('#include <project_vertex>', '#include <project_vertex>\n vArchWorld = (modelMatrix * vec4(transformed, 1.0)).xyz;');
      shader.fragmentShader = WAR_GLSL + `varying vec3 vArchWorld; uniform float uArchWear;
        float archHash(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5453); }
        float archNoise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(archHash(i), archHash(i + vec2(1.0, 0.0)), f.x), mix(archHash(i + vec2(0.0, 1.0)), archHash(i + vec2(1.0, 1.0)), f.x), f.y); }
        float archStain, archStreak;\n` + shader.fragmentShader
        .replace('#include <color_fragment>', `#include <color_fragment>
          { vec3 archN = normalize(cross(dFdx(vArchWorld), dFdy(vArchWorld))); float archWall = 1.0 - abs(archN.y);
            vec2 archAlong = abs(archN.x) > abs(archN.z) ? vArchWorld.zy : vArchWorld.xy;
            archStain = mix(archNoise(vArchWorld.xz * 0.45), archNoise(archAlong * vec2(0.5, 0.35)), archWall) * 0.65 + archNoise(vArchWorld.xz * 2.3 + vArchWorld.y * 1.7) * 0.35;
            archStreak = archWall * smoothstep(0.55, 0.95, archNoise(vec2(archAlong.x * 2.6, archAlong.y * 0.16)));
            vec2 archJoint = abs(fract(archAlong * vec2(0.4167, 0.3125)) - 0.5); float archSeam = archWall * smoothstep(0.487, 0.497, max(archJoint.x, archJoint.y));   // formwork joints, 2.4 m by 3.2 m
            diffuseColor.rgb *= (1.0 - uArchWear * 0.5) + uArchWear * 0.62 * archStain; diffuseColor.rgb *= (1.0 - uArchWear * 0.45 * archStreak) * (1.0 - 0.3 * archSeam);
            float archWar = warAt(vArchWorld.xz); if (archWar > 0.01) { vec2 wq = abs(archN.y) > 0.6 ? vArchWorld.xz : archAlong; float wPock = step(0.8, archHash(floor(wq / 0.35))) * (1.0 - smoothstep(0.04, 0.11, length(fract(wq / 0.35) - 0.5)));
              diffuseColor.rgb = mix(diffuseColor.rgb, diffuseColor.rgb * vec3(0.3, 0.28, 0.27), archWar * (0.4 + 0.6 * archStain)) * (1.0 - archWar * 0.75 * wPock);
              diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.015), archWar * smoothstep(0.62, 0.7, archNoise(wq * 0.13 + 17.0) * 0.72 + archNoise(wq * 0.9) * 0.28)); } }`)
        .replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\n roughnessFactor = clamp(roughnessFactor + (archStain - 0.55) * 0.5 * uArchWear - archStreak * 0.3 * uArchWear, 0.06, 1.0);');
    };
    material.customProgramCacheKey = () => 'arch-weather';
  }
  /* ---- streets and sidewalks: asphalt, paving and road paint are shaded in world space, so there is no tiling and
     the detail holds up underfoot. The block grid (PITCH, BLOCK) places wheel tracks, gutters, drain grates, the
     brick furnishing strip along the kerb and the tactile pads at each corner; other layouts get the surface only. ---- */
  const GROUND = { ASPHALT: 0, PAVERS: 1, MARK_W: 2, MARK_Y: 2, TW_DECK: 3, TW_TILE: 4, TW_MARBLE: 5 };
  function ground(material, kind) {
    if (kind === 0) { for (const k of ['map', 'roughnessMap', 'metalnessMap']) material[k] = null; material.color.setRGB(0.19, 0.19, 0.195); material.roughness = 0.94; material.metalness = 0; }   // dry road: the old maps carried the wet patches
    if (kind === 1) { for (const k of ['map', 'roughnessMap', 'metalnessMap']) material[k] = null; material.color.setRGB(0.3, 0.3, 0.285); material.roughness = 0.86; material.metalness = 0; }
    if (kind === 2) material.roughness = 0.5;
    if (kind === 3) { material.map = null; material.color.setRGB(0.3, 0.16, 0.085); material.roughness = 0.6; }                  // oiled hardwood decking
    if (kind === 4) { material.map = null; material.color.setRGB(0.1, 0.42, 0.5); material.roughness = 0.22; }                   // glass mosaic
    if (kind === 5) material.roughness = 0.16;
    material.onBeforeCompile = shader => {
      const grid = typeof geographicLayoutRequested === 'function' && geographicLayoutRequested() ? 0 : 1;
      shader.uniforms.uGnd = { value: new THREE.Vector3(PITCH, BLOCK / 2, grid) }; warUniforms(shader);
      shader.vertexShader = 'varying vec3 vGW;\n' + shader.vertexShader.replace('#include <project_vertex>', '#include <project_vertex>\n vGW = (modelMatrix * vec4(transformed, 1.0)).xyz;');
      shader.fragmentShader = WAR_GLSL + `#define GND_KIND ${kind}
        varying vec3 vGW; uniform vec3 uGnd; float gRough; vec2 gSlope;
        float gH(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5453); }
        float gN(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(gH(i), gH(i + vec2(1.0, 0.0)), f.x), mix(gH(i + vec2(0.0, 1.0)), gH(i + vec2(1.0, 1.0)), f.x), f.y); }
        float gCrackAt(vec2 p) {                                           // crazing: the edges between irregular cells, only where the surface has failed
          vec2 q = p / 2.4 + (gN(p * 0.7) - 0.5) * 0.4, i = floor(q), f = fract(q); float d1 = 9.0, d2 = 9.0;
          for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 g = vec2(float(x), float(y)); float d = length(g + vec2(gH(i + g), gH(i + g + 17.3)) - f); if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d; }
          return (1.0 - smoothstep(0.006, 0.018, d2 - d1)) * smoothstep(0.5, 0.66, gN(p * 0.07 + 50.0)); }
        float gSlabJoint(vec2 p) { vec2 l = abs(fract(p / 1.5) - 0.5); return 1.0 - smoothstep(0.006, 0.022, (0.5 - max(l.x, l.y)) * 1.5); }
        float gBrickJoint(vec2 p) { vec2 b = p / vec2(0.2, 0.1); b.x += 0.5 * mod(floor(b.y), 2.0); vec2 l = abs(fract(b) - 0.5); return smoothstep(0.4, 0.48, max(l.x, l.y * 1.0)); }
        float gHeight(vec2 p, float band) {
          #if GND_KIND == 0
            return gN(p * 46.0) * 0.0022 + gN(p * 110.0) * 0.0008 - gCrackAt(p) * 0.008;
          #elif GND_KIND == 1
            return gN(p * 70.0) * 0.0025 - mix(gSlabJoint(p), gBrickJoint(p), band) * 0.006;
          #elif GND_KIND == 2
            return gN(p * 46.0) * 0.004;
          #elif GND_KIND == 3
            return gN(vec2(p.x * 3.0, p.y * 60.0)) * 0.0015 - (1.0 - smoothstep(0.0, 0.05, 0.5 - abs(fract(p.y / 0.14) - 0.5))) * 0.006;
          #elif GND_KIND == 4
            { vec2 l = abs(fract(p / 0.05) - 0.5); return -smoothstep(0.4, 0.48, max(l.x, l.y)) * 0.002; }
          #else
            return 0.0;
          #endif
        }\n` + shader.fragmentShader.replace('#include <color_fragment>', `#include <color_fragment>
        { vec3 gFn = normalize(cross(dFdx(vGW), dFdy(vGW))); float gFlat = step(0.6, abs(gFn.y)); vec2 gp = gFlat > 0.5 ? vGW.xz : abs(gFn.x) > abs(gFn.z) ? vGW.zy : vGW.xy; float gDist = length(vViewPosition), gNear = 1.0 - smoothstep(7.0, 26.0, gDist);
          vec2 gCell = floor(gp / uGnd.x + 0.5), gq = abs(gp - gCell * uGnd.x);
          float gIn = uGnd.z * step(max(abs(gCell.x), abs(gCell.y)), 2.5), gEdge = max(gq.x, gq.y) - uGnd.y;      // metres out from the kerb line
          float gLat = uGnd.x * 0.5 - max(gq.x, gq.y), gRun = min(gq.x, gq.y), gCross = step(uGnd.y, gRun);
          float gAgg = mix(0.5, gN(gp * 46.0) * 0.55 + gN(gp * 110.0) * 0.45, gNear), gMacro = gN(gp * 0.06 + 3.0) * 0.6 + gN(gp * 0.31) * 0.4;
          float gBand = 0.0; vec3 c = diffuseColor.rgb; gRough = 0.0;
          #if GND_KIND == 0
            vec2 gpc = floor(gp / vec2(11.0, 8.0)), gpl = fract(gp / vec2(11.0, 8.0)); float gph = step(0.9, gH(gpc));
            vec2 gps = vec2(0.25 + 0.4 * gH(gpc + 3.0), 0.2 + 0.35 * gH(gpc + 5.0)), gpd = abs(gpl - vec2(0.1 + 0.3 * gH(gpc + 9.0), 0.1 + 0.3 * gH(gpc + 11.0)) - gps * 0.5) - gps * 0.5;
            float gpm = max(gpd.x * 11.0, gpd.y * 8.0), gPatch = gph * (1.0 - smoothstep(-0.02, 0.02, gpm)), gSeal = gph * (1.0 - smoothstep(0.0, 0.05, abs(gpm)));   // utility repairs with a tar seal
            float gCrack = gCrackAt(gp) * (1.0 - smoothstep(25.0, 60.0, gDist));
            float gLane = gIn * (1.0 - gCross) * step(0.0, gEdge) * step(gLat, 7.2);
            float gTrack = gLane * (1.0 - smoothstep(0.12, 0.42, abs(abs(mod(gLat, 2.6) - 1.3) - 0.78)));                       // tyres polish two lines per lane
            float gOil = gLane * (1.0 - smoothstep(0.0, 0.4, abs(mod(gLat, 2.6) - 1.3))) * smoothstep(0.35, 0.8, gN(gp * 0.9));  // drips down the middle
            float gGut = gIn * step(0.0, gEdge) * (1.0 - smoothstep(0.0, 0.9, gEdge));
            float gDrain = gIn * (1.0 - gCross) * step(0.06, gEdge) * step(gEdge, 0.5) * step(abs(gRun - 9.0), 0.45);
            c *= (0.72 + 0.56 * gAgg) * (0.8 + 0.4 * gMacro); c += vec3(0.006) * gNear * smoothstep(0.82, 0.96, gN(gp * 160.0));   // pale stones in the mix
            c = mix(c, c * 0.8, gPatch); c *= (1.0 - 0.35 * gSeal) * (1.0 - 0.5 * gCrack) * (1.0 + 0.07 * gTrack * (0.4 + gMacro)) * (1.0 - 0.14 * gOil) * (1.0 - 0.3 * gGut);   // wear reads up close, not as stripes from a rooftop
            c = mix(c, vec3(0.03, 0.032, 0.036) * step(0.45, fract(gRun * 11.0)), gDrain);
            gRough = (gAgg - 0.5) * 0.12 - gTrack * 0.1 - gSeal * 0.25 - gOil * 0.12 - gPatch * 0.08 + gCrack * 0.2 - gDrain * 0.3;
          #elif GND_KIND == 1
            gBand = gIn * smoothstep(-1.12, -1.08, gEdge);                                                                       // brick furnishing strip against the kerb
            float gFw = fwidth(gp.x) + fwidth(gp.y); vec2 gs = gp / 1.5, gsc = floor(gs), gsl = abs(fract(gs) - 0.5);
            float gJoint = 1.0 - smoothstep(0.006, 0.014 + gFw, (0.5 - max(gsl.x, gsl.y)) * 1.5);
            float gTone = mix(0.84 + 0.26 * gH(gsc + 0.5), 1.25, step(0.93, gH(gsc + 17.0)));                                    // one slab in fifteen has been replaced
            vec2 gsf = fract(gs) - 0.5; float gBroke = step(gH(gsc + 4.0), 0.09) * (1.0 - smoothstep(0.004, 0.012, abs(gsf.x + gsf.y * (gH(gsc + 6.0) - 0.5) * 1.4 + 0.05 * sin(gsf.y * 9.0)))) * gNear;
            vec2 gg = gp / 0.45, ggc = floor(gg); float gGum = step(0.88, gH(ggc)) * (1.0 - smoothstep(0.025, 0.04, length(fract(gg) - 0.5 - (vec2(gH(ggc + 1.0), gH(ggc + 2.0)) - 0.5) * 0.6) * 0.45)) * gNear;
            vec3 slab = c * gTone * (0.86 + 0.28 * gAgg) * (0.74 + 0.5 * gMacro) * (1.0 - 0.6 * gJoint) * (1.0 - 0.7 * gBroke) * (1.0 - 0.6 * gGum);
            vec2 gb = gp / vec2(0.2, 0.1); gb.x += 0.5 * mod(floor(gb.y), 2.0); float gbh = gH(floor(gb)), gbj = mix(0.2, gBrickJoint(gp), gNear);
            vec3 brick = mix(vec3(0.17, 0.085, 0.065), vec3(0.1, 0.085, 0.08), step(0.7, gbh)) * (0.7 + 0.6 * gbh) * (0.85 + 0.3 * gAgg) * (0.75 + 0.5 * gMacro) * (1.0 - 0.7 * gbj);
            float gPad = gIn * step(-1.08, gEdge) * step(uGnd.y - 3.4, gRun);                                                    // tactile warning pad wrapping each corner
            float gDome = (1.0 - smoothstep(0.2, 0.32, length(fract(gp / 0.06) - 0.5))) * gNear;
            c = mix(slab, brick, gBand); c = mix(c, vec3(0.42, 0.3, 0.035) * (0.7 + 0.5 * gDome) * (0.8 + 0.3 * gMacro), gPad);
            gRough = (gAgg - 0.5) * 0.2 - gGum * 0.3 + gJoint * 0.1 - gBand * 0.12 - (gMacro - 0.5) * 0.25;
          #elif GND_KIND == 3
            vec2 gbd = vec2(gp.x / 2.6, gp.y / 0.14); gbd.x += gH(vec2(floor(gbd.y), 1.0)); vec2 gbi = floor(gbd);                 // boards 14 cm wide, staggered butt joints
            float gGap = 1.0 - smoothstep(0.0, 0.05 + fwidth(gbd.y), 0.5 - abs(fract(gbd.y) - 0.5)), gButt = 1.0 - smoothstep(0.0, 0.004, (0.5 - abs(fract(gbd.x) - 0.5)) * 2.6);
            float gGrain = gN(vec2(gp.x * 2.5 + gH(gbi) * 9.0, gp.y * 70.0)) * 0.6 + gN(vec2(gp.x * 9.0, gp.y * 160.0)) * 0.4;
            vec2 gsw = vec2(fract(gbd.x) * 2.6, fract(gbd.y) * 0.14); float gScrew = (1.0 - smoothstep(0.004, 0.007, length(vec2(min(gsw.x, 2.6 - gsw.x) - 0.04, abs(gsw.y - 0.07) - 0.035)))) * gNear;
            c *= (0.72 + 0.56 * gH(gbi + 0.5)) * (0.7 + 0.6 * mix(0.5, gGrain, gNear)) * (0.85 + 0.3 * gMacro); c = mix(c, c * vec3(0.8, 0.86, 0.9) * 1.25, 0.35 * smoothstep(0.55, 0.9, gN(gp * 0.35 + 9.0)));   // sun-silvered patches
            c *= (1.0 - 0.85 * gGap) * (1.0 - 0.7 * gButt); c = mix(c, vec3(0.35, 0.36, 0.38), gScrew);
            gRough = (gGrain - 0.5) * 0.3 * gNear - gScrew * 0.3;
          #elif GND_KIND == 4
            vec2 gm = gp / 0.05, gmi = floor(gm), gml = abs(fract(gm) - 0.5); float gmh = gH(gmi), gGrout = mix(0.25, smoothstep(0.4, 0.48, max(gml.x, gml.y)), gNear);
            c = mix(mix(vec3(0.03, 0.2, 0.32), vec3(0.08, 0.45, 0.55), gmh), vec3(0.4, 0.75, 0.78), step(0.86, gmh)) * (0.85 + 0.3 * gH(gmi + 7.0)); c = mix(c, vec3(0.5, 0.55, 0.55), gGrout * 0.8);
            gRough = gGrout * 0.5 + (gmh - 0.5) * 0.1;
          #elif GND_KIND == 5
            float gWarp = gN(gp * 2.6) * 1.6 + gN(gp * 7.0) * 0.5, gVein = 1.0 - smoothstep(0.0, 0.035, abs(gN(gp * 1.1 + gWarp) - 0.5)), gVein2 = 1.0 - smoothstep(0.0, 0.012, abs(gN(gp * 3.3 - gWarp * 0.6) - 0.5));
            vec2 gmt = abs(fract(gp / 0.9) - 0.5); float gSlabLine = 1.0 - smoothstep(0.003, 0.006 + fwidth(gp.x), (0.5 - max(gmt.x, gmt.y)) * 0.9);
            c *= (0.9 + 0.16 * gMacro) * (1.0 - 0.42 * gVein * (0.5 + 0.5 * gN(gp * 0.8))) * (1.0 - 0.2 * gVein2) * (1.0 - 0.55 * gSlabLine); c = mix(c, c * vec3(1.06, 0.98, 0.86), gN(gp * 0.5 + 4.0) * 0.5);
            gRough = gVein * 0.08 + gSlabLine * 0.3;
          #else
            float gWear = smoothstep(0.35, 0.85, gN(gp * 1.1) * 0.7 + gN(gp * 3.7) * 0.3);                                      // paint scuffed back to the road
            c = mix(c * (0.8 + 0.4 * gAgg), vec3(0.05, 0.05, 0.055), gWear * 0.4); c *= 1.0 - 0.7 * gCrackAt(gp) * gNear;
            gRough = gWear * 0.35 + (gAgg - 0.5) * 0.2;
          #endif
          float gWar = warAt(vGW.xz); if (gWar > 0.01) {                                                                              // craters, scorch and rubble
            vec2 gk = gp / 13.0, gkc = floor(gk); float gkh = gH(gkc + 31.0), gkr = 1.0 + 2.2 * gH(gkc + 37.0), gkd = length((fract(gk) - 0.25 - 0.5 * vec2(gH(gkc + 41.0), gH(gkc + 43.0))) * 13.0) / gkr;
            float gCrater = step(0.45, gkh) * (1.0 - smoothstep(0.75, 1.0, gkd)), gScorch = step(0.45, gkh) * (1.0 - smoothstep(0.8, 2.6, gkd)), gRubble = step(0.9, gN(gp * 7.0)) * gNear;
            c = mix(c, c * 0.45, gWar * (0.35 + 0.4 * gMacro)); c = mix(c, vec3(0.012), gWar * gScorch * 0.85); c = mix(c, vec3(0.09, 0.075, 0.06) * (0.5 + gN(gp * 9.0)), gWar * gCrater * 0.9);
            c = mix(c, vec3(0.3, 0.29, 0.27) * (0.5 + 0.8 * gH(floor(gp * 14.0))), gWar * gRubble * 0.8); gRough += gWar * 0.15; }
          float ge = 0.012, gh0 = gHeight(gp, gBand); gSlope = vec2(gHeight(gp + vec2(ge, 0.0), gBand) - gh0, gHeight(gp + vec2(0.0, ge), gBand) - gh0) / ge * gNear * gFlat;
          diffuseColor.rgb = c; }`)
        .replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\n roughnessFactor = clamp(roughnessFactor + gRough, 0.05, 1.0);')
        .replace('#include <normal_fragment_maps>', '#include <normal_fragment_maps>\n normal = normalize(normal + (viewMatrix * vec4(-gSlope.x, 0.0, -gSlope.y, 0.0)).xyz);');
    };
    material.customProgramCacheKey = () => 'arch-ground-' + kind;
  }
  /* ---- pool: moving caustics on the lit floor and ripples on the surface ---- */
  function pool(material) {
    material.roughness = 0.04; material.metalness = 0;
    material.onBeforeCompile = shader => {
      shader.uniforms.uArchTime = time;
      shader.vertexShader = 'varying vec3 vGW;\n' + shader.vertexShader.replace('#include <project_vertex>', '#include <project_vertex>\n vGW = (modelMatrix * vec4(transformed, 1.0)).xyz;');
      shader.fragmentShader = `varying vec3 vGW; uniform float uArchTime;
        float gH(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5453); }
        float gN(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(gH(i), gH(i + vec2(1.0, 0.0)), f.x), mix(gH(i + vec2(0.0, 1.0)), gH(i + vec2(1.0, 1.0)), f.x), f.y); }
        float gWave(vec2 p) { return gN(p * 1.3 + vec2(uArchTime * 0.35, uArchTime * 0.2)) + 0.5 * gN(p * 3.1 - vec2(uArchTime * 0.3, -uArchTime * 0.42)); }
        float gCaustic(vec2 p) { vec2 q = p + 0.35 * vec2(gN(p * 0.9 + uArchTime * 0.25), gN(p * 0.9 + 7.0 - uArchTime * 0.2)); float a = 1.0 - abs(2.0 * gN(q * 2.2 + uArchTime * 0.18) - 1.0), b = 1.0 - abs(2.0 * gN(q * 3.4 - uArchTime * 0.22 + 5.0) - 1.0); return pow(a * b, 2.2); }\n` + shader.fragmentShader
        .replace('#include <normal_fragment_maps>', `#include <normal_fragment_maps>
          { float e = 0.05, h0 = gWave(vGW.xz); vec2 sl = vec2(gWave(vGW.xz + vec2(e, 0.0)) - h0, gWave(vGW.xz + vec2(0.0, e)) - h0) / e * 0.05; normal = normalize(normal + (viewMatrix * vec4(-sl.x, 0.0, -sl.y, 0.0)).xyz); }`)
        .replace('#include <emissivemap_fragment>', `#include <emissivemap_fragment>
          { vec2 tile = abs(fract(vGW.xz / 0.3) - 0.5); float grout = smoothstep(0.44, 0.49, max(tile.x, tile.y));                    // the tiled floor seen through the water
            totalEmissiveRadiance = vec3(0.03, 0.42, 0.55) * (0.55 + 1.5 * gCaustic(vGW.xz)) * (1.0 - 0.25 * grout) * (0.85 + 0.3 * gN(vGW.xz * 0.2)); }`);
    };
    material.customProgramCacheKey = () => 'arch-pool';
  }
  /* ---- trees and planting: every palm and shrub moves in the breeze and loses the single flat green ---- */
  const FOLIAGE = { FROND: 0, TW_LEAF: 0, SHRUB: 1, TRUNK: 2, TW_PALM: 2, CROWNSHAFT: 3 };
  function foliage(material, kind, base) {
    material.onBeforeCompile = shader => {
      shader.uniforms.uArchTime = time; shader.uniforms.uLeaf = { value: new THREE.Vector2(base, kind) };
      shader.vertexShader = 'varying vec3 vGW; varying vec3 vLeafObj; uniform float uArchTime; uniform vec2 uLeaf;\n' + shader.vertexShader.replace('#include <project_vertex>', `#include <project_vertex>
        { vec4 lp = vec4(transformed, 1.0);
          #ifdef USE_INSTANCING
            lp = instanceMatrix * lp;
          #endif
          vec3 w = (modelMatrix * lp).xyz; vLeafObj = w; float up = max(w.y - uLeaf.x, 0.0), lean = ${kind === 1 ? '0.0' : 'smoothstep(1.5, 9.0, up) * 0.16'};
          float ph = w.x * 0.045 + w.z * 0.038, gust = 0.6 + 0.4 * sin(uArchTime * 0.23 + ph * 0.4);
          vec3 off = vec3(sin(uArchTime * 0.9 + ph), 0.0, cos(uArchTime * 0.7 + ph * 1.3)) * lean * gust;                             // the whole palm leans together
          ${kind === 0 ? 'off += vec3(sin(uArchTime * 2.3 + w.x * 1.7 + w.y * 0.9), sin(uArchTime * 3.1 + w.z * 2.1 + w.x), cos(uArchTime * 2.7 + w.z * 1.5)) * 0.035 * gust * smoothstep(3.5, 7.0, up);' : ''}
          ${kind === 1 ? 'off += vec3(sin(uArchTime * 2.6 + w.x * 4.0 + w.y * 3.0), 0.0, cos(uArchTime * 2.2 + w.z * 4.0)) * 0.012 * gust;' : ''}
          vGW = w + off; mvPosition = viewMatrix * vec4(vGW, 1.0); gl_Position = projectionMatrix * mvPosition; }`);
      shader.fragmentShader = `#define LEAF_KIND ${kind}
        varying vec3 vGW; varying vec3 vLeafObj; uniform vec2 uLeaf;
        float gH(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5453); }
        float gN(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(gH(i), gH(i + vec2(1.0, 0.0)), f.x), mix(gH(i + vec2(0.0, 1.0)), gH(i + vec2(1.0, 1.0)), f.x), f.y); }
        float gN3(vec3 p) { return (gN(p.xy + p.z * 1.7) + gN(p.yz * 1.1 + p.x * 2.3) + gN(p.zx * 0.9 + p.y * 1.3)) / 3.0; }\n` + shader.fragmentShader.replace('#include <color_fragment>', `#include <color_fragment>
        { vec3 p = vLeafObj; float tree = gN(floor(p.xz / 6.0) + 0.5), big = gN3(p * 0.7), fine = gN3(p * 9.0), near = 1.0 - smoothstep(10.0, 34.0, length(vViewPosition)); vec3 c = diffuseColor.rgb;
          #if LEAF_KIND == 0
            float rib = mix(0.5, gN3(p * 7.0), near);                                                                                        // light and shade between leaflets
            c = mix(c * 1.5, vec3(0.2, 0.3, 0.05), 0.5 * big) * (0.6 + 0.8 * tree) * (0.6 + 0.6 * rib); c = mix(c, vec3(0.3, 0.22, 0.06), smoothstep(0.72, 0.95, gN3(p * 1.3 + 9.0)) * 0.7);   // a few dry, browning fronds
          #elif LEAF_KIND == 1
            float leaf = mix(0.5, gN3(p * 22.0), near), depth = smoothstep(0.0, 0.9, p.y - uLeaf.x);
            c = mix(c * 0.7, vec3(0.1, 0.24, 0.05), big) * (0.45 + 1.1 * leaf) * (0.55 + 0.6 * depth); c = mix(c, vec3(0.5, 0.1, 0.25), step(0.93, gN3(p * 14.0 + 3.0)) * near * step(0.5, tree));   // some beds are in flower
          #elif LEAF_KIND == 2
            float ring = abs(fract(p.y * 4.2 + fine * 0.25) - 0.5) * 2.0;                                                                   // leaf-scar rings up the trunk
            c *= (0.55 + 0.5 * big) * (0.72 + 0.4 * smoothstep(0.1, 0.5, ring) * near + 0.14 * (1.0 - near)) * (0.8 + 0.4 * fine); c = mix(c, c * vec3(0.7, 0.9, 0.6), 0.35 * smoothstep(0.6, 0.9, gN3(p * 0.9 + 5.0)));   // lichen
          #else
            c *= (0.7 + 0.5 * big) * (0.85 + 0.3 * abs(fract(p.y * 9.0) - 0.5));
          #endif
          diffuseColor.rgb = c; }`)
        .replace('#include <roughnessmap_fragment>', `#include <roughnessmap_fragment>\n roughnessFactor = clamp(roughnessFactor ${kind === 0 ? '- 0.22' : kind === 2 ? '+ 0.15' : '+ 0.0'}, 0.1, 1.0);`);
    };
    material.customProgramCacheKey = () => 'arch-foliage-' + kind + '-' + base;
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
  function style(material, key, tile, far) { if (material && material.isMeshStandardMaterial && !upgraded.has(material) && STYLE_KEYS.includes(key)) { jobs.push([material, key, tile || null, far ? 'FAR_' : 'FAC_']); pump(); } return material; }
  const sets = {}, upgraded = new Set(), ours = new Set();
  // Every shop bay draws a different storefront from the sheet, chosen from the bay, the side of the block and the building.
  function shopVariety(material) {
    material.onBeforeCompile = shader => {
      shader.vertexShader = 'attribute float aBld; varying float vBld; varying vec3 vArchWorld;\n' + shader.vertexShader.replace('#include <project_vertex>', '#include <project_vertex>\n vBld = aBld; vArchWorld = (modelMatrix * vec4(transformed, 1.0)).xyz;');
      let f = shader.fragmentShader; for (const chunk of ['map_fragment', 'emissivemap_fragment', 'roughnessmap_fragment', 'metalnessmap_fragment', 'normal_fragment_maps']) f = f.replace('#include <' + chunk + '>', THREE.ShaderChunk[chunk].replace(/texture2D\(\s*(\w+)\s*,\s*vUv\s*\)/g, 'shopTex($1)'));
      shader.fragmentShader = `varying float vBld; varying vec3 vArchWorld; vec2 shopUv, shopDx, shopDy;
        vec4 shopTex(sampler2D s) {
          #if __VERSION__ >= 300
            return textureGrad(s, shopUv, shopDx, shopDy);
          #else
            return texture2D(s, shopUv);
          #endif
        }\n` + f.replace('void main() {', `void main() {
        #ifdef USE_UV
        { float sx = vUv.x * 3.0; vec3 fn = normalize(cross(dFdx(vArchWorld), dFdy(vArchWorld))); float side = abs(fn.x) > abs(fn.z) ? sign(fn.x) : sign(fn.z) * 2.0;
          float bld = floor(vBld * 997.0), bay = floor(sx), rnd = fract(sin(dot(vec2(bay * 7.13 + side * 3.7, bld + 0.5), vec2(41.3, 289.1))) * 43758.5453), bh = fract(sin(bld * 12.9898 + 4.1) * 43758.5453);
          float front = floor(bh * 4.0), sideIx = side == 1.0 ? 0.0 : side == 2.0 ? 1.0 : side == -1.0 ? 2.0 : 3.0;                       // one shop side per building, sometimes the opposite side too
          float open = (sideIx == front || (fract(bh * 7.3) < 0.35 && sideIx == mod(front + 2.0, 4.0))) ? 1.0 : 0.0;
          open *= step(mod(bay + floor(bh * 97.0), 8.0), 0.5);                                                                              // and one bay in eight along it
          float pick = open > 0.5 ? floor(rnd * 24.0) : 24.0 + floor(rnd * 6.0);
          shopUv = vec2((mod(pick, 6.0) + fract(sx)) / 6.0, (floor(pick / 6.0) + clamp(fract(vUv.y), 0.004, 0.996)) / 5.0); shopDx = dFdx(vUv) * vec2(0.5, 0.2); shopDy = dFdy(vUv) * vec2(0.5, 0.2); }
        #endif`);
    };
    material.customProgramCacheKey = () => 'arch-shops';
  }
  /* ---- real palms: the model's five flat blades per tree are replaced by a full crown of arching fronds. Each frond is
     a bent, V-folded card carrying a painted frond (midrib and some sixty leaflets) with its gaps cut out, so a crown
     of eighteen costs about 580 triangles and every palm in the city is one instanced draw call. ---- */
  let frondTex = null, crownGeo = null;
  function frondTexture() {
    if (frondTex) return frondTex; const R = rng(57);
    frondTex = textCanvas(256, 1024, (x, w, h) => {
      x.clearRect(0, 0, w, h); const cx = w / 2;
      for (let i = 0; i < 64; i++) for (const side of [-1, 1]) {
        const t = i / 63, y = h * (0.97 - t * 0.95), len = w * 0.47 * Math.pow(Math.sin(Math.PI * Math.pow(t, 0.7) * 0.94 + 0.08), 0.8) * (0.85 + R() * 0.3), up = h * (0.035 + 0.05 * t) * (0.7 + R() * 0.6), wd = 5.5 + R() * 3;
        const dry = R() < 0.07, g = 70 + R() * 70; x.fillStyle = dry ? `rgb(${110 + R() * 40 | 0},${88 + R() * 30 | 0},40)` : `rgb(${g * 0.32 | 0},${g | 0},${g * 0.28 | 0})`;
        x.beginPath(); x.moveTo(cx, y + wd); x.quadraticCurveTo(cx + side * len * 0.55, y - up * 0.35 + wd, cx + side * len, y - up); x.quadraticCurveTo(cx + side * len * 0.5, y - up * 0.55 - wd * 0.6, cx, y - wd * 0.4); x.closePath(); x.fill();
        x.strokeStyle = 'rgba(190,220,120,0.25)'; x.lineWidth = 1; x.beginPath(); x.moveTo(cx, y); x.quadraticCurveTo(cx + side * len * 0.55, y - up * 0.45, cx + side * len, y - up); x.stroke();
      }
      const g = x.createLinearGradient(0, h, 0, 0); g.addColorStop(0, '#6f7a32'); g.addColorStop(1, '#3f6a22'); x.strokeStyle = g; x.lineCap = 'round';
      for (let k = 0; k < 20; k++) { x.lineWidth = 9 - k * 0.38; x.beginPath(); x.moveTo(cx, h * (1 - k / 20)); x.lineTo(cx, h * (1 - (k + 1) / 20) - 1); x.stroke(); }
    });
    frondTex.anisotropy = 8; return frondTex;
  }
  function crownGeometry() {
    if (crownGeo) return crownGeo; const R = rng(123), pos = [], uv = [], idx = [], SEG = 8, N = 18, v = new THREE.Vector3();
    for (let f = 0; f < N; f++) {
      const ring = f < 7 ? 0 : f < 13 ? 1 : 2, az = f * 2.399 + R() * 0.4, e0 = [0.2, 0.75, 1.2][ring] + (R() - 0.5) * 0.25, L = 3.4 * [1, 0.95, 0.72][ring] * (0.88 + R() * 0.24), droop = [1.45, 1.0, 0.45][ring] * (0.85 + R() * 0.3), W = 0.62 * (0.9 + R() * 0.2), twist = (R() - 0.5) * 0.5;
      const ca = Math.cos(az), sa = Math.sin(az), base = pos.length / 3;
      for (let k = 0; k <= SEG; k++) {
        const t = k / SEG, out = L * t * Math.cos(e0 * (1 - t * 0.5)), y = L * (Math.sin(e0) * t - droop * 0.5 * t * t) + 0.1, wd = W * (0.35 + 0.65 * Math.sin(Math.PI * Math.min(1, t * 1.05 + 0.02))), fold = 0.42 + t * 0.35 + twist * t;   // leaflets hang lower toward the tip
        for (const [side, u] of [[-1, 0], [0, 0.5], [1, 1]]) { v.set(out * ca - side * wd * sa, y - Math.abs(side) * wd * Math.sin(fold), out * sa + side * wd * ca); pos.push(v.x, v.y, v.z); uv.push(u, t); }
        if (k < SEG) { const a = base + k * 3; idx.push(a, a + 3, a + 1, a + 1, a + 3, a + 4, a + 1, a + 4, a + 2, a + 2, a + 4, a + 5); }
      }
    }
    crownGeo = new THREE.BufferGeometry(); crownGeo.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); crownGeo.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2)); crownGeo.setIndex(idx); crownGeo.computeVertexNormals(); return crownGeo;
  }
  function islands(mesh) {                                                // world-space bounds of each separate part of a merged mesh
    const pos = mesh.geometry.attributes.position, n = pos.count, parent = new Int32Array(n).map((_, i) => i), seen = new Map(), v = new THREE.Vector3();
    const find = i => { while (parent[i] !== i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }, join = (a, b) => { a = find(a); b = find(b); if (a !== b) parent[b] = a; };
    for (let i = 0; i < n; i++) { const k = pos.getX(i) + ',' + pos.getY(i) + ',' + pos.getZ(i), j = seen.get(k); if (j == null) seen.set(k, i); else join(j, i); }
    const idx = mesh.geometry.index; for (let i = 0, c = idx ? idx.count : n; i + 2 < c; i += 3) { const a = idx ? idx.getX(i) : i, b = idx ? idx.getX(i + 1) : i + 1, d = idx ? idx.getX(i + 2) : i + 2; join(a, b); join(a, d); }
    const norm = pos.normalized ? 1 / (pos.array instanceof Int16Array ? 32767 : pos.array instanceof Uint16Array ? 65535 : pos.array instanceof Int8Array ? 127 : 255) : 1, out = new Map(); mesh.updateMatrixWorld(true);
    for (let i = 0; i < n; i++) { v.set(pos.getX(i) * norm, pos.getY(i) * norm, pos.getZ(i) * norm).applyMatrix4(mesh.matrixWorld); const r = find(i); let b = out.get(r); if (!b) out.set(r, b = { x0: 1e9, x1: -1e9, z0: 1e9, z1: -1e9, y0: 1e9, y1: -1e9 }); b.x0 = Math.min(b.x0, v.x); b.x1 = Math.max(b.x1, v.x); b.z0 = Math.min(b.z0, v.z); b.z1 = Math.max(b.z1, v.z); b.y0 = Math.min(b.y0, v.y); b.y1 = Math.max(b.y1, v.y); }
    return [...out.values()];
  }
  function replant(root) {
    const R = rng(808); let trunks = [], shafts = [], leaves = [], base = 0;
    root.traverse(o => { if (!o.isMesh) return; const n = (o.material.userData && o.material.userData.cyber) || ''; if (n === 'TRUNK' || n === 'TW_PALM') { trunks.push(o); if (n === 'TW_PALM' && typeof TOWER !== 'undefined' && TOWER) base = TOWER.deck; } else if (n === 'CROWNSHAFT') shafts.push(o); else if (n === 'FROND' || n === 'TW_LEAF') leaves.push(o); });
    if (!trunks.length || !leaves.length || root.userData.replanted) return; root.userData.replanted = true;
    const tops = []; for (const m of shafts.length ? shafts : trunks) for (const b of islands(m)) if (b.x1 - b.x0 < 2.5 && b.z1 - b.z0 < 2.5 && b.y1 - base > 1.5) tops.push([(b.x0 + b.x1) / 2, b.y1, (b.z0 + b.z1) / 2]);
    if (!tops.length) return; for (const m of leaves) m.visible = false;
    const mat = new THREE.MeshStandardMaterial({ map: frondTexture(), alphaTest: 0.35, side: THREE.DoubleSide, roughness: 0.62, metalness: 0, color: 0xffffff }); mat.userData.cyber = 'FROND_CARD'; if (CYBER.probeEnv) { mat.envMap = CYBER.probeEnv; mat.envMapIntensity = 0.3; }
    foliage(mat, 0, base); upgraded.add(mat);
    const mesh = new THREE.InstancedMesh(crownGeometry(), mat, tops.length), o = new THREE.Object3D(); mesh.name = 'Palm crowns'; mesh.frustumCulled = false; mesh.castShadow = false; mesh.receiveShadow = false;
    tops.forEach(([x, y, z], i) => { const k = Math.max(0.45, Math.min(1.08, (y - base) * 0.42 / 3.4)) * (0.9 + R() * 0.2); o.position.set(x, y - 0.25 * k, z); o.rotation.set((R() - 0.5) * 0.12, R() * 6.283, (R() - 0.5) * 0.12); o.scale.setScalar(k); o.updateMatrix(); mesh.setMatrixAt(i, o.matrix); });
    mesh.instanceMatrix.needsUpdate = true; root.add(mesh); mesh.updateMatrixWorld(true);
  }
  // Tag every vertex with the building it belongs to, so one shared facade material can still give each building its own look.
  function tagBuildings(geo) {
    if (geo.attributes.aBld || !geo.attributes.position) return; const pos = geo.attributes.position, n = pos.count, parent = new Int32Array(n).map((_, i) => i), seen = new Map();
    const find = i => { while (parent[i] !== i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }, join = (a, b) => { a = find(a); b = find(b); if (a !== b) parent[b] = a; };
    for (let i = 0; i < n; i++) { const k = pos.getX(i) + ',' + pos.getY(i) + ',' + pos.getZ(i), j = seen.get(k); if (j == null) seen.set(k, i); else join(j, i); }
    const idx = geo.index; for (let i = 0, c = idx ? idx.count : n; i + 2 < c; i += 3) { const a = idx ? idx.getX(i) : i, b = idx ? idx.getX(i + 1) : i + 1, d = idx ? idx.getX(i + 2) : i + 2; join(a, b); join(a, d); }
    const boxes = new Map(); for (let i = 0; i < n; i++) { const r = find(i), x = pos.getX(i), z = pos.getZ(i); let b = boxes.get(r); if (!b) boxes.set(r, b = [x, x, z, z, r]); if (x < b[0]) b[0] = x; if (x > b[1]) b[1] = x; if (z < b[2]) b[2] = z; if (z > b[3]) b[3] = z; }
    const list = [...boxes.values()].sort((a, b) => (b[1] - b[0]) * (b[3] - b[2]) - (a[1] - a[0]) * (a[3] - a[2]));                 // setback tiers and crowns join the footprint they stand on
    for (let i = 1; i < list.length; i++) { const cx = (list[i][0] + list[i][1]) / 2, cz = (list[i][2] + list[i][3]) / 2; for (let j = 0; j < i; j++) if (cx >= list[j][0] && cx <= list[j][1] && cz >= list[j][2] && cz <= list[j][3]) { list[i][4] = list[j][4]; break; } }
    const owner = new Map(list.map(b => [b[4], b])), seedOf = new Map(); for (const [r, b] of boxes) { const o = owner.get(b[4]) || b, v = Math.sin((o[0] + o[1]) * 0.0129898 + (o[2] + o[3]) * 0.0782331 + 1.7) * 43758.5453; seedOf.set(r, 0.02 + 0.97 * (v - Math.floor(v))); }
    const out = new Float32Array(n); for (let i = 0; i < n; i++) out[i] = seedOf.get(find(i)); geo.setAttribute('aBld', new THREE.BufferAttribute(out, 1));
  }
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
      if (key === 'shop') { m.emissiveIntensity = 1.0; shopVariety(m); } else { m.emissiveIntensity = name.startsWith('SKY_') ? 1.5 : name === 'FAR_' ? 0.5 : 1.1; litWindows(m, set.grid, set.lit); }
      if (CYBER.probeEnv) { m.envMap = CYBER.probeEnv; m.envMapIntensity = 0.55; }
      upgraded.add(m); m.needsUpdate = true; setTimeout(next, 0);
    };
    setTimeout(next, 0);
  }
  function upgrade(root) {
    const materials = new Map(); root.traverse(o => { if (o.isMesh && o.material.userData && o.material.userData.cyber === 'PUDDLE') o.visible = false; });   // clear, dry night
    root.traverse(o => { if (o.isMesh && /^(FAC_|SKY_|SHOP$)/.test((o.material.userData && o.material.userData.cyber) || '')) tagBuildings(o.geometry); });
    root.traverse(o => { if (o.isMesh) for (const m of [].concat(o.material)) if (m.userData && m.userData.cyber && !upgraded.has(m)) materials.set(m, m.userData.cyber); });
    for (const [m, name] of materials) {
      if (m.isMeshBasicMaterial && name.startsWith('NEON_')) { upgraded.add(m); m.color.multiplyScalar(name === 'NEON_ffe7c2' || name === 'NEON_dff6ff' || name === 'NEON_ffffff' ? 0.36 : 0.82); continue; }   // white soffit bands were brighter than any real fitting
      if (!m.isMeshStandardMaterial) continue;
      if (name === 'KERB') m.color.setRGB(0.3, 0.3, 0.29);                // cast concrete, not black
      if (GROUND[name] != null) { upgraded.add(m); ground(m, GROUND[name]); m.needsUpdate = true; }
      else if (name === 'POOL_WATER') { upgraded.add(m); pool(m); m.needsUpdate = true; }
      else if (FOLIAGE[name] != null) { upgraded.add(m); foliage(m, FOLIAGE[name], name.startsWith('TW_') && typeof TOWER !== 'undefined' && TOWER ? TOWER.deck : 0); m.needsUpdate = true; }
      else if (WEATHERED[name] != null) finish(m, WEATHERED[name]);
      else if (name === 'SHOP') jobs.push([m, 'shop', null, name]);
      else if (styleFor(name)) jobs.push([m, styleFor(name), TILE[name] || null, name]);
    }
    pump();
    try { replant(root); } catch (e) { console.warn('[palms]', e.message); }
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
  /* ---- city pass: the things a real street has and the light a real city gives off. Street furniture is instanced
     (one draw call per kind) and collides; lamp heads glow and throw wider pools; the sky carries the city's glow. ---- */
  let skyGlow = null, lampHalos = null, parked = [], parkedCount = 0, parkedTick = 0;
  function furnish() {
    const R = rng(311), parts = (...g) => mergeGeos(g), at = (g, x, y, z) => { g.translate(x, y, z); return g; }, std = (o = {}) => { const m = new THREE.MeshStandardMaterial(Object.assign({ roughness: 0.7, metalness: 0.2 }, o)); if (CYBER.probeEnv) { m.envMap = CYBER.probeEnv; m.envMapIntensity = 0.4; } return m; };
    const cyl = (r0, r1, h, n = 12) => new THREE.CylinderGeometry(r0, r1, h, n), box = (w, h, d) => new THREE.BoxGeometry(w, h, d);
    const kinds = {
      hydrant: [parts(at(cyl(0.1, 0.12, 0.5), 0, 0.25, 0), at(new THREE.SphereGeometry(0.105, 12, 8, 0, 6.3, 0, 1.6), 0, 0.5, 0), at(cyl(0.035, 0.035, 0.08, 6), 0, 0.63, 0), at(cyl(0.15, 0.15, 0.04), 0, 0.02, 0), at(cyl(0.05, 0.05, 0.34, 8).rotateZ(Math.PI / 2), 0, 0.36, 0), at(cyl(0.06, 0.06, 0.1, 8).rotateX(Math.PI / 2), 0, 0.3, 0.12)), std({ roughness: 0.55, metalness: 0.35 }), [0.14, 0.14, 0.7]],
      bin: [parts(at(cyl(0.27, 0.23, 0.82, 16), 0, 0.43, 0), at(cyl(0.3, 0.3, 0.05, 16), 0, 0.86, 0), at(cyl(0.2, 0.26, 0.12, 16), 0, 0.94, 0), at(cyl(0.25, 0.25, 0.03, 16), 0, 0.015, 0)), std({ roughness: 0.6, metalness: 0.5 }), [0.3, 0.3, 1.0]],
      bench: [parts(at(box(1.7, 0.05, 0.14), 0, 0.46, -0.14), at(box(1.7, 0.05, 0.14), 0, 0.46, 0.02), at(box(1.7, 0.05, 0.14), 0, 0.46, 0.18), at(box(1.7, 0.12, 0.04).rotateX(-0.2), 0, 0.7, -0.26), at(box(1.7, 0.12, 0.04).rotateX(-0.2), 0, 0.88, -0.3), at(box(0.06, 0.46, 0.5), -0.7, 0.23, 0), at(box(0.06, 0.46, 0.5), 0.7, 0.23, 0), at(box(0.05, 0.5, 0.05).rotateX(-0.2), -0.7, 0.7, -0.27), at(box(0.05, 0.5, 0.05).rotateX(-0.2), 0.7, 0.7, -0.27)), std({ roughness: 0.75, metalness: 0.1 }), [0.9, 0.32, 0.95]],
      bollard: [parts(at(cyl(0.075, 0.085, 0.9, 10), 0, 0.45, 0), at(new THREE.SphereGeometry(0.075, 10, 6, 0, 6.3, 0, 1.6), 0, 0.9, 0), at(cyl(0.11, 0.11, 0.03, 10), 0, 0.015, 0)), std({ roughness: 0.4, metalness: 0.8 }), [0.1, 0.1, 0.95]],
      kiosk: [parts(at(box(0.52, 1.15, 0.42), 0, 0.675, 0), at(box(0.58, 0.05, 0.48), 0, 1.27, 0), at(box(0.4, 0.1, 0.38), 0, 0.05, 0)), std({ roughness: 0.5, metalness: 0.45 }), [0.3, 0.25, 1.3]],
      bag: [parts(at(new THREE.SphereGeometry(0.3, 9, 7).scale(1, 0.72, 0.9), 0, 0.2, 0), at(new THREE.ConeGeometry(0.07, 0.14, 6), 0, 0.46, 0)), std({ roughness: 0.32, metalness: 0, color: 0x0b0b0d }), null],
      carton: [at(box(0.5, 0.36, 0.38), 0, 0.18, 0), std({ roughness: 0.95, metalness: 0 }), null]
    };
    const list = {}; for (const k in kinds) list[k] = [];
    const busy = (x, z, r) => { for (const q of solids) if (q.h > 0.3 && (q.y0 || 0) < 1 && x > q.x0 - r && x < q.x1 + r && z > q.z0 - r && z < q.z1 + r) return true; return false; };
    const put = (k, x, z, yaw, col, scale = 1) => {
      const dx = Math.cos(yaw), dz = -Math.sin(yaw);                       // along the kerb
      for (let i = 0; i < 5 && kinds[k][2] && busy(x, z, 0.75); i++) { x += dx * 1.4; z += dz * 1.4; }
      if (kinds[k][2] && busy(x, z, 0.5)) return; list[k].push([x, z, yaw, col, scale]);
      const c = kinds[k][2]; if (c) { const w = Math.abs(dx) > 0.5 ? c[0] : c[1], d = Math.abs(dx) > 0.5 ? c[1] : c[0]; solids.push({ x0: x - w, x1: x + w, z0: z - d, z1: z + d, h: c[2], furniture: k }); }
    };
    const HY = [0xb3261e, 0xc9a514, 0xb3261e], BIN = [0x1f3b2c, 0x24262a, 0x1c2f45], WOOD = [0x5a3a22, 0x4a3324, 0x6b4a2c], KIO = [0x1c3f8a, 0x8a1c2a, 0x202326, 0xb38a14];
    for (let i = -2; i <= 2; i++) for (let j = -2; j <= 2; j++) for (let s = 0; s < 4; s++) {
      const nx = [1, 0, -1, 0][s], nz = [0, 1, 0, -1][s], tx = -nz, tz = nx, cx = i * PITCH, cz = j * PITCH, e = BLOCK / 2 - 0.75, yaw = Math.atan2(nx, nz);   // furniture faces the street
      const P2 = (t, inset = 0) => [cx + nx * (e - inset) + tx * t, cz + nz * (e - inset) + tz * t];
      put('hydrant', ...P2(-10.5 + R() * 2), yaw, HY[R() * 3 | 0]);
      put('bin', ...P2(-5 + R() * 2), yaw, BIN[R() * 3 | 0]); if (R() < 0.6) put('bin', ...P2(9 + R() * 2), yaw, BIN[R() * 3 | 0]);
      if (R() < 0.7) put('bench', ...P2(1.5 + R() * 3, 0.5), yaw + Math.PI, WOOD[R() * 3 | 0]);
      if (R() < 0.55) put('kiosk', ...P2(5.5 + R() * 2, 0.2), yaw + Math.PI, KIO[R() * 4 | 0]);
      for (const t of [-14.6, -13.4, 13.4, 14.6]) put('bollard', ...P2(t), yaw, 0x8f959c);
      if (R() < 0.45) { const t = -5 + R() * 14, n = 2 + (R() * 3 | 0); for (let b = 0; b < n; b++) put('bag', ...P2(t + b * 0.5 + R() * 0.2, 0.4 + R() * 0.5), R() * 6.3, 0x0b0b0d, 0.75 + R() * 0.5); if (R() < 0.6) put('carton', ...P2(t - 0.7, 0.6), R() * 6.3, 0x8a6f4a, 0.8 + R() * 0.5); }
    }
    const o = new THREE.Object3D(), c = new THREE.Color();
    for (const k in kinds) { const L = list[k]; if (!L.length) continue; const mesh = new THREE.InstancedMesh(kinds[k][0], kinds[k][1], L.length); mesh.name = 'Street furniture ' + k; mesh.castShadow = false; mesh.receiveShadow = true;
      L.forEach(([x, z, yaw, col, sc], n) => { o.position.set(x, 0.12, z); o.rotation.set(0, yaw, 0); o.scale.setScalar(sc); o.updateMatrix(); mesh.setMatrixAt(n, o.matrix); mesh.setColorAt(n, c.setHex(col)); });
      mesh.instanceMatrix.needsUpdate = true; if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true; mesh.frustumCulled = false; dressing.add(mesh); }
    // Parked cars along the kerb: the game's own car bodies baked to one vertex-coloured mesh per model, instanced per
    // block so a whole street of them is a handful of draw calls. They are scenery with collision, not traffic.
    let carData = null; try { carData = (typeof CAR_DATA !== 'undefined' && CAR_DATA) || JSON.parse(document.getElementById('car-data').textContent); } catch (e) {}
    if (carData && carData.specs) {
      const LOOK = [[1, 1, 1, 0.3, 0.45, 1], [0.043, 0.063, 0.094, 0.06, 0.9, 0], [0.078, 0.078, 0.078, 0.92, 0, 0], [0.72, 0.74, 0.77, 0.25, 1, 0], [0.082, 0.086, 0.1, 0.5, 0.3, 0], [1, 1, 1, 0.3, 0.45, 1], [0.5, 0.42, 0.2, 0.5, 0, 0], [0.082, 0.086, 0.1, 0.5, 0.3, 0], [0.082, 0.086, 0.1, 0.5, 0.3, 0]];
      const bake = kind => { const spec = carData.specs[kind], pos = [], nor = [], col = [], car = [], v = new THREE.Vector3();
        const add = (g, ox, oy, oz, flip) => { const P0 = g.attributes.position, N0 = g.attributes.normal, I = g.index; for (const gr of g.groups) { const L = LOOK[gr.materialIndex] || LOOK[4]; for (let i = gr.start; i < gr.start + gr.count; i++) { const k = I.getX(i); v.fromBufferAttribute(P0, k); pos.push((flip ? -v.x : v.x) + ox, v.y + oy, (flip ? -v.z : v.z) + oz); v.fromBufferAttribute(N0, k); nor.push(flip ? -v.x : v.x, v.y, flip ? -v.z : v.z); col.push(L[0], L[1], L[2]); car.push(L[5], L[3], L[4]); } } };
        add(carGeo(spec.body), 0, 0, 0, false); const wheel = carGeo(spec.wheel); for (const sx of [-1, 1]) for (const sz of [-1, 1]) add(wheel, sx * spec.wheelX, spec.wheelR, sz * spec.wheelZ, sx < 0);
        const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(nor, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(col, 3)); g.setAttribute('aCar', new THREE.Float32BufferAttribute(car, 3));
        g.boundingSphere = new THREE.Sphere(new THREE.Vector3(0, 1, 0), BLOCK / 2 + 8); return { g, spec }; };
      const carMat = std({ vertexColors: true, roughness: 0.4, metalness: 0.5 }); carMat.envMapIntensity = 1.1;
      carMat.onBeforeCompile = shader => {
        shader.vertexShader = 'attribute vec3 aCar; attribute vec3 aTint; varying vec2 vCar;\n' + shader.vertexShader.replace('#include <color_vertex>', '#include <color_vertex>\n vColor.rgb = mix(vColor.rgb, aTint, aCar.x); vCar = aCar.yz;');
        shader.fragmentShader = 'varying vec2 vCar;\n' + shader.fragmentShader.replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\n roughnessFactor = min(1.0, vCar.x + 0.06);').replace('#include <metalnessmap_fragment>', '#include <metalnessmap_fragment>\n metalnessFactor = vCar.y * 0.7;');
      };
      carMat.customProgramCacheKey = () => 'arch-parked';
      const baked = { sedan: bake('sedan'), suv: bake('suv'), taxi: bake('taxi') }, PAINT = [0x2a2d36, 0xe8e8ea, 0xa01c22, 0x1f4a8a, 0x7a808a, 0x3f6a3a, 0xc8c2b6, 0x7a3a7a, 0x9aa0a8, 0x4a4e58, 0xd9d5cb, 0xb8862a, 0xe8e8ea, 0x9aa0a8];
      parked = []; let count = 0; const shade = [];
      for (let i = -2; i <= 2; i++) for (let j = -2; j <= 2; j++) { const lots = { sedan: [], suv: [], taxi: [] }, cx = i * PITCH, cz = j * PITCH;
        for (let sd = 0; sd < 4; sd++) { const nx = [1, 0, -1, 0][sd], nz = [0, 1, 0, -1][sd], fx = -nz, fz = nx, e = BLOCK / 2 + 1.2;
          for (const slot of [-9.6, -3.4, 2.8, 9]) { if (R() > 0.42) continue; const kind = R() < 0.6 ? 'sedan' : R() < 0.75 ? 'suv' : R() < 0.5 ? 'taxi' : 'sedan', sp = baked[kind].spec, t = slot + (R() - 0.5) * 0.8, off = e + (R() - 0.5) * 0.24;
            const lx = nx * off + fx * t, lz = nz * off + fz * t, wx = cx + lx, wz = cz + lz; if (busy(wx, wz, 1.2)) continue;
            const yaw = Math.atan2(fx, fz) + (R() - 0.5) * 0.05; lots[kind].push([lx, lz, yaw, kind === 'taxi' ? 0xf2c21a : PAINT[R() * PAINT.length | 0]]); shade.push([wx, wz, yaw, sp]);
            const hw = Math.abs(fx) > 0.5 ? sp.len / 2 : sp.half, hd = Math.abs(fx) > 0.5 ? sp.half : sp.len / 2; solids.push({ x0: wx - hw, x1: wx + hw, z0: wz - hd, z1: wz + hd, h: 1.35, furniture: 'car' }); count++; } }
        for (const kind in lots) { const L = lots[kind]; if (!L.length) continue; const geo = baked[kind].g.clone(); geo.boundingSphere = baked[kind].g.boundingSphere; const tint = new Float32Array(L.length * 3), mesh = new THREE.InstancedMesh(geo, carMat, L.length);
          L.forEach(([x, z, yaw, hex], n) => { o.position.set(x, 0.02, z); o.rotation.set(0, yaw, 0); o.scale.setScalar(1); o.updateMatrix(); mesh.setMatrixAt(n, o.matrix); c.setHex(hex); tint[n * 3] = c.r; tint[n * 3 + 1] = c.g; tint[n * 3 + 2] = c.b; });
          geo.setAttribute('aTint', new THREE.InstancedBufferAttribute(tint, 3)); mesh.position.set(cx, 0, cz); mesh.name = 'Parked cars'; mesh.castShadow = false; mesh.receiveShadow = true; mesh.instanceMatrix.needsUpdate = true; dressing.add(mesh); parked.push(mesh); } }
      if (shade.length) {                                                 // the dark under a car is what sits it on the road
        const st = textCanvas(64, 128, (x, w, h) => { x.clearRect(0, 0, w, h); const g = x.createRadialGradient(32, 64, 4, 32, 64, 62); g.addColorStop(0, 'rgba(0,0,0,0.92)'); g.addColorStop(0.62, 'rgba(0,0,0,0.8)'); g.addColorStop(1, 'rgba(0,0,0,0)'); x.fillStyle = g; x.save(); x.translate(32, 64); x.scale(0.52, 1); x.translate(-32, -64); x.fillRect(-40, 0, 144, 128); x.restore(); });
        const pg = new THREE.PlaneGeometry(1, 1); pg.rotateX(-Math.PI / 2); const sm = new THREE.InstancedMesh(pg, new THREE.MeshBasicMaterial({ map: st, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -2 }), shade.length);
        shade.forEach(([x, z, yaw, sp], n) => { o.position.set(x, 0.215, z); o.rotation.set(0, yaw, 0); o.scale.set(sp.half * 2 + 0.9, 1, sp.len + 1.0); o.updateMatrix(); sm.setMatrixAt(n, o.matrix); }); sm.instanceMatrix.needsUpdate = true; sm.frustumCulled = false; sm.renderOrder = 3; sm.name = 'Parked car shadows'; dressing.add(sm);
      }
      parkedCount = count;
    }
    // The city does not stop at the last block: a far skyline of lit towers rings the map, beyond where you can walk.
    for (const [styleKey, seed] of [['office', 5], ['condo', 9], ['aqua', 13]]) {
      const Q = rng(seed), pos = [], uv = [], idx = [];
      for (let n = 0; n < 24; n++) { const a = (n + Q()) / 24 * 6.2832 + seed, r = 300 + Q() * 230, w = 22 + Q() * 30, d = 22 + Q() * 30, hgt = (45 + Q() * 120) * (Q() < 0.22 ? 1.7 : 1), x = Math.cos(a) * r, z = Math.sin(a) * r, yaw = Q() * 1.57, ca = Math.cos(yaw), sa = Math.sin(yaw);
        const corners = [[-w / 2, -d / 2], [w / 2, -d / 2], [w / 2, d / 2], [-w / 2, d / 2]].map(([lx, lz]) => [x + lx * ca - lz * sa, z + lx * sa + lz * ca]); let run = 0;
        for (let k = 0; k < 4; k++) { const A = corners[k], B = corners[(k + 1) % 4], len = k % 2 ? d : w, b = pos.length / 3; pos.push(A[0], 0, A[1], B[0], 0, B[1], B[0], hgt, B[1], A[0], hgt, A[1]); uv.push(run / 12, 0, (run + len) / 12, 0, (run + len) / 12, hgt / 12, run / 12, hgt / 12); idx.push(b, b + 2, b + 1, b, b + 3, b + 2); run += len; }
        const b = pos.length / 3; pos.push(corners[0][0], hgt, corners[0][1], corners[1][0], hgt, corners[1][1], corners[2][0], hgt, corners[2][1], corners[3][0], hgt, corners[3][1]); uv.push(0, 0, 0, 0, 0, 0, 0, 0); idx.push(b, b + 2, b + 1, b, b + 3, b + 2); }
      const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(idx); g.computeVertexNormals(); tagBuildings(g);
      const m = new THREE.MeshStandardMaterial({ color: 0xffffff, side: THREE.DoubleSide }); m.fog = false; m.userData.cyber = 'SKY_far_' + styleKey; const mesh = new THREE.Mesh(g, m); mesh.name = 'Far skyline'; mesh.frustumCulled = false; mesh.castShadow = mesh.receiveShadow = false; dressing.add(mesh); style(m, styleKey, null, true);
    }
    // lamp heads glow, and each throws a wider, warmer pool
    const lamps = STREET_DATA.lamps, pos = new Float32Array(lamps.length * 3); lamps.forEach((l, n) => { pos[n * 3] = l[0]; pos[n * 3 + 1] = l[1] - 0.25; pos[n * 3 + 2] = l[2]; });
    const hg = new THREE.BufferGeometry(); hg.setAttribute('position', new THREE.BufferAttribute(pos, 3));
    const halo = textCanvas(64, 64, (x, w) => { const g = x.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, 'rgba(255,236,200,1)'); g.addColorStop(0.18, 'rgba(255,190,110,0.55)'); g.addColorStop(0.5, 'rgba(255,150,60,0.12)'); g.addColorStop(1, 'rgba(255,140,50,0)'); x.fillStyle = g; x.fillRect(0, 0, w, w); });
    lampHalos = new THREE.Points(hg, new THREE.PointsMaterial({ map: halo, size: 2.6, sizeAttenuation: true, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, color: 0xffc890, fog: true })); lampHalos.frustumCulled = false; dressing.add(lampHalos);
    if (typeof lampPools !== 'undefined' && lampPools.mesh) { lamps.forEach(([x, y, z], n) => { o.position.set(x, 0.2, z); o.rotation.set(0, 0, 0); o.scale.setScalar(15); o.updateMatrix(); lampPools.mesh.setMatrixAt(n, o.matrix); }); lampPools.mesh.instanceMatrix.needsUpdate = true; lampPools.mesh.material.color.setRGB(2.1, 1.35, 0.7); }   // sodium light, bright enough to read on the road
    // the glow a city this size puts into the sky, strongest at the horizon
    skyGlow = new THREE.Mesh(new THREE.CylinderGeometry(520, 520, 420, 48, 1, true), new THREE.ShaderMaterial({ side: THREE.BackSide, transparent: true, depthWrite: false, depthTest: true, fog: false, blending: THREE.AdditiveBlending,
      vertexShader: 'varying vec2 vU; void main() { vU = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }',
      fragmentShader: 'varying vec2 vU; void main() { float h = vU.y, a = vU.x * 6.2832; float lobes = 0.75 + 0.25 * sin(a * 3.0 + 1.0) * sin(a * 5.0); vec3 low = mix(vec3(0.34, 0.15, 0.2), vec3(0.2, 0.16, 0.3), 0.5 + 0.5 * sin(a * 2.0)); vec3 c = mix(low, vec3(0.03, 0.05, 0.1), smoothstep(0.42, 0.7, h)) * (1.0 - smoothstep(0.45, 0.95, h)) * smoothstep(0.3, 0.5, h) * lobes; gl_FragColor = vec4(c * 0.55, 1.0); }' }));
    skyGlow.renderOrder = -5; skyGlow.frustumCulled = false; scene.add(skyGlow);
  }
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
    try { furnish(); } catch (e) { console.warn('[city furniture]', e.message); }
  }
  function update(t) {
    time.value = t % 3600;
    if (parked.length && (parkedTick++ % 20) === 0) for (const m of parked) m.visible = Math.hypot(m.position.x - camera.position.x, m.position.z - camera.position.z) < 190;   // far blocks drop their cars
    if (skyGlow) { skyGlow.position.set(camera.position.x, 0, camera.position.z); skyGlow.visible = !(typeof P !== 'undefined' && P.inside); }
    if (dressing) { dressing.visible = !!(CYBER.city && CYBER.city.visible); if (beaconMaterial) { const p = Math.pow(Math.max(0, Math.sin(t * 2.1)), 6); beaconMaterial.color.setRGB(0.25 + 2.4 * p, 0.03 + 0.2 * p, 0.02 + 0.12 * p); } }
  }
  return { upgrade, finish, style, ground, warZone, WAR, get parkedCars() { return parkedCount; }, dress, update, time, FACADES, WEATHERED, TILE };
})();
