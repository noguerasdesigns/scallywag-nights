"""New Scallywag closet items derived from library assets (textures + folder copies). Geometry edits are in derive_geo.py.
   sc_wheat_boots  <- mindfront_shoes_biker_boots_male  (wheat nubuck upper, dark rubber lug sole)
   sc_hoodie       <- elvs_hooded_sweat_jacket1          (light heather fleece, dyes to any colour)
   textures for sc_fitted_cap (plain wool, no lettering) and sc_bushy_beard (opaque inner + wispy outer shells atlas)"""
import os, shutil, re, glob, numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage
D = '/root/.config/blender/4.2/extensions/.user/user_default/mpfb/data/clothes/'
for d in glob.glob(D + 'sc_*'): shutil.rmtree(d)
rs = np.random.RandomState(4)
def noise(h, w, cells, seed):
    r = np.random.RandomState(seed).rand(cells, cells).astype(np.float32)
    return np.array(Image.fromarray((r * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32) / 255
def lum(a): return a[..., 0] * 0.299 + a[..., 1] * 0.587 + a[..., 2] * 0.114

def clone(src, dst, author_note):
    s = D + src; d = D + dst; os.makedirs(d)
    for f in os.listdir(s):
        if f.endswith('.thumb'): continue
        shutil.copy(s + '/' + f, d + '/' + f)
    mh = glob.glob(d + '/*.mhclo')[0]; t = open(mh, errors='ignore').read()
    t = re.sub(r'(?m)^name .*$', 'name ' + dst, t, 1); t = re.sub(r'(?m)^uuid .*$', 'uuid ' + dst, t, 1)
    t = re.sub(r'(?m)^(# ?author.*)$', r'\1 (' + author_note + ')', t, 1)
    os.remove(mh); open(d + '/' + dst + '.mhclo', 'w').write(t)
    return d

# ---------- boots ----------
d = clone('mindfront_shoes_biker_boots_male', 'sc_wheat_boots', 'wheat nubuck recolour by Scallywag Nights')
im = np.asarray(Image.open(d + '/Shoes_Biker_Boots.png').convert('RGBA'), np.float32) / 255
H, W = im.shape[:2]; rgb = im[..., :3]; L = lum(rgb)
yy, xx = np.mgrid[0:H, 0:W] / np.array([H, W])[:, None, None]
orange = (rgb[..., 0] > 0.7) & (rgb[..., 1] > 0.25) & (rgb[..., 1] < 0.6) & (rgb[..., 2] < 0.2)
sole = (xx > 0.73) & (yy > 0.36) & ~orange                                       # outsole island (bottom right)
lining = (yy < 0.12) & ~orange                                                    # fur strip → padded leather collar lining
grey = (np.abs(rgb[..., 0] - rgb[..., 1]) < 0.04) & (L > 0.45) & (xx < 0.22) & (yy > 0.15) & (yy < 0.33) & ~orange   # metal buckle plate
upper = ~orange & ~sole & ~lining & ~grey
Ln = (L - np.percentile(L[upper], 5)) / max(1e-3, np.percentile(L[upper], 95) - np.percentile(L[upper], 5))
nub = 0.86 + 0.14 * noise(H, W, 220, 1) + 0.06 * (noise(H, W, 30, 2) - 0.5)
wheat = np.array([0.80, 0.55, 0.22])
out = rgb.copy()
out[upper] = (wheat[None, :] * (0.62 + 0.55 * np.clip(Ln[upper], 0, 1))[:, None] * nub[upper][:, None])
seam = upper & (Ln < 0.12)                                                         # stitch / seam lines read darker
out[seam] = out[seam] * 0.55
out[sole] = np.array([0.20, 0.13, 0.08]) * (0.7 + 0.6 * np.clip(L[sole] * 3, 0, 1))[:, None]
out[lining] = np.array([0.40, 0.25, 0.12]) * (0.8 + 0.4 * L[lining])[:, None]
Image.fromarray((np.dstack([np.clip(out, 0, 1), im[..., 3:]]) * 255).astype(np.uint8)).save(d + '/sc_wheat_boots_diffuse.png')
os.remove(d + '/Shoes_Biker_Boots.png')
if os.path.exists(d + '/Shoes_Biker_Boots_SPEC.png'): os.remove(d + '/Shoes_Biker_Boots_SPEC.png')
mm = glob.glob(d + '/*.mhmat')[0]; t = open(mm).read().replace('Shoes_Biker_Boots.png', 'sc_wheat_boots_diffuse.png')
t = '\n'.join(l for l in t.splitlines() if 'SPEC' not in l and not l.startswith('name ')); open(mm, 'w').write('name sc_wheat_boots\n' + t + '\n')

# ---------- hoodie ----------
d = clone('elvs_hooded_sweat_jacket1', 'sc_hoodie', 'heather fleece recolour by Scallywag Nights')
im = np.asarray(Image.open(d + '/hoodietex1.png').convert('RGBA'), np.float32) / 255
rgb = im[..., :3]; L = lum(rgb); H, W = L.shape
used = L < 0.85                                                                    # UV islands (background is white)
blue = (rgb[..., 2] > rgb[..., 0] + 0.15) & (L > 0.12)                             # rib cuffs / zipper tape detail
Lr = (L - np.percentile(L[used], 3)) / max(1e-3, np.percentile(L[used], 97) - np.percentile(L[used], 3))
heather = 0.80 + 0.10 * noise(H, W, 400, 5) + 0.05 * noise(H, W, 60, 6)
fib = np.random.RandomState(7).rand(H, W).astype(np.float32) * 0.06
base = np.clip(0.70 + 0.30 * Lr, 0, 1) * heather + fib
out = np.ones_like(rgb)
for c, k in enumerate((0.90, 0.90, 0.92)): out[..., c] = np.where(used, base * k, 1.0)
out[blue] *= 0.86                                                                  # rib knit a shade deeper
Image.fromarray((np.dstack([np.clip(out, 0, 1), im[..., 3:]]) * 255).astype(np.uint8)).save(d + '/sc_hoodie_diffuse.png')
os.remove(d + '/hoodietex1.png')
mm = glob.glob(d + '/*.mhmat')[0]; t = open(mm).read().replace('hoodietex1.png', 'sc_hoodie_diffuse.png')
t = re.sub(r'(?m)^diffuseColor .*$', 'diffuseColor 1 1 1', t); t = re.sub(r'(?m)^name .*$', 'name sc_hoodie', t, 1); open(mm, 'w').write(t)

# ---------- cap texture (from the cap's own UV layout, lettering removed) ----------
os.makedirs('/home/claude/creator/assets_tex', exist_ok=True)
im = np.asarray(Image.open(D + 'toigo_maga_hat/maga-hatdiff.jpg').convert('RGB').resize((2048, 2048), Image.LANCZOS), np.float32) / 255
L = lum(im); red = (im[..., 0] > im[..., 1] + 0.25)
mask = ndimage.binary_fill_holes(ndimage.binary_closing(red, iterations=6))      # fills in where the lettering was
detail = np.where(red, L / max(1e-3, np.median(L[red])), 1.0)
detail = np.where(mask & ~red, 1.0, detail)                                        # lettering → plain wool
H, W = L.shape
wool = (0.82 + 0.08 * noise(H, W, 500, 11) + 0.04 * noise(H, W, 40, 12)) * np.clip(detail, 0.5, 1.2)
cap = np.ones((H, W, 3), np.float32)
for c, k in enumerate((0.88, 0.88, 0.90)): cap[..., c] = np.where(mask, wool * k, 1.0)
# grey under-visor: the upper of the two brim pieces in the layout is the underside (no stitching rows)
lab, n = ndimage.label(mask); sizes = ndimage.sum(mask, lab, range(1, n + 1)); order = np.argsort(sizes)[::-1] + 1
pieces = sorted(order[:3], key=lambda i: ndimage.center_of_mass(mask, lab, i)[1])
Image.fromarray((np.clip(cap, 0, 1) * 255).astype(np.uint8)).save('/home/claude/creator/assets_tex/sc_fitted_cap_diffuse.png')
print('cap pieces', [(int(sizes[i - 1]), tuple(int(v) for v in ndimage.center_of_mass(mask, lab, i))) for i in order[:4]])

# ---------- beard atlas: left = original full beard, right = wispy strand version for the outer shells ----------
b = np.asarray(Image.open(D + 'grinsegold_full_beard/Full_beard_black_diff.png').convert('RGBA'), np.float32) / 255
H, W = b.shape[:2]
strands = np.zeros((H, W), np.float32)
for _ in range(30000):
    x = rs.randint(0, W); y = rs.randint(0, H); Ls = rs.randint(10, 34); dx = rs.uniform(-0.35, 0.35)
    for t_ in range(Ls):
        xi = int(x + dx * t_) % W; yi = (y + t_) % H; strands[yi, xi] = max(strands[yi, xi], 1 - t_ / Ls * 0.5)
strands = np.array(Image.fromarray((strands * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6)), np.float32) / 255
wisp = b.copy(); wisp[..., 3] = np.clip(b[..., 3] * (0.5 + 0.7 * strands), 0, 1)
wisp[..., :3] = np.clip(b[..., :3] * (0.9 + 0.5 * strands[..., None]), 0, 1)
atlas = np.concatenate([b, wisp], 1)
Image.fromarray((atlas * 255).astype(np.uint8)).save('/home/claude/creator/assets_tex/sc_bushy_beard_diffuse.png')
print('textures done')
