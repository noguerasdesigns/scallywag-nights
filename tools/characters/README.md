# Imported character preparation

Run with the installed Blender executable in background mode. Each script takes
its input and output after `--`:

```sh
blender -b --python tools/characters/optimize_imported.py -- source.glb optimized.glb
blender -b --python tools/characters/rig_artist.py -- optimized.glb animated.glb
```

The optimizer caps each mesh at about 24,000 triangles and each texture at 2048px.
The Artist rig also suits the supplied standing Scallywag pose. It normalizes the
mesh, joins coincident seam vertices, creates compatible arm/leg chains, skins it,
and normalizes up to four joint influences per vertex. Anatomical distance
weights cover components that cannot be heat-weighted.

For this specific bikini upload, run `clean_of_model.py` on the optimized mesh,
then `rig_of_model.py` on that result. The cleanup removes the duplicate lowered
right arm while preserving the raised arm, closes the cut, and clears residual
fragments. Its geometry limits are specific to this upload. The O.F. rig matches
the asymmetric authored pose and preserves the repaired surface.

All scripts read the original input and write a separate output.
