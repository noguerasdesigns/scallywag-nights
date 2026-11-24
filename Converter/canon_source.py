#!/usr/bin/env python3
"""Writes Assets/StreamingAssets/Story/canon.json, the single canon registry for Scallywag Nights: Miami 2099
(docs/CANON.md is the human-readable source). Every system that needs to know who someone is, which side they're
on, or what can't happen to them reads this file through ScallywagNights.Story.Canon:
  Factions (alliances, rivalries, God Tier), CharacterCatalog display names, mission/cinematic speakers, the journal.
Rerun after editing:  python3 Converter/canon_source.py
Characters marked "placeholderModel" use a stand-in body until their own model exists (see docs/CANON.md)."""
import json, os

def ch(id, name, faction, role, bio, motivation, model=None, rank="member", playable=False, godTier=False,
       stealth=1.0, silent=False, placeholderModel=None, aliases=()):
    d = dict(id=id, name=name, faction=faction, role=role, rank=rank, bio=bio, motivation=motivation,
             model=model or id, playable=playable, godTier=godTier, stealth=stealth, silent=silent, aliases=list(aliases))
    if placeholderModel: d["placeholderModel"] = placeholderModel
    return d

characters = [
    # ---- founders ----
    ch("bob", "Bob", "scallywags", "Co-founder of the Scallywag Brotherhood", "Armed the rebellion in World War IV, then paid for the flood walls that saved what was left of Miami. Off the streets now: he is building a waterproof tunnel network under the city.",
       "Finish the tunnels, a hidden city beneath the city.", rank="founder", godTier=True, placeholderModel="patron.glb (El Patron) until Bob's own model exists"),
    # ---- current leadership (God Tier) ----
    ch("bully", "Bully", "scallywags", "Co-founder · supreme overlord, Scallywag Industries", "Born Omar, Bob's brother. The two of them armed the rebellion in World War IV and built the flood walls that saved Miami; the city calls him Bully now. With Papo he sits above everyone in New Miami, holding court on the Skydeck with cold drinks and beautiful company. He owns the money, the towers and, quietly, the police.",
       "Keep the city exactly as it is: theirs.", rank="overlord", godTier=True, aliases=["Omar"]),
    ch("papo", "Papo", "scallywags", "Supreme overlord, Scallywag Industries", "Bully's partner at the top. Untouchable, unhurried, everywhere at once.",
       "Keep the city exactly as it is: theirs.", rank="overlord", godTier=True, aliases=["Papo Suarez"]),
    # ---- Scallywag network ----
    ch("bobbybeyond", "Bobby", "scallywags", "Director of Technology and Intelligence", "Bob and Bully's protégé. His hackers helped the brothers take the police department; now he watches the whole city through its own cameras.",
       "Keep the Scallywag network ahead of everyone, including the feds.", rank="director", playable=True, aliases=["Bobby Beyond"]),
    ch("thaiky", "ThaiKy", "ocho-kings", "Leader of the Ocho Kings · tattoo artist", "Scallywag member who runs the Ocho Kings in Little Havana. His tattoo shop hears everything: people talk while the needle works.",
       "Protect Little Havana; feed the Scallywags what his chair hears.", rank="leader", playable=True),
    ch("proph", "Proph", "scallywags", "Retired Scallywag · maritime smuggler", "Officially a rich retiree who fishes all day from a mega yacht. Actually the man who pulls cartel drops out of the ocean for the Scallywags.",
       "Land every shipment, and every fish, without the feds noticing.", rank="lieutenant", playable=True),
    ch("joshua", "Robert", "scallywags", "Transport specialist", "Proph's partner on land. His moving company trucks take what Proph pulls from the water to whoever has paid for it.",
       "Deliver on time, untouched, unseen.", rank="lieutenant", playable=True),
    ch("blondie", "Blondie", "scallywags", "Skydeck regular", "Part of Bully and Papo's inner circle on the Skydeck.", "Stay close to the top.", rank="associate"),
    ch("coco", "Coco", "scallywags", "Skydeck regular", "Part of Bully and Papo's inner circle on the Skydeck.", "Stay close to the top.", rank="associate"),
    # ---- clubs ----
    ch("dj", "The DJ", "rogue", "Club drug trade", "Sofia Moretti, the DJ. Plays the decks at Club Space and runs the product moving through every nightclub in New Miami. Every faction buys from her; none of them own her.",
       "Keep every club supplied and every faction dependent.", rank="boss", aliases=["Sofia Moretti"]),
    # ---- OT Boys ----
    ch("bigbro", "Big Bro", "ot-boys", "Leader of the OT Boys", "Runs Overtown's drugs, gambling and girls. Wants all of New Miami and will go to war with anyone, the Ocho Kings first.",
       "Rule New Miami.", rank="leader", playable=True),
    # ---- Dragons ----
    ch("ben", "Ben", "the-dragons", "Leader of the Dragons", "Took the Dragons in an internal fracture by murdering the old leader, Chen's father. Ruthless about keeping what he took.",
       "Hold the Dragons; push the Dogs out of his way.", rank="leader", placeholderModel="dragon1.glb until Ben's own model exists"),
    ch("chen", "Chen", "the-dragons", "Errand boy · hidden heir", "Runs errands for the Dragons. His father led them until Ben killed him. Chen knows, and says nothing.",
       "Revenge, slowly, invisibly.", rank="errand boy", playable=True, placeholderModel="dragon3.glb until Chen's own model exists"),
    ch("ninja", "Ninja", "the-dragons", "The Dragons' assassin", "The quietest man in New Miami. Gets in, finishes it, and nobody can say he was ever there.",
       "Perfect, clean work.", rank="assassin", playable=True, stealth=0.35, silent=True, placeholderModel="dragon4.glb until Ninja's own model exists"),
    # ---- Dogs ----
    ch("dog1", "Dogs Commander", "the-dogs", "Dogs field commander", "Ex-military; runs Downtown raid teams for the Dogs' existing leadership.", "Take the city by force.", rank="commander", playable=True),
    ch("outlander1", "Outlander Chief", "outlanders", "Leads the nearest Outlander band", "More machine than the others, and less stable for it.", "Take what the city throws away, including people.", rank="leader"),
    # ---- minor characters ----
    ch("hale", "Marcus Hale", "civilian", "Loan shark", "Lends to people who can't pay, then collects from their families. Has been doing it in Brickell for years without a scratch.", "More interest.", placeholderModel="bookie.glb"),
    ch("bodyguard", "Hired muscle", "civilian", "Bodyguard", "Paid by the hour; asks no questions.", "Get paid.", placeholderModel="bouncer.glb"),
    # ---- police / federal ----
    ch("cyborg", "AI Police Commissioner", "police", "Head of the mechanised Miami Police", "A machine intelligence that runs every drone, mech and cyborg from Port headquarters. Seen only as a hologram. Funded, and influenced, by Scallywag money.",
       "Order. Whose order, it doesn't ask.", rank="commissioner"),
    ch("fbi", "Special Agent Brian Snatchem", "federal", "FBI · federal task force", "An outside investigator. Not part of the Miami police, and not owned by anybody, yet.", "Prove who really runs the Miami police."),
    ch("dea", "DEA Agent", "federal", "DEA · federal task force", "Tracks the cartel drops off the Florida coast.", "Follow the shipments to the people who receive them."),
    # ---- rogues ----
    ch("spy", "Weston", "rogue", "Burned intelligence operative", "A disavowed spy working off the books in Miami: surveillance, planning, improvisation, close combat.",
       "Take the jobs that matter, and find out who burned him.", rank="operative", playable=True),
    ch("fi", "Fi", "rogue", "Former operative · explosives", "Aggressive, resourceful and completely independent. Works with Weston when she feels like it, which is usually.", "Do it her way.", rank="operative"),
    ch("finley", "Finley", "rogue", "Former military intelligence", "The team's investigator and fixer. Knows someone everywhere.", "Keep the team alive and paid.", rank="operative"),
    ch("damien", "Damien Morgan", "rogue", "The Brickell Bay Butcher", "A polite, forgettable man with an ordinary job, and a second life the city only knows by its nickname.",
       "Keep the two lives from ever touching.", rank="rogue", playable=True, aliases=["The Brickell Bay Butcher"]),
    ch("artist", "The Artist", "rogue", "Graffiti artist · VIBES", "Wants to be the most recognised street artist in New Miami: one signature, one hundred walls.", "Put VIBES on 100 walls.", rank="rogue", playable=True, aliases=["VibesOner"]),
    ch("rednotice", "The Fugitive", "rogue", "Red Notice Crew lead", "Leads the Red Notice Crew: contract killers with one rule, finish every name on the list without dying. (Placeholder identity until the crew's canon is set.)",
       "Eliminate every eligible leader. Survive.", rank="rogue", playable=True, placeholderModel="fugitivo.glb; identity not yet defined in canon"),
]

factions = [
    dict(id="scallywags", name="Scallywags", territory="Brickell", zone=1, leader="bully", allies=["ocho-kings"], rivals=[], gang=True, note="Bully and Papo can never lose Brickell."),
    dict(id="ocho-kings", name="Ocho Kings", territory="Little Havana", zone=5, leader="thaiky", allies=["scallywags"], rivals=["ot-boys"], gang=True, note="Street-level enforcement arm of Scallywag Industries."),
    dict(id="ot-boys", name="OT Boys", territory="Overtown", zone=3, leader="bigbro", allies=[], rivals=["ocho-kings"], gang=True, note="Overtown's damage is never repaired."),
    dict(id="the-dragons", name="Dragons", territory="Edgewater", zone=4, leader="ben", allies=[], rivals=["the-dogs"], gang=True, note="Rumoured ties to a foreign power."),
    dict(id="the-dogs", name="The Dogs", territory="Downtown", zone=2, leader="dog1", allies=[], rivals=["the-dragons"], gang=True, note="Ex-military militia planning a power grab."),
    dict(id="police", name="Miami Police", territory="Port of Miami", zone=6, leader="cyborg", allies=[], rivals=[], gang=False, note="Fully mechanised; influenced by Scallywag money."),
    dict(id="outlanders", name="Outlanders", territory="Outskirts", zone=0, leader="outlander1", allies=[], rivals=[], gang=True, note="Cybernetically modified, unstable humans. No fixed turf."),
    dict(id="federal", name="Federal task force (ATF/DEA/FBI)", territory="", zone=-1, leader="fbi", allies=[], rivals=[], gang=False, note="External investigators, not part of the Miami police."),
    dict(id="rogue", name="Rogue", territory="", zone=-1, leader="", allies=[], rivals=[], gang=False, note="No permanent allegiance; may take contracts from anyone."),
    dict(id="civilian", name="Civilian", territory="", zone=-1, leader="", allies=[], rivals=[], gang=False, note=""),
]

# Wealth tiers, richest first (owner's canon), buildings, businesses, prices, cars and crowds follow these.
districts = [
    dict(zone=1, name="Brickell", tier=1, wealth="richest", note="Towers, money, luxury cars, the Skydeck."),
    dict(zone=4, name="Edgewater", tier=2, wealth="rich", note="Quiet money; waterfront condos."),
    dict(zone=2, name="Downtown", tier=3, wealth="middle", note="Offices, arenas, the Dogs' turf."),
    dict(zone=5, name="Little Havana", tier=4, wealth="working class", note="Family businesses, Calle Ocho, Domino Park."),
    dict(zone=3, name="Overtown", tier=5, wealth="poorest", note="Burned out and never repaired."),
]

rules = [
    "The Ascension: during the nuclear devastation of World War IV, the Veyr Dominion revealed itself to humanity and endowed selected individuals. The empowered Scallywags choose what to do with their gifts.",
    "The six Ascension specializations belong to eligible Scallywags. Ordinary human factions rely on weapons, training and technology. Dogs and the Dragons assassin Ninja alone have the Stealthy specialization.",
    "The Veyr Dominion, Abyssal Concord and Outlanders retain their established biology and powers. Outlander resurrection is a distinct technological process.",
    "Ocho Kings and Scallywags are permanent allies and cross each other's territory without hostility.",
    "OT Boys and Ocho Kings are rivals; Dragons and The Dogs are rivals. Rivals fight on sight anywhere.",
    "Any other gang member entering a gang's turf is attacked there.",
    "Police answer to the AI Commissioner and lean toward Scallywag interests.",
    "Rogue characters have no permanent faction allegiance.",
    "Bully and Papo can never be defeated or lose Brickell. No mission may target Bully, Papo or Bob.",
    "The DJ controls the nightclub drug trade. The Port of Miami has no nightclub.",
    "Bob and Bully (born Omar) are the founding brothers, not soldiers. Bob is building the tunnels; Bully rules from the Skydeck with Papo.",
    "Bully, Papo and Bob are God Tier: they cannot be killed and cannot be played.",
    "Chen is a low-ranking errand boy hiding his intentions; his plans are not revealed early.",
    "Ninja is the most stealth-capable character in the game.",
    "ATF/DEA/FBI agents are federal investigators, never Miami police.",
    "Road vehicles hover; they cannot cross water. Proph's yacht floats.",
    "Wealth, richest to poorest: Brickell, Edgewater, Downtown, Little Havana, Overtown.",
]

# ThaiKy is an identified member of the Brotherhood and remains the leader of the Ocho Kings.
for character in characters:
    if character["id"] == "thaiky":
        character["ascended"] = True

out = dict(characters=characters, factions=factions, districts=districts, rules=rules)
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
p = os.path.join(root, "Assets", "StreamingAssets", "Story", "canon.json")
os.makedirs(os.path.dirname(p), exist_ok=True)
json.dump(out, open(p, "w"), indent=1, ensure_ascii=False)
print("canon.json:", len(characters), "characters,", len(factions), "factions")

# Keep the Unity cast list (Assets/ScallywagNights/Data/cast.json) in step with the canon: names, sides, roles.
cp = os.path.join(root, "Assets", "ScallywagNights", "Data", "cast.json")
cast = json.load(open(cp)); byid = {c["id"]: c for c in cast["characters"]}; proto = dict(byid.get("proph", {"sex": "m"}))
for c in characters:
    e = byid.get(c["id"])
    if e is None: e = dict(proto); e.update(id=c["id"], stationary=False); cast["characters"].append(e); byid[c["id"]] = e
    e["displayName"] = c["name"]; e["faction"] = c["faction"] if c["faction"] not in ("rogue", "federal") else "civilian"
    e["playable"] = c["playable"]; e["group"] = c["role"]; e["realName"] = c["aliases"][0] if c["aliases"] else c["name"]
json.dump(cast, open(cp, "w"), indent=1)
print("cast.json:", len(cast["characters"]), "characters")
