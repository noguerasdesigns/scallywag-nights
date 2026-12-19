# Unity → Three.js migration

## Owner decision

Move active development to Three.js **inside noguerasdesigns/scallywag-nights**, preserve Unity, and store future completed changes in GitHub rather than only on the local machine. Provide a working preview. No public website deployment is requested.

## Source checkpoints

- Browser foundation: main at `cc19a7da84cbcaf6dd5158da8035ed54dc898352`.
- Published Unity source: unity at `54f69d6552e29f3d310b62a5a7a67d9be2a62984`.
- Local Unity inspection found newer modified and untracked source, including the Office, Arena, SecureSites and Underwater systems. These are **not fully represented by the published Unity checkpoint**. Do not delete that local project or assert it has been fully transferred.

## Available in the browser foundation

Existing Three.js world, geographic layout, GLB cast and creator assets, movement, vehicles, shops, police, UI and playtest hooks are retained. Presence in the source is not proof of full gameplay validation or parity.

## Added for repository-first development

- Node game server without npm dependencies; GLB MIME types, HEAD and byte ranges.
- Private Codespaces preview configuration and launch instructions.
- Automated server and browser-script syntax checks in GitHub Actions.
- Historical Unity branch retained as migration reference.

## Still to transfer and validate

These are migration work items, not completed features:

- Preserve and inventory newer unpublished Unity work before claiming a full transfer.
- Current Skydeck VIP office, duplicate top-floor megayacht office, yacht fleet and their interactions.
- Full regional Greater Miami and coastal infrastructure additions.
- Miami real-time clock and seasonal solar lighting.
- Mothership solid hull, skydeck entrance, Mirror City, abductions and capsule hallways.
- Underwater South Beach, SeaDwellers and activity.
- Current character powers, factions, NPC schedules and population.
- Latest menus, creator, navigation, traffic and camera behavior.
- Current private transit, residential interiors and other Unity-only systems.
- Full end-to-end gameplay, rendering performance and asset licensing verification.

## Next concrete step

Run and visually verify the preserved Three.js game, then inventory the latest Unity source and assets against its browser counterparts. Port systems in reviewable changes with tests and migration evidence. Do not represent this browser foundation as a completed Unity conversion.
