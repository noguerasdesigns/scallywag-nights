# First-person conversation and combat

The local gameplay clip informed this pass: approach a contact in the world, stay
at eye level during dialogue, then move directly back into armed gameplay.
The existing third-person mode remains available.

1. Start Big Bro's campaign and play **Overtown Pays**.
2. Switch to first person with **1**, **V**, or **right-stick click** (if currently
   in third person). On keyboard, **3** returns to third person.
3. Meet Dre and use **E / G** or **Y / Triangle** to talk. Look around with mouse
   or right stick; the view stays at the player's eyes with a limited glance.
4. Choose a response with **1–4**, or **arrows / D-pad** and **Interact**.
5. Follow the objectives to the bar and the stash house. Select the pistol with
   **2**, or cycle weapons with the controller bumpers. Aim, fire, and reload
   with the existing controls.

[First-person pistol in Miami2099](gameplay/first-person-pistol.jpg)

The camera-space weapon presentation uses the existing in-repo weapon kit, and
reuses silhouettes for some slots. It has aim placement, movement sway, recoil,
a reload dip, and close-wall clearance. The player's original world-space
muzzle, hit detection, ammo, and police response still govern combat. This pass
does not add separate animated first-person hands.

Two save-isolated Unity Play Mode probes covered kit loading and render
visibility, weaponless and third-person transitions, blocked and different-floor
contacts, real gamepad input events for the Dre and bar conversations, the quiet
response flag, the transition to four hostile actors, aiming, held-click fire
suppression after dialogue, subsequent trigger fire, and reload completion.
They did not complete the firefight or run every mission.
