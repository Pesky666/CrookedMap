window.EPISODE_SEED = {
  "$schema": "crooked-map-episode-v1",
  "id": "EP01",
  "title": "Episode 1",
  "scene": "Episode 1",
  "summary": "Find the lost shrine of St. Kecks, help the Daves, and claim the Rat King's crown for Vetch.",
  "players": [
    { "id": "PIP", "displayName": "Pip" },
    { "id": "BRAMBLE", "displayName": "Bramble", "legacyEngineId": "BRONCH" }
  ],
  "locations": [
    { "id": "EP01_PUB", "displayName": "'THE CROOKED MAP' TAVERN", "sceneObject": "LOCATION_PUB", "characters": ["DAVE_BARMAID", "BRAVE_SIR_SCRUFFLES", "LOTTERY_POSTER"], "exits": [{"to":"EP01_VILLAGE_SQUARE","portal":"EXIT_PUB_TO_SQUARE","entrance":"EP01_SQUARE_FROM_PUB"}] },
    { "id": "EP01_VILLAGE_SQUARE", "displayName": "THE VILLAGE SQUARE", "sceneObject": "LOCATION_VILLAGE_SQUARE", "characters": ["PIP_OR_BRAMBLE_COMPANION"], "exits": [{"to":"EP01_PUB"},{"to":"EP01_SHOP"},{"to":"EP01_WOODS"}] },
    { "id": "EP01_SHOP", "displayName": "SHOP", "sceneObject": "LOCATION_SHOP", "exits": [{"to":"EP01_VILLAGE_SQUARE"}] },
    { "id": "EP01_WOODS", "displayName": "CHEESEWEASEL WOODS", "sceneObject": "LOCATION_WOODS", "characters": ["DAVE_WASTRIL"], "items": ["RAKE"], "encounters": ["RAT_PACK"], "exits": [{"to":"EP01_VILLAGE_SQUARE"},{"to":"EP01_POND"},{"to":"EP01_FOREST_SHRINE"},{"to":"EP01_DUNGEON"}] },
    { "id": "EP01_POND", "displayName": "POOK'S POND", "sceneObject": "LOCATION_POND", "activities": ["POOKS_POND_FISHING"], "exits": [{"to":"EP01_WOODS"},{"to":"EP01_DUNGEON"}] },
    { "id": "EP01_FOREST_SHRINE", "aliases": ["EP01_FOREST SHRINE"], "displayName": "FOREST SHRINE", "sceneObject": "LOCATION_SHRINE", "characters": ["VETCH"], "onFirstEntry": [{"completeQuest":"FIND_SHRINE"},{"playDialogue":"SHRINE_MEMORY"}], "exits": [{"to":"EP01_WOODS"}] },
    { "id": "EP01_DUNGEON", "displayName": "DUSTY DUNGEON", "sceneObject": "LOCATION_DUNGEON", "encounters": ["RAT_KING"], "items": ["RAT_KING_CROWN"], "exits": [{"to":"EP01_WOODS"},{"to":"EP01_POND"}] }
  ],
  "characters": [
    { "id": "PIP_OR_BRAMBLE_COMPANION", "displayName": "Companion", "sceneBinding": "inactive-player-character", "interactionDialogue": "OPENING_SHRINE_QUEST" },
    { "id": "DAVE_BARMAID", "displayName": "DAVE THE BARMAID", "sceneObject": "DAVE THE BARMAID", "interactionDialogue": "DAVE_BARMAID_RAKE", "shop": "TAVERN_LOTTERY" },
    { "id": "DAVE_WASTRIL", "displayName": "DAVE THE WASTRIL", "sceneObject": "DAVE THE WASTRIL", "interactionDialogue": "DAVE_WASTRIL_RAKE" },
    { "id": "VETCH", "displayName": "VETCH", "sceneObject": "VETCH", "interactionDialogue": "VETCH_RAT_KING" },
    { "id": "BRAVE_SIR_SCRUFFLES", "displayName": "BRAVE SIR SCRUFFLES", "sceneObject": "BRAVE SIR SCRUFFLES", "interactionDialogue": "SCRUFFLES_SLEEPING" },
    { "id": "LOTTERY_POSTER", "displayName": "POSTER", "sceneObject": "Poster", "interactionDialogue": "LOTTERY_POSTER" }
  ],
  "dialogues": [
    { "id": "OPENING_SHRINE_QUEST", "displayName": "Opening: Shrine Quest", "lines": [
      {"speaker":"companion","text":"Today's the day, Bramble!","pipText":"","brambleText":""},
      {"speaker":"player","text":"","pipText":"YOU SAY THAT EVERY SINGLE DAY.","brambleText":"YOU SAY THAT EVERY SINGLE DAY."},
      {"speaker":"companion","text":"OUR LUCK MUST CHANGE SOON...","pipText":"","brambleText":""},
      {"speaker":"player","text":"","pipText":"WE COULD TRY PRAYING AT THE LOST SHRINE OF ST. KECKS?","brambleText":"WE COULD TRY PRAYING AT THE LOST SHRINE OF ST. KECKS?"},
      {"speaker":"companion","text":"","pipText":"IT'S LOST FOR A REASON. BUT HEY, WHAT'S THE WORST THING THAT COULD HAPPEN (AGAIN).","brambleText":"IT'S LOST FOR A REASON. BUT HEY, WHAT'S THE WORST THING THAT COULD HAPPEN (AGAIN)."}
    ], "effects": [{"type":"startQuest","target":"FIND_SHRINE"}] },
    { "id": "DAVE_BARMAID_RAKE", "displayName": "Dave the Barmaid: Rake", "lines": [{"speaker":"DAVE_BARMAID","text":"FIND MY RAKE. IT HAS IMPORTANT LEAVES TO MOVE.","pipText":"","brambleText":""}], "effects": [{"type":"startQuest","target":"FIND_RAKE"}] },
    { "id": "DAVE_WASTRIL_RAKE", "displayName": "Dave the Wastrel: Rake", "lines": [{"speaker":"DAVE_WASTRIL","text":"FIND MY RAKE. IT HAS IMPORTANT LEAVES TO MOVE.","pipText":"","brambleText":""}], "effects": [{"type":"startQuest","target":"FIND_RAKE"}] },
    { "id": "VETCH_RAT_KING", "displayName": "Vetch: Rat King", "lines": [
      {"speaker":"VETCH","text":"IF YOU HAVE A COMPLETED FORM W1 I WILL WELCOME YOU.","pipText":"","brambleText":""},
      {"speaker":"VETCH","text":"JUST JOKING. IT'S FORM W42.","pipText":"","brambleText":""},
      {"speaker":"VETCH","text":"DISPENSING WITH THE PRELIMINARIES, HOW MAY VETCH (JOBSWORTH LEVEL 4) ASSIST YOU?","pipText":"","brambleText":""},
      {"speaker":"player","text":"","pipText":"FORM W-HAT? YOU GOT ANY QUESTS NEED QUESTING?","brambleText":"FORM W-HAT? I'M REQUESTING A QUEST."}
    ], "choices": [{"id":"accept","label":"YES?","next":"","effects":"startQuest:RAT_KING"},{"id":"refuse","label":"I SEE NO RATS.","next":"","effects":""}] },
    { "id": "SCRUFFLES_SLEEPING", "displayName": "Scruffles Sleeping", "lines": [{"speaker":"BRAVE_SIR_SCRUFFLES","text":"[zzzzzzz.... rats.... zzzzzzzz]","pipText":"","brambleText":""}] },
    { "id": "LOTTERY_POSTER", "displayName": "Lottery Poster", "lines": [{"speaker":"LOTTERY_POSTER","text":"LOTTERY OPEN\n\n- 1 groat per ticket, ask at the bar -","pipText":"","brambleText":""}] },
    { "id": "SHRINE_MEMORY", "displayName": "Shrine Memory", "trigger": "SHRINE_MEMORY_TRIGGER", "lines": [{"speaker":"player","text":"","pipText":"I REMEMBER THIS PLACE.","brambleText":"I REMEMBER THIS PLACE. WEIRD!"}] }
  ],
  "quests": [
    { "id": "FIND_SHRINE", "title": "FIND THE SHRINE", "description": "LOCATE THE LOST SHRINE OF ST. KECKS.", "icon": "QuestIcons/Shrine", "questGiver": "PIP_OR_BRAMBLE_COMPANION", "offerDialogue": "OPENING_SHRINE_QUEST", "activeDialogue": "", "completionDialogue": "SHRINE_MEMORY", "objectives": [{"type":"enterLocation","target":"EP01_FOREST_SHRINE","count":1}], "rewards": [], "completionEffects": [] },
    { "id": "FIND_RAKE", "title": "FIND THE RAKE", "description": "FIND THE MISSING RAKE AND RETURN IT TO ITS OWNER.", "icon": "QuestIcons/Rake", "questGiver": "DAVE_BARMAID", "offerDialogue": "DAVE_BARMAID_RAKE", "activeDialogue": "DAVE_BARMAID_RAKE", "completionDialogue": "DAVE_BARMAID_RAKE", "requiredItem": "RAKE", "objectives": [{"type":"collectItem","target":"RAKE","count":1},{"type":"turnInItem","target":"RAKE","count":1}], "rewards": [{"type":"gold","target":"","amount":1}], "completionEffects": [{"type":"consumeItem","target":"RAKE"}] },
    { "id": "RAT_KING", "title": "CLAIM THE RAT KING'S CROWN", "description": "BRING VETCH THE RAT KING'S CROWN. CHECK THE VILLAGE NOTICE FOR Ts AND Cs.", "icon": "QuestIcons/RatCrown", "questGiver": "VETCH", "offerDialogue": "VETCH_RAT_KING", "activeDialogue": "VETCH_RAT_KING", "completionDialogue": "VETCH_RAT_KING", "requiredItem": "RAT_KING_CROWN", "completionSequence": "EPISODE_END", "objectives": [{"type":"collectItem","target":"RAT_KING_CROWN","count":1},{"type":"turnInItem","target":"RAT_KING_CROWN","count":1}], "rewards": [{"type":"item","target":"LETTER","amount":1}], "completionEffects": [{"type":"consumeItem","target":"RAT_KING_CROWN"},{"type":"playSequence","target":"EPISODE_END"}] }
  ],
  "items": [
    {"id":"RAKE","displayName":"RAKE","description":"GOOD FOR LEAVES. TERRIBLE FOR SUBTLETY.","icon":"QuestIcons/Rake"},
    {"id":"LOTTERY_TICKET","displayName":"LOTTERY TICKET","description":"ONE ENTRY IN THE CROOKED MAP LOTTERY.","icon":"InventoryIcons/LotteryTicket"},
    {"id":"RAT_RING","displayName":"THE RAT RING","description":"THIS RING REALLY SMELLS OF... CHEESE?","icon":"InventoryIcons/RatRing"},
    {"id":"TROUT","displayName":"TROUT","description":"A TROUT WITH A POUT.","icon":"QuestIcons/TROUT"},
    {"id":"RAT_KING_CROWN","displayName":"RAT KING CROWN","description":"THE RAT KING'S CROWN.","icon":"QuestIcons/RatCrown"},
    {"id":"LETTER","displayName":"Letter","description":"Letter","icon":"InventoryIcons/Letter"}
  ],
  "shops": [{"id":"TAVERN_LOTTERY","displayName":"Tavern Lottery","seller":"DAVE_BARMAID","offers":[{"item":"LOTTERY_TICKET","price":1,"reward":"RAT_RING"}]}],
  "activities": [{"id":"POOKS_POND_FISHING","displayName":"Pook's Pond Fishing","type":"fishing","location":"EP01_POND","outcomes":[{"name":"MINNOW","weight":1},{"name":"WEEDS","weight":2},{"name":"TROUT","weight":1,"item":"TROUT"}]}],
  "encounters": [
    {"id":"RAT_PACK","displayName":"Rat Pack","location":"EP01_WOODS","sceneObject":"rat","defeatDrops":"","notes":"Attracted to a player carrying RAT_RING."},
    {"id":"RAT_KING","displayName":"Rat King","location":"EP01_DUNGEON","sceneObject":"RAT KING","defeatDrops":"RAT_KING_CROWN","notes":"Activates the crown pickup when defeated."}
  ],
  "sequences": [{"id":"EPISODE_END","displayName":"Episode ending","trigger":"questCompleted:RAT_KING","sceneObject":"EPISODE_TITLE","notes":"LAST_RAT runs between authored markers, then the iris closes and the end card appears."}]
};
