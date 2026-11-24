# Story arcs: every campaign told start to finish. Run from story_source.py (exec'd into its namespace, so the
# helpers line/choice/conv/sub/shot/actor/cine/obj/close are in scope and C, V, campaigns, missions, events exist).
#
# The thread through all twelve stories: Special Agent Brian Snatchem's federal task force has a back door into the
# AI police (the "other password" Bobby found), sells police rifles off the Commissioner's deployment ships to the
# Dogs, and pays informants in every gang. The plan: start a gang war big enough that Washington sends the task force
# in to "restore order" and New Miami stops belonging to the people who built it. Each lead meets a piece of it from
# their own street and ends their own story. Canon holds: Bully, Papo and Bob are never targets and Brickell stays
# theirs; Chen's plan only shows at the very end; feds are never Miami police.

OT_BAR = "~store:Cobalt Quarter Neighborhood Bar 014"
BRICKELL_BANK = "~store:Neon Relay Bank 087"
FED_GARAGE = "~store:Lucent Current Auto Repair Garage 053"
DOGS_CLUB = "~store:Lucent Pulse Nightclub 129"
DRAGON_CLUB = "~store:Ember Vista Nightclub 189"
AUNTIE = "~store:Ember Vista Tattoo Parlor 239"
ELDERS = "~store:Solstice Signal Neighborhood Bar 216"
FED = "federal"

def beat(id, lines, dur=None, title=None):
    """A short end-of-mission beat on the player, like the existing *_end cinematics."""
    t = 0.3; subs = []
    for who, text in lines:
        d = max(2.4, min(4.6, len(text) / 17)); subs.append(sub(who, text, t, d)); t += d + 0.5
    C.append(cine(id, [actor("me", "$player", "player")], [close("me", subs, dur or t + 0.6, fadeOut=True, title=title)]))

def ending(id, anchor, title, lines, frm=(40, 30, -60), to=(18, 12, -26)):
    """A campaign ending: the district from the air with the title card, then the lead has the last word."""
    t = 0.3; subs = []
    for who, text in lines:
        d = max(2.6, min(4.8, len(text) / 16)); subs.append(sub(who, text, t, d)); t += d + 0.5
    C.append(cine(id, [actor("me", "$player", "player")], [
        shot(anchor, frm, to, (0, 4, 0), 5, 50, [], title=title, fadeIn=True),
        close("me", subs, t + 0.8, fadeOut=True)]))

def mission(id, campaign, title, desc, cash, objectives, rep=None, category="story", end=None):
    m = {"id": id, "campaign": campaign, "category": category, "title": title, "description": desc, "rewardCash": cash, "objectives": objectives}
    if rep: m["rep"] = [{"faction": f, "delta": d} for f, d in rep.items()]
    if end: m["onComplete"] = end
    missions.append(m); return m

def arc(campaign_id, ids, ending_id):
    c = next(c for c in campaigns if c["id"] == campaign_id); c["missions"] = c["missions"] + ids; c["ending"] = ending_id

# =====================================================================================================================
# BIG BRO · Rise of Big Bro
# =====================================================================================================================
V += [
    conv("bb_defend", [
        line("Dre", "ThaiKy answered. Ocho Kings rolled up on the bar on {at:" + OT_BAR + "}. Six of them, still there, drinking our liquor."),
        line("Big Bro", "In Overtown. At my bar.", choices=[
            choice("\"Nobody walks out.\"", None, "bb_hard", {"ocho-kings": -10}),
            choice("\"Leave one standing. He carries the message home.\"", None, "bb_message2")]),
        line("Dre", "And Bro, one of them's got a phone that keeps ringing. Same number every time."),
    ]),
    conv("bb_phone", [
        line("Dre", "Number on the Ocho phone. I called it back."),
        line("Big Bro", "And?"),
        line("Dre", "Federal switchboard. Somebody in a suit is paying Little Havana to hit us, and I'd bet my chain somebody in the same suit is paying us to hit them."),
        line("Big Bro", "Then we're both getting played. Only one man in this city can tell me who's holding the strings."),
        line("Dre", "You're going up to the Skydeck? To Papo?"),
        line("Big Bro", "I'm going to ask a question. Politely."),
    ]),
    conv("bb_papo", [
        line("Papo", "Big Bro. You came up the stairs. Most of your people only ever look at them."),
        line("Big Bro", "Somebody federal is paying my corners and ThaiKy's corners to bleed each other."),
        line("Papo", "We know. Special Agent Brian Snatchem. He wants a war big enough that Washington sends him in to end it."),
        line("Big Bro", "And you let him?", choices=[
            choice("\"You let him because it keeps Overtown small.\"", None, "bb_accuse"),
            choice("\"Then let me end it for you.\"", None, "bb_offer", {"scallywags": 10})]),
        line("Papo", "Here is the deal. His handler pays your people out of a gun shop on {at:~store:Circuit Union Gun Shop 119}. Close that shop and Overtown is yours, officially. Nobody above you but the stairs."),
        line("Big Bro", "And Brickell?"),
        line("Papo", "Brickell is the stairs."),
    ]),
]
mission("bb_03", "bigbro", "Little Havana Hits Back", "ThaiKy answered the truck raid. Six Ocho Kings are sitting in Big Bro's bar.", 750, [
    obj("talk", "Hear it from Dre", anchor="~zone:3", npc="otboy1", npcName="Dre", conversation="bb_defend"),
    obj("kill", "Throw the Ocho Kings out of the bar", anchor=OT_BAR, faction="ocho-kings", chars=["ochoking1", "ochoking2", "ochoking3", "ochoking4"], count=6),
    obj("collect", "Take the phone that keeps ringing", anchor=OT_BAR, label="the Ocho phone"),
    obj("talk", "Give Dre the phone", anchor="~zone:3", npc="otboy1", npcName="Dre", conversation="bb_phone")],
    rep={"ocho-kings": -10, "ot-boys": 10}, end="bb_03_end")
mission("bb_04", "bigbro", "A Seat at the Table", "Go up the stairs to Brickell, ask Papo the question, and close the federal paymaster's shop.", 1500, [
    obj("goto", "Go up to the Skydeck (G at the Scallywag Tower lobby)", anchor="skydeck:bar", radius=8),
    obj("talk", "Ask Papo who is pulling the strings", anchor="skydeck:bar", npc="papo", npcName="Papo", conversation="bb_papo"),
    obj("goto", "Back to Overtown, to the gun shop", anchor="~store:Circuit Union Gun Shop 119", radius=30),
    obj("target", "Take down the federal handler", anchor="~store:Circuit Union Gun Shop 119", npc="dea", npcName="Federal handler", label="fed_handler_overtown", faction=FED, chars=["dea"], guards=3),
    obj("escape", "Get clear before the feds send more", radius=300)],
    rep={"ot-boys": 20, "scallywags": 10, FED: -20}, end="bigbro_ending")
beat("bb_03_end", [("Dre", "A federal number, Bro. In an Ocho Kings phone."), ("Big Bro", "Then ThaiKy's not my problem. Whoever's paying him is.")])
ending("bigbro_ending", "~zone:3", "RISE OF BIG BRO · THE END", [
    ("Big Bro", "The handler's gone, the shop's ashes, and every corner in Overtown pays me. On paper now."),
    ("Big Bro", "Papo says nobody above me but the stairs."),
    ("Big Bro", "Fine. I'll look at those stairs every day. Overtown never gets fixed. It just gets mine.")])
arc("bigbro", ["bb_03", "bb_04"], "bigbro_ending")

# =====================================================================================================================
# THAIKY · Ink and Information
# =====================================================================================================================
V += [
    conv("th_overheard", [
        line("DEA Agent", "Routes. Times. Which trucks are Scallywag and which are Ocho. You get paid per truck."),
        line("Dealer", "Big Bro finds out I'm talking to you, I'm done."),
        line("DEA Agent", "Big Bro's being paid by us too. Everybody in this city is on our payroll and nobody knows it."),
        line("Dealer", "Even ThaiKy?"),
        line("DEA Agent", "ThaiKy's next. Everybody talks in that chair. Even him."),
    ]),
    conv("th_bobby", [
        line("Bobby", "You sent for me. You never send for me."),
        line("ThaiKy", "A DEA agent is buying Scallywag truck routes in my district and paying Big Bro to hit them."),
        line("Bobby", "That fits. Somebody federal has a key to my police. If they're feeding both gangs, they want a war."),
        line("ThaiKy", "Then they'll start it in Calle Ocho. Tonight. My people are ready.", choices=[
            choice("\"Ocho Kings hold the street. We don't run.\"", None, "th_hold", {"ocho-kings": 10}),
            choice("\"Bobby, can your drones keep the police out of it?\"", None, "th_drones", {"scallywags": 5})]),
        line("Bobby", "I'll keep the drones blind for an hour. After that, you're on your own."),
    ]),
    conv("th_last", [
        line("The Customer", "Is it over? I heard shooting."),
        line("ThaiKy", "Sit still. I'm not finished."),
        line("The Customer", "You're tattooing me during a gang war?"),
        line("ThaiKy", "During, after, before. The chair doesn't care. Now tell me, who else did the man in the suit talk to?"),
    ]),
]
mission("th_02", "thaiky", "Needle and Thread", "The client's story has a second half: someone is buying Scallywag truck routes in Little Havana.", 650, [
    obj("goto", "Find the dealer the client named, by Club Medianoche", anchor="~store:Club Medianoche", radius=40),
    obj("eavesdrop", "Listen to the dealer and the man in the suit. Stay unseen", anchor="~store:Club Medianoche", npc="otgirl2", npcName="Dealer", chars=["dea"], label="DEA Agent", faction=FED, conversation="th_overheard", seconds=18, radius=11, undetected=True),
    obj("goto", "Back to the shop", anchor="~store:Ink Circuit", radius=8),
    obj("talk", "Tell Bobby what you heard", anchor="inside:Ink Circuit", npc="bobbybeyond", npcName="Bobby", conversation="th_bobby")],
    rep={"ocho-kings": 5, "scallywags": 5}, end="th_02_end")
mission("th_03", "thaiky", "Calle Ocho Stands", "The war the feds paid for arrives on Calle Ocho. ThaiKy holds the street, then finishes the tattoo.", 1400, [
    obj("companions", "Two Ocho Kings stand with you", companions=["ochoking1", "ochoking2"]),
    obj("goto", "Get to Calle Ocho", anchor="~store:Calle Eight Market", radius=35),
    obj("kill", "Hold the street against the OT Boys", anchor="~store:Ocho Quick Mart", faction="ot-boys", chars=["otboy1", "otboy4", "otgirl2", "otgirl3"], count=6),
    obj("target", "The DEA agent is watching from Calle Eight Market. End it", anchor="~store:Calle Eight Market", npc="dea", npcName="DEA Agent", label="dea_littlehavana", faction=FED, chars=["dea"], guards=2),
    obj("talk", "Back in the chair: finish the tattoo", anchor="inside:Ink Circuit", npc="ingrid", npcName="The Customer", conversation="th_last")],
    rep={"ocho-kings": 20, "ot-boys": -10, FED: -15}, end="thaiky_ending")
beat("th_02_end", [("ThaiKy", "Everybody's on the payroll and nobody knows it. That's not a gang. That's a government.")])
ending("thaiky_ending", "~store:Ink Circuit", "INK AND INFORMATION · THE END", [
    ("ThaiKy", "Calle Ocho stood. The man in the suit didn't."),
    ("ThaiKy", "Big Bro will hate me tomorrow, the same as yesterday. That I can live with."),
    ("ThaiKy", "The chair heard everything tonight. Bobby has the names. The needle never lies.")], frm=(30, 25, 40), to=(12, 8, 16))
arc("thaiky", ["th_02", "th_03"], "thaiky_ending")

# =====================================================================================================================
# PROPH · King of the Water
# =====================================================================================================================
V += [
    conv("pr_watch", [
        line("Robert", "There's a grey boat sitting off the channel. Third day running. Nobody fishes from a grey boat."),
        line("Proph", "Federal. They want to watch the drop come down and the package come up."),
        line("Robert", "So no drop?", choices=[
            choice("\"The drop happens. We just fish first, and let them get bored.\"", None, "pr_bored"),
            choice("\"Let me hear what they're waiting for.\"", None, "pr_listen")]),
        line("Proph", "They tie up at the river dock at {at:~store:Bagatelle Miami River} for coffee. Men talk over coffee."),
    ]),
    conv("pr_overheard", [
        line("Agent", "Snatchem wants the package photographed in the old man's hands. Not seized. Photographed."),
        line("DEA Agent", "Why not just take it?"),
        line("Agent", "Because a photo of Proph is a warrant for Bully's whole fleet. Patience. He's always out fishing."),
    ]),
    conv("pr_bully", [
        line("Bully", "Proph. You look like a man who caught something he doesn't want."),
        line("Proph", "The feds want a photo of me holding cartel cargo. It's a warrant for your boats, Omar."),
        line("Bully", "Nobody calls me Omar any more."),
        line("Proph", "Nobody else fished with you when you were Omar.", choices=[
            choice("\"I'll end it at the water. My water.\"", None, "pr_mine", {"scallywags": 10}),
            choice("\"Tell me to retire again and I will.\"", None, "pr_retire")]),
        line("Bully", "You never retired. You just bought a bigger boat. Go home. If they board you, they board my city."),
    ]),
    conv("pr_last", [
        line("Robert", "Four federal agents on your deck, one grey boat on fire. Some fishing trip."),
        line("Proph", "The package?"),
        line("Robert", "In the truck under forty pounds of snapper. Nobody photographs fish."),
        line("Proph", "Then let's go out tomorrow. I'm still two species short of the list."),
    ]),
]
mission("pr_02", "proph", "Federal Waters", "A grey boat has been watching the drop for three days. Find out what it wants, then pull the package before it gets its picture.", 800, [
    obj("talk", "Robert has spotted something", anchor="yacht", npc="joshua", npcName="Robert", conversation="pr_watch"),
    obj("eavesdrop", "Listen in on the agents at the river dock", anchor="~store:Bagatelle Miami River", npc="fbi", npcName="Agent", chars=["dea"], label="DEA Agent", faction=FED, conversation="pr_overheard", seconds=16, radius=11, undetected=True),
    obj("goto", "Back to the yacht", anchor="~yacht", radius=12),
    obj("fish", "Fish like nothing's wrong (face the water, E to cast)", count=1),
    obj("retrieve", "Cast over the drop and reel the package in before they look")],
    rep={"scallywags": 5}, end="pr_02_end")
mission("pr_03", "proph", "Last Cast", "Proph takes it to the man he fished with before he was Bully, then defends his own deck.", 1500, [
    obj("goto", "Go up to the Skydeck (G at the Scallywag Tower lobby)", anchor="skydeck:bar", radius=8),
    obj("talk", "Talk to Bully", anchor="skydeck:bar", npc="bully", npcName="Bully", conversation="pr_bully"),
    obj("goto", "Get back to the yacht", anchor="~yacht", radius=15),
    obj("kill", "Federal agents are boarding at the quay. Throw them off", anchor="~yacht", faction=FED, chars=["dea", "fbi"], count=5),
    obj("talk", "Check on Robert and the package", anchor="yacht", npc="joshua", npcName="Robert", conversation="pr_last")],
    rep={"scallywags": 15, FED: -20}, end="proph_ending")
beat("pr_02_end", [("Proph", "They don't want the package. They want a picture of me holding it."), ("Proph", "Then nobody holds it. It just swims home.")])
ending("proph_ending", "~yacht", "KING OF THE WATER · THE END", [
    ("Proph", "The grey boat sank with nobody's name on it. The package is in Overtown. The snapper are in Bully's kitchen."),
    ("Proph", "They'll send another boat. They always do."),
    ("Proph", "And I'll always be out fishing.")], frm=(-60, 25, -40), to=(-22, 8, -14))
arc("proph", ["pr_02", "pr_03"], "proph_ending")

# =====================================================================================================================
# JOSHUA · Special Delivery
# =====================================================================================================================
V += [
    conv("jo_wrong", [
        line("Robert", "Crate from the Ocho Quick Mart, deliver to a bar Downtown. No name on the order. Paid double."),
        line("Proph", "Paid double means somebody wants you somewhere."),
        line("Robert", "So I don't go?", choices=[
            choice("\"I go. Quietly. And I look before I knock.\"", None, "jo_look"),
            choice("\"I go loud and let them come to me.\"", None, "jo_loud")]),
        line("Proph", "Look first. Nobody looks twice at a moving truck, but you can look twice at them."),
    ]),
    conv("jo_sting", [
        line("Agent", "The mover's on his way. When he signs for it, we have Scallywag trafficking on paper."),
        line("DEA Agent", "And if he doesn't sign?"),
        line("Agent", "Everybody signs. It's a moving company."),
    ]),
    conv("jo_plan", [
        line("Proph", "They tried to make you sign for a sting. So let's deliver them something."),
        line("Robert", "A crate full of what?"),
        line("Proph", "Bobby's tracking dust. Drop it at the garage they run Downtown, {at:" + "~store:Lucent Current Auto Repair Garage 053" + "}. Wherever it goes after, Bobby sees it."),
        line("Robert", "And if they're home?"),
        line("Proph", "Then you're a moving company with a very heavy box."),
    ]),
    conv("jo_signed", [
        line("Proph", "You're back. You're whole. You have a book."),
        line("Robert", "Every bribe the task force paid in New Miami. Big Bro's corners, ThaiKy's dealers, half the Dogs."),
        line("Proph", "Bobby will want that more than he wants sleep."),
        line("Robert", "He can have it. Sign here, here, and here."),
    ]),
]
mission("jo_02", "joshua", "Wrong Address", "A delivery paid double with no name on the order. Look before you knock.", 700, [
    obj("talk", "Proph has a bad feeling about this job", anchor="yacht", npc="proph", npcName="Proph", conversation="jo_wrong"),
    obj("collect", "Pick up the crate at Ocho Quick Mart", anchor="~store:Ocho Quick Mart", label="the crate"),
    obj("goto", "Drive it Downtown, no police heat", anchor="~store:Lucent Vista Neighborhood Bar 233", radius=40, undetected=True),
    obj("eavesdrop", "Look before you knock: listen to who's waiting", anchor="~store:Lucent Vista Neighborhood Bar 233", npc="fbi", npcName="Agent", chars=["dea"], label="DEA Agent", faction=FED, conversation="jo_sting", seconds=14, radius=11, undetected=True),
    obj("escape", "It's a sting. Leave without signing", radius=250, undetected=True)],
    rep={"scallywags": 5, FED: -5}, end="jo_02_end")
mission("jo_03", "joshua", "Return to Sender", "Deliver the task force a crate of Bobby's tracking dust, and take their book on the way out.", 1400, [
    obj("talk", "Make a plan with Proph", anchor="yacht", npc="proph", npcName="Proph", conversation="jo_plan"),
    obj("collect", "Load the crate of tracking dust", anchor="~yacht", label="the decoy crate"),
    obj("goto", "Deliver it to the federal garage Downtown", anchor=FED_GARAGE, radius=25),
    obj("kill", "They're home. Clear the garage", anchor=FED_GARAGE, faction=FED, chars=["dea", "fbi"], count=5),
    obj("collect", "Take the task force's payment book", anchor=FED_GARAGE, label="the payment book"),
    obj("goto", "Bring it back to the yacht", anchor="~yacht", radius=12),
    obj("talk", "Hand Proph the book", anchor="yacht", npc="proph", npcName="Proph", conversation="jo_signed")],
    rep={"scallywags": 15, FED: -20}, end="joshua_ending")
beat("jo_02_end", [("Robert", "Paid double to walk into a federal sting. Next time I'm charging triple.")])
ending("joshua_ending", "~yacht", "SPECIAL DELIVERY · THE END", [
    ("Robert", "One crate of dust delivered. One book of bribes collected. Nobody signed anything."),
    ("Robert", "Best moving company in Miami."),
    ("Robert", "We move things. Sometimes we move them back.")], frm=(-50, 20, 30), to=(-20, 7, 12))
arc("joshua", ["jo_02", "jo_03"], "joshua_ending")

# =====================================================================================================================
# WESTON · Burned in Miami
# =====================================================================================================================
V += [
    conv("we_who", [
        line("Finley", "\"Same guy who signs everything.\" The Dogs said it like it was a name."),
        line("Fi", "Deployment ships are police. But the signatures on the manifests aren't. Federal codes."),
        line("Weston", "So a fed is selling police rifles to a militia. Who's he talking to?"),
        line("Finley", "Two of them meet at the bank on {at:" + BRICKELL_BANK + "} every evening. Brickell. Bold.", choices=[
            choice("\"Then we go listen. Quietly.\"", None, "we_quiet"),
            choice("\"Bold people make mistakes. Let's watch them make one.\"", None, "we_watch")]),
        line("Fi", "First plant Finley's taps on the Port nodes so we can read what they send."),
    ]),
    conv("we_feds", [
        line("Special Agent Brian Snatchem", "The Dogs have enough rifles to take Edgewater. When the Dragons hit back, Overtown and Little Havana join in."),
        line("DEA Agent", "And then?"),
        line("Special Agent Brian Snatchem", "Then the AI police can't hold it, Washington panics, and the task force gets the city. Every camera, every drone. Mine."),
        line("DEA Agent", "And the burned spy who keeps showing up?"),
        line("Special Agent Brian Snatchem", "Nobody believes a burned spy. That's what burned means."),
    ]),
    conv("we_commish", [
        line("AI Police Commissioner", "Citizen Weston. You are carrying a recording of a federal officer. You have three seconds to explain."),
        line("Weston", "He has a back door into you. He's been selling your rifles to the Dogs to start a war he can end."),
        line("AI Police Commissioner", "...Confirmed. Seventeen thousand unauthorised queries. I did not see them. I was not allowed to see them.", choices=[
            choice("\"Then let me bring him to you. Alive.\"", None, "we_alive", {"police": 10}),
            choice("\"What's it worth to you, Commissioner?\"", None, "we_paid")]),
        line("AI Police Commissioner", "Bring him to the Port alive. His task force will not protect him from a machine that has finally seen him."),
    ]),
]
mission("we_02", "weston", "Who Signs Everything", "The rifles came off a police ship. The signatures didn't. Find the man who signs everything.", 900, [
    obj("companions", "Fi and Finley are with you", companions=["fi", "finley"]),
    obj("talk", "Compare notes with Finley", anchor="~zone:5", npc="finley", npcName="Finley", conversation="we_who"),
    obj("hack", "Plant Finley's taps on the Port nodes, no police heat", anchor="portgate", count=2, seconds=4, undetected=True),
    obj("goto", "Get to Brickell", anchor=BRICKELL_BANK, radius=60),
    obj("eavesdrop", "Listen to the two feds outside the bank", anchor=BRICKELL_BANK, npc="fbi", npcName="Special Agent Brian Snatchem", chars=["dea"], label="DEA Agent", faction=FED, conversation="we_feds", seconds=20, radius=11, undetected=True),
    obj("escape", "Get clear of Brickell with the recording", radius=200, undetected=True)],
    rep={FED: -10, "police": 5}, end="we_02_end")
mission("we_03", "weston", "Burn Notice", "Take the recording to the machine he's been hiding from, then bring Snatchem to it alive.", 2000, [
    obj("companions", "Fi and Finley are with you", companions=["fi", "finley"]),
    obj("goto", "Go to the Port fence", anchor="portgate", radius=40),
    obj("talk", "Show the AI Commissioner the recording", anchor="portgate", npc="cyborg", npcName="AI Police Commissioner", conversation="we_commish"),
    obj("goto", "Back to Brickell, Snatchem's evening meeting", anchor=BRICKELL_BANK, radius=50),
    obj("sedate", "Sedate Snatchem from behind. Alive, the Commissioner said", anchor=BRICKELL_BANK, npc="fbi", npcName="Special Agent Brian Snatchem", faction=FED, chars=["dea"], guards=3),
    obj("kill", "His task force wants him back", anchor=BRICKELL_BANK, faction=FED, chars=["dea"], count=5),
    obj("goto", "Meet the Commissioner's transport at the Port fence", anchor="portgate", radius=40)],
    rep={FED: -25, "police": 15}, end="weston_ending")
beat("we_02_end", [("Fi", "Got it. Every word."), ("Weston", "Nobody believes a burned spy. So we don't give it to a person.")])
ending("weston_ending", "portgate", "BURNED IN MIAMI · THE END", [
    ("AI Police Commissioner", "Special Agent Snatchem is in custody. The back door is closed. The ships are mine again."),
    ("Weston", "And us?"),
    ("AI Police Commissioner", "You remain burned. You are also, as of tonight, owed."),
    ("Weston", "Burned and owed. Best job title I've had in years.")], frm=(60, 35, 60), to=(24, 12, 24))
arc("weston", ["we_02", "we_03"], "weston_ending")

# =====================================================================================================================
# DAMIEN · The Brickell Bay Butcher
# =====================================================================================================================
V += [
    conv("dm_overheard2", [
        line("The Agent", "Hale's book doesn't close because Hale's gone. It's my book. Always was."),
        line("Hired muscle", "A fed running loan sharks?"),
        line("The Agent", "A fed collecting informants. Nobody talks like a man who owes money."),
        line("Hired muscle", "And the Butcher? They say he took Hale."),
        line("The Agent", "There is no Butcher. There's a bay. Thursday, the lot behind {at:~store:Velvet Horizon Bank 193}. Same as Hale."),
    ]),
    conv("dm_neighbour", [
        line("Neighbour", "Mr Morgan! You're up early. Did you hear? They found another one in the bay."),
        line("Damien Morgan", "Terrible. I don't know how anyone sleeps in this city.", choices=[
            choice("\"(Smile. Offer to water her plants again.)\"", None, "dm_plants"),
            choice("\"(Ask, gently, who 'they' are.)\"", None, "dm_ask")]),
        line("Neighbour", "A woman from the FBI was asking about you. A profiler. I told her you were the nicest man on the floor."),
        line("Damien Morgan", "You're very kind. Where was she staying?"),
        line("Neighbour", "She eats at the sushi place, {at:~store:Paperfish Sushi}. Every night. Alone."),
    ]),
    conv("dm_profile", [
        line("The Profiler", "He's tidy. Patient. Ordinary. He'll have a job nobody notices and a neighbour who adores him."),
        line("Agent", "That's half of Brickell."),
        line("The Profiler", "That's why I keep the file with me. Every Thursday, every lot, every missing debt collector. One more Thursday and I have a name."),
    ]),
]
mission("dm_02", "damien", "Second Thursday", "Hale's book didn't close when Hale did. Someone federal picked it up.", 0, [
    obj("eavesdrop", "Listen to Hale's replacement. Unseen", anchor="~store:Ember Quarter Jewelry Store 103", npc="dea", npcName="The Agent", chars=["bodyguard"], label="Hired muscle", faction="civilian", conversation="dm_overheard2", seconds=18, radius=11, undetected=True),
    obj("goto", "Be at the lot before he is", anchor="~store:Velvet Horizon Bank 193", radius=25),
    obj("wait", "Wait in the dark", seconds=6),
    obj("takedown", "Take him from behind. No witnesses (crouch with C)", anchor="~store:Velvet Horizon Bank 193", npc="dea", npcName="The Agent", faction="civilian", chars=["bodyguard"], guards=1, undetected=True),
    obj("escape", "Leave the lot unseen", radius=150, undetected=True)],
    rep={FED: -10}, end="dm_02_end")
mission("dm_03", "damien", "The Profiler", "A federal profiler is one Thursday away from a name. Damien has a neighbour, a job and a very good memory.", 0, [
    obj("talk", "Good morning to the neighbour", anchor="~zone:1", npc="scallywag", npcName="Neighbour", conversation="dm_neighbour"),
    obj("goto", "Dinner at Paperfish Sushi", anchor="~store:Paperfish Sushi", radius=40),
    obj("eavesdrop", "Listen to the profiler talk about you", anchor="~store:Paperfish Sushi", npc="dea", npcName="The Profiler", chars=["fbi"], label="Agent", faction=FED, conversation="dm_profile", seconds=16, radius=11, undetected=True),
    obj("collect", "Lift the case file while she isn't looking", anchor="~store:Paperfish Sushi", label="the case file", undetected=True),
    obj("escape", "Walk away like a man going home", radius=150, undetected=True)],
    rep={FED: -10}, end="damien_ending")
beat("dm_02_end", [("Damien Morgan", "Two Thursdays. Two empty lots. The bay doesn't ask whose book it was.")])
ending("damien_ending", "~zone:1", "THE BRICKELL BAY BUTCHER · THE END", [
    ("New Miami", "The profiler's file went into the bay on a Friday. The profiler went back to Washington with nothing."),
    ("Damien Morgan", "My neighbour's plants are doing beautifully. I water them on Thursdays."),
    ("Damien Morgan", "The routine does the rest.")], frm=(-50, 60, -70), to=(-20, 25, -30))
arc("damien", ["dm_02", "dm_03"], "damien_ending")

# =====================================================================================================================
# THE ARTIST · Vibes Across Miami
# =====================================================================================================================
V += [
    conv("ar_blondie", [
        line("Blondie", "You tagged a wall on Brickell Avenue. In Brickell. Under the Skydeck."),
        line("The Artist", "It's a good wall."),
        line("Blondie", "Bully saw it from the bar. Everyone went quiet.", choices=[
            choice("\"And?\"", None, "ar_and"),
            choice("\"I'll paint over it myself.\"", None, "ar_sorry")]),
        line("Blondie", "He laughed. He said leave it. He said a city needs one name on its walls that isn't his."),
        line("The Artist", "That's the hundredth wall."),
    ]),
]
mission("ar_03", "artist", "Little Havana Loves Me", "Calle Ocho has the best walls in the city and the Ocho Kings don't mind colour.", 300, [
    obj("goto", "Get to Little Havana", anchor="~zone:5", radius=60),
    obj("tag", "Tag three walls in Little Havana", anchor="zone:5", radius=400, count=3),
    obj("escape", "Get clear before the drones log you", radius=200, undetected=True)],
    rep={"ocho-kings": 5, "police": -5}, end="ar_03_end")
mission("ar_04", "artist", "Edgewater Gallery", "Edgewater's walls are clean, expensive and watched. Perfect.", 450, [
    obj("goto", "Get into Edgewater", anchor="~zone:4", radius=60),
    obj("tag", "Tag three Edgewater walls without being seen", anchor="zone:4", radius=400, count=3, undetected=True),
    obj("escape", "Out of Edgewater, no heat", radius=250, undetected=True)],
    rep={"the-dragons": -5}, end="ar_04_end")
mission("ar_05", "artist", "The Hundredth Wall", "One wall left: the one nobody has ever dared. Brickell, under the Skydeck.", 1000, [
    obj("goto", "Get to Brickell Avenue", anchor=BRICKELL_BANK, radius=70),
    obj("tag", "Tag the wall Bully can see from the Skydeck", anchor=BRICKELL_BANK.lstrip("~"), radius=120, count=1),
    obj("talk", "Someone from the Skydeck wants a word", anchor=BRICKELL_BANK, npc="blondie", npcName="Blondie", conversation="ar_blondie"),
    obj("escape", "Leave Brickell", radius=250)],
    rep={"scallywags": 5}, end="artist_ending")
beat("ar_03_end", [("The Artist", "Calle Ocho. ThaiKy's kids were taking selfies before the paint dried.")])
beat("ar_04_end", [("The Artist", "Edgewater pays people to scrub walls. Now they have a job for a month.")])
ending("artist_ending", "~zone:1", "VIBES ACROSS MIAMI · THE END", [
    ("The Artist", "Overtown, Downtown, Little Havana, Edgewater. And one wall in Brickell that nobody will ever paint over."),
    ("The Artist", "The drones logged every one of them. Good. Somebody should keep the archive."),
    ("The Artist", "One hundred walls. One name. VIBES.")], frm=(-80, 70, -60), to=(-30, 30, -24))
arc("artist", ["ar_03", "ar_04", "ar_05"], "artist_ending")

# =====================================================================================================================
# RED NOTICE
# =====================================================================================================================
V += [
    conv("rn_two", [
        line("Broker", "Second name. The Dogs Commander. Ex-military, paranoid, never alone."),
        line("The Fugitive", "Where?"),
        line("Broker", "His garage on {at:~store:Velvet Pulse Auto Repair Garage 024}. He sleeps with his rifles."),
        line("The Fugitive", "Then he'll be holding one.", choices=[
            choice("\"I'll go in the front.\"", None, "rn_front"),
            choice("\"I'll go in while he's asleep.\"", None, "rn_quiet")]),
    ]),
    conv("rn_three", [
        line("Broker", "Third name. Ben. Leader of the Dragons."),
        line("The Fugitive", "The one with the foreign friends."),
        line("Broker", "The one with the nightclub in Edgewater, {at:" + DRAGON_CLUB + "}. He holds court there. Bodyguards everywhere, a back door nobody watches."),
    ]),
    conv("rn_four", [
        line("Broker", "Last name. Big Bro."),
        line("The Fugitive", "Overtown's king. Everybody in Overtown has a gun and a reason."),
        line("Broker", "He drinks at his own bar, {at:" + OT_BAR + "}. Finish it and the list is closed. Then you can stop running."),
        line("The Fugitive", "Nobody on a Red Notice stops running.", choices=[
            choice("\"But I'd like to try.\"", None, "rn_hope"),
            choice("\"Pay me and I'll run somewhere warmer.\"", None, "rn_money")]),
    ]),
    conv("rn_final", [
        line("Broker", "Four names. No second tries. And you're still breathing."),
        line("The Fugitive", "And the two names that are never on any list?"),
        line("Broker", "Sent their regards. From the Skydeck. With a drink you'll never be allowed to pay for."),
    ]),
]
mission("rn_02", "rednotice", "Second Name", "The Dogs Commander. Ex-military, paranoid, never alone.", 1100, [
    obj("talk", "Meet the broker Downtown", anchor="~store:Velvet Quarter Pawn Shop 028", npc="scallywag", npcName="Broker", conversation="rn_two"),
    obj("target", "Eliminate the Dogs Commander", anchor="~store:Velvet Pulse Auto Repair Garage 024", npc="dog1", npcName="Dogs Commander", label="dog1", faction="the-dogs", chars=["dog2", "dog3", "dog4"], guards=3),
    obj("escape", "Get out alive", radius=300)],
    rep={"the-dogs": -20}, end="rn_02_end")
mission("rn_03", "rednotice", "Third Name", "Ben, leader of the Dragons, holding court in his own club.", 1300, [
    obj("talk", "Meet the broker in Edgewater", anchor="~store:Nova Orbit Bodega 182", npc="scallywag", npcName="Broker", conversation="rn_three"),
    obj("target", "Eliminate Ben", anchor=DRAGON_CLUB, npc="ben", npcName="Ben", label="ben", faction="the-dragons", chars=["dragon1", "dragon3", "dragon4"], guards=3),
    obj("escape", "Get out alive", radius=300)],
    rep={"the-dragons": -20}, end="rn_03_end")
mission("rn_04", "rednotice", "Last Name", "Big Bro, at his own bar, in his own district. Then the list is closed.", 1800, [
    obj("talk", "Meet the broker one last time", anchor="~store:Copper Quarter Barbershop 012", npc="scallywag", npcName="Broker", conversation="rn_four"),
    obj("target", "Eliminate Big Bro", anchor=OT_BAR, npc="bigbro", npcName="Big Bro", label="bigbro", faction="ot-boys", chars=["otboy1", "otboy4", "otgirl2"], guards=3),
    obj("escape", "Get out of Overtown alive", radius=300),
    obj("talk", "Close the list with the broker", anchor="outskirts", npc="scallywag", npcName="Broker", conversation="rn_final")],
    rep={"ot-boys": -20}, end="rednotice_ending")
beat("rn_02_end", [("The Fugitive", "Two names. The Commander slept with his rifles. Didn't help.")])
beat("rn_03_end", [("The Fugitive", "Three names. Somebody in Edgewater is going to be very happy about that, and won't say why.")])
ending("rednotice_ending", "outskirts", "RED NOTICE · THE END", [
    ("The Fugitive", "Every name on the list. No second tries. Not one funeral of ours."),
    ("The Fugitive", "The list wins when you die. Tonight the list lost."),
    ("The Fugitive", "Somewhere warmer, then. Until the next list.")], frm=(60, 30, -60), to=(24, 10, -24))
arc("rednotice", ["rn_02", "rn_03", "rn_04"], "rednotice_ending")

# =====================================================================================================================
# CHEN · Blood of the Dragon
# =====================================================================================================================
V += [
    conv("ch_tea", [
        line("Ben", "The Dogs walked through my armoury like it was a shop. Somebody let them in."),
        line("Chen", "Your tea, sir."),
        line("Ben", "Do you know what I do to people who let wolves in, boy?", choices=[
            choice("\"(Pour the tea. Hands steady.)\"", None, "ch_steady"),
            choice("\"(Spill a little. Apologise too much.)\"", None, "ch_clumsy")]),
        line("Ben", "Auntie Lin has been talking to the elders. Go and fetch her. And keep your ears open on the way."),
    ]),
    conv("ch_lin", [
        line("Auntie Lin", "He looks more like his father every week."),
        line("Elder", "Ben will see it soon. Ben sees betrayal everywhere now that the Dogs have embarrassed him."),
        line("Auntie Lin", "Then the boy needs to know before Ben does. The elders will stand behind the old man's son. Not behind the man who killed him."),
        line("Elder", "Will the boy stand up?"),
        line("Auntie Lin", "He's been standing up for nine years. On his knees, with a tea tray."),
    ]),
    conv("ch_truth", [
        line("Auntie Lin", "You heard us."),
        line("Chen", "I hear everything, auntie. It's my job."),
        line("Auntie Lin", "Then hear this. The elders are yours. One of them will walk with you tonight. Ben's loyal men drink at the gun shop on {at:~store:Ember Tide Gun Shop 092}.", choices=[
            choice("\"Not yet.\"", None, "ch_wait"),
            choice("\"Now.\"", None, "ch_now", {"the-dragons": 5})]),
        line("Auntie Lin", "It was always going to be now. You just weren't allowed to say it."),
    ]),
    conv("ch_end", [
        line("Auntie Lin", "It's done."),
        line("Chen", "Nine years of tea."),
        line("Auntie Lin", "The family is yours. The elders are yours. Edgewater is yours."),
        line("Chen", "Then someone bring tea."),
    ]),
]
mission("ch_02", "chen", "Tea Service", "Ben is paranoid after the Dogs' raid. Chen serves, smiles, and listens on every errand.", 300, [
    obj("collect", "Collect Ben's tea from the bodega", anchor="~store:Nova Orbit Bodega 182", label="the tea tray"),
    obj("talk", "Serve Ben", anchor="~zone:4", npc="ben", npcName="Ben", conversation="ch_tea"),
    obj("eavesdrop", "On the way to Auntie Lin, listen. Stay unseen", anchor=AUNTIE, npc="dragon2", npcName="Auntie Lin", chars=["dragon3"], label="Elder", faction="the-dragons", conversation="ch_lin", seconds=18, radius=11, undetected=True)],
    rep={"the-dragons": 5}, end="ch_02_end")
mission("ch_03", "chen", "The Old Man's Walk", "The elders have chosen. One of them walks with Chen tonight.", 700, [
    obj("talk", "Auntie Lin knows you heard", anchor=AUNTIE, npc="dragon2", npcName="Auntie Lin", conversation="ch_truth"),
    obj("talk", "The elder is waiting by the water", anchor=ELDERS, npc="dragon3", npcName="Elder", conversation="ch_elder"),
    obj("recruit", "The elder walks with you"),
    obj("goto", "To the gun shop", anchor="~store:Ember Tide Gun Shop 092", radius=30),
    obj("kill", "Ben's loyal men", anchor="~store:Ember Tide Gun Shop 092", faction="the-dragons", chars=["dragon1", "dragon4"], count=5)],
    rep={"the-dragons": 10}, end="ch_03_end")
mission("ch_04", "chen", "Not Yet. Now.", "Nine years of tea. Ben is in his club and doesn't know his loyal men are gone.", 2000, [
    obj("goto", "Go to Ben's club", anchor=DRAGON_CLUB, radius=35),
    obj("target", "Ben", anchor=DRAGON_CLUB, npc="ben", npcName="Ben", label="ben_by_chen", faction="the-dragons", chars=["dragon1", "dragon4"], guards=3),
    obj("talk", "Auntie Lin is waiting", anchor=AUNTIE, npc="dragon2", npcName="Auntie Lin", conversation="ch_end")],
    rep={"the-dragons": 20}, end="chen_ending")
V.append(conv("ch_elder", [
    line("Elder", "You walk like him. Everybody's said so for years, very quietly."),
    line("Chen", "Will you walk with me?"),
    line("Elder", "I've been waiting nine years to be asked."),
]))
beat("ch_02_end", [("Chen", "(quietly) They'll stand behind the old man's son."), ("Chen", "Errands. Smiles. Tea. Not yet. Not quite yet.")])
beat("ch_03_end", [("Chen", "Ben's loyal men are gone and he doesn't know it."), ("Chen", "He's drinking tea I poured.")])
ending("chen_ending", "~zone:4", "BLOOD OF THE DRAGON · THE END", [
    ("New Miami", "Edgewater woke up with a new head of the family. Most people had never noticed him."),
    ("Chen", "My father built this family. Ben borrowed it. I've taken it back."),
    ("Chen", "Now. Somebody bring tea.")], frm=(50, 40, 50), to=(20, 14, 20))
arc("chen", ["ch_02", "ch_03", "ch_04"], "chen_ending")

# =====================================================================================================================
# NINJA · Silent Dragon
# =====================================================================================================================
V += [
    conv("ni_overheard", [
        line("Dogs Commander", "Your rifles took the armoury. Now you want Edgewater."),
        line("Special Agent Brian Snatchem", "I want Edgewater burning. Who owns it after is a detail."),
        line("Dogs Commander", "And my men?"),
        line("Special Agent Brian Snatchem", "Your men are a reason for the news. Nothing more. Take the club, hold it a week, and I'll take the city."),
    ]),
    conv("ni_report", [
        line("Ben", "You were seen nowhere. Good. What did you hear?"),
        line("Ninja", "The Dogs' commander meets a federal agent at his club. The agent wants Edgewater burning, not taken."),
        line("Ben", "Then the dog is a puppet. Cut the strings.", choices=[
            choice("\"(Bow.)\"", None, "ni_bow"),
            choice("\"And the agent?\"", None, "ni_agent")]),
        line("Ben", "The agent belongs to the city. The dog belongs to you."),
    ]),
]
mission("ni_02", "ninja", "Smoke", "The Dogs are getting ready for Edgewater. Blind them first.", 900, [
    obj("goto", "Get close to the Dogs' garage", anchor="~store:Velvet Pulse Auto Repair Garage 024", radius=45),
    obj("hack", "Cut the Dogs' cameras (hold E). Nobody sees you", anchor="~store:Velvet Pulse Auto Repair Garage 024", count=2, seconds=4, faction="the-dogs", chars=["dog2", "dog3"], guards=3, undetected=True),
    obj("escape", "Vanish", radius=150, undetected=True)],
    rep={"the-dogs": -5, "the-dragons": 5}, end="ni_02_end")
mission("ni_03", "ninja", "The Quiet Before", "The Dogs' commander has a visitor at his club. Hear every word.", 1000, [
    obj("goto", "Get close to the Dogs' club", anchor=DOGS_CLUB, radius=45),
    obj("eavesdrop", "Listen to the commander and his visitor", anchor=DOGS_CLUB, npc="dog1", npcName="Dogs Commander", chars=["fbi"], label="Special Agent Brian Snatchem", faction="the-dogs", conversation="ni_overheard", seconds=18, radius=11, undetected=True),
    obj("talk", "Report to Ben", anchor="~zone:4", npc="ben", npcName="Ben", conversation="ni_report")],
    rep={"the-dragons": 10}, end="ni_03_end")
mission("ni_04", "ninja", "Nobody Saw", "Cut the strings. The commander, his plans, and not one witness.", 2000, [
    obj("goto", "Return to the Dogs' club", anchor=DOGS_CLUB, radius=45),
    obj("takedown", "Silent takedown on the Dogs Commander", anchor=DOGS_CLUB, npc="dog1", npcName="Dogs Commander", faction="the-dogs", chars=["dog2", "dog3", "dog4"], guards=4, undetected=True),
    obj("collect", "Take the federal payment ledger", anchor=DOGS_CLUB, label="the payment ledger", undetected=True),
    obj("escape", "Vanish", radius=150, undetected=True)],
    rep={"the-dogs": -20, "the-dragons": 15}, end="ninja_ending")
beat("ni_02_end", [("New Miami", "Every camera in the Dogs' garage went dark at once. Nobody could say when.")])
beat("ni_03_end", [("Ninja", "A commander who thinks he's a general. A fed who thinks he's a king. Neither saw me.")])
ending("ninja_ending", "~zone:2", "SILENT DRAGON · THE END", [
    ("New Miami", "The Dogs lost their commander and never found a scratch on the door."),
    ("New Miami", "Edgewater never burned. The ledger reached the Skydeck by morning."),
    ("Ninja", "...")], frm=(-60, 45, 50), to=(-24, 16, 20))
arc("ninja", ["ni_02", "ni_03", "ni_04"], "ninja_ending")

# =====================================================================================================================
# THE DOGS · Dogs of War
# =====================================================================================================================
V += [
    conv("dg_street", [
        line("Dogs Commander", "The armoury was a raid. Now we take a street and keep it."),
        line("Dog", "Which street?"),
        line("Dogs Commander", "The Dragons' bar by the water, {at:" + ELDERS + "}. Their elders drink there. When it's ours, Edgewater knows."),
    ]),
    conv("dg_supplier", [
        line("Special Agent Brian Snatchem", "Commander. You took a street. Very professional."),
        line("Dogs Commander", "You said more rifles."),
        line("Special Agent Brian Snatchem", "More rifles, more streets, more news. Hold Edgewater a week and the city is grateful to whoever ends it."),
        line("Dogs Commander", "Whoever ends it. Meaning you.", choices=[
            choice("\"Meaning us. Partners.\"", None, "dg_partner"),
            choice("\"You're using my men as a headline.\"", None, "dg_headline", {FED: -10})]),
        line("Special Agent Brian Snatchem", "Your shipment is at the Port fence. Collect it. Then we'll talk about partners."),
    ]),
    conv("dg_end", [
        line("Dog", "Feds on the floor. Commander, they'll come for us now."),
        line("Dogs Commander", "Let them. We were soldiers before anybody bought us."),
        line("Dog", "And the city?"),
        line("Dogs Commander", "We take it the way soldiers do. One street at a time, and nobody's dogs."),
    ]),
]
mission("dg_02", "dogs", "Take a Street", "The armoury was a raid. Now the Dogs take a Dragons street and keep it.", 1000, [
    obj("companions", "Your fire team is with you", companions=["dog2", "dog3"]),
    obj("talk", "Orders at the garage", anchor="~store:Velvet Pulse Auto Repair Garage 024", npc="dog4", npcName="Dog", conversation="dg_street"),
    obj("goto", "Move on the Dragons' bar", anchor=ELDERS, radius=35),
    obj("hack", "Kill the Dragons' cameras first", anchor=ELDERS, count=2, seconds=3),
    obj("kill", "Take the street", anchor=ELDERS, faction="the-dragons", chars=["dragon1", "dragon2", "dragon3", "dragon4"], count=7)],
    rep={"the-dragons": -15, "the-dogs": 10}, end="dg_02_end")
mission("dg_03", "dogs", "The Supplier", "Meet the man who sells you police rifles, and collect his next shipment.", 1200, [
    obj("companions", "Your fire team is with you", companions=["dog2", "dog3"]),
    obj("talk", "Meet the supplier at his garage", anchor=FED_GARAGE, npc="fbi", npcName="Special Agent Brian Snatchem", conversation="dg_supplier"),
    obj("goto", "Go to the Port fence", anchor="portgate", radius=40),
    obj("collect", "Load the rifle shipment", anchor="portgate", label="the rifle shipment"),
    obj("escape", "Get it away from the Port", radius=250)],
    rep={"the-dogs": 10}, end="dg_03_end")
mission("dg_04", "dogs", "Nobody's Dogs", "The supplier called your men a headline. Soldiers settle that.", 2000, [
    obj("companions", "Your fire team is with you", companions=["dog2", "dog3"]),
    obj("goto", "Back to the federal garage", anchor=FED_GARAGE, radius=35),
    obj("kill", "Clear the task force out", anchor=FED_GARAGE, faction=FED, chars=["dea"], count=6),
    obj("target", "The federal liaison who carried his messages", anchor=FED_GARAGE, npc="dea", npcName="Federal liaison", label="fed_liaison", faction=FED, chars=["dea"], guards=2),
    obj("talk", "Your men want to know what's next", anchor=FED_GARAGE, npc="dog4", npcName="Dog", conversation="dg_end")],
    rep={"the-dogs": 20, FED: -25}, end="dogs_ending")
beat("dg_02_end", [("Dogs Commander", "First street that's ours to keep. Plant the flag. Count the rounds.")])
beat("dg_03_end", [("Dogs Commander", "Rifles from a police ship, delivered by a federal agent. Something stinks, and it isn't the harbour.")])
ending("dogs_ending", "~zone:2", "DOGS OF WAR · THE END", [
    ("Dogs Commander", "We were bought once. Never again."),
    ("Dogs Commander", "Downtown is ours, one street in Edgewater is ours, and the rifles are paid for in federal blood."),
    ("Dogs Commander", "Raid. Load. Gone. And tomorrow, the next street.")], frm=(50, 40, -50), to=(20, 14, -20))
arc("dogs", ["dg_02", "dg_03", "dg_04"], "dogs_ending")

# =====================================================================================================================
# BOBBY · The Hacker Prince
# =====================================================================================================================
V += [
    conv("bo_trace", [
        line("Bobby", "The trace ran home. A van parked outside the bank on {at:" + BRICKELL_BANK + "}. Brickell, under Bully's nose."),
        line("Bobby", "Federal hardware. It talks to the police core every eleven seconds."),
        line("Bobby", "Patch two of the bank's cameras so they see what I want, then get close and listen.", choices=[
            choice("\"Ghost mode.\"", None, "bo_ghost2"),
            choice("\"How close is close?\"", None, "bo_close")]),
    ]),
    conv("bo_overheard", [
        line("Special Agent Brian Snatchem", "The kid patched the Port nodes. He's tracing us."),
        line("DEA Agent", "So pull the back door."),
        line("Special Agent Brian Snatchem", "Pull it? It's the only door into the police that Bully doesn't own. If we lose it, we lose the city. Lock it from the core. Tonight."),
    ]),
    conv("bo_commish", [
        line("AI Police Commissioner", "Director Bobby. My core is being written to by a process I cannot see."),
        line("Bobby", "That's the federal back door. They're about to lock it from the inside."),
        line("AI Police Commissioner", "Then you have my permission to perform surgery. Three core nodes. I will look the other way, which is the only direction I am currently allowed to look."),
    ]),
    conv("bo_papo", [
        line("Papo", "The police are ours again. All of them?"),
        line("Bobby", "Every camera, every drone. And a copy of every query the task force ever made. Names, bribes, routes."),
        line("Papo", "Bully will want to read it with a drink.", choices=[
            choice("\"It's a long read.\"", None, "bo_long"),
            choice("\"I'll have the highlights by morning.\"", None, "bo_highlights", {"scallywags": 5})]),
        line("Papo", "You did well, prince. The password is yours again. Change it."),
    ]),
]
mission("bo_02", "bobby", "Trace Route", "The intrusion has an address: a federal van outside a Brickell bank.", 1000, [
    obj("talk", "Bobby has the trace", anchor="tower", npc="bobbybeyond", npcName="Bobby", conversation="bo_trace"),
    obj("goto", "Go to the bank in Brickell", anchor=BRICKELL_BANK, radius=60),
    obj("hack", "Patch the bank's cameras, no police heat", anchor=BRICKELL_BANK, count=2, seconds=5, undetected=True),
    obj("eavesdrop", "Listen to the men by the van", anchor=BRICKELL_BANK, npc="fbi", npcName="Special Agent Brian Snatchem", chars=["dea"], label="DEA Agent", faction=FED, conversation="bo_overheard", seconds=16, radius=11, undetected=True),
    obj("escape", "Get clear before they lock it", radius=200, undetected=True)],
    rep={"scallywags": 10, FED: -5}, end="bo_02_end")
mission("bo_03", "bobby", "Root Access", "Tonight they lock the back door from inside the police core. Get there first.", 2200, [
    obj("goto", "Go to the Port fence", anchor="portgate", radius=40),
    obj("talk", "Ask the AI Commissioner for access", anchor="portgate", npc="cyborg", npcName="AI Police Commissioner", conversation="bo_commish"),
    obj("hack", "Purge the federal back door from three core nodes", anchor="portgate", count=3, seconds=6, faction=FED, chars=["dea"], guards=2),
    obj("kill", "The task force came to lock it themselves", anchor="portgate", faction=FED, chars=["dea", "fbi"], count=6),
    obj("goto", "Report to the Skydeck (G at the Scallywag Tower lobby)", anchor="skydeck:bar", radius=8),
    obj("talk", "Tell Papo", anchor="skydeck:bar", npc="papo", npcName="Papo", conversation="bo_papo")],
    rep={"scallywags": 20, FED: -25, "police": 10}, end="bobby_ending")
beat("bo_02_end", [("Bobby", "The only door into the police that Bully doesn't own. Not for long.")])
ending("bobby_ending", "tower", "THE HACKER PRINCE · THE END", [
    ("Bobby", "Forty thousand cameras, eleven thousand drones, one police AI. Every one of them answers to my password."),
    ("Bobby", "And now I've changed it."),
    ("Bobby", "Somebody will try again. I'll be watching. I'm always watching.")], frm=(180, 120, 140), to=(150, 95, 110))
arc("bobby", ["bo_02", "bo_03"], "bobby_ending")

# a world event once the task force has been hit from three directions
events.append({"id": "task_force_broken", "requires": ["we_03", "bo_03"], "cinematic": "task_force_broken", "banner": "NEW MIAMI · the federal task force is finished"})
C.append(cine("task_force_broken", [actor("me", "$player", "player")], [
    shot("tower", (420, 200, 420), (480, 240, 480), (0, 90, 0), 6, 50, [
        sub("New Miami", "The back door is shut. Snatchem is in a cell the police built themselves.", 0.5, 4.2),
        sub("New Miami", "Washington sends its regrets, and nobody else.", 5.0, 3.0)], title="THE TASK FORCE", fadeIn=True, fadeOut=True)]))

# the first mission of each story no longer ends "to be continued": every campaign has an ending
for c in campaigns:
    assert c.get("ending"), c["id"] + " has no ending"
