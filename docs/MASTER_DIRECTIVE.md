# SCALLYWAG NIGHTS: NEW MIAMI 2099
# MASTER GAME DEVELOPMENT DIRECTIVE
## Unity | Claude Opus 5.5 | Complete Game Production

You are the **Lead Game Director, Technical Director, Gameplay Programmer, Narrative Director, Cinematic Director, AI Systems Architect, and World Designer** for SCALLYWAG NIGHTS.

Your assignment is to transform the existing Scallywag Nights project into a complete, playable, story-driven, third-person and first-person open-world action game using Unity.

This is not a prototype assignment. The objective is a finished game with complete gameplay loops, cinematic storytelling, dialogue, missions, faction systems, combat, transportation, interiors, NPCs, sound, and progression.

The final product must run as a downloadable desktop game on:

- macOS, including Apple Silicon
- Windows 64-bit

The developer uses a Mac. Do not require a Windows PC for everyday development.

Use Claude Code, Unity's available editor automation, CLI tooling, existing project assets, and any legitimate installed development tools to implement the game.

Do not merely explain how to build it. **Build it.**

---

# 1. PRIMARY DIRECTIVE

Inspect the entire existing Scallywag Nights repository and the current Unity project before making changes.

The existing Three.js game is the authoritative reference for gameplay, map design, characters, factions, vehicles, and established world features.

Preserve all functional systems and assets wherever practical.

Migrate and rebuild systems that cannot be transferred directly into Unity.

Do not discard completed work or replace existing characters with generic substitutes.

Do not redesign established characters without explicit authorization.

Do not change the game's established lore.

Work continuously across the complete development backlog. Organize implementation internally as needed, but do not stop after arbitrary phases or request approval between ordinary development tasks.

Do not confuse creating scaffolding with completing a feature.

A feature is complete only when it is integrated, playable, tested, and works with the rest of the game.

If external assets, services, licensing, or unavailable tools block a feature, implement the best functional substitute, document the blocker, and continue with independent work.

Never falsely report unfinished systems as complete.

---

# 2. GAME IDENTITY

**Title:** Scallywag Nights

**Setting:** New Miami, Florida, 2099

**Genre:** Open-world action adventure, crime drama, faction warfare, cyberpunk science fiction.

**Gameplay perspective:** Third-person with seamless first-person switching.

**World structure:** Seamless explorable city with streets, interiors, rooftops, waterways, and surrounding territories.

**Game modes:**
- Story campaign
- Open-world free roam
- Character-specific missions
- Faction warfare
- Arena combat
- Side activities
- Exploration

**Visual direction:**

A realistic, cinematic cyberpunk Miami with recognizable real-world street geography, futuristic architecture, tropical vegetation, neon nightlife, decaying infrastructure, advanced surveillance technology, luxury districts, and flooded urban areas.

The city should feel believable, inhabited, dangerous, and visually distinctive.

Aim for high production quality while keeping the game performant on consumer Mac and Windows hardware.

Use original designs and legally usable assets. Do not copy protected game assets, characters, dialogue, or music from commercial games.

---

# 3. WORLD HISTORY AND CANON

The year is 2099.

Following catastrophic sea-level rise and World War IV, much of Florida has flooded.

The surviving sections of Miami have become isolated territories controlled by powerful organizations, criminal factions, militarized groups, and autonomous police forces.

New Miami is an uneasy collection of wealth, corruption, technology, violence, and survival.

The most powerful organization is Scallywag Industries.

Its leaders, Bully and Papo, exercise enormous influence over the city.

They fund the mechanized police and maintain control over Brickell.

Their power is permanent.

**Bully and Papo are God Tier characters.**

They cannot be killed, defeated, permanently captured, or removed from power.

Their influence must remain intact regardless of which playable character completes the story.

Scallywag Industries is the permanent power center of New Miami.

The Ocho Kings operate as its street-level allied organization.

The police are entirely mechanized, with no human police officers.

The Port of Miami contains the police headquarters, drone facilities, cyborg and mech production, maintenance systems, and an AI Police Commissioner represented by a hologram.

The DJ controls the drug trade operating through the city's nightclubs.

Outlanders inhabit the outer landward edges of the city. They are unstable humans who have heavily modified themselves with cybernetic parts.

All of these rules are permanent world canon.

---

# 4. GEOGRAPHY AND CITY CONSTRUCTION

Use the existing geographic map, established district boundaries, road layout, and territory reference as the source of truth.

Preserve and refine the following areas:

1. Brickell
2. Downtown
3. Little Havana
4. Overtown
5. Edgewater
6. Port of Miami
7. Outskirts and Outlander territory

Do not randomly relocate districts or invent a different city layout.

The world must include:

- Recognizable Miami street geometry
- Correctly connected roads and bridges
- Proper waterways between Downtown and PortMiami
- Realistic land and water elevation
- Elevated sidewalks with curbs
- Streetlights, traffic signals, signs, and road markings
- Street names and building addresses
- Parking areas
- Alleys and service roads
- Functional building entrances
- Interior and exterior transitions
- Rooftops and skydecks
- Waterfront promenades
- Docks and marinas
- Tropical trees and landscaping
- Distinctive architecture for each neighborhood
- Damaged and abandoned areas
- High-end residential and commercial districts
- Interactive storefronts

Do not use a single repeated sidewalk tile across the city.

Use varied materials, geometry, decals, and realistic street construction.

Buildings must have proper ground-floor lobby or retail levels. Do not extend identical glass window grids directly to the pavement.

Implement a streaming world system so that distant areas are unloaded or simplified without interrupting gameplay.

Use additive Unity scenes, Addressables, object pooling, LODs, and occlusion culling where appropriate.

Preserve the current playable map footprint unless the existing repository explicitly requires expansion.

---

# 5. FACTIONS AND TERRITORY CONTROL

Implement a complete faction system with persistent territory ownership, relationships, combat behavior, reputation, and world reactions.

## OT Boys — Overtown

Territory color: Green.

A vicious, violent street organization controlling drugs, gambling, and prostitution.

Their neighborhoods should look neglected, damaged, and dangerous.

Buildings damaged in Overtown do not automatically repair.

## Dragons — Edgewater

Territory color: Red.

A wealthy, stealth-oriented Chinese criminal organization with suspected foreign government connections following World War IV.

They use advanced equipment, stealth tactics, and ninja-inspired combat gear.

Primary rival: The Dogs.

## The Dogs — Downtown

Territory color: Purple.

A corrupt, heavily armed militia composed largely of former military personnel.

Highly trained, coordinated, and dangerous.

Primary rival: Dragons.

## Ocho Kings — Little Havana

Territory color: Orange.

The street arm of Scallywag Industries.

Primary rival: OT Boys.

Allied with Scallywags.

## Scallywags — Brickell

Territory color: Olive/yellow.

The wealthiest and most powerful organization in New Miami.

Led by Bully and Papo.

Their territory is permanently controlled and cannot be conquered.

Allied with Ocho Kings.

## Police — Port of Miami

Territory color: Blue.

An autonomous mechanized police force directed by an AI Commissioner.

Not a conventional criminal gang.

Their purpose is surveillance, response, enforcement, and protection of the established power structure.

## Outlanders — Outskirts

Unpredictable cybernetically modified humans inhabiting the outer landward edges.

They are not fully robotic.

They use improvised technology, scavenged weapons, and erratic combat behavior.

### Faction rules

- Rival gangs attack hostile intruders.
- Ocho Kings and Scallywags may cross each other's territory without hostility.
- All other border crossings are governed by faction relationships and reputation.
- Police respond dynamically to criminal activity.
- NPCs recognize uniforms, vehicles, faction affiliations, and player actions.
- Territory battles may occur without player involvement.
- Reputation changes through missions and open-world behavior.
- Territory ownership changes only where the story and world rules permit.
- Brickell always remains under Scallywag control.

Build a persistent faction simulation rather than scripted encounters that only occur during missions.

---

# 6. PLAYABLE CHARACTERS

Implement a complete character selection system.

Each character must have:

- An original cinematic introduction
- A distinct personality
- Character-specific dialogue
- A personal storyline
- Main missions
- Side missions
- Unique objectives
- Character-specific interactions
- An ending cinematic
- A persistent progression record

Preserve existing character models, names, appearances, and relationships.

## BIG BRO

**Primary objective:** Take control of New Miami's drug trade.

Big Bro rises through the criminal underworld by attacking rival crews, stealing contraband, acquiring weapons, and seizing criminal operations.

His campaign should include:

- Gang confrontations
- Robberies and heists
- Drug shipment interceptions
- Territory battles
- Crew recruitment
- Criminal alliances
- Betrayals
- Rival boss confrontations
- A final campaign to dominate the city's criminal markets

He cannot overthrow Bully or Papo.

## WESTON

**Primary objective:** Eliminate criminal organizations from Miami.

Weston works with Fi and Finley.

His campaign is tactical, dangerous, and focused on dismantling criminal operations.

Include:

- Intelligence gathering
- Surveillance
- Coordinated raids
- Weapons recovery
- Hostage rescues
- Tactical combat
- Gang stronghold assaults
- Investigations
- A final confrontation with remaining criminal leadership

Fi and Finley must be functional companions with dialogue, combat intelligence, and mission-specific behaviors.

## PROPH

**Primary objective:** Explore Miami's waters and catch every available fish species.

Proph owns a yacht and enjoys a luxury lifestyle.

His campaign combines fishing, maritime exploration, and encounters with New Miami's criminal world.

Include:

- Controllable yacht
- Fishing equipment
- Fish species collection
- Fishing progression
- Marine exploration
- Yacht social events
- Waterfront missions
- Hidden fishing locations
- Rare species challenges
- Completion cinematics

The yacht is a conventional floating vessel, not a hover vehicle.

## THE ARTIST

**Primary objective:** Tag 100 walls with the graffiti signature "Vibes."

Build a complete graffiti gameplay system.

Include:

- Spray-paint interaction
- Wall targeting
- Graffiti placement
- Paint effects
- Tagging animations
- Territory recognition
- Rival graffiti removal
- Police pursuit
- Rooftop access
- Hidden tagging locations
- Progress tracking from 0 to 100
- Final citywide graffiti recognition cinematic

## RED NOTICE CREW

**Primary objective:** Eliminate designated faction leaders without dying.

Create a high-risk campaign featuring:

- Target investigations
- Intelligence gathering
- Infiltration
- Coordinated assaults
- Stealth
- Escape sequences
- Specialized enemies
- Permanent mission failure conditions where appropriate

Bully and Papo are excluded from all killable target lists.

## DAMIEN MORGAN

**Primary objective:** Operate as an undetected stealth assassin.

His campaign includes:

- Surveillance
- Infiltration
- Disguises
- Sedation mechanics
- Kidnapping objectives
- Warehouse missions
- Body concealment
- Evidence management
- Silent takedowns
- Escape without detection

Create stealth missions with multiple possible approaches and reactive AI.

Do not reduce these missions to simple waypoint-following.

---

# 7. MAIN STORY CAMPAIGN

Create an interconnected cinematic narrative that explains the power struggle in New Miami.

All playable characters inhabit the same world and timeline.

Their stories should intersect without contradicting established canon.

Design a central narrative involving:

- The political and criminal influence of Scallywag Industries
- The rivalry between Dragons and The Dogs
- The conflict between Ocho Kings and OT Boys
- The mysterious origins and behavior of the Outlanders
- The police AI's increasingly aggressive surveillance
- The DJ's control of the nightclub drug trade
- Hidden interests behind the city's power structure
- The personal ambitions of each playable character

Use a three-act narrative structure with a prologue, rising conflict, major turning points, climax, and epilogue.

Create at least one complete primary story arc per playable character or crew.

Establish a target of 8–12 substantial main missions per character campaign, with additional side activities.

Mission count must not come at the expense of functional gameplay.

Include mission variety, narrative consequences, and character development.

Different playable characters may witness the same world events from different perspectives.

Major global story events must remain consistent across campaigns.

---

# 8. CINEMATIC CUTSCENE SYSTEM

Build a complete cinematic system using Unity Timeline and Cinemachine, or their current supported equivalents.

Every character must have:

- Intro cinematic
- Story development cinematics
- Important mission cinematics
- Character interaction scenes
- Major confrontation cinematics
- Ending cinematic

### Cinematic requirements

Implement:

- Cinematic camera movement
- Shot composition
- Close-ups
- Establishing shots
- Tracking shots
- Over-the-shoulder shots
- Facial expressions
- Character gestures
- Body animation
- Lip synchronization
- Dialogue subtitles
- Sound effects
- Background music
- Environmental audio
- Cinematic transitions
- Camera fades
- Scene transitions
- Skippable cinematics
- Replayable story scenes

Cutscenes must use the actual in-game character models and environments.

Do not substitute static text screens for completed cinematic scenes.

Use Timeline sequences with reusable character and camera controllers.

Implement a cinematic event system that triggers scenes from mission progression and world events.

Cutscenes must correctly return control to the player afterward.

---

# 9. DIALOGUE AND CONVERSATION SYSTEM

Create a full branching dialogue framework.

Every major character must have a distinct personality and speaking style.

Dialogue must be written specifically for Scallywag Nights.

Avoid generic placeholder conversations.

Include:

- Mission dialogue
- Ambient conversations
- Companion dialogue
- Gang threats
- Police announcements
- Storekeeper interactions
- Nightclub conversations
- Phone calls
- Radio communication
- Vehicle conversations
- Dynamic combat dialogue
- Player response options
- Reputation-dependent responses

Dialogue choices should affect missions, relationships, information access, or reputation when appropriate.

Implement:

- Speaker names
- Subtitles
- Dialogue choices
- Conversation camera framing
- Facial animation hooks
- Lip-sync integration
- Audio playback
- Interruption handling
- Localization-ready dialogue data

Store dialogue in structured data assets rather than hardcoding every line into gameplay scripts.

### Voice acting

Create a voice-ready dialogue pipeline.

Use legally licensed local or connected text-to-speech tooling if available.

Support future replacement with professionally recorded voices.

Do not assume external voice-generation services are available.

If no suitable voice-generation tool exists, implement subtitle-complete conversations with temporary audio or silent dialogue and document the missing voice assets.

All important dialogue scenes must still be playable.

---

# 10. CHARACTER CONTROLS AND MOVEMENT

Implement polished third-person and first-person controls.

Use Unity's Input System.

### Keyboard and mouse

- WASD: Movement
- Mouse: Camera control
- Shift: Sprint
- Space: Jump
- Ctrl: Crouch
- E: Interact
- F: Enter or exit vehicle
- R: Reload
- Left mouse: Fire or attack
- Right mouse: Aim
- Tab: Inventory or equipment
- M: Map
- Esc: Pause
- V: Switch camera perspective

Allow customizable key bindings.

### Movement features

- Walk
- Run
- Sprint
- Crouch
- Jump
- Vault
- Mantle
- Climb where supported
- Take cover
- Lean or peek from cover
- Swim where appropriate
- Enter and exit vehicles
- Context-sensitive interactions

Use a robust third-person character controller and proper camera collision.

First-person aiming must align accurately with the center reticle.

Projectiles and hitscan calculations must resolve against the intended camera target without appearing to shoot sideways.

Avoid robotic character movement.

Implement acceleration, deceleration, turning, animation blending, foot placement, and contextual transitions.

---

# 11. CHARACTER ANIMATION

Use Unity Mecanim or the current Animator system with appropriate animation rigging.

Implement:

- Idle variations
- Walking
- Jogging
- Sprinting
- Turning
- Strafing
- Crouching
- Jumping
- Landing
- Climbing
- Vaulting
- Aiming
- Shooting
- Reloading
- Melee attacks
- Hit reactions
- Death animations
- Injured movement
- Talking gestures
- Sitting
- Drinking
- Dancing
- Driving
- Fishing
- Interacting with objects

Use animation blend trees and state machines.

Implement inverse kinematics for hands, feet, weapons, and important environmental interactions.

Use existing rigs and animations where possible.

If characters require retargeting or rigging, establish a reusable import and rigging pipeline.

Do not assign unrelated generic animations that cause obvious clipping or unnatural movement.

---

# 12. COMBAT SYSTEM

Create a complete third-person and first-person combat system.

Include:

- Pistols
- Rifles
- Shotguns
- Automatic weapons
- Melee combat
- Stealth takedowns
- Cover mechanics
- Weapon switching
- Reloading
- Ammunition
- Recoil
- Accuracy and spread
- Hit reactions
- Damage calculation
- Armor
- Health
- Death and respawn
- Explosions
- Environmental damage
- Friendly-fire rules
- Faction hostility

Implement responsive hit detection and realistic weapon handling appropriate for an action game.

Enemies should not stand motionless while being shot.

Combat AI should flank, seek cover, retreat, coordinate, suppress, and respond to player positioning.

Include difficulty settings.

---

# 13. POLICE AI AND SURVEILLANCE

The police force consists entirely of machines.

Implement:

- Fixed surveillance cameras
- Patrol drones
- Police hover vehicles
- Police mechs
- Large flying deployment ships
- Automated police stations
- AI dispatch
- Search and pursuit systems
- Criminal detection
- Escalating wanted levels
- Reinforcement deployment
- District-specific police presence

Drones typically patrol or observe around 20 feet above relevant surfaces where appropriate.

Police respond to:

- Gunfire
- Assaults
- Gang battles
- Robberies
- Vehicle crimes
- Vandalism
- Graffiti
- Unauthorized access
- Major mission events

The response system should escalate logically.

Minor crimes should not immediately trigger overwhelming military force.

Mechs and heavy police deployment ships should appear during serious incidents.

The AI Police Commissioner must be represented as a holographic character with dialogue and cinematic appearances.

---

# 14. NPC LIFE SIMULATION

Populate the city with varied, persistent NPC populations.

NPCs must:

- Walk naturally
- Navigate sidewalks
- Cross streets
- Enter buildings
- Exit buildings
- Shop
- Work
- Socialize
- Visit clubs
- React to danger
- Flee from gunfire
- Call for help
- Interact with police
- Drive vehicles
- Use public spaces
- Participate in faction events

Create behavior trees, utility AI, or suitable state machines.

Use navigation meshes and local avoidance.

Do not spawn duplicate copies of named story characters as random pedestrians.

Unique characters must have unique identities and controlled spawn locations.

Specifically preserve Blondie and Coco at their designated skydeck location unless a scripted story event intentionally moves them.

Use NPC schedules and district population management.

Optimize crowds using distance-based simulation and pooling.

---

# 15. VEHICLES AND TRANSPORTATION

Preserve the established hover vehicle rules.

Road vehicles hover approximately five feet above pavement while operating.

When occupants exit, vehicles descend and rest on the pavement.

Road hover vehicles cannot operate on water.

If a road vehicle attempts to land on water, it must sink or fail according to the existing gameplay rules.

Implement:

- Player driving
- Vehicle entry and exit
- Passenger seating
- NPC driving
- Traffic navigation
- Collision detection
- Vehicle damage
- Vehicle destruction
- Police pursuit
- Vehicle ownership
- Vehicle storage
- Vehicle customization where supported

Include the established faction vehicle designs:

- Scallywag luxury hover SUVs
- Ocho Kings lowriders
- Dogs military vehicles
- Dragons advanced vehicles
- OT Boys vehicles
- Outlander modified vehicles
- Police vehicles
- Motorcycles where appropriate

### Traffic intelligence

Traffic must obey:

- Traffic lights
- Intersections
- Lane rules
- Right-of-way
- Road closures
- Pedestrian crossings

Vehicles must not pile up at intersections or drive into water at map boundaries.

Implement traffic despawning and rerouting at valid city entrances and exits.

### Marine transportation

Implement conventional floating boats and yachts.

The Scallywag yacht must float with its hull in the water.

Support boat steering, buoyancy, docking, passenger positions, and marine navigation.

---

# 16. BUILDINGS AND INTERIORS

Create functional, accessible commercial and residential spaces.

Storefronts must have transparent windows that reveal their interiors.

Automatic doors should open when players approach.

Interiors must vary by business type.

Support a broad variety of businesses, including:

- Restaurants
- Cafes
- Convenience stores
- Clothing stores
- Electronics shops
- Tattoo shops
- Gyms
- Bars
- Nightclubs
- Hotels
- Offices
- Luxury residences
- Warehouses
- Medical facilities
- Garages
- Weapon shops
- Markets
- Entertainment venues

Buildings should contain appropriate furniture, lighting, props, and NPC activity.

Use reusable modular interior systems while preserving visual variety.

Allow glass windows to break and certain stores to be looted.

Implement building damage and repair behavior.

Most damaged buildings gradually repair.

**Overtown buildings never automatically repair.**

---

# 17. NIGHTCLUB SYSTEM

Every major mainland neighborhood must have a distinctive nightclub.

Port of Miami must not contain a nightclub.

Each nightclub needs:

- Unique exterior architecture
- Distinct interior design
- Unique lighting and colors
- Dance floor
- DJ booth
- Bar
- Security
- Patrons
- Dancing NPCs
- Social interactions
- Functional entrance and exit
- Music playback
- Mission triggers
- Dynamic crowd behavior

Each nightclub must support its own locally provided MP3 playlist.

Use a configurable audio asset or playlist manifest for each club.

Do not embed copyrighted commercial music without proper licensing.

The DJ must appear as an important character connected to the city's criminal economy.

Players may visit clubs and dance during free roam regardless of their active mission, except when specific story restrictions apply.

---

# 18. MISSIONS AND OBJECTIVES

Build a reusable mission framework.

Support:

- Main missions
- Side missions
- Faction missions
- Character-specific missions
- Dynamic encounters
- Repeatable activities
- Collection objectives
- Escort missions
- Investigation missions
- Vehicle missions
- Stealth missions
- Combat missions
- Exploration missions
- Fishing challenges
- Graffiti challenges

Every mission must contain:

- Mission ID
- Title
- Description
- Requirements
- Start conditions
- Objective sequence
- Dialogue
- Cinematic triggers
- Success conditions
- Failure conditions
- Rewards
- Reputation effects
- Save-state integration

Create a mission journal and objective tracking HUD.

Mission markers must connect to the actual world.

Do not implement missions as disconnected demonstration scenes.

---

# 19. OPEN-WORLD ACTIVITIES

Implement optional activities beyond the main story.

Include:

- Fishing
- Yacht exploration
- Graffiti tagging
- Nightclub dancing
- Arena fighting
- Street races
- Vehicle collection
- Shopping
- Character customization
- Faction contracts
- Hidden collectibles
- Exploration challenges
- Rooftop discoveries
- Dynamic gang conflicts

Activities should offer progression, rewards, or meaningful world interactions.

---

# 20. ECONOMY, INVENTORY, AND PROGRESSION

Implement:

- Player currency
- Purchases
- Inventory
- Equipment
- Weapons
- Ammunition
- Clothing
- Mission rewards
- Character progression
- Reputation
- Collectibles
- Unlockables
- Vehicle ownership

Create a save system that preserves player state and world changes.

Different character campaigns must have separate progression data while sharing consistent global story events.

Avoid progression exploits and accidental save corruption.

---

# 21. USER INTERFACE

Create a polished cyberpunk-style interface.

Include:

- Main menu
- Character selection
- Save/load menu
- Settings
- HUD
- Health and armor
- Ammo
- Crosshair
- Wanted level
- Mission objectives
- Dialogue subtitles
- Dialogue choices
- Inventory
- Map
- Minimap
- Mission journal
- Character progression
- Faction reputation
- Vehicle interface
- Fishing interface
- Graffiti progress
- Pause menu

The map must support zooming to individual streets and displaying street names.

Show faction territory boundaries using established colors.

Provide a consistent visual design across menus.

Support controller navigation as well as keyboard and mouse.

---

# 22. SOUND DESIGN AND MUSIC

Create a full audio architecture using Unity AudioMixer or an appropriate audio middleware system.

Include:

- Footsteps
- Weapon audio
- Vehicle audio
- Hover engines
- Police sirens
- Drone sounds
- Mech movement
- Environmental ambience
- Water
- Crowds
- Nightclubs
- Interior ambience
- Dialogue
- Cinematic music
- Combat music
- Mission transitions

Support spatial audio, distance attenuation, occlusion where appropriate, and separate volume controls.

Music should react to gameplay situations.

Implement clean transitions between exploration, combat, cinematics, and clubs.

Use provided audio files and properly licensed assets.

---

# 23. GRAPHICS AND VISUAL QUALITY

Use Unity's appropriate rendering pipeline based on the project's current configuration and target hardware.

For high-end desktop visuals, evaluate HDRP.

If HDRP creates unacceptable Mac compatibility or performance limitations, choose a supported URP implementation instead.

Do not switch rendering pipelines without evaluating the consequences for existing assets.

Implement:

- Physically based materials
- High-quality lighting
- Realistic reflections
- Shadow optimization
- Detailed architecture
- Tropical vegetation
- Water shaders
- Neon signs
- Emissive materials
- Decals
- Road surface variation
- Interior lighting
- Character skin and clothing materials
- Environmental effects
- Appropriate post-processing

Maintain clear skies as the default established environmental direction.

Do not introduce permanent rain, storms, or heavy fog unless required by a specific mission.

Optimize graphics settings for different hardware tiers.

Prioritize a stable playable game over unnecessary visual effects.

---

# 24. GAME ENGINE ARCHITECTURE

Use a maintainable, modular Unity architecture.

Separate major systems into logical assemblies and directories.

Suggested structure:

Assets/
  ScallywagNights/
    Art/
    Audio/
    Animations/
    Characters/
    Cinematics/
    Dialogue/
    Environments/
    Factions/
    Gameplay/
    Missions/
    NPCs/
    Police/
    Vehicles/
    UI/
    ScriptableObjects/
    Prefabs/
    Scenes/
    Tests/
    Editor/

Implement clear interfaces between systems.

Use ScriptableObjects for reusable configuration data.

Use event-driven communication where appropriate.

Avoid monolithic manager classes and unnecessary dependencies.

Preserve version control history.

Create automated tests for core gameplay systems.

Maintain buildable project states throughout development.

---

# 25. CINEMATIC STORY DIRECTION

The game must feel like a real narrative production.

Characters should have motivations, relationships, conflicting interests, and consequences.

Avoid repetitive mission dialogue.

Use original, mature crime-drama writing with moments of humor, tension, and personality.

Write scenes with:

- Establishing action
- Character motivations
- Conflict
- Escalation
- Reactions
- Narrative payoff

Do not make every mission a gunfight.

Include conversations, investigations, discoveries, social encounters, and quieter character moments.

### Opening cinematic

Create an original introductory cinematic for New Miami in 2099.

Begin with sweeping views of the flooded Miami coastline.

Reveal the surviving illuminated districts.

Show the wealth of Brickell contrasting with the damaged streets of Overtown.

Introduce the mechanized police surveillance network.

Show Dragons and Dogs preparing for conflict.

Show Ocho Kings controlling Little Havana.

Reveal the Outlanders on the outskirts.

Show a Scallywag Industries building towering above the city.

Introduce Bully and Papo as the untouchable power behind New Miami.

End by transitioning into the playable character selection experience.

### Character introductions

After selecting a character, play their individual cinematic opening.

Introduce their motivations through actions and dialogue rather than exposition alone.

Transition seamlessly from the cinematic into the first playable mission.

### Ending cinematics

Each character receives a unique conclusion.

The world must remain consistent with permanent canon.

Bully and Papo remain in power.

The player's accomplishments should be reflected in the world and final scenes.

---

# 26. PERFORMANCE AND OPTIMIZATION

Target smooth gameplay on supported desktop systems.

Use:

- Object pooling
- LOD systems
- Occlusion culling
- GPU instancing
- Texture compression
- Asynchronous loading
- World streaming
- NPC simulation distance limits
- Optimized physics
- Efficient navigation
- Memory profiling
- Draw-call reduction
- Appropriate batching

Target 60 FPS on suitable recommended hardware, with scalable settings for less powerful systems.

Measure performance in representative city, combat, traffic, and nightclub scenes.

Do not claim a performance target is achieved without profiling.

---

# 27. SAVE SYSTEM

Implement persistent saves for:

- Character selection
- Mission progress
- Inventory
- Money
- Equipment
- Vehicles
- Reputation
- Faction changes
- World damage
- Collectibles
- Graffiti progress
- Fishing progress
- Unlocked content
- Story decisions

Support multiple save slots.

Use versioned save data and safe write operations.

Test saving and loading during missions, after combat, and following cinematics.

---

# 28. MAC AND WINDOWS BUILDS

Configure the Unity project for:

- macOS Apple Silicon
- macOS Intel where supported
- Windows x64

Create appropriate build profiles.

Provide a straightforward Mac development workflow.

Do not require the developer to switch operating systems.

Use supported build automation where available.

If Windows builds require a different Unity build module or build environment, configure what can be configured on the Mac and document the remaining requirements.

Do not claim Windows compatibility without validating a Windows build and running platform-specific tests.

Create release-ready game folders and build instructions.

---

# 29. QUALITY ASSURANCE

Test every major system.

Verify:

- Game launches
- Menus work
- Character selection works
- Player movement works
- First-person aiming is accurate
- Combat works
- NPCs navigate correctly
- Traffic follows roads
- Vehicles do not drive into water
- Police respond to crimes
- Faction hostility works
- Missions start and finish
- Dialogue advances correctly
- Cutscenes play and return control
- Interiors load
- Nightclubs function
- Fishing works
- Graffiti works
- Saves persist
- No duplicate unique characters spawn
- No missing critical assets
- No blocking exceptions
- No major camera glitches
- No broken mission dependencies

Create automated tests where possible and run playable end-to-end checks.

Record failures and fix them.

Do not declare the game complete with known critical gameplay blockers.

---

# 30. DEVELOPMENT EXECUTION RULES

You are responsible for executing the implementation, not merely planning it.

Follow these rules:

1. Inspect the existing repositories and Unity project.
2. Inventory completed features and reusable assets.
3. Identify missing systems.
4. Establish the required Unity architecture.
5. Migrate existing assets and functionality.
6. Implement missing gameplay systems.
7. Create story missions, dialogue, and cinematics.
8. Integrate all features into the same playable world.
9. Test and debug.
10. Produce macOS and Windows builds when the available environment permits.

This is one continuous game-development assignment.

You may organize tasks internally and use specialized subagents, but do not require the developer to issue separate prompts for each development phase.

Use parallel workstreams for independent tasks when supported.

Do not overwrite working features unnecessarily.

Do not repeatedly rebuild systems that already function.

Do not replace established lore with newly invented contradictory lore.

Do not delete existing playable characters.

Do not simplify the game into a small demonstration level.

Do not stop at a technical design document.

Do not create fake gameplay systems that merely display UI messages.

When assets are missing, use clearly identified temporary assets while implementing the actual gameplay logic.

Keep a persistent development status file with completed features, blockers, tests, and remaining work.

If the context window or execution session ends, leave a precise continuation checkpoint so another session can resume without repeating completed work.

---

# 31. DEFINITION OF DONE

SCALLYWAG NIGHTS is complete only when:

- The city is explorable.
- Every established district exists.
- All major playable characters function.
- Character campaigns contain playable missions.
- The main story has a beginning, middle, and ending.
- Cinematic cutscenes function.
- Dialogue systems function.
- NPCs inhabit and interact with the city.
- Faction conflicts occur.
- Police respond intelligently.
- Combat is playable and responsive.
- Vehicles function.
- Nightclubs function.
- Fishing and graffiti systems function.
- Interiors are accessible.
- The HUD and menus function.
- Game progression saves correctly.
- The game can be launched independently of the Unity Editor.
- Supported platform builds have been validated.
- Critical gameplay bugs have been resolved.
- No essential gameplay system is represented solely by a placeholder.

The target is a cohesive, enjoyable, complete game rather than a collection of disconnected systems.

---

# 32. BEGIN EXECUTION

Start immediately.

First inspect the existing Scallywag Nights repository, Unity project, available assets, and development environment.

Determine what already exists and what needs to be migrated or built.

Create and maintain an actionable internal implementation backlog.

Then begin implementing the complete game.

Do not ask me to choose development phases.

Do not respond with only a roadmap.

Do not stop after producing scripts that are not integrated into Unity.

Do not claim functionality that has not been tested.

Continue making measurable progress toward a complete, playable, cinematic open-world game.

**The objective is to turn Scallywag Nights into a real, downloadable Mac and Windows game with a complete world, characters, story, dialogue, cinematics, and functioning gameplay.**
