"""First-person shooter controls (idempotent). Applies to the scratchpad game file and the repo index.html.
In first person (press 1): click the game to capture the mouse, the mouse aims directly (no dragging), a crosshair sits
in the middle, left click shoots exactly where the crosshair points (no lock-on), right click zooms in, hits flash the
crosshair red, Esc frees the mouse."""
import sys
FILES = sys.argv[1:] or ['/tmp/claude-0/-home-claude/04272f58-15cf-5460-add8-3eb4f2ef9b5f/scratchpad/street.frag.html', '/home/claude/scallywag-nights/index.html']
R = [
    # no camera auto-swing behind the character in first person
    ("if (CFG.autoFollow >= 1 && now - cam.lastLook > 0.9", "if (!cam.fp && CFG.autoFollow >= 1 && now - cam.lastLook > 0.9"),
    # zoom (right mouse) in first person
    ("cam.fov += (72 - cam.fov) * damp(4, dt);", "const fpFov = (WEAPON.mouseAim || keys.KeyE) && P.armed ? 40 : 72; cam.fov += (fpFov - cam.fov) * damp(10, dt);"),
    # aiming in first person = armed, never locks on; free aim through the crosshair
    ("const wantAim = game.inputOn && P.state === 'ok' && (WEAPON.mouseAim || !!keys.KeyE || WEAPON.touchAim);",
     "const FPS = cam.fp && !P.car; if (FPS) WEAPON.target = null;\n  if (document.pointerLockElement === canvas && (!game.inputOn || !FPS || window.CC_OPEN === true)) document.exitPointerLock();\n  const wantAim = game.inputOn && P.state === 'ok' && (WEAPON.mouseAim || !!keys.KeyE || WEAPON.touchAim || (FPS && P.armed));"),
    ("if (wantAim && !P.aiming) WEAPON.target = candidates()[0] || null;", "if (wantAim && !P.aiming && !FPS) WEAPON.target = candidates()[0] || null;"),
    ("if (WEAPON.target && !validTarget(WEAPON.target)) WEAPON.target = P.aiming ? candidates()[0] || null : null;",
     "if (WEAPON.target && !validTarget(WEAPON.target)) WEAPON.target = P.aiming && !FPS ? candidates()[0] || null : null;"),
    ("if (!P.aiming && !WEAPON.target) { const c = candidates()[0];", "if (!P.aiming && !WEAPON.target && !cam.fp) { const c = candidates()[0];"),
    # crosshair always up in first person; flash red on a hit
    ("crosshair.hidden = !(game.inputOn && P.armed && P.aiming && !T);",
     "crosshair.hidden = !(game.inputOn && P.state === 'ok' && ((P.armed && P.aiming && !T) || (cam.fp && !P.car)));\n  crosshair.classList.toggle('dot', cam.fp && !P.armed); crosshair.classList.toggle('hit', performance.now() < (P.hitMarkT || 0));"),
    ("    hurtEnemy(hitE, Object.assign({}, GUN_HIT, { dmg: GUN_HIT.dmg * P.gunMul }), dx / dl, dz / dl);",
     "    hurtEnemy(hitE, Object.assign({}, GUN_HIT, { dmg: GUN_HIT.dmg * P.gunMul }), dx / dl, dz / dl); P.hitMarkT = performance.now() + 140;"),
    # capture the mouse in first person; look without dragging while captured
    ("if (e.button === 2) { WEAPON.mouseAim = true; dragging = true; }",
     "if (cam.fp && !P.car && game.inputOn && document.pointerLockElement !== canvas && canvas.requestPointerLock) { try { canvas.requestPointerLock(); } catch (err) { } }\n  if (e.button === 2) { WEAPON.mouseAim = true; dragging = true; }"),
    ("canvas.addEventListener('pointermove', e => {\n  if (!dragging || e.pointerType !== 'mouse') return;\n  look(e.movementX, e.movementY);",
     "canvas.addEventListener('pointermove', e => {\n  if (document.pointerLockElement === canvas) { const k = cam.fov / 72 * 0.8; if (game.inputOn) look(e.movementX * k, e.movementY * k); return; }\n  if (!dragging || e.pointerType !== 'mouse') return;\n  look(e.movementX, e.movementY);"),
    # entering first person explains the controls; leaving releases the mouse
    ("  showBanner('Camera', fp ? 'First person' : 'Third person');",
     "  if (!fp && document.pointerLockElement) document.exitPointerLock();\n  showBanner(fp ? 'First person' : 'Third person', fp ? 'Click to aim with the mouse \\u00b7 Left click shoot \\u00b7 Right click zoom \\u00b7 Esc frees the mouse' : '');"),
    # crosshair styles
    ("#crosshair::after { left: 0; top: 10px; width: 22px; height: 2px; }",
     "#crosshair::after { left: 0; top: 10px; width: 22px; height: 2px; }\n#crosshair.hit::before, #crosshair.hit::after { background: #ff3b5c; box-shadow: 0 0 6px #ff3b5c; }\n#crosshair.dot::before { left: 9px; top: 9px; width: 4px; height: 4px; border-radius: 50%; }\n#crosshair.dot::after { display: none; }"),
]
for f in FILES:
    s = open(f).read(); n = 0
    for a, b in R:
        if b in s: continue
        if a not in s: print('MISSING in', f, ':', a[:70]); continue
        s = s.replace(a, b, 1); n += 1
    open(f, 'w').write(s); print(f, 'applied', n)
