SCALLYWAG NIGHTS - CALLE OCHO  (three.js, self-hosted build)

Upload this whole folder to any static web host (Netlify, Vercel, Cloudflare Pages,
GitHub Pages, or your own server) and open index.html through the site's URL.

  Netlify:  drag the "scallywag-nights" folder onto app.netlify.com/drop
  Vercel:   vercel deploy  (from inside the folder)
  Your own: copy the folder into your web root, e.g. /var/www/html/scallywag-nights/

It must be served over http(s). Double-clicking index.html from your disk will not
load the models (browsers block file:// fetches). To test locally run, inside the folder:
  python3 -m http.server 8000      then open http://localhost:8000

Folder layout
  index.html            the game (three.js r128 from CDN, all game code inline)
  models/chars/*.glb    the cast (binary GLB, meshopt-compressed)
  models/cyber/, props, the-artist   city, cars, tower, props, The Artist (.glb.txt = base64 GLB)
  cc/                   Character Creator library: base bodies, 563 garments/hair/accessories
                        (cc/f = women, cc/m = men), 49 skins, 61 eye colours, thumbnails, catalog.json
  cards/                character ID card art

Keys: L = Character Creator, F1 = controls.
Saved characters live in each player's browser (localStorage).
Clothing, hair, skins and eyes come from the MakeHuman community asset packs (CC0 / CC-BY);
CC-BY authors are listed under "Asset credits" inside the creator.

## Playing it from GitHub
Turn on GitHub Pages (Settings → Pages → Deploy from branch → main / root) and open the Pages URL.
(GitHub Pages on a private repo needs a paid plan; otherwise make the repo public or use Netlify/Vercel connected to this repo.)

## Source
- `index.html` — the whole game (Character Creator code is inlined between `<!-- CC:BEGIN -->` and `<!-- CC:END -->`)
- `tools/creator/` — Character Creator source (`cc-core.js`, `cc-ui.js`) and the Blender/MakeHuman build scripts used to fit the asset library
