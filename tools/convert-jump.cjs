// Converts models/anim/Jumping.fbx into the game's jump clip and writes it into #mocap-data in index.html.
// Needs Playwright with Chrome, three@0.128.0 (THREE_DIR) and the game served on PORT (python3 -m http.server).
const fs = require('fs'), path = require('path'), root = path.join(__dirname, '..');
const { chromium } = require(process.env.PLAYWRIGHT || 'playwright'), T = process.env.THREE_DIR, PORT = process.env.PORT || 8765;
(async () => {
  const browser = await chromium.launch({ executablePath: process.env.CHROME || undefined, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--no-sandbox'] }), page = await browser.newPage();
  await page.setContent('<!doctype html><title>convert</title>'); await page.goto(`http://localhost:${PORT}/README.md`).catch(() => {}); await page.setContent('<!doctype html><title>convert</title>');
  for (const f of ['build/three.min.js', 'examples/js/libs/fflate.min.js', 'examples/js/loaders/FBXLoader.js']) await page.addScriptTag({ content: fs.readFileSync(path.join(T, f), 'utf8') });
  await page.addScriptTag({ content: fs.readFileSync(path.join(__dirname, 'fbx-to-mocap.js'), 'utf8') });
  const html = fs.readFileSync(path.join(root, 'index.html'), 'utf8'), a = html.indexOf('id="mocap-data">') + 16, b = html.indexOf('</script>', a), D = JSON.parse(html.slice(a, b));
  const out = await page.evaluate(async ([url, D]) => fbxToMocapJump(url, { fps: D.fps, bones: D.bones, hipsH: D.hipsH }), [`http://localhost:${PORT}/models/anim/Jumping.fbx`, D]);
  console.log(JSON.stringify(out.info)); if (!D.clips.jumpCmu) D.clips.jumpCmu = D.clips.jump; D.clips.jump = out.clip;
  fs.writeFileSync(path.join(root, 'index.html'), html.slice(0, a) + JSON.stringify(D) + html.slice(b)); await browser.close();
})().catch(e => { console.error('FAIL', e.message); process.exit(1); });
