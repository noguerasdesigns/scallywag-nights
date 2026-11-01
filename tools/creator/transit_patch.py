"""Install the Brickell transit system (Metromover loop + Metrorail) into the game file(s). Idempotent."""
import re, sys
FILES = sys.argv[1:] or ['/tmp/claude-0/-home-claude/04272f58-15cf-5460-add8-3eb4f2ef9b5f/scratchpad/street.frag.html', '/home/claude/scallywag-nights/index.html']
TJ = open('/home/claude/cyber/outbk/transit.json').read()
JS = open('/home/claude/creator/transit.js').read()
HOOKS = [
    ("  if (!P.car && !HELI.on && !P.jailT) { combatPlayer(sdt); updateWeapon(sdt); }",
     "  if (!P.car && !HELI.on && !P.jailT && !TR.ride) { combatPlayer(sdt); updateWeapon(sdt); }"),
    ("  const s = P.jailT ? jailedPlayer(sdt) : HELI.on ? flyHeli(sdt) :",
     "  const s = P.jailT ? jailedPlayer(sdt) : TR.ride ? rideStep(sdt) : HELI.on ? flyHeli(sdt) :"),
    ("  updateCity(now, dt);\n  if (HELI.on) heliCamera(dt);",
     "  updateCity(now, dt); updateTransit(dt);\n  if (TR.ride) rideCamera(dt); else if (HELI.on) heliCamera(dt);"),
]
for f in FILES:
    s = open(f).read()
    if 'id="transit-data"' in s: s = re.sub(r'(<script type="application/json" id="transit-data">).*?(</script>)', lambda m: m.group(1) + TJ + m.group(2), s, count=1, flags=re.S)
    else: s = s.replace('<script type="application/json" id="street-data">', '<script type="application/json" id="transit-data">' + TJ + '</script>\n<script type="application/json" id="street-data">', 1)
    if '// ==== TRANSIT BEGIN ====' in s: s = re.sub(r'// ==== TRANSIT BEGIN ====.*?// ==== TRANSIT END ====\n?', lambda m: JS, s, count=1, flags=re.S)
    else: s = s.replace('// ==== CC GLUE BEGIN ====', JS + '// ==== CC GLUE BEGIN ====', 1)
    for a, b in HOOKS:
        if b in s: continue
        assert a in s, (f, a[:60]); s = s.replace(a, b, 1)
    open(f, 'w').write(s); print('transit installed', f)
