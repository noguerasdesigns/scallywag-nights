// Detailed first-person models for the M4 carbine and the service pistol, built from bevelled side profiles
// instead of boxes. Source of the block inlined in index.html between GUN MODELS BEGIN and GUN MODELS END.
// Axes match the other viewmodels: bore along -Z, origin on the bore line above the grip. No maker's marks.
(function detailGuns() {
  const std = (color, metalness, roughness) => new THREE.MeshStandardMaterial({ color, metalness, roughness });
  const anodized = std(0x1c1d21, 0.75, 0.42), polymer = std(0x121315, 0.08, 0.68), phosphate = std(0x24262a, 0.6, 0.55), steel = std(0x3a3d42, 0.9, 0.32), worn = std(0x777b82, 0.95, 0.28), recess = std(0x060607, 0.3, 0.85);
  const dot = new THREE.MeshBasicMaterial({ color: 0xe8ece6 });
  // Every part is collected by material and merged, so each gun draws in a handful of calls.
  function kit() {
    const bins = new Map();
    const add = (geo, mat) => {
      const flat = geo.index ? geo.toNonIndexed() : geo; let bin = bins.get(mat); if (!bin) bins.set(mat, bin = { position: [], normal: [] });
      for (const name of ['position', 'normal']) { const a = flat.attributes[name].array, out = bin[name]; for (let i = 0; i < a.length; i++) out.push(a[i]); }
      if (flat !== geo) flat.dispose(); geo.dispose();
    };
    // f = distance forward of the origin, y = height above the bore
    const profile = (points, width, mat, bevel = 0.0025, x = 0, hole) => {
      const shape = new THREE.Shape(points.map(p => new THREE.Vector2(p[0], p[1]))); if (hole) shape.holes.push(new THREE.Path(hole.map(p => new THREE.Vector2(p[0], p[1]))));
      const depth = Math.max(0.0005, width - bevel * 2), geo = new THREE.ExtrudeGeometry(shape, { depth, bevelEnabled: bevel > 0, bevelThickness: bevel, bevelSize: bevel, bevelSegments: 2, curveSegments: 6 });
      geo.translate(0, 0, -depth / 2); geo.rotateY(Math.PI / 2); geo.translate(x, 0, 0); add(geo, mat);
    };
    const box = (mat, x, y, f, w, h, len) => { const geo = new THREE.BoxGeometry(w, h, len); geo.translate(x, y, -f); add(geo, mat); };
    const tube = (mat, y, f0, f1, r, sides = 18, x = 0, r1, spin = 0) => { const geo = new THREE.CylinderGeometry(r1 === undefined ? r : r1, r, f1 - f0, sides); geo.rotateY(spin); geo.rotateX(Math.PI / 2); geo.translate(x, y, -(f0 + f1) / 2); add(geo, mat); };
    const build = group => { for (const [mat, bin] of bins) { const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.Float32BufferAttribute(bin.position, 3)); geo.setAttribute('normal', new THREE.Float32BufferAttribute(bin.normal, 3)); const mesh = new THREE.Mesh(geo, mat); mesh.castShadow = false; mesh.frustumCulled = false; mesh.userData.gunDetail = true; group.add(mesh); } };
    return { profile, box, tube, build };
  }
  const ring = (points, inset) => { let cx = 0, cy = 0; for (const p of points) { cx += p[0] / points.length; cy += p[1] / points.length; } return points.map(p => { const dx = cx - p[0], dy = cy - p[1], d = Math.hypot(dx, dy) || 1; return [p[0] + dx / d * inset, p[1] + dy / d * inset]; }); };
  const rail = (f0, f1, y) => { const points = [[f0, y]]; for (let f = f0; f < f1 - 0.0099; f += 0.01) points.push([f + 0.002, y + 0.0065], [f + 0.0075, y + 0.0065], [f + 0.0085, y + 0.002], [f + 0.01, y + 0.002]); points.push([f1, y]); return points; };

  { // M4 carbine: flat-top receiver, free-float handguard, curved magazine, collapsible stock. The holographic sight is kept.
    const g = VM.guns.m4, first = g.children.findIndex(c => c.isMesh && c.geometry.parameters && Math.abs(c.position.y - 0.03) < 1e-6 && Math.abs(c.geometry.parameters.depth - 0.085) < 1e-6);
    if (first > 0) {
      for (const old of g.children.slice(0, first)) if (old.isMesh) { g.remove(old); old.geometry.dispose(); }
      const K = kit();
      K.profile([[-0.105, -0.036], [-0.105, 0.012], [-0.085, 0.02], [0.145, 0.02], [0.145, -0.03], [0.03, -0.036]], 0.036, anodized);                    // upper receiver
      K.profile(rail(-0.09, 0.39, 0.0185), 0.021, anodized, 0);                                                                                           // full-length top rail
      K.box(phosphate, 0, 0.008, -0.113, 0.05, 0.011, 0.018); K.box(phosphate, 0.014, 0.008, -0.108, 0.02, 0.008, 0.01);                                   // charging handle and latch
      K.box(recess, 0.0186, -0.008, 0.035, 0.002, 0.019, 0.062); K.box(worn, 0.0175, -0.008, 0.03, 0.002, 0.012, 0.04);                                    // ejection port and bolt carrier
      K.tube(phosphate, -0.004, 0.0, 0.016, 0.0065, 10, 0.022);                                                                                            // forward assist
      K.profile([[-0.105, -0.034], [0.112, -0.034], [0.114, -0.09], [0.05, -0.084], [0.04, -0.062], [-0.06, -0.06], [-0.105, -0.052]], 0.032, anodized);    // lower receiver and magazine well
      K.box(phosphate, -0.0172, -0.045, -0.03, 0.003, 0.006, 0.022); K.tube(worn, -0.05, -0.084, -0.078, 0.004, 8, -0.0165); K.tube(worn, -0.046, 0.098, 0.104, 0.004, 8, -0.0165);   // selector, takedown and pivot pins
      const guard = [[-0.058, -0.058], [0.042, -0.058], [0.042, -0.1], [-0.05, -0.102]];
      K.profile(guard, 0.012, anodized, 0, 0, ring(guard, 0.006));                                                                                         // trigger guard
      K.profile([[-0.012, -0.06], [-0.003, -0.06], [-0.007, -0.088], [-0.016, -0.09]], 0.006, steel, 0);                                                   // trigger
      K.profile([[-0.052, -0.058], [-0.098, -0.058], [-0.118, -0.09], [-0.15, -0.165], [-0.104, -0.172], [-0.078, -0.1], [-0.058, -0.076]], 0.03, polymer, 0.004);   // pistol grip
      K.profile([[0.056, -0.082], [0.108, -0.086], [0.122, -0.15], [0.148, -0.218], [0.097, -0.232], [0.075, -0.16]], 0.024, phosphate, 0.002);            // 30-round magazine
      for (const y of [-0.12, -0.15, -0.18]) K.box(recess, 0.0124, y, 0.1 + (-0.086 - y) * 0.28, 0.0012, 0.004, 0.04);                                      // magazine ribs
      K.tube(phosphate, -0.003, 0.145, 0.164, 0.03, 20);                                                                                                   // barrel nut
      K.tube(anodized, -0.003, 0.164, 0.39, 0.0275, 8, 0, undefined, Math.PI / 8);                                                                          // free-float handguard
      for (const f of [0.2, 0.25, 0.3, 0.35]) for (const x of [-0.0258, 0.0258]) K.box(recess, x, -0.003, f, 0.003, 0.009, 0.032);                          // lightening slots
      for (const f of [0.215, 0.275, 0.335]) for (const x of [-0.019, 0.019]) K.box(recess, x, -0.022, f, 0.008, 0.008, 0.03);
      K.profile(rail(0.27, 0.385, 0).map(p => [p[0], -0.0295 - p[1]]).reverse(), 0.02, anodized, 0);                                                        // lower rail section
      K.tube(steel, 0, 0.39, 0.5, 0.0085, 16); K.tube(phosphate, 0, 0.5, 0.548, 0.0118, 14); for (const f of [0.512, 0.524, 0.536]) K.box(recess, 0, 0.0108, f, 0.006, 0.004, 0.006);   // barrel and flash hider
      K.box(phosphate, 0, 0.031, 0.365, 0.016, 0.012, 0.034); K.box(phosphate, 0, 0.031, -0.075, 0.016, 0.012, 0.03);                                       // folded back-up sights
      K.tube(phosphate, -0.014, -0.275, -0.105, 0.0165, 16);                                                                                                // buffer tube
      K.profile([[-0.15, 0.006], [-0.29, 0.01], [-0.305, -0.005], [-0.31, -0.095], [-0.286, -0.1], [-0.25, -0.05], [-0.15, -0.042]], 0.042, polymer, 0.004);   // stock
      K.box(recess, 0, -0.045, -0.312, 0.036, 0.1, 0.006);                                                                                                  // butt pad
      K.build(g);
    }
  }
  { // Service pistol: polymer frame, squared slide, three-dot sights
    const g = VM.guns.pistol;
    for (const old of g.children.slice()) if (old.isMesh) { g.remove(old); old.geometry.dispose(); }
    const K = kit();
    K.profile([[-0.035, -0.012], [-0.035, 0.016], [-0.028, 0.02], [0.15, 0.02], [0.155, 0.012], [0.155, -0.012]], 0.027, phosphate);                        // slide
    for (let i = 0; i < 6; i++) for (const x of [-0.0138, 0.0138]) K.box(recess, x, 0.003, -0.027 + i * 0.0055, 0.0014, 0.026, 0.0028);                     // rear serrations
    K.box(recess, 0.0085, 0.0145, 0.06, 0.012, 0.013, 0.036); K.box(worn, 0.007, 0.0135, 0.06, 0.012, 0.011, 0.032);                                        // ejection port and barrel hood
    K.tube(worn, 0.003, 0.148, 0.1575, 0.0068, 16); K.tube(recess, 0.003, 0.1565, 0.1585, 0.0044, 12);                                                      // muzzle and bore
    K.tube(recess, -0.007, 0.15, 0.156, 0.0032, 10);                                                                                                        // guide rod
    K.profile([[-0.04, -0.012], [0.152, -0.012], [0.152, -0.032], [0.05, -0.036], [0.02, -0.036], [-0.004, -0.034], [-0.036, -0.034]], 0.026, polymer);     // frame and dust cover
    for (const f of [0.09, 0.105, 0.12]) K.box(recess, 0, -0.0345, f, 0.02, 0.004, 0.005);                                                                  // accessory rail
    const guard = [[-0.006, -0.034], [0.056, -0.034], [0.06, -0.062], [0.052, -0.072], [0.0, -0.072]];
    K.profile(guard, 0.012, polymer, 0, 0, ring(guard, 0.0055));                                                                                            // trigger guard
    K.profile([[0.016, -0.036], [0.024, -0.036], [0.02, -0.058], [0.011, -0.06]], 0.006, steel, 0);                                                         // trigger
    K.profile([[0.004, -0.034], [-0.04, -0.03], [-0.05, -0.05], [-0.062, -0.135], [-0.012, -0.14], [0.002, -0.075]], 0.028, polymer, 0.004);                // grip
    for (let i = 0; i < 5; i++) for (const x of [-0.0146, 0.0146]) K.box(recess, x, -0.07 - i * 0.012, -0.03 - i * 0.002, 0.001, 0.005, 0.028);              // grip texture
    K.box(polymer, 0, -0.143, -0.037, 0.03, 0.008, 0.056);                                                                                                  // magazine base plate
    K.box(phosphate, -0.0135, -0.02, 0.04, 0.002, 0.004, 0.022); K.box(phosphate, -0.0138, -0.003, 0.012, 0.0016, 0.006, 0.012);                             // slide stop and release
    for (const x of [-0.0062, 0.0062]) { K.box(recess, x, 0.0235, -0.027, 0.005, 0.007, 0.008); K.box(dot, x, 0.0242, -0.0312, 0.0022, 0.0022, 0.0004); }     // rear sight
    K.box(recess, 0, 0.0235, 0.142, 0.004, 0.007, 0.007); K.box(dot, 0, 0.0245, 0.1383, 0.0022, 0.0022, 0.0004);                                             // front sight
    K.build(g);
  }
})();
