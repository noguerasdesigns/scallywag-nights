#!/usr/bin/env python3
"""Writes Assets/StreamingAssets/Story/story.json: campaigns, missions, conversations, cinematics, barks and world
events for Scallywag Nights: Miami 2099. Canon (who is who, who is allied) lives in canon_source.py / canon.json;
this file is the story told with it. All writing is original. Edit here and rerun:
    python3 Converter/story_source.py
Canon guardrails kept by this data (and enforced in code where possible):
  * Bully and Papo are God Tier, never targets, never beaten, Brickell stays theirs.
  * Big Bro leads the OT Boys; ThaiKy leads the Ocho Kings; Ben leads the Dragons; Chen hides what he wants.
  * Weston, Fi and Finley are rogues for hire; Damien is the Brickell Bay Butcher; ATF/DEA/FBI are outsiders.
  * The Port has no nightclub. Proph's yacht floats. Overtown never gets fixed.
Signature scenes (canon Part 10) -> cinematic ids:
  1 brothers_who_saved_miami  2 kings_of_brickell  3 retired_legend (Bully, born Omar)  4 beneath_the_city  5 hacker_prince
  6 ink_and_information  7 gone_fishing  8 special_delivery  9 king_of_overtown  10 blood_of_the_dragon
  11 silent_assassin  12 dogs_of_war  13 burned_operatives  14 brickell_bay_butcher  15 federal_eyes
  16 ai_commissioner  17 djs_empire  18 vibes
"""
import json, os

# ---------------------------------------------------------------- helpers
def line(speaker, text, id=None, next=None, choices=None):
    d = {"speaker": speaker, "text": text}
    if id: d["id"] = id
    if next: d["next"] = next
    if choices: d["choices"] = choices
    return d

def choice(text, next=None, flag=None, rep=None):
    d = {"text": text}
    if next: d["next"] = next
    if flag: d["flag"] = flag
    if rep: d["rep"] = [{"faction": f, "delta": v} for f, v in rep.items()]
    return d

def conv(id, lines):
    for i, l in enumerate(lines): l.setdefault("id", f"l{i}")
    return {"id": id, "lines": lines}

def sub(speaker, text, at, dur=4.0):
    return {"speaker": speaker, "text": text, "at": at, "dur": dur}

def shot(anchor=None, frm=(0, 3, -8), to=None, look=(0, 1.6, 0), duration=5, fov=50, lines=(), title=None, lookAt=None, fadeIn=False, fadeOut=False):
    d = {"from": list(frm), "to": list(to or frm), "look": list(look), "duration": duration, "fov": fov, "lines": list(lines), "fadeIn": fadeIn, "fadeOut": fadeOut}
    if anchor: d["anchor"] = anchor
    if title: d["title"] = title
    if lookAt: d["lookAt"] = lookAt
    return d

def actor(key, character, anchor, offset=(0, 0, 0), yaw=0, anim=None, hologram=False, moveTo=None, moveAt=0, moveSpeed=1.4):
    d = {"key": key, "character": character, "anchor": anchor, "offset": list(offset), "yaw": yaw, "hologram": hologram}
    if anim: d["anim"] = anim
    if moveTo: d.update(moveTo=list(moveTo), moveAt=moveAt, moveSpeed=moveSpeed)
    return d

def cine(id, actors, shots, next=None):
    d = {"id": id, "actors": actors, "shots": shots}
    if next: d["next"] = next
    return d

def obj(type, text, **kw):
    d = {"type": type, "text": text}; d.update(kw); return d

def close(key, speaker_lines, duration=7, side=1, fadeOut=False, fadeIn=False, title=None):
    """A close-up on one actor (front three-quarter), with subtitles."""
    return shot(None, (1.7 * side, 1.75, 2.3), (1.2 * side, 1.7, 1.7), (0, 1.55, 0), duration, 38, speaker_lines, lookAt=key, fadeOut=fadeOut, fadeIn=fadeIn, title=title)

def ots(key, speaker_lines, duration=7, fadeOut=False):
    """Over the shoulder of `key`, looking at whoever they face."""
    return shot(None, (-0.55, 1.75, -1.2), (-0.45, 1.72, -0.9), (0.6, 1.5, 3.5), duration, 42, speaker_lines, lookAt=key, fadeOut=fadeOut)

N = "New Miami"
# ---------------------------------------------------------------- cinematics
C = []

# 1 · The Brothers Who Saved Miami  (chains into 2)
C.append(cine("brothers_who_saved_miami", [
    actor("bob", "bob", "~yacht", (-4, 0, -14), 90, "talk"), actor("omar", "bully", "~yacht", (-2.6, 0, -13.2), 250, "talk"),
], [
    shot("tower", (1300, 60, -1300), (900, 40, -900), (0, 10, 0), 8, 45, [
        sub(N, "World War Four ended the old map. The ocean finished the job.", 0.8, 3.6),
        sub(N, "The Keys went first. Then the coast. Then most of Miami.", 4.6, 3.2)], title="2081 · THE WAR", fadeIn=True),
    shot("~yacht", (-12, 2.6, -24), (-9, 2.4, -19), (-3, 1.6, -13.5), 8, 40, [
        sub(N, "Two brothers got rich selling guns to the rebellion: Bob and Omar, the man New Miami now calls Bully.", 0.4, 3.6),
        sub("Bob", "Everybody's going to need walls, Omar. Big ones.", 4.2, 3.4)]),
    close("omar", [sub("Omar", "Then we sell them walls, too.", 0.3, 2.6),
                   sub(N, "They built the flood walls with war money. The water stopped at their line.", 3.0, 3.8)], 7, -1),
    shot("tower", (640, 140, -40), (480, 120, 120), (0, 40, 0), 7, 50, [
        sub(N, "Criminals. Profiteers. The men who saved Miami. All true at once.", 0.5, 4.2)]),
    shot("tower", (900, 160, -900), (520, 110, -560), (0, 60, 0), 6, 45, [
        sub(N, "Out of the Brotherhood came Scallywag Industries. Out of the flood came New Miami.", 0.4, 4.6)], title="NEW MIAMI · 2099"),
], next="kings_of_brickell"))

# 2 · The Kings of Brickell
C.append(cine("kings_of_brickell", [
    actor("bully", "bully", "skydeck:bar", (0, 0, 0), 0, "talk"), actor("papo", "papo", "skydeck:bar", (1.4, 0, 0.6), 220, "talk"),
    actor("blondie", "blondie", "skydeck:bar", (-1.8, 0, 1.6), 140), actor("coco", "coco", "skydeck:bar", (2.6, 0, 2.4), 210),
], [
    shot("~zone:1", (-160, 190, -260), (40, 150, -190), (0, 50, 0), 7, 50, [
        sub(N, "Brickell: the towers, the money, the law if you can call it that.", 0.6, 3.8)]),
    shot(None, (-3.2, 2.0, 3.6), (-2.0, 1.8, 2.6), (0, 1.6, 0), 9, 40, [
        sub(N, "Today it belongs to Bully and Papo. It always will.", 0.4, 3.2),
        sub("Bully", "Every gang down there thinks it's climbing. They're just walking up our stairs.", 3.8, 3.6),
        sub("Papo", "And we own the stairs.", 7.4, 1.6)], lookAt="bully"),
    shot("~zone:3", (0, 45, -110), (60, 22, -70), (0, 5, 0), 6, 55, [
        sub(N, "Overtown burns and stays burned. Downtown arms itself. Edgewater keeps its secrets.", 0.4, 4.6)]),
    shot("tower", (420, 200, 420), (480, 260, 480), (0, 90, 0), 5, 50, [], title="SCALLYWAG NIGHTS", fadeOut=True),
]))

# 3 · The Retired Legend
C.append(cine("retired_legend", [
    actor("me", "$player", "player"), actor("omar", "bully", "skydeck:bar", (0.5, 0, 1.2), 200, "talk"),
    actor("blondie", "blondie", "skydeck:bar", (-1.4, 0, 1.8), 150), actor("coco", "coco", "skydeck:bar", (1.8, 0, 2.4), 220),
], [
    shot("skydeck", (30, 14, 30), (14, 6, 14), (0, 1, 0), 5, 50, [], title="THE KING WHO WAS OMAR", fadeIn=True),
    close("omar", [sub("Bully", "People ask me how we got the police. They expect a gun story.", 0.3, 3.6),
                   sub("Bully", "It was a payroll story. Bobby's kids rewrote who signs the checks. The machines never noticed.", 4.1, 4.4)], 9),
    close("omar", [sub("Bully", "My brother still thinks in walls. Now he's digging under them. Me? I took the view, and the city that comes with it.", 0.3, 4.6)], 6, -1, fadeOut=True),
]))

# 4 · Beneath the City
C.append(cine("beneath_the_city", [
    actor("me", "$player", "player"), actor("bob", "bob", "player", (2.2, 0, 2.6), 220, "talk"),
], [
    shot(None, (-6, 4, -8), (-3, 2.6, -5), (0, 1, 0), 5, 50, [], title="BENEATH THE CITY", lookAt="bob", fadeIn=True),
    close("bob", [sub("Bob", "Under this street is a tunnel you can't see, and under that, another one.", 0.3, 3.8),
                  sub("Bob", "Waterproof, quiet, ours. When it's finished, a Scallywag can cross New Miami without ever seeing the sky.", 4.3, 4.6)], 9),
    close("bob", [sub("Bob", "Somebody's been walking off with my boring heads. Find them.", 0.3, 3.4)], 4.5, -1, fadeOut=True),
]))

# 5 · The Hacker Prince
C.append(cine("hacker_prince", [actor("me", "$player", "player")], [
    shot("tower", (180, 120, 140), (150, 95, 110), (0, 80, 0), 5, 50, [], title="THE HACKER PRINCE", fadeIn=True),
    close("me", [sub("Bobby", "Forty thousand cameras, eleven thousand drones, one police AI. And every one of them answers to my password.", 0.3, 5.2)], 6),
    close("me", [sub("Bobby", "Which is why somebody else trying my password tonight is a problem.", 0.3, 3.6)], 4.5, -1, fadeOut=True),
]))

# 6 · Ink and Information
C.append(cine("ink_and_information", [
    actor("me", "$player", "inside:Ink Circuit", (0, 0, 0), 180), actor("client", "otboy4", "inside:Ink Circuit", (0.2, 0, -1.4), 0, "talk"),
], [
    shot("~store:Ink Circuit", (-8, 5, -10), (-4, 3, -6), (0, 2, 0), 5, 50, [], title="INK AND INFORMATION", fadeIn=True),
    close("client", [sub("Client", "...so Big Bro says Overtown's too small for him now. Says Calle Ocho's next.", 0.3, 4.2)], 5.5),
    close("me", [sub("ThaiKy", "Hold still. Big Bro says a lot of things.", 0.3, 2.8),
                 sub("Client", "Thursday. Trucks. That's all I heard, I swear.", 3.4, 2.8)], 6.5, -1),
    close("me", [sub("ThaiKy", "(to himself) Thursday. Trucks. And now so do the Scallywags.", 0.3, 3.6)], 4.5, fadeOut=True),
]))

# 7 · Gone Fishing
C.append(cine("gone_fishing", [
    actor("me", "$player", "player"), actor("josh", "joshua", "player", (1.8, 0, 1.6), 220, "talk"),
], [
    shot("yacht", (40, 25, 40), (18, 8, 16), (0, 2, 0), 6, 50, [
        sub(N, "Proph: retired, rich, and always fishing.", 0.6, 3.0)], title="GONE FISHING", fadeIn=True),
    close("me", [sub("Proph", "Best part of the day. The water doesn't talk back.", 0.3, 3.2)], 4),
    close("josh", [sub("Robert", "Plane went over low at the marker twenty minutes ago. Something splashed.", 0.3, 3.8),
                   sub("Proph", "Then let's go see what's biting.", 4.4, 2.4)], 7.5, -1, fadeOut=True),
]))

# 8 · Special Delivery
C.append(cine("special_delivery", [
    actor("me", "$player", "player"), actor("proph", "proph", "player", (1.8, 0, 1.6), 220, "talk"),
], [
    shot("yacht", (-30, 12, 30), (-14, 5, 14), (0, 2, 0), 5, 50, [], title="SPECIAL DELIVERY", fadeIn=True),
    close("proph", [sub("Proph", "Sealed, dry, and nobody saw a thing. It's yours from here.", 0.3, 3.4)], 4.5),
    close("me", [sub("Robert", "Moving company, Proph. We move things. Says so right on the truck.", 0.3, 3.8)], 5, -1, fadeOut=True),
]))

# 9 · The King of Overtown
C.append(cine("king_of_overtown", [
    actor("me", "$player", "player"),
    actor("ot1", "otboy1", "player", (-1.6, 0, 3.4), 170), actor("ot2", "otgirl2", "player", (0.2, 0, 4.0), 180),
    actor("ot3", "otboy4", "player", (1.8, 0, 3.6), 195), actor("ot4", "otgirl3", "player", (3.0, 0, 2.6), 215),
], [
    shot("~zone:3", (-25, 30, -30), (-8, 8, -10), (0, 2, 0), 5, 55, [], title="THE KING OF OVERTOWN", fadeIn=True),
    shot(None, (0.6, 1.6, 7.5), (0.4, 1.7, 6.2), (0, 1.6, 0), 8, 45, [
        sub("Big Bro", "Look around. Nobody fixes Overtown. Nobody's coming to save it.", 0.3, 3.6),
        sub("Big Bro", "So we stop waiting. Little Havana first. Then Downtown. Then all of it.", 4.1, 3.6)], lookAt="me"),
    close("me", [sub("Big Bro", "Bully and Papo had their turn. New Miami needs a king who still bleeds.", 0.3, 4.2)], 5.5, fadeOut=True),
]))

# 10 · Blood of the Dragon
C.append(cine("blood_of_the_dragon", [
    actor("me", "$player", "player"), actor("ben", "ben", "player", (2.6, 0, 2.2), 230, "talk"), actor("lt", "dragon2", "player", (3.6, 0, 0.8), 270, "talk"),
], [
    shot("~zone:4", (30, 45, -40), (12, 12, -16), (0, 2, 0), 5, 50, [], title="BLOOD OF THE DRAGON", fadeIn=True),
    close("ben", [sub("Ben", "The old man ran this family like a temple. Slow. Proud. Soft.", 0.3, 3.6),
                  sub("Ben", "A family needs teeth. So I became the teeth.", 4.1, 2.8)], 7.5),
    close("me", [sub("Ben", "Boy. The tea is cold.", 0.3, 2.0), sub("Chen", "Yes, sir. Right away, sir.", 2.6, 2.2)], 5.5, -1),
    shot(None, (0.25, 1.62, 0.9), (0.2, 1.62, 0.75), (0, 1.62, 0), 3.5, 28, [], lookAt="me", fadeOut=True),
]))

# 11 · The Silent Assassin
C.append(cine("silent_assassin", [
    actor("me", "$player", "player"), actor("g1", "dog2", "player", (0.6, 0, 6.5), 180), actor("g2", "dog3", "player", (-3.5, 0, 9), 90),
], [
    shot("~zone:2", (-30, 26, -30), (-10, 9, -12), (0, 2, 0), 5, 50, [], title="THE SILENT ASSASSIN", fadeIn=True),
    shot(None, (5, 2.2, 7), (4, 2.0, 5), (0, 1.0, 4), 6, 45, [
        sub(N, "Twelve guards. Four cameras. Two dogs that don't bark anymore.", 0.4, 3.6),
        sub(N, "Nobody will ever say they saw him.", 4.2, 1.8)], lookAt="me"),
    close("me", [sub("Ninja", "...", 0.5, 1.5)], 3, -1, fadeOut=True),
]))

# 12 · Dogs of War
C.append(cine("dogs_of_war", [
    actor("me", "$player", "player"), actor("d2", "dog2", "player", (-1.2, 0, -1.4), 0), actor("d3", "dog3", "player", (1.3, 0, -1.6), 0),
    actor("d4", "dog4", "player", (0, 0, -2.8), 0),
], [
    shot("~zone:2", (40, 60, -60), (15, 18, -25), (0, 2, 0), 5, 50, [], title="DOGS OF WAR", fadeIn=True),
    shot(None, (0.8, 1.7, 3.2), (0.6, 1.7, 2.5), (0, 1.5, -1), 7, 42, [
        sub("Dogs Commander", "Dragons are sitting on a warehouse of rifles in Edgewater. They think the war's over.", 0.3, 4.0),
        sub("Dogs Commander", "Two teams. Breach, clear, load, gone. We don't steal from them, we liberate.", 4.5, 3.4)], lookAt="me", fadeOut=True),
]))

# 13 · The Burned Operatives
C.append(cine("burned_operatives", [
    actor("me", "$player", "player"), actor("fi", "fi", "player", (1.6, 0, 1.4), 225, "talk"), actor("fin", "finley", "player", (-1.6, 0, 1.6), 140, "talk"),
    actor("client", "scallywag", "player", (0.2, 0, 3.4), 180, "talk"),
], [
    shot("~zone:5", (-30, 40, -40), (-12, 14, -18), (0, 2, 0), 5, 50, [], title="THE BURNED OPERATIVES", fadeIn=True),
    close("client", [sub("Client", "My brother runs a warehouse. The Dogs took it, and him, and nobody will touch them.", 0.3, 4.4)], 5),
    close("me", [sub("Weston", "When you're burned, you don't get backup. You get whatever's in the trunk.", 0.3, 3.8),
                 sub("Fi", "And what's in my trunk is extremely effective.", 4.3, 2.6)], 7.5),
    close("fin", [sub("Finley", "I know a guy who knows the guy who sells the Dogs their coffee. We'll be inside by lunch.", 0.3, 4.2)], 5, -1, fadeOut=True),
]))

# 14 · The Brickell Bay Butcher
C.append(cine("brickell_bay_butcher", [actor("me", "$player", "player")], [
    shot("~zone:1", (-20, 22, 30), (-6, 4, 12), (0, 2, 0), 5, 50, [], title="THE BRICKELL BAY BUTCHER", fadeIn=True),
    close("me", [sub("Damien Morgan", "Good morning, Mrs. Ortiz. Yes, the bay is lovely today.", 0.3, 3.0),
                 sub(N, "Damien Morgan: polite neighbour, punctual employee, forgettable face.", 3.6, 3.6)], 7.5),
    close("me", [sub(N, "The news has another name for him.", 0.3, 2.4),
                 sub("Damien Morgan", "Everyone has a routine. You learn it, you wait, and the routine does the rest.", 2.9, 4.0)], 7.5, -1, fadeOut=True),
]))

# 15 · Federal Eyes  (world event: after Proph's drop and Robert's delivery)
C.append(cine("federal_eyes", [
    actor("fbi", "fbi", "~port", (-30, 0, 20), 60, "talk"), actor("dea", "dea", "~port", (-28.6, 0, 20.8), 240, "talk"),
], [
    shot("~port", (-60, 30, 0), (-40, 10, 12), (-29, 2, 20), 6, 50, [
        sub(N, "Some people in New Miami don't take Scallywag money.", 0.5, 3.4)], title="FEDERAL EYES", fadeIn=True),
    close("dea", [sub("DEA Agent", "Cartel plane over the bay, Tuesday. A yacht 'fishing' under it. A moving truck in Overtown by dinner.", 0.3, 5.2)], 6),
    close("fbi", [sub("Special Agent Snatchem", "And not one police unit within a mile of any of it. The machines didn't miss it. They were told to.", 0.3, 4.8),
                  sub("Special Agent Snatchem", "Find out who wrote the order.", 5.4, 2.2)], 8, -1, fadeOut=True),
]))

# 16 · The AI Commissioner
C.append(cine("ai_commissioner", [
    actor("holo", "cyborg", "~port", (6, 0, 0), 90, hologram=True), actor("me", "$player", "player"),
], [
    shot("~port", (-40, 26, -30), (-20, 12, -14), (6, 3, 0), 6, 50, [
        sub(N, "Port of Miami: drone foundries, mech bays, deployment ships. No people.", 0.5, 4.2)], title="THE AI COMMISSIONER", fadeIn=True),
    shot(None, (-7, 3.5, 6), (-4, 2.2, 4), (0, 1.6, 0), 8, 45, [
        sub("AI Police Commissioner", "Every street in New Miami is observed. Order is maintained.", 0.4, 3.4),
        sub("AI Police Commissioner", "Anomaly logged: an unregistered user is reading my patrol orders.", 4.2, 3.4)], lookAt="holo", fadeOut=True),
]))

# 17 · The DJ's Empire
C.append(cine("djs_empire", [actor("me", "$player", "player"), actor("dj", "dj", "player", (2.0, 0, 2.2), 220, "talk")], [
    shot("~store:Club Space", (-20, 22, 30), (-6, 4, 12), (0, 2, 0), 5, 50, [], title="THE DJ'S EMPIRE", fadeIn=True),
    close("dj", [sub("The DJ", "Every club in this city runs on two things: my music, and what I sell between songs.", 0.3, 4.2),
                 sub("The DJ", "Somebody's selling in Overtown who isn't me. Find them. Bring me a name.", 4.8, 3.6)], 9, fadeOut=True),
]))

# 18 · Vibes
C.append(cine("vibes", [actor("me", "$player", "player")], [
    shot("~zone:3", (-25, 30, -30), (-8, 6, -10), (0, 2, 0), 5, 55, [], title="VIBES", fadeIn=True),
    shot(None, (0, 9, -6), (0, 7, -4), (0, 1.4, 1.5), 4.5, 45, [sub(N, "A police drone sweeps the block. It logs everything it sees.", 0.4, 3.4)], lookAt="me"),
    close("me", [sub("The Artist", "Good. Log this.", 0.3, 2.0),
                 sub("The Artist", "One hundred walls. When I'm done, nobody in New Miami will be able to look away from my name.", 2.6, 4.4)], 7.5, fadeOut=True),
]))

# ---- mission endings / short beats ----
C.append(cine("bb_01_end", [actor("me", "$player", "player")], [close("me", [
    sub("Dre", "Overtown pays you now. All of it.", 0.3, 2.6), sub("Big Bro", "Overtown was always mine. Now the money knows it too.", 3.1, 3.2)], 7, fadeOut=True)]))
C.append(cine("bb_02_end", [actor("me", "$player", "player")], [close("me", [
    sub("Big Bro", "ThaiKy's trucks, my garage. Tell Calle Ocho the tax went up.", 0.3, 3.6),
    sub("Dre", "And Brickell? They're Scallywag trucks too, Bro.", 4.1, 2.6), sub("Big Bro", "Then Brickell can come ask for them.", 6.9, 2.4)], 9.5, fadeOut=True)]))
C.append(cine("th_01_end", [actor("me", "$player", "player")], [close("me", [
    sub("ThaiKy", "Big Bro wants Calle Ocho. He'll have to come through my chair first.", 0.3, 3.8),
    sub("ThaiKy", "Send word to Bobby: OT Boys are moving on Scallywag routes.", 4.3, 3.2)], 8, fadeOut=True)]))
C.append(cine("pr_01_end", [actor("me", "$player", "player")], [
    shot("skydeck", (30, 25, 30), (12, 10, 12), (0, 1, 0), 6, 50, [
        sub("Robert", "Twenty bales on the quay, one box truck, four neighbourhoods. Moving company. We move things.", 0.5, 4.5)], fadeOut=True)]))
C.append(cine("jo_01_end", [actor("me", "$player", "player")], [close("me", [
    sub("Robert", "Twenty bales, four neighbourhoods, one empty truck, and Big Bro still doesn't have any of it. Delivered, signed for, forgotten.", 0.3, 4.6)], 4.5, fadeOut=True)]))
C.append(cine("we_01_end", [actor("me", "$player", "player"), actor("holo", "cyborg", "player", (2.2, 0, 2.2), 225, hologram=True)], [
    shot(None, (-1.5, 1.9, -2.5), (-1.2, 1.8, -1.8), (0, 1.6, 0), 9, 40, [
        sub("AI Police Commissioner", "Citizen Weston. Your removal of unlicensed weapons has been logged.", 0.3, 3.6),
        sub("AI Police Commissioner", "So has the fact that the Dogs bought those rifles from one of my own deployment ships.", 4.0, 3.8),
        sub("Weston", "Somebody's selling you out, Commissioner. I'd find out who.", 8.0, 1.0)], lookAt="holo", fadeOut=True)]))
C.append(cine("ar_01_end", [actor("me", "$player", "player")], [close("me", [
    sub("The Artist", "Three down. Ninety-seven to go. The drones can keep the photos.", 0.3, 3.8)], 4.5, fadeOut=True)]))
C.append(cine("ar_02_end", [actor("me", "$player", "player")], [close("me", [
    sub("The Artist", "VIBES on Dogs turf. Now they know my name in Downtown too.", 0.3, 3.6)], 4.5, fadeOut=True)]))
C.append(cine("rn_01_end", [actor("me", "$player", "player")], [close("me", [
    sub("The Fugitive", "One name off the list. Still breathing. That's the only score that matters.", 0.3, 4.2)], 5, fadeOut=True)]))
C.append(cine("dm_01_end", [actor("me", "$player", "player")], [close("me", [
    sub(N, "Marcus Hale missed his Thursday collections. Then his Friday ones.", 0.3, 3.6),
    sub("Damien Morgan", "The bay keeps its own counsel. So do I.", 4.1, 2.8)], 7.5, fadeOut=True)]))
C.append(cine("ch_01_end", [actor("me", "$player", "player")], [close("me", [
    sub("Chen", "(quietly) He called it 'the old man's mistake'. He laughed.", 0.3, 3.4),
    sub("Chen", "Errands. Smiles. Tea. Not yet.", 4.0, 2.6)], 7, fadeOut=True)]))
C.append(cine("ni_01_end", [actor("me", "$player", "player")], [close("me", [
    sub(N, "Downtown woke up one quartermaster short and nobody could say why.", 0.3, 3.8)], 4.5, fadeOut=True)]))
C.append(cine("dg_01_end", [actor("me", "$player", "player")], [close("me", [
    sub("Dogs Commander", "Rifles loaded, Dragons bleeding, and not a scratch on us. Next time we take a street.", 0.3, 4.2)], 5, fadeOut=True)]))
C.append(cine("bo_01_end", [actor("me", "$player", "player")], [close("me", [
    sub("Bobby", "Found the other password. It's not a gang. The access traces to a federal task force.", 0.3, 4.4),
    sub("Bobby", "Tell Bully and Papo the feds are reading the police. Politely.", 5.0, 3.0)], 8.5, fadeOut=True)]))
C.append(cine("dj_side_end", [actor("me", "$player", "player")], [close("me", [
    sub("The DJ", "OT dealers in my clubs. Big Bro's people. Of course it is.", 0.3, 3.4)], 4.5, fadeOut=True)]))
C.append(cine("bob_side_end", [actor("me", "$player", "player")], [close("me", [
    sub("Bob", "The controller's back, the tunnel's dry, and the Dogs know where the edge of my patience is.", 0.3, 4.4)], 5, fadeOut=True)]))
# world event: the Dogs' raid lands on Ben's desk (Chen is serving the tea)
C.append(cine("dogs_raid_fallout", [actor("ben", "ben", "~zone:4", (0, 0, 0), 0, "talk"), actor("chen", "chen", "~zone:4", (1.6, 0, 1.4), 220)], [
    shot("~zone:4", (30, 45, -40), (12, 12, -16), (0, 2, 0), 4, 50, [], title="EDGEWATER", fadeIn=True),
    close("ben", [sub("Ben", "The Dogs took a whole armoury and nobody saw them come. Somebody let them in.", 0.3, 4.2),
                  sub("Ben", "When I find who, they'll join the old man.", 4.8, 2.6)], 8),
    shot(None, (0.25, 1.62, 0.9), (0.2, 1.62, 0.75), (0, 1.62, 0), 3, 28, [], lookAt="chen", fadeOut=True),
]))
C.append(cine("ochos_answer", [actor("thaiky", "thaiky", "inside:Ink Circuit", (0, 0, 0), 180, "talk")], [
    close("thaiky", [sub("ThaiKy", "Big Bro hit my trucks. Overtown will hear from Little Havana tonight.", 0.3, 3.8),
                     sub("ThaiKy", "And Brickell will hear about Big Bro.", 4.3, 2.4)], 7.5, fadeIn=True, fadeOut=True, title="LITTLE HAVANA"),
]))

# ---------------------------------------------------------------- conversations
V = [
    conv("bb_dre", [
        line("Dre", "Big Bro. Half the corners paid this week. The other half say Outlanders are squatting the stash house and they ain't moving."),
        line("Big Bro", "Outlanders in my building?", choices=[
            choice("\"Then we clear it and every corner sees us do it.\"", None, "bb_public", {"ot-boys": 5}),
            choice("\"Quiet. Clear it, take the box, let the rumour do the work.\"", None, "bb_quiet")]),
        line("Dre", "The bar at {at:~store:Cobalt Quarter Neighborhood Bar 014} first, the owner's two weeks behind. Then the stash house."),
    ]),
    conv("bb_owner", [
        line("Bar owner", "Big Bro, I swear, Thursday -"),
        line("Big Bro", "It's always Thursday. Today it's today."),
        line("Bar owner", "Okay. Okay. It's in the register. All of it."),
    ]),
    conv("bb_raid", [
        line("Dre", "ThaiKy's people move product off a truck behind Calle Eight Market, {at:~store:Calle Eight Market}. Scallywag product."),
        line("Big Bro", "Ocho Kings guarding Scallywag trucks. In my city.", choices=[
            choice("\"We take the trucks. All of them.\"", None, "bb_greedy", {"ocho-kings": -15}),
            choice("\"We take the cargo and leave ThaiKy a message.\"", None, "bb_message", {"ocho-kings": -10, "ot-boys": 5})]),
        line("Dre", "Bully's people won't like it."),
        line("Big Bro", "Bully's people aren't here."),
    ]),
    conv("th_client", [
        line("ThaiKy", "You were saying. About Thursday."),
        line("Client", "I didn't say Thursday. Did I say Thursday?"),
        line("ThaiKy", "You said Thursday, trucks, and Big Bro. The needle doesn't lie. Neither should you.", choices=[
            choice("\"Relax. This stays between you and my chair.\"", None, "th_gentle", {"ocho-kings": 5}),
            choice("\"Who else is coming with him?\"", None, "th_press")]),
        line("Client", "Crew of five. Tonight, not Thursday. Behind Calle Eight Market, {at:~store:Calle Eight Market}. Please don't tell him it was me."),
        line("ThaiKy", "Tell who? I'm just a tattoo artist."),
    ]),
    conv("pr_josh", [
        line("Robert", "Rods are rigged. Cooler's empty. The plane dropped twenty bales off the channel an hour ago."),
        line("Proph", "Then we fish like we mean it. If a federal drone is watching, it sees a rich man catching snapper."),
        line("Robert", "And if it's watching closely?", choices=[
            choice("\"It sees a rich man catching a lot of snapper.\"", None, "pr_cover"),
            choice("\"Then it gets bored first. We're patient.\"", None, "pr_patient", {"scallywags": 5})]),
        line("Robert", "I'll take the helm and run us out. You fish off the stern: E to cast, strike when it bites. When we're over the drop, cast at the bales and reel them in."),
    ]),
    conv("pr_handoff", [
        line("Proph", "Twenty bales, two snapper, and not a grey boat on the horizon. Another good day on the water."),
        line("Robert", "Best haul this month. Dry, tagged and stacked like a Coast Guard photo, except nobody's taking the photo."),
        line("Proph", "Same split as always. Bully's people first, then the neighbourhoods."),
        line("Robert", "Then I'll deliver them. Truck's on the quay. Overtown, Little Havana, Downtown, Edgewater: five bales a stop, home by sunrise."),
        line("Proph", "Drive like your grandmother. I'm going back out, I'm still two species short of the list."),
    ]),
    conv("jo_proph", [
        line("Proph", "It came up dry. Feels like it's worth more than the yacht."),
        line("Robert", "Who's buying?"),
        line("Proph", "Big Bro's people, at the bar on {at:~store:Cobalt Quarter Neighborhood Bar 014}. Cash on the counter. Scallywags get their cut either way."),
        line("Robert", "And the cops?", choices=[
            choice("\"Cops don't stop a Scallywag truck.\"", None, "jo_bold"),
            choice("\"I'll drive like my grandmother.\"", None, "jo_careful")]),
        line("Proph", "It's not the cops I'm worried about. Stay off the radar anyway, no heat, Robert."),
    ]),
    conv("jo_buyer", [
        line("OT buyer", "Moving company?"),
        line("Robert", "Five boxes of Thursday. Sign here, here, and here."),
        line("OT buyer", "Five. And how many more in the back of that truck?"),
        line("Robert", "Enough for everybody who paid for them.", choices=[
            choice("\"(Smile. Close the roll door.)\"", None, "jo_closed"),
            choice("\"Tell Big Bro the rest is spoken for.\"", None, "jo_spoken", {"ot-boys": -5})]),
        line("OT buyer", "Big Bro's gonna love that. Drive safe, mover."),
    ]),
    conv("jo_ocho", [
        line("Lalo", "Robert. ThaiKy said you'd come by with the truck."),
        line("Robert", "Five, tagged pink, dry as a church."),
        line("Lalo", "Calle Ocho thanks the Scallywags. And Robert: a black OT car came in right behind you. Four of them, sitting on the corner, looking at your truck."),
        line("Robert", "I'm a moving company. Nobody fights the moving company."),
        line("Lalo", "Big Bro doesn't want a fight. He wants the whole load. Watch your truck."),
    ]),
    conv("jo_dj", [
        line("The DJ", "You're early. I like early."),
        line("Robert", "Five for the clubs. The rest is spoken for."),
        line("The DJ", "Everything in this city is spoken for. Leave them by the booth door."),
    ]),
    conv("jo_bodega", [
        line("Bodega owner", "In the back, behind the plantains. Nobody counts plantains."),
        line("Robert", "That's the last five. Truck's empty, I'm going home."),
        line("Bodega owner", "Drive safe. Edgewater sleeps light."),
    ]),
    conv("we_witness", [
        line("Fi", "Two Dogs by the van at {at:~store:Club Space} are talking about tonight. Get close. Don't get seen."),
        line("Finley", "I'll be on the roof eating something. Professionally."),
    ]),
    conv("we_brother", [
        line("The brother", "You're not Dogs. Who sent you?"),
        line("Weston", "Your sister. Can you run?"),
        line("The brother", "For you? I can fly."),
        line("Fi", "Lovely. Fly that way. Now."),
    ]),
    conv("we_overheard", [
        line("Dog", "Rifles came off the deployment ship this morning. Police-grade."),
        line("Dog", "From the Commissioner's own ship? Who signed that off?"),
        line("Dog", "Same guy who signs everything. Don't ask. We hit the Dragons' armoury after, while they're still counting."),
        line("Dog", "And the hostage?"),
        line("Dog", "In the warehouse with the crates. Nobody's coming for him."),
    ]),
    conv("rn_brief", [
        line("Broker", "You know the rules of a Red Notice list."),
        line("The Fugitive", "Every name, no second tries, no funeral for us."),
        line("Broker", "And two names that are never on any list in this city, for any price."),
        line("The Fugitive", "Bully and Papo. I can read."),
        line("Broker", "First name: an Outlander chief camped out past {at:outskirts}, taking people off the highway. Guarded. Unstable.", choices=[
            choice("\"Unstable I can work with.\"", None, "rn_cool"),
            choice("\"Double the fee for 'unstable'.\"", None, "rn_greedy")]),
        line("Broker", "Die and the list wins. Don't let the list win."),
    ]),
    conv("dm_overheard", [
        line("Marcus Hale", "She'll pay. They always pay when you visit the kids' school."),
        line("Hired muscle", "Same time Thursday?"),
        line("Marcus Hale", "Same time every Thursday. Collections, then the bayside lot by {at:~yacht}, alone. I like the quiet."),
        line("Hired muscle", "You sure you don't want us there?"),
        line("Marcus Hale", "Who in Brickell would touch me?"),
    ]),
    conv("ch_contact", [
        line("Auntie Lin", "Ben's errand boy. You're late."),
        line("Chen", "Sorry, auntie. The bridge was busy."),
        line("Auntie Lin", "You have your father's face. Did anyone ever tell you that?", choices=[
            choice("\"No. Nobody talks about him.\"", None, "ch_quiet"),
            choice("\"(Say nothing. Bow.)\"", None, "ch_bow")]),
        line("Auntie Lin", "Hm. Smart boy. The elders sit by the water at {at:~store:Solstice Signal Neighborhood Bar 216}. Ben wants their answer. Don't interrupt them, just listen for it."),
    ]),
    conv("ch_overheard", [
        line("Elder", "Ben asks for our answer again."),
        line("Elder", "Our answer is what it was the night the old man died. We are loyal to whoever is still alive."),
        line("Elder", "The boy who carries his tea has the old man's walk."),
        line("Elder", "Then let us hope Ben never watches him walk."),
    ]),
    conv("ch_ben", [
        line("Ben", "Well?"),
        line("Chen", "The elders say they are loyal, sir.", choices=[
            choice("\"(Keep your eyes down.)\"", None, "ch_obedient"),
            choice("\"(Hold his gaze, a moment too long.)\"", None, "ch_risk")]),
        line("Ben", "Loyal. Good. Bring tea."),
    ]),
    conv("dg_brief", [
        line("Dogs Commander", "Dragons have rifles stacked behind the gun shop at {at:~store:Ember Tide Gun Shop 092} like it's a museum."),
        line("Dog", "Rules of engagement?"),
        line("Dogs Commander", "Anything in red armour is hostile. Anything with a trigger is ours."),
    ]),
    conv("bo_brief", [
        line("Bobby", "The intrusion came in through three camera nodes on the Port perimeter. Old hardware, my favourite kind."),
        line("Bobby", "I patch them by hand, the trace runs back to whoever's knocking. Police units sweep that fence, so no noise.", choices=[
            choice("\"I'll be a ghost.\"", None, "bo_ghost"),
            choice("\"If they see me, they see a Scallywag. They work for us.\"", None, "bo_bold", {"police": -5})]),
        line("Bobby", "They work for the money. Tonight somebody else might be paying."),
    ]),
    conv("dj_brief", [
        line("The DJ", "You want the job or the speech?"),
        line("The DJ", "Job, then. Two dealers working Overtown with somebody else's product, around {at:~store:Cobalt Quarter Neighborhood Bar 014}. Find where they talk business."),
    ]),
    conv("dj_overheard", [
        line("Dealer", "DJ's tax is too high. Big Bro says we sell our own now."),
        line("Dealer", "In the DJ's clubs? That's suicide."),
        line("Dealer", "Big Bro says the DJ needs Overtown more than Overtown needs her."),
    ]),
    conv("bob_hello", [
        line("Bob", "You're the one my brother says doesn't ask questions."),
        line("Bob", "Good. Somebody's lifting my tunnel equipment and the Dogs are wearing it. Last seen at the garage on {at:~store:Velvet Pulse Auto Repair Garage 024}."),
    ]),
]

barks = [
    {"id": "combat", "lines": ["Put him down!", "Flank left!", "You picked the wrong street!", "Reloading, cover me!", "He's behind the car!"]},
    {"id": "alarm", "lines": ["Hey! Who's there?", "Intruder!", "Contact! Wake everybody up!", "Something's wrong, eyes up!"]},
    {"id": "companion", "lines": ["Contact front.", "I've got the one on the left.", "Moving up.", "Watch your corner.", "Target down."]},
]

# ---------------------------------------------------------------- campaigns
OT_BAR = "~store:Cobalt Quarter Neighborhood Bar 014"
campaigns = [
    {"id": "bigbro", "title": "Rise of Big Bro", "lead": "bigbro", "tagline": "Overtown first. Then New Miami.", "startAnchor": "~zone:3", "intro": "king_of_overtown",
     "bio": "Leader of the OT Boys. Big Bro wants every corner in the city, starting with the Ocho Kings', and he knows exactly who sits above him.", "missions": ["bb_01", "bb_02"]},
    {"id": "thaiky", "title": "Ink and Information", "lead": "thaiky", "tagline": "The chair hears everything.", "startAnchor": "~store:Ink Circuit", "intro": "ink_and_information",
     "bio": "Leader of the Ocho Kings and a Scallywag. His tattoo shop in Little Havana is the best intelligence operation in the city.", "missions": ["th_01"]},
    {"id": "proph", "title": "King of the Water", "lead": "proph", "tagline": "Fishing is the cover. The water is the business.", "startAnchor": "yacht", "intro": "gone_fishing",
     "bio": "Retired Scallywag with a mega yacht and a life list of fish. The cartel planes drop their cargo into his water, and Proph is always out fishing.", "missions": ["pr_01"]},
    {"id": "joshua", "title": "Special Delivery", "lead": "joshua", "tagline": "Moving company. We move things.", "startAnchor": "~yacht", "intro": "special_delivery",
     "bio": "Proph's partner on land. Whatever comes out of the water leaves the quay in Robert's moving truck.", "missions": ["jo_01"]},
    {"id": "weston", "title": "Burned in Miami", "lead": "spy", "tagline": "No backup. No allegiance. Just the job.", "startAnchor": "~zone:5", "intro": "burned_operatives", "companions": ["fi", "finley"],
     "bio": "A disavowed operative working for whoever needs him, with Fi and Finley at his side. No faction owns them.", "missions": ["we_01"]},
    {"id": "damien", "title": "The Brickell Bay Butcher", "lead": "damien", "tagline": "Learn the routine. The routine does the rest.", "startAnchor": "~zone:1", "intro": "brickell_bay_butcher",
     "bio": "A polite, forgettable man with an ordinary job, and a second life the city only knows by its nickname.", "missions": ["dm_01"]},
    {"id": "artist", "title": "Vibes Across Miami", "lead": "artist", "tagline": "One hundred walls. One name.", "startAnchor": "~zone:3", "intro": "vibes",
     "bio": "The Artist wants to be the most recognised name on New Miami's walls. Every tag is saved; the drones are watching.", "missions": ["ar_01", "ar_02"]},
    {"id": "rednotice", "title": "Red Notice", "lead": "rednotice", "tagline": "Every name on the list. Don't die.", "startAnchor": "outskirts", "intro": None, "noDeath": True,
     "targets": ["outlander1", "dog1", "ben", "bigbro"],
     "bio": "A contract crew with one rule: finish every eligible leader on the list without dying once. Bully and Papo are never on it.", "missions": ["rn_01"]},
    {"id": "chen", "title": "Blood of the Dragon", "lead": "chen", "tagline": "Errands. Smiles. Tea. Not yet.", "startAnchor": "~zone:4", "intro": "blood_of_the_dragon",
     "bio": "A Dragons errand boy. Ben killed his father and took the family. Chen knows, and must never let it show.", "missions": ["ch_01"]},
    {"id": "ninja", "title": "Silent Dragon", "lead": "ninja", "tagline": "Nobody will say they saw him.", "startAnchor": "~zone:2", "intro": "silent_assassin",
     "bio": "The Dragons' assassin and the quietest man in the game: guards notice him at a third of the usual speed, and he makes no sound.", "missions": ["ni_01"]},
    {"id": "dogs", "title": "Dogs of War", "lead": "dog1", "tagline": "Raid. Load. Gone.", "startAnchor": "~zone:2", "intro": "dogs_of_war", "companions": ["dog2", "dog3"],
     "bio": "Ex-military militia running Downtown, raiding every rival armoury they can find on the way to taking the whole city.", "missions": ["dg_01"]},
    {"id": "bobby", "title": "The Hacker Prince", "lead": "bobbybeyond", "tagline": "Every camera answers to him. Almost.", "startAnchor": "tower", "intro": "hacker_prince",
     "bio": "Bob and Bully's protégé, director of the Scallywag Network. He helped take the police; now someone is trying to take it from him.", "missions": ["bo_01"]},
]

# ---------------------------------------------------------------- missions
missions = [
    # ---- Big Bro ----
    {"id": "bb_01", "campaign": "bigbro", "category": "story", "title": "Overtown Pays", "description": "Make every corner of Overtown pay Big Bro, starting with the bar and the stash house.", "rewardCash": 450,
     "rep": [{"faction": "ot-boys", "delta": 10}, {"faction": "outlanders", "delta": -10}], "onComplete": "bb_01_end", "objectives": [
        obj("talk", "Meet Dre on the block", anchor="~zone:3", npc="otboy1", npcName="Dre", conversation="bb_dre"),
        obj("talk", "Collect from the bar owner", anchor="inside:Cobalt Quarter Neighborhood Bar 014", npc="scallywag", npcName="Bar owner", conversation="bb_owner"),
        obj("kill", "Clear the Outlanders out of the stash house", anchor="~zone:3", faction="outlanders", chars=["outlander2", "outlander3", "outlander4"], count=4),
        obj("collect", "Take the cash box", anchor="~zone:3", label="the cash box"),
        obj("goto", "Bring it back to Dre", anchor="~zone:3", radius=8)]},
    {"id": "bb_02", "campaign": "bigbro", "category": "faction", "title": "Raid on Calle Ocho", "description": "Hit the Ocho Kings' truck behind Calle Eight Market and take the Scallywag cargo.", "rewardCash": 700,
     "rep": [{"faction": "ocho-kings", "delta": -15}, {"faction": "ot-boys", "delta": 10}, {"faction": "scallywags", "delta": -5}], "onComplete": "bb_02_end", "objectives": [
        obj("talk", "Get the plan from Dre", anchor="~zone:3", npc="otboy1", npcName="Dre", conversation="bb_raid"),
        obj("goto", "Get to Little Havana", anchor="~store:Calle Eight Market", radius=35),
        obj("kill", "Take out the Ocho Kings guarding the truck", anchor="~store:Calle Eight Market", faction="ocho-kings", chars=["ochoking1", "ochoking2", "ochoking3", "ochoking4"], count=5),
        obj("collect", "Grab the cargo", anchor="~store:Calle Eight Market", label="the cargo"),
        obj("escape", "Get out of Little Havana", radius=300)]},
    # ---- ThaiKy ----
    {"id": "th_01", "campaign": "thaiky", "category": "investigation", "title": "The Chair Hears Everything", "description": "A client talks too much in ThaiKy's chair. Big Bro is coming for Calle Ocho tonight.", "rewardCash": 500,
     "rep": [{"faction": "ocho-kings", "delta": 10}, {"faction": "ot-boys", "delta": -15}, {"faction": "scallywags", "delta": 5}], "onComplete": "th_01_end", "objectives": [
        obj("talk", "Finish the tattoo, and the conversation", anchor="inside:Ink Circuit", npc="otboy4", npcName="Client", conversation="th_client"),
        obj("goto", "Get behind Calle Eight Market before the OT Boys", anchor="~store:Calle Eight Market", radius=25),
        obj("kill", "Stop the OT Boys raid", anchor="~store:Calle Eight Market", faction="ot-boys", chars=["otboy1", "otgirl2", "otboy4", "otgirl3"], count=5),
        obj("goto", "Back to the shop", anchor="~store:Ink Circuit", radius=6)]},
    # ---- Proph ----
    {"id": "pr_01", "campaign": "proph", "category": "maritime", "title": "Gone Fishing", "description": "Robert pilots the yacht out into the bay. Fish like a retiree, then reel in the cartel's twenty floating bales like a Scallywag.", "rewardCash": 600,
     "rep": [{"faction": "scallywags", "delta": 5}], "onComplete": "pr_01_end", "playAs": "joshua", "objectives": [
        obj("talk", "Talk to Robert on deck", anchor="yacht", npc="joshua", npcName="Robert", conversation="pr_josh"),
        obj("fish", "Catch two fish for the cover story (face the water, E to cast)", count=2),
        obj("retrieve", "Robert has stopped over the drop: cast at the floating bales and reel in all 20", count=20),
        obj("dock", "Robert brings her back to the HQ marina"),
        obj("talk", "Step off onto the dock with Robert", anchor="~yacht", npc="joshua", npcName="Robert", conversation="pr_handoff")]},
    # ---- Robert ----
    {"id": "jo_01", "campaign": "joshua", "category": "delivery", "title": "Moving Day", "description": "Twenty bales off Proph's boat, one box truck, four neighbourhoods. Nobody shoots the mover, but the OT Boys want the whole load.", "rewardCash": 1200,
     "rep": [{"faction": "scallywags", "delta": 10}, {"faction": "ot-boys", "delta": 5}, {"faction": "ocho-kings", "delta": 5}], "onComplete": "jo_01_end", "objectives": [
        obj("truck", "Your box truck is on the quay", anchor="~yacht"),
        obj("load", "Load the twenty bales into the truck, five at a time", anchor="~yacht", count=4),
        obj("goto", "Drive the truck to Overtown (F to get in)", anchor=OT_BAR, radius=30, item="drive"),
        obj("collect", "Take five bales off the back of the truck", anchor="truck", label="five bales"),
        obj("talk", "Deliver them to Big Bro's man", anchor=OT_BAR, npc="otboy4", npcName="OT buyer", conversation="jo_buyer"),
        obj("goto", "Drive to Little Havana", anchor="~store:Calle Eight Market", radius=30, item="drive"),
        obj("collect", "Take five bales off the back of the truck", anchor="truck", label="five bales"),
        obj("talk", "Deliver them to the Ocho Kings", anchor="~store:Calle Eight Market", npc="ochoking1", npcName="Lalo", conversation="jo_ocho"),
        obj("rob", "The OT Boys followed you from Overtown and they're going for the truck. Stop them, or get in and drive off with the load", anchor="truck", faction="ot-boys", chars=["otboy1", "otgirl2", "otboy4", "otgirl3"], count=5),
        obj("goto", "Drive Downtown to Club Space", anchor="~store:Club Space", radius=30, item="drive"),
        obj("collect", "Take five bales off the back of the truck", anchor="truck", label="five bales"),
        obj("talk", "Deliver them to the DJ", anchor="~store:Club Space", npc="dj", npcName="The DJ", conversation="jo_dj"),
        obj("goto", "Drive to Edgewater", anchor="~store:Nova Orbit Bodega 182", radius=30, item="drive"),
        obj("collect", "Take the last five bales off the truck", anchor="truck", label="five bales"),
        obj("talk", "Deliver them to the bodega", anchor="~store:Nova Orbit Bodega 182", npc="scallywag", npcName="Bodega owner", conversation="jo_bodega"),
        obj("goto", "Bring the empty truck back to the marina", anchor="~yacht", radius=30, item="drive")]},
    # ---- Weston ----
    {"id": "we_01", "campaign": "weston", "category": "investigation", "title": "Burned", "description": "A client's brother is held by the Dogs in a warehouse full of stolen police rifles. Find out where, then get him out.", "rewardCash": 650,
     "rep": [{"faction": "the-dogs", "delta": -15}, {"faction": "police", "delta": 5}], "onComplete": "we_01_end", "objectives": [
        obj("companions", "Fi and Finley are with you", companions=["fi", "finley"]),
        obj("goto", "Head Downtown", anchor="~zone:2", radius=40),
        obj("eavesdrop", "Listen in on the two Dogs by the van", anchor="~store:Club Space", npc="dog2", npcName="Dog", chars=["dog3"], label="Dog", faction="the-dogs", conversation="we_overheard", seconds=20, radius=11, undetected=True),
        obj("hack", "Plant Finley's tap on the warehouse camera", anchor="~store:E11EVEN", count=1, seconds=4),
        obj("kill", "Clear the warehouse", anchor="~store:E11EVEN", faction="the-dogs", chars=["dog1", "dog2", "dog3", "dog4"], count=6),
        obj("talk", "Free the client's brother", anchor="~store:E11EVEN", npc="scallywag", npcName="The brother", conversation="we_brother"),
        obj("escape", "Get everyone clear of Downtown", radius=250)]},
    # ---- Damien ----
    {"id": "dm_01", "campaign": "damien", "category": "stealth", "title": "Thursday", "description": "Marcus Hale, loan shark. Learn his routine, wait for him to be alone, and leave nothing behind.", "rewardCash": 0,
     "onComplete": "dm_01_end", "objectives": [
        obj("eavesdrop", "Learn Hale's routine, listen without being noticed", anchor="~store:Velvet Relay Cigar Lounge 328", npc="hale", npcName="Marcus Hale", chars=["bodyguard"], label="Hired muscle", faction="civilian", conversation="dm_overheard", seconds=18, radius=10, undetected=True),
        obj("goto", "Get to the bayside lot before Hale does", anchor="~yacht", radius=25),
        obj("wait", "Wait in the dark", seconds=6),
        obj("takedown", "Take Hale from behind. No witnesses (crouch with C)", anchor="~yacht", npc="hale", npcName="Marcus Hale", faction="civilian", chars=["bodyguard"], guards=1, undetected=True),
        obj("escape", "Leave the lot unseen", radius=150, undetected=True)]},
    # ---- The Artist ----
    {"id": "ar_01", "campaign": "artist", "category": "graffiti", "title": "First Coat", "description": "Overtown's walls stay painted forever. Start the hundred there.", "rewardCash": 150,
     "rep": [{"faction": "ot-boys", "delta": 5}, {"faction": "police", "delta": -5}], "onComplete": "ar_01_end", "objectives": [
        obj("tag", "Tag three Overtown walls with VIBES (hold E at a wall)", anchor="zone:3", radius=400, count=3),
        obj("escape", "Get clear before the drones log you", radius=200, undetected=True)]},
    {"id": "ar_02", "campaign": "artist", "category": "graffiti", "title": "Dogs' Turf", "description": "Downtown repaints in a week. Make them work for it.", "rewardCash": 250,
     "rep": [{"faction": "the-dogs", "delta": -5}], "onComplete": "ar_02_end", "objectives": [
        obj("goto", "Get into Downtown", anchor="~zone:2", radius=60),
        obj("tag", "Tag three walls in Dogs territory", anchor="zone:2", radius=400, count=3, undetected=True),
        obj("escape", "Get out with no police heat", radius=250, undetected=True)]},
    # ---- Red Notice ----
    {"id": "rn_01", "campaign": "rednotice", "category": "assassination", "title": "First Name", "description": "An Outlander chief has been taking people off the highway. He's first on the list.", "rewardCash": 900,
     "rep": [{"faction": "outlanders", "delta": -20}], "onComplete": "rn_01_end", "objectives": [
        obj("talk", "Meet the broker at the edge of the outskirts", anchor="outskirts", npc="scallywag", npcName="Broker", conversation="rn_brief"),
        obj("target", "Eliminate the Outlander Chief", anchor="outskirts", npc="outlander1", npcName="Outlander Chief", label="outlander1", faction="outlanders", chars=["outlander2", "outlander3", "outlander4"], guards=3),
        obj("escape", "Get out alive", radius=300)]},
    # ---- Chen ----
    {"id": "ch_01", "campaign": "chen", "category": "investigation", "title": "Errands", "description": "Carry a package for Ben. Listen to what the elders say when they think nobody important is near.", "rewardCash": 80,
     "rep": [{"faction": "the-dragons", "delta": 5}], "onComplete": "ch_01_end", "objectives": [
        obj("collect", "Pick up Ben's package at the bodega", anchor="~store:Nova Orbit Bodega 182", label="Ben's package"),
        obj("talk", "Deliver it to Auntie Lin", anchor="~store:Ember Vista Tattoo Parlor 239", npc="dragon2", npcName="Auntie Lin", conversation="ch_contact"),
        obj("eavesdrop", "Listen to the elders. Stay unseen.", anchor="~store:Solstice Signal Neighborhood Bar 216", npc="dragon1", npcName="Elder", chars=["dragon3"], label="Elder", faction="the-dragons", conversation="ch_overheard", seconds=16, radius=10, undetected=True),
        obj("talk", "Report back to Ben", anchor="~zone:4", npc="ben", npcName="Ben", conversation="ch_ben")]},
    # ---- Ninja ----
    {"id": "ni_01", "campaign": "ninja", "category": "stealth", "title": "No Witnesses", "description": "The Dogs' quartermaster keeps their raid plans. Remove him and the plans. Nobody sees you.", "rewardCash": 900,
     "rep": [{"faction": "the-dogs", "delta": -15}, {"faction": "the-dragons", "delta": 10}], "onComplete": "ni_01_end", "objectives": [
        obj("goto", "Get close to the Dogs' post by Club Space", anchor="~store:Club Space", radius=45),
        obj("takedown", "Silent takedown on the quartermaster (from behind)", anchor="~store:Club Space", npc="dog4", npcName="Quartermaster", faction="the-dogs", chars=["dog1", "dog2", "dog3"], guards=4, undetected=True),
        obj("collect", "Take the raid plans", anchor="~store:Club Space", label="the raid plans", undetected=True),
        obj("escape", "Vanish", radius=150, undetected=True)]},
    # ---- Dogs ----
    {"id": "dg_01", "campaign": "dogs", "category": "raid", "title": "Hit the Armoury", "description": "Breach the Dragons' armoury behind the Edgewater gun shop, take the rifles, get out.", "rewardCash": 800,
     "rep": [{"faction": "the-dragons", "delta": -20}, {"faction": "the-dogs", "delta": 10}], "onComplete": "dg_01_end", "objectives": [
        obj("companions", "Your fire team is with you", companions=["dog2", "dog3"]),
        obj("talk", "Brief the team at the Dogs' garage", anchor="inside:Velvet Pulse Auto Repair Garage 024", npc="dog4", npcName="Dog", conversation="dg_brief"),
        obj("goto", "Move on the Edgewater armoury", anchor="~store:Ember Tide Gun Shop 092", radius=30),
        obj("kill", "Clear the Dragons", anchor="~store:Ember Tide Gun Shop 092", faction="the-dragons", chars=["dragon1", "dragon2", "dragon3", "dragon4"], count=6),
        obj("collect", "Load the rifle crates", anchor="~store:Ember Tide Gun Shop 092", label="the rifle crates"),
        obj("escape", "Exfil, get clear of Edgewater", radius=300)]},
    # ---- Bobby ----
    {"id": "bo_01", "campaign": "bobby", "category": "hacking", "title": "Ghost in the Grid", "description": "Someone is using Bobby's own access to read the police AI. Patch three Port camera nodes by hand and trace them.", "rewardCash": 700,
     "rep": [{"faction": "scallywags", "delta": 10}], "onComplete": "bo_01_end", "objectives": [
        obj("cinematic", "", cinematic="ai_commissioner"),
        obj("hack", "Patch the three camera nodes outside the Port fence, no police heat", anchor="portgate", count=3, seconds=4, undetected=True),
        obj("escape", "Slip away before a patrol sweeps the fence", radius=250, undetected=True)]},
    # ---- side jobs (givers in the world) ----
    {"id": "om_side", "campaign": "side", "category": "side", "title": "How We Got the Police", "description": "Bully holds court on the Skydeck. Sit down and listen.", "rewardCash": 0,
     "giver": "bully", "giverName": "Bully", "giverAnchor": "skydeck:bar", "objectives": [obj("cinematic", "", cinematic="retired_legend")]},
    {"id": "bob_side", "campaign": "side", "category": "side", "title": "Beneath the City", "description": "Somebody is stealing Bob's tunnel equipment. The Dogs are wearing it.", "rewardCash": 600,
     "giver": "bob", "giverName": "Bob", "giverAnchor": "~zone:1", "giverConversation": "bob_hello", "rep": [{"faction": "the-dogs", "delta": -10}, {"faction": "scallywags", "delta": 10}], "onComplete": "bob_side_end", "objectives": [
        obj("cinematic", "", cinematic="beneath_the_city"),
        obj("goto", "Track the stolen equipment into Downtown", anchor="~store:Velvet Pulse Auto Repair Garage 024", radius=30),
        obj("kill", "Deal with the Dogs who took it", anchor="~store:Velvet Pulse Auto Repair Garage 024", faction="the-dogs", chars=["dog1", "dog2", "dog3", "dog4"], count=4),
        obj("collect", "Recover the boring-head controller", anchor="~store:Velvet Pulse Auto Repair Garage 024", label="the controller"),
        obj("goto", "Return it to Bob's site", anchor="~zone:1", radius=12)]},
    {"id": "dj_side", "campaign": "side", "category": "side", "title": "Somebody Else's Product", "description": "The DJ wants the name behind the new dealers in Overtown.", "rewardCash": 500,
     "giver": "dj", "giverName": "The DJ", "giverAnchor": "~store:Club Space", "giverConversation": "dj_brief", "onComplete": "dj_side_end", "objectives": [
        obj("cinematic", "", cinematic="djs_empire"),
        obj("eavesdrop", "Find the dealers in Overtown and listen in", anchor=OT_BAR, npc="otboy4", npcName="Dealer", chars=["otgirl2"], label="Dealer", faction="ot-boys", conversation="dj_overheard", seconds=14, radius=10, undetected=True),
        obj("goto", "Bring the name back to the DJ", anchor="~store:Club Space", radius=10)]},
]

# ---- outbreak side jobs (Outlander necromancy; optional, never part of a campaign's main line) ----
FG, OMG, DC, INK = "cemetery:forgotten", "cemetery:overtown", "cemetery:crypt", "~store:Ink Circuit"
missions += [
    {"id": "z_ninja", "campaign": "side", "category": "side", "character": "ninja", "title": "Silent Grave", "description": "Ben wants the Outlanders' resurrection rig at the Forgotten Graves broken before it fires again.", "rewardCash": 900,
     "giver": "ben", "giverName": "Ben", "giverAnchor": "~zone:4", "giverConversation": "z_ben", "rep": [{"faction": "the-dragons", "delta": 8}, {"faction": "outlanders", "delta": -10}], "objectives": [
        obj("goto", "Slip into the Forgotten Graves", anchor=FG, radius=26),
        obj("hack", "Sabotage the rig's med-tech crates", anchor=FG, count=2, seconds=5),
        obj("outbreak", "The rig misfires and the graves open. Survive", anchor=FG, count=6, label="shambler,crawler,runner"),
        obj("escape", "Get clear of the cemetery", radius=150)]},
    {"id": "z_bigbro", "campaign": "side", "category": "side", "character": "bigbro", "title": "Dead Territory", "description": "The dead are coming up out of Overtown's own ground. Big Bro doesn't give up a block to anyone.", "rewardCash": 800,
     "giver": "otboy1", "giverName": "Dre", "giverAnchor": "~zone:3", "giverConversation": "z_dre", "rep": [{"faction": "ot-boys", "delta": 10}], "objectives": [
        obj("goto", "Get to the Overtown Memorial Grounds", anchor=OMG, radius=30),
        obj("outbreak", "Hold Overtown: put every one of them down", anchor=OMG, count=12, label="runner,shambler,brute,crawler")]},
    {"id": "z_bobby", "campaign": "side", "category": "side", "character": "bobbybeyond", "title": "Patient Zero", "description": "Somebody sold the Outlanders hospital-grade neural kit. Bobby wants the supply chain.", "rewardCash": 1000,
     "giver": "papo", "giverName": "Papo", "giverAnchor": "skydeck", "giverConversation": "z_papo", "objectives": [
        obj("goto", "Find the Drowned Crypt", anchor=DC, radius=24),
        obj("hack", "Pull the device logs off the rig", anchor=DC, count=2, seconds=6),
        obj("outbreak", "Something heard you. Put them down", anchor=DC, count=7, label="stalker,runner,revenant"),
        obj("goto", "Bring the logs back to the Skydeck", anchor="skydeck", radius=10)]},
    {"id": "z_weston", "campaign": "side", "category": "side", "character": "spy", "title": "Containment Contract", "description": "A client who won't give a name is paying to have the Forgotten Graves emptied. Again.", "rewardCash": 1500,
     "giver": "fi", "giverName": "Fi", "giverAnchor": "~zone:5", "giverConversation": "z_fi", "objectives": [
        obj("goto", "Get to the Forgotten Graves", anchor=FG, radius=40),
        obj("outbreak", "Clear the grounds for the client", anchor=FG, count=16, label="runner,shambler,stalker,brute,crawler")]},
    {"id": "z_thaiky", "campaign": "side", "category": "side", "character": "thaiky", "title": "The Last Customer", "description": "ThaiKy's best source is in the chair when the dead reach Little Havana.", "rewardCash": 900,
     "giver": "ochoking1", "giverName": "Lalo", "giverAnchor": INK, "giverConversation": "z_lalo", "rep": [{"faction": "ocho-kings", "delta": 8}], "objectives": [
        obj("talk", "Talk to the customer in the chair", anchor="inside:Ink Circuit", npc="ingrid", npcName="The Customer", conversation="z_customer"),
        obj("outbreak", "Keep the customer alive", anchor=INK, count=10, label="runner,shambler,crawler", npc="ingrid", npcName="The Customer")]},
    {"id": "z_bob", "campaign": "side", "category": "side", "title": "Dead Below", "description": "Bob's tunnel crew broke into old graves. What came out is heading for the boring machine.", "rewardCash": 1200,
     "giver": "bob", "giverName": "Bob", "giverAnchor": "~zone:1", "giverConversation": "z_bob", "requires": ["bob_side"], "rep": [{"faction": "scallywags", "delta": 5}], "objectives": [
        obj("goto", "Get down to the tunnel mouth", anchor="~zone:1", radius=15),
        obj("outbreak", "Hold the tunnel mouth", anchor="~zone:1", count=12, label="crawler,shambler,brute,crawler")]},
]
V += [
    conv("z_ben", [line("Ben", "The Outlanders built a machine that wakes the dead, and the dead don't know whose side anyone is on."),
                   line("Ben", "Forgotten Graves, out past Little Havana. Break the rig quietly. If it fires, don't be standing near it.")]),
    conv("z_dre", [line("Dre", "Big Bro, they're coming up out of the memorial grounds. Our ground."),
                   line("Big Bro", "Then it's our problem. Get everybody with a gun.")]),
    conv("z_papo", [line("Papo", "Bobby. Somebody sold the Outlanders hospital neural kit. Serial numbers mean a supply chain."),
                    line("Papo", "There's a rig in the Drowned Crypt downtown. Pull its logs and find me patient zero.")]),
    conv("z_fi", [line("Fi", "Client wants the Forgotten Graves emptied. Cash up front, no name."),
                  line("Weston", "No name usually means the client made the problem."),
                  line("Fi", "Then we get paid twice.")]),
    conv("z_lalo", [line("Lalo", "ThaiKy, your two o'clock is in the chair. Says he's got the Dragons' shipping schedule."),
                    line("Lalo", "And there's people on Calle Ocho walking wrong. Like they forgot how.")]),
    conv("z_customer", [line("The Customer", "Finish the line work and I'll give you the whole schedule. Every boat."),
                        line("The Customer", "What's that noise outside?")]),
    conv("z_bob", [line("Bob", "My crew cut into an old burial vault under the tunnel. Something's walking up the shaft."),
                   line("Bob", "That machine cost more than this block. Nothing touches it.")]),
]

events = [
    {"id": "federal_pressure", "requires": ["pr_01", "jo_01"], "cinematic": "federal_eyes", "banner": "FEDERAL PRESSURE · the feds are watching the water"},
    {"id": "dogs_raid_fallout", "requires": ["dg_01"], "cinematic": "dogs_raid_fallout", "banner": "EDGEWATER · Ben wants a name"},
    {"id": "ochos_answer", "requires": ["bb_02"], "cinematic": "ochos_answer", "banner": "LITTLE HAVANA · ThaiKy heard about the trucks"},
]

# every campaign told through to its ending (story_arcs.py extends the lists above)
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "story_arcs.py"), encoding="utf-8").read())

out = {"campaigns": campaigns, "missions": missions, "conversations": V, "cinematics": C, "barks": barks, "events": events}

# ---------------------------------------------------------------- validation (fails loudly instead of shipping bad data)
canon = json.load(open(os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "StreamingAssets", "Story", "canon.json")))
god = {c["id"] for c in canon["characters"] if c["godTier"]}
cine_ids = {c["id"] for c in C}; conv_ids = {c["id"] for c in V}; mission_ids = {m["id"] for m in missions}
problems = []
for m in missions:
    for o in m["objectives"]:
        if o["type"] in ("kill", "target", "takedown", "sedate") and (o.get("npc") in god or any(x in god for x in o.get("chars", []))):
            problems.append(f"{m['id']}: God Tier character used as an enemy")
        if o.get("conversation") and o["conversation"] not in conv_ids: problems.append(f"{m['id']}: missing conversation {o['conversation']}")
        if o.get("cinematic") and o["cinematic"] not in cine_ids: problems.append(f"{m['id']}: missing cinematic {o['cinematic']}")
    for k in ("onComplete",):
        if m.get(k) and m[k] not in cine_ids: problems.append(f"{m['id']}: missing cinematic {m[k]}")
    if m.get("giverConversation") and m["giverConversation"] not in conv_ids: problems.append(f"{m['id']}: missing giver conversation")
for c in campaigns:
    if c.get("intro") and c["intro"] not in cine_ids: problems.append(f"{c['id']}: missing intro {c['intro']}")
    for t in c.get("targets", []):
        if t in god: problems.append(f"{c['id']}: God Tier on the target list")
    for mid in c["missions"]:
        if mid not in mission_ids: problems.append(f"{c['id']}: missing mission {mid}")
for e in events:
    if e["cinematic"] not in cine_ids: problems.append(f"event {e['id']}: missing cinematic")
for c in C:
    if c.get("next") and c["next"] not in cine_ids: problems.append(f"{c['id']}: missing next")
if problems: raise SystemExit("story data problems:\n  " + "\n  ".join(problems))

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
path = os.path.join(root, "Assets", "StreamingAssets", "Story", "story.json")
json.dump(out, open(path, "w"), indent=1, ensure_ascii=False)
print(f"story.json: {len(campaigns)} campaigns, {len(missions)} missions, {len(V)} conversations, {len(C)} cinematics, {len(events)} events")
