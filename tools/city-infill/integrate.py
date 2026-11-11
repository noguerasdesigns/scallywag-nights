"""Embed the isolated pilot at the geographic game's final script boundary."""
from pathlib import Path

root = Path(__file__).resolve().parents[2]
page = root / 'index.html'
source = page.read_text()
start = '// Begin bounded city infill pilot.\n'
end = '// End bounded city infill pilot.\n'
if start in source:
    prefix, old = source.split(start, 1)
    source = prefix + old.split(end, 1)[1]
anchor = 'window.streetDemo = {'
assert source.count(anchor) == 1
page.write_text(source.replace(anchor, (root/'tools/city-infill/runtime.js').read_text() + anchor))
