"""Gritty, Gotham-style night instead of the cyberpunk glow (idempotent): smoggy sodium-orange sky and haze, cold desaturated
grade with heavier grain/vignette and no scanlines, much less bloom, muted neon, sodium street lamps, no flying cars."""
import sys
FILES = sys.argv[1:] or ['/tmp/claude-0/-home-claude/04272f58-15cf-5460-add8-3eb4f2ef9b5f/scratchpad/street.frag.html', '/home/claude/scallywag-nights/index.html']
NIGHT_SKY = "['#050608', '#121418', '#4a3622', '#0a0a0b']"
R = [
    ("const NIGHT = { hemi: [0x5a4aa0, 0x0c0814, 0.62], moon: [0x9fbfff, 0.5], rim: [0xff2bd6, 0.38] };",
     "const NIGHT = { hemi: [0x5a5e68, 0x0e0e10, 0.78], moon: [0x8f9cb8, 0.4], rim: [0xff9a48, 0.22] };"),
    ("scene.fog = new THREE.FogExp2(0x150a24, 0.0046);", "scene.fog = new THREE.FogExp2(0x1d1a16, 0.0058);"),
    ("  { h: 0, sky: ['#030208', '#0d0620', '#5a1648', '#0a0510'], fog: 0x150a24, hemi: 0.62, sun: 0.5, sunc: 0x9fbfff, bloom: 0.85 },",
     "  { h: 0, sky: " + NIGHT_SKY + ", fog: 0x1d1a16, hemi: 0.78, sun: 0.45, sunc: 0x8f9cb8, bloom: 0.42 },"),
    ("  { h: 5.5, sky: ['#0a0c22', '#2a2450', '#c45a5a', '#180c18'], fog: 0x3a2a4a, hemi: 0.75, sun: 0.7, sunc: 0xffa070, bloom: 0.7 },",
     "  { h: 5.5, sky: ['#0c0e14', '#2a2a30', '#8a5a3a', '#141214'], fog: 0x3a342e, hemi: 0.75, sun: 0.7, sunc: 0xffa070, bloom: 0.4 },"),
    ("  { h: 8, sky: ['#3d6fb0', '#79a6d6', '#d8e4ee', '#5a6878'], fog: 0x8aa0b8, hemi: 2.1, sun: 2.3, sunc: 0xfff2dd, bloom: 0.35 },",
     "  { h: 8, sky: ['#5a6670', '#8a949c', '#c8c6be', '#5a5e62'], fog: 0x8a8c8a, hemi: 1.8, sun: 1.9, sunc: 0xfff0dc, bloom: 0.25 },"),
    ("  { h: 16.5, sky: ['#3a68aa', '#7aa2cf', '#e2dccf', '#5a6070'], fog: 0x93a2b4, hemi: 2.0, sun: 2.2, sunc: 0xfff0d8, bloom: 0.38 },",
     "  { h: 16.5, sky: ['#566270', '#86909a', '#cfc8b8', '#5a5c60'], fog: 0x8e8c86, hemi: 1.8, sun: 1.9, sunc: 0xffeed4, bloom: 0.25 },"),
    ("  { h: 19, sky: ['#1a1440', '#5a2a60', '#ff7a3a', '#2a1020'], fog: 0x4a2a40, hemi: 0.85, sun: 0.9, sunc: 0xff8a50, bloom: 0.65 },",
     "  { h: 19, sky: ['#14141a', '#3a302c', '#b86a32', '#1a1412'], fog: 0x3e3226, hemi: 0.8, sun: 0.8, sunc: 0xff8a50, bloom: 0.4 },"),
    ("  { h: 21, sky: ['#030208', '#0d0620', '#5a1648', '#0a0510'], fog: 0x150a24, hemi: 0.62, sun: 0.5, sunc: 0x9fbfff, bloom: 0.85 },",
     "  { h: 21, sky: " + NIGHT_SKY + ", fog: 0x1d1a16, hemi: 0.78, sun: 0.45, sunc: 0x8f9cb8, bloom: 0.42 },"),
    ("  { h: 24, sky: ['#030208', '#0d0620', '#5a1648', '#0a0510'], fog: 0x150a24, hemi: 0.62, sun: 0.5, sunc: 0x9fbfff, bloom: 0.85 }];",
     "  { h: 24, sky: " + NIGHT_SKY + ", fog: 0x1d1a16, hemi: 0.78, sun: 0.45, sunc: 0x8f9cb8, bloom: 0.42 }];"),
    ("  let fogCol = lerpHex(A.fog, B.fog, t), dens = 0.0046,", "  let fogCol = lerpHex(A.fog, B.fog, t), dens = 0.0058,"),
    ("  gr.addColorStop(0, '#030208'); gr.addColorStop(0.42, '#0d0620'); gr.addColorStop(0.62, '#2a0c3c'); gr.addColorStop(0.72, '#5a1648'); gr.addColorStop(0.8, '#1a0a26'); gr.addColorStop(1, '#0a0510');",
     "  gr.addColorStop(0, '#050608'); gr.addColorStop(0.42, '#101216'); gr.addColorStop(0.62, '#2a241e'); gr.addColorStop(0.72, '#4a3622'); gr.addColorStop(0.8, '#1a1612'); gr.addColorStop(1, '#0a0a0b');"),
    # grade: colder, desaturated, contrasty, grainier, no CRT scanlines
    ("        c = mix(c, c * vec3(0.8, 0.98, 1.14), smoothstep(0.4, 0.0, l) * 0.5 * (1.0 - uInside));   // teal shadows",
     "        c = mix(c, c * vec3(0.86, 0.95, 1.06), smoothstep(0.4, 0.0, l) * 0.5 * (1.0 - uInside));   // cold shadows"),
    ("        c = mix(c, c * vec3(1.1, 1.0, 0.8), smoothstep(0.5, 1.0, l) * 0.3);                  // warm highlights",
     "        c = mix(c, c * vec3(1.14, 0.98, 0.78), smoothstep(0.45, 1.0, l) * 0.35);              // sodium highlights"),
    ("        c = mix(vec3(l), c, 1.12);                                                          // a touch more saturation",
     "        c = mix(vec3(l), c, 0.68); c = (c - 0.5) * 1.12 + 0.48;                              // grimy: desaturated, contrasty"),
    ("        c *= 1.0 - r2 * 1.05;", "        c *= 1.0 - r2 * 1.35;"),
    ("        c += (hash(vUv * uRes + fract(uTime) * 91.0) - 0.5) * 0.03;", "        c += (hash(vUv * uRes + fract(uTime) * 91.0) - 0.5) * 0.055;"),
    ("        c *= 0.975 + 0.025 * sin(vUv.y * uRes.y * 1.6);", ""),
    ("  FX.bloom.strength = P.inside ? 0.45 : (FX.bloomBase ?? 0.85);", "  FX.bloom.strength = P.inside ? 0.3 : (FX.bloomBase ?? 0.42);"),
    # muted neon and holo screens
    ("      if (n.startsWith('NEON_')) r = new THREE.MeshBasicMaterial({ color: m.color.clone().convertLinearToSRGB().multiplyScalar(n === 'NEON_ff3355' ? 2.3 : n === 'NEON_dff6ff' ? 1.6 : 2.0) });",
     "      if (n.startsWith('NEON_')) { const c0 = m.color.clone().convertLinearToSRGB(); c0.lerp(new THREE.Color(0xffd6a0), n === 'NEON_ff3355' ? 0.15 : 0.55); r = new THREE.MeshBasicMaterial({ color: c0.multiplyScalar(n === 'NEON_ff3355' ? 1.5 : n === 'NEON_ffe7c2' ? 1.1 : 0.9) }); }"),
    ("      else if (n === 'HOLO') { r = new THREE.MeshBasicMaterial({ vertexColors: true }); r.color.setScalar(2.4); }",
     "      else if (n === 'HOLO') { r = new THREE.MeshBasicMaterial({ vertexColors: true }); r.color.setScalar(1.1); }"),
    # sodium-vapour street lamps
    ("color: 0x7fb0e0 }), Math.max(1, L.length));", "color: 0xffa548 }), Math.max(1, L.length));"),
    ("new THREE.PointLight(i % 3 === 2 ? 0xff5ad8 : 0xbfe6ff, 0, 13, 1.8)", "new THREE.PointLight(i % 3 === 2 ? 0xffb46a : 0xff9a3c, 0, 13, 1.8)"),
    # no flying cars
    ("  const parts = ['street', 'city', 'av'];", "  const parts = ['street', 'city'];"),
]
for f in FILES:
    s = open(f).read(); n = 0
    for a, b in R:
        if b and b in s: continue
        if a not in s: print('MISSING', f[-20:], a[:80]); continue
        s = s.replace(a, b, 1); n += 1
    open(f, 'w').write(s); print('gotham', f[-30:], n)
