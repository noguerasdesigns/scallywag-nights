"""Install the arsenal (first-person M4 with holo sight, other automatic weapons, pickups, louder shots). Idempotent."""
import re, sys
FILES = sys.argv[1:] or ['/tmp/claude-0/-home-claude/04272f58-15cf-5460-add8-3eb4f2ef9b5f/scratchpad/street.frag.html', '/home/claude/scallywag-nights/index.html']
JS = open('/home/claude/creator/weapons.js').read()
GUNSND = ("    shot() { if (playSample('shot', 0.7)) return; noise(0.18, 0.55, 3200, 0.7); tone(160, 40, 0.16, 'square', 0.35); noise(0.35, 0.12, 700, 0.5, 'lowpass', 0.03); },",
          "    shot() { if (playSample('shot', 0.9)) return; noise(0.18, 0.75, 3200, 0.7); tone(160, 40, 0.16, 'square', 0.45); noise(0.35, 0.18, 700, 0.5, 'lowpass', 0.03); },\n"
          "    gun(k) { const v = { pistol: 0.9, uzi: 0.8, m4: 1.1, ak: 1.2, saw: 1.15, aa12: 1.3 }[k] || 1; if (playSample('shot', 1.0 * v)) return;\n"
          "      noise(0.05, 1.3 * v, 4500, 0.6, 'highpass'); noise(0.2, 1.1 * v, 1500, 0.7); tone(115, 36, 0.24, 'sine', 1.0 * v); tone(260, 70, 0.07, 'square', 0.35 * v);\n"
          "      noise(0.75, 0.32 * v, 480, 0.5, 'lowpass', 0.03); noise(0.45, 0.14 * v, 2600, 0.4, 'bandpass', 0.11); },")
R = [
    GUNSND,
    ("      noise(0.75, 0.32 * v, 480, 0.5, 'lowpass', 0.03); noise(0.45, 0.14 * v, 2600, 0.4, 'bandpass', 0.11); },\n    empty() {",
     "      noise(0.75, 0.32 * v, 480, 0.5, 'lowpass', 0.03); noise(0.45, 0.14 * v, 2600, 0.4, 'bandpass', 0.11); },\n    knife() { noise(0.12, 0.35, 5200, 1.2, 'bandpass'); noise(0.08, 0.2, 2400, 0.8, 'highpass', 0.04); },\n    empty() {"),
    ("  const a = !P.armed ? 'Gun holstered. Press Q to draw.' : P.reloadT > 0 ? 'Reloading...' : 'Ammo ' + P.mag + ' / ' + P.reserve + (P.mag === 0 && P.reserve === 0 ? ' (out)' : '');",
     "  const gN = (typeof GUNS !== 'undefined' && GUNS[P.gunId]) ? GUNS[P.gunId].n + (GUNS[P.gunId].modes.length > 1 ? ' [' + (gunMode() === 'auto' ? 'AUTO' : 'SEMI') + ']' : '') + ' · ' : '';\n"
     "  const a = !P.armed ? 'Gun holstered. Press Q to draw.' : gN + (P.reloadT > 0 ? 'Reloading...' : P.mag + ' / ' + P.reserve + (P.mag === 0 && P.reserve === 0 ? ' (out)' : ''));"),
    ("  crosshair.classList.toggle('dot', cam.fp && !P.armed);",
     "  if (cam.fp && P.armed && (P.ads || 0) > 0.5) crosshair.hidden = true;\n  crosshair.classList.toggle('dot', cam.fp && !P.armed);"),
    ("const fpFov = (WEAPON.mouseAim || keys.KeyE) && P.armed ? 40 : 72; cam.fov += (fpFov - cam.fov) * damp(10, dt);",
     "const fpFov = (WEAPON.mouseAim || keys.KeyE) && P.armed ? ((typeof GUNS !== 'undefined' && GUNS[P.gunId]) ? GUNS[P.gunId].adsFov : 50) : 72; cam.fov += (fpFov - cam.fov) * damp(10, dt);"),
    ("  updateCity(now, dt); updateTransit(dt);", "  updateCity(now, dt); updateTransit(dt); updatePickupsArsenal(dt, now);"),
    ("  updateReticle();\n  sun.position.set(", "  updateViewmodel(dt); updateReticle();\n  sun.position.set("),
    ("apply() { P.magSize += 6; P.mag = P.magSize; P.reserve += 24; }", "apply() { P.magSize += 6; P.magBonus = (P.magBonus || 0) + 6; P.mag = P.magSize; P.reserve += 24; }"),
    ("  P.armed = false; P.mag = P.magSize = 12; P.reserve = 36; P.reloadT = 0;", "  P.arsenal = null; P.armed = false; P.mag = P.magSize = 12; P.reserve = 36; P.reloadT = 0;"),
]
for f in FILES:
    s = open(f).read()
    if '// ==== ARSENAL BEGIN ====' in s: s = re.sub(r'// ==== ARSENAL BEGIN ====.*?// ==== ARSENAL END ====\n?', lambda m: JS, s, count=1, flags=re.S)
    else: s = s.replace('// ==== CC GLUE BEGIN ====', JS + '// ==== CC GLUE BEGIN ====', 1)
    for a, b in R:
        if b in s: continue
        assert a in s, (f, a[:70]); s = s.replace(a, b, 1)
    open(f, 'w').write(s); print('arsenal installed', f)
