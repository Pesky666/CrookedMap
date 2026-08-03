# Dungeons & Flagons

## Season One: Season of the Witch

## One-person, one-week production constraint

This is a tiny game, not a full television season translated literally into six levels. The script may imply a large world, but production must reuse a very small set of rooms, characters and interactions.

### Hard scope

- Target **45–60 minutes total**, divided into six short episodes of roughly 6–10 minutes.
- Build **one tavern hub**, **one modular outdoor map** and **one modular indoor map**.
- Redress those maps with props, lighting, fog, signs and palette changes.
- Use **one player controller**, **one companion controller**, **one NPC interaction system** and **one enemy behaviour** with different presentation.
- Keep Attack, Dodge and Interact, but make Interact the solution to most encounters.
- Use no more than **three active NPCs in a room** outside the final static feast tableau.
- Deliver story mostly through dialogue boxes, portraits and characters entering or leaving—not bespoke cinematics.
- Each episode gets one new prop behaviour, not one new foundational system.
- Include **one three-room dungeon**, reached by a long outdoor route in Episode 1 and reused through a tavern shortcut thereafter.
- Collections are fixed interaction points with dialogue rewards. Do not build inventory trading or branching economies.
- The Episode 6 “crowd” is assembled from stationary sprites/models, portraits and off-screen voices. It does not require crowd AI.

### Reuse budget

| Reusable element | Episode variations |
|---|---|
| Tavern | Morning, paperwork office, choir stage, market stall, Witchseason finale |
| Outdoor map | Wood, mountain switchbacks, mushroom forest, floating-market walkways |
| Indoor map | Permit archive, library, Witch's impossible tavern |
| Dungeon | Barrel cellar, paper vault, mushroom crypt, library undercroft |
| Basic enemy | Slime, paper bundle, angry instrument, loose book |
| Charge boss | Barrel King, Bureau Dragon head, giant gull, Sad Dragon |
| Interaction puzzle | Ring bell, stamp form, play note, return object, choose dialogue prop |
| NPC base face | Hair, hat, beard, glasses, palette and costume overlays create different identities |
| Brave Sir Scruffles | One cat model; fixed perches, one walk cycle, one paw-swipe and one heroic idle |

If a scene requires a new system, rewrite the scene around a door, carried prop, dialogue choice, trigger volume or existing enemy state.

### The one dungeon and its shortcut

The season has one compact dungeon: **The Underbarrel**. It is three modular rooms and one boss arena beneath Crooked Wood.

On the first visit, its entrance is deliberately inconvenient. The player leaves The Crooked Map, crosses Crooked Wood, passes the wolves, opens the abandoned picnic gate and descends the old brewery steps.

At the end of Episode 1, the Barrel King opens the dungeon's service exit. It leads directly through a small door beneath the tavern stairs bearing a large painted sign:

> **DEFINITELY NOT A DUNGEON**

The door is visible and interactable from the beginning. Before the reveal, examining it produces increasingly implausible cupboard descriptions. Nobody calls attention to the sign.

Once unlocked, it becomes a permanent shortcut into The Underbarrel. Later episodes redress the same rooms and enter through this door. The long woodland route remains available for missed tankards.

Implementation requires one door flag, one dungeon scene and prop/lighting variants—not multiple dungeons.

Brave Sir Scruffles' cat flap is built into the secret door. He uses it from the beginning, but the player cannot follow. During the shortcut reveal, he emerges from the dungeon side before the door opens, proving that he has known the short route all along.

### Minimum shippable version

If time contracts, retain:

1. Episode 1 as the complete tutorial.
2. One short montage quest representing Episodes 2–4.
3. Episode 5's library reveal.
4. Episode 6's tavern farce and emotional ending.

The six episode titles can still appear as chapter cards even when the middle three are two- or three-minute vignettes.

### The comic engine

The Witch is Pip's mother.

Pip does **not** know it. She believes her mother, Mara, died during the original Witchseason and privately blames the Witch for that death. Dave the Barmaid, the Witch and Brave Sir Scruffles know the truth. Several other people possess fragments without understanding what they mean.

There are an improbable number of unrelated Daves in this world, especially among the recurring tavern and quest cast. It is an unexplained comic pattern, not a universal law. Pip, Bronch, the Witch and many other people have other names. Nobody comments on the abundance of Daves.

The season uses classic farce architecture:

1. **A dangerous secret:** the Witch is Pip's supposedly dead mother.
2. **A reasonable fear:** Dave the Barmaid believes the truth will destroy Pip's memory of her mother and make her feel abandoned twice.
3. **A small lie:** Dave told young Pip that Mara died during Witchseason.
4. **Maintenance lies:** every episode forces Dave—and later the disguised Witch—to explain new evidence.
5. **A circulating prop:** an undelivered letter keeps changing hands.
6. **Mistaken identities:** Bronch repeatedly encounters the Witch without recognising her.
7. **Entrances and exits:** people arrive precisely when they must not meet.
8. **Acceleration:** each solution creates two new complications.
9. **The forced gathering:** by Episode 6, every major character, lie, prop and grievance occupies The Crooked Map at once.
10. **Public exposure:** Dave's secret and the Witch's identity are revealed at the worst possible moment.
11. **Emotional release:** the truth is painful but less catastrophic than the machinery built to hide it.

### Brave Sir Scruffles

Brave Sir Scruffles is The Crooked Map's cat. He is small, orange, extremely fluffy and addressed by his complete title whenever paperwork is involved.

Bronch believes they are heroic rivals. Brave Sir Scruffles is unaware of this.

#### Backstory

Scruffles belonged to Pip when she was very young. She called him **Sir Scruffles** after trying to knight him with a butter knife. Her mother added **Brave** later, and unlike every grand title Bronch gives himself, this one was earned.

During the first Witchseason, Pip became lost among the folded roads. Scruffles found her. He led her through The Underbarrel, squeezed through the cat flap beneath The Crooked Map's stairs and made enough noise for Dave the Barmaid to discover them. This is the actual heroic quest recorded on his licence.

When the Witch accepted exile, Scruffles stayed in the tavern to watch over Pip. Pip was too young and frightened to remember that he had once been hers; she simply grew up believing The Crooked Map had always contained a cat. His unnaturally long life is an after-effect of spending too long inside Witchseason. Nobody finds this worth discussing.

Scruffles therefore knows:

- the hidden route into The Underbarrel;
- that Pip was the Witch's missing child;
- that the Witch left to protect Pip;
- and that Pip never received her mother's letter.

He cannot explain any of it because he is a cat. Pip does not know he was once hers. His entire season arc consists of trying to put the right people and objects in the same room.

The reveal should arrive through objects rather than exposition. In Episode 5, the restored history includes a tiny illustration of a kitten leading a child through the cat flap. Pip recognises his torn left ear. Dave the Goblin then reads the original licence entry:

> **BRAVE SIR SCRUFFLES**  
> Recovery of one lost child.  
> Route: classified.  
> Signature: one muddy paw.

He never speaks. Other characters interpret the same look differently:

- Bronch sees a challenge.
- Pip sees a cat who wants the warm chair.
- Dave the Barmaid sees someone who has missed lunch.
- Dave the Goblin sees a fully licensed adventurer.
- The Witch is the only person he immediately obeys.

His comedy comes from placement rather than animation. He is always sitting at the destination before the heroes arrive, including sealed rooms. Nobody explains how.

#### Production rules

- No free-roaming cat AI or pathfinding.
- Teleport him between authored perch points when the player crosses triggers.
- Required animations: idle, sleep, walk, paw-swipe and optional jump.
- Use off-screen meows and falling props for actions the budget cannot animate.
- He may reveal clues or trigger mechanisms, but he must not solve mandatory puzzles for the player.
- His season arc is visual: he gradually moves from the tavern hearth to the Witch's chair, signalling that she belongs before anyone says so.

### Disguise rule

Disguises are encouraged because they serve both the farce and the production budget.

All major disguise identities reuse the same face asset. Recognition is communicated through one strong accessory, one colour and one posture:

| Identity | Reused asset treatment |
|---|---|
| The Witch | Uncovered face, pointed hat, black-violet palette |
| Mavis the Herbalist | Same face, green shawl, round glasses, herb basket |
| Dave the Barmaid disguised as the Witch | Same Barmaid face, Witch hat placed over beard |
| Bronch as the Acting Witch | Bronch face, cheap paper hat, badly applied beauty spot |
| Pip avoiding recognition after Episode 5 | Pip face, oversized Dave-style beard tied with visible string |

The disguises should be visibly inadequate. Characters accept them because of confidence, paperwork, politeness or narrative expectation. The player must always recognise the performer immediately.

Do not make alternate facial rigs, lip-sync sets or bespoke disguise animations. Swap accessories and portrait layers; use a short spin, smoke puff or screen wipe for costume changes.

The comedy follows Feydeau and *Fawlty Towers*: characters pursue clear, incompatible objectives with absolute seriousness. The structure also borrows Greek dramatic irony: the audience gradually suspects that Pip is condemning her own mother whenever she condemns the Witch, while Pip remains unaware until Episode 5.

### British farce patterns applied

The season also uses the consequence-driven patterns identified in CineNoir's survey, *The Architecture of Absurdity: 10 Definitive British Farces*:

- **Social rigidity creates the pressure.** The Department's rules, Pip's emotional reserve and Bronch's idea of heroism are systems characters struggle to preserve after those systems stop fitting reality.
- **The innocent obstacle is the strongest one.** A helpful Dave, a child-sized chair, a gull or an apologetic slime defeats careful deception simply by behaving honestly.
- **Idiocy is precisely timed.** Apparently spontaneous disasters must be scripted as exact chains of cause and effect. Nobody creates chaos merely because the scene needs a joke.
- **Closed rooms force public humiliation.** The library and tavern compress private grief until it must become public.
- **A trivial object ruins the perfect plan.** The seating card, confidential sticker, mushroom consent form, deed and letter each carry more destructive power than a sword.
- **Bureaucracy remains banal at dangerous moments.** Dave the Goblin treats exile, family identity and the end of time as filing classifications. The comedy never erases the cost.
- **Local cunning opposes official order.** The tavern community ultimately defeats the Department's erasure through shared memory, mild document fraud and dinner.
- **The anxiety curve accelerates.** Episode 6 plays substantially in real time; background noise, arrivals and unresolved objectives accumulate until Dave and the Witch can no longer maintain the lie around Pip.
- **Collective hysteria misidentifies the hero and villain.** Bronch is celebrated while causing complications; the Witch is condemned while returning lost things; Pip appears sensible while creating the central chaos.
- **Dignity is the comic casualty.** The emotional stakes stay real, but the visible loss is status: Pip's composure, Bronch's hero pose, the Witch's terrifying entrance and Dave the Barmaid's maternal authority all collapse in front of the entire pub.

The operational rule is: **every comic beat must alter the situation**. If a joke can be removed without changing who knows what, who possesses the prop or who is trapped where, it is flavour rather than farce and should be brief.

### Additional stage-comedy patterns applied

The second reference set contributes useful mechanisms, with several factual corrections:

| Work | Accurate mechanism to borrow | Season application |
|---|---|---|
| *The Rivals* | Jack Absolute courts Lydia as “Ensign Beverley,” while rival suitors and a duel turn romantic disguise into social danger. | Bronch and the disguised Witch think they are rivals for Pip's trust, but repeatedly help one another protect her. Their Episode 5 “duel” is an exchange of useful objects neither realises the other needs. |
| *The Importance of Being Earnest* | Parallel double lives, invented identities, obsession with a desirable name and a final lineage revelation. | The Witch invents “Mavis the Herbalist,” a harmless identity that becomes more socially welcome than her real self. Pip's lineage reveal then collapses the distinction between the feared Witch and the liked Mavis. |
| *Blithe Spirit* | A séance introduces an invisible former spouse into a current household; selective perception makes ordinary conversation appear deranged. | In Episode 3, only Pip can initially see Mavis's magical projection. Pip argues with the apparent stranger while Dave the Barmaid, who knows who she is, pretends to see nobody. |
| *The Odd Couple* | Two incompatible domestic systems turn habits, tidiness and care into conflict. | In Episode 6, Pip and her mother are magically forced to share the tavern quarters. Pip labels, schedules and suppresses; the Witch animates objects and leaves emotional mess everywhere. Their fight is expressed through domestic behaviour before exposition. |
| *The Producers* | A plan depends on failure but accidentally succeeds, converting concealment into celebrity. | Pip spreads an intentionally dull account of the Witch to make everyone lose interest. Bronch stages it as a tavern pageant; its spectacular awfulness becomes a hit and makes the Witch newly famous. |
| *The Full Monty* | Unemployed men turn economic humiliation into a risky public performance and find solidarity through exposure. | The finale's feast includes an amateur pageant in which villagers publicly perform the humiliating roles they played in the Witch's exile. Comic exposure becomes voluntary accountability rather than nudity or a wager. |
| *She Stoops to Conquer* | Marlow mistakes a private house for an inn; Kate deliberately adopts the appearance of lower status to learn his true character. | The Witch enters her own former tavern disguised as a travelling herbalist. Bronch treats the co-founder as hired help, revealing his kindness; officials treat her as disposable, revealing their prejudice. The place is misidentified along with the person. |
| *The Way of the World* | Dense courtship plots, impersonation, blackmail and property contracts culminate in a prior legal instrument defeating the extortion. | The original tavern deed and Witchseason abolition form are not lore decorations: their clauses determine who controls the tavern, the season and Pip's legal identity. Dave the Goblin wins the official confrontation with archived paperwork. |
| *The Glass Menagerie* | A subjective memory play organised around family obligation, escape and fragile symbolic objects—not a farce. | Borrow tone, not plot machinery. Pip's tiny childhood chair is the season's fragile memory object; quiet encounters with it create breathing space between farcical sequences. |
| *The Comedy of Errors* | Two pairs of separated twins with matching names generate escalating mistaken identity in one place and a final family recognition. | Do not add literal twins. Exploit the unusually large number of Daves: two radically different Daves share the same job title in Episode 6, making characters assign debts, confidences and accusations to the wrong one until the family recognition resolves the chaos. |

#### Corrections to the supplied summaries

- *The Rivals* does not simply concern two men fighting over one woman while accidentally helping each other; its stronger engine is Absolute's assumed identity, Lydia's romantic fantasy and the duel created by interlocking misinformation.
- *The Importance of Being Earnest* was first performed in 1895. Two men use “Ernest” identities, and two women attach absurd importance to that name.
- *Blithe Spirit* dates from 1941, not the 1930s. The central mechanism is a first wife's ghost disrupting her husband's second marriage.
- *The Producers* stage musical premiered in 2001, adapted from the 1967 film. Its scheme is theatrical investment fraud, not “Wall Street.”
- The British *Full Monty* stage play is by Simon Beaufoy, adapted from his film screenplay. The American musical has a book by Terrence McNally and music/lyrics by David Yazbek. Terry Johnson is not the author of either standard version.
- In *She Stoops to Conquer*, Kate Hardcastle poses as a barmaid/poor relation after Marlow mistakes her father's house for an inn; it is not a servant posing as a noblewoman to win a fortune.
- *The Way of the World* premiered in 1700, so “17th Century” is misleading. Its engine includes inheritance, impersonation, concealed relationships, blackmail and protective legal documents.
- *The Glass Menagerie* is a 1944 memory play and family drama, not a farce. Its theatrical subjectivity and fragile symbols are useful tonal references, but it should not guide joke construction.
- *The Comedy of Errors* uses two sets of separated identical twins, all gathered within one city and a compressed time frame; its final recognition is as important as the confusion.

### The truth beneath the lies

Years ago, the Witch protected the region by creating a magical fifth season: **Witchseason**, a brief interval when lost people and neglected things could find their way home.

During one Witchseason, Pip disappeared. Her mother panicked and refused to let the season end until Pip was found. Roads folded, buildings migrated and winter failed to arrive. The village called it a curse.

Pip was recovered, but the Department of Heroic Permits abolished Witchseason. The Witch accepted exile to prevent Pip being identified as her daughter and blamed for the damage. Before leaving, she asked Dave the Barmaid to give Pip a letter when Pip was old enough.

He never did. He thought silence would protect her.

Pip grew up believing her mother died during Witchseason and that the Witch was responsible. The Witch believes Pip learned the truth, received the letter and chose never to answer. Both women have constructed their lives around opposite versions of the same silence.

The Witch returns because Witchseason has started again without her. It is responding to all the forgotten creatures and objects helped by Bronch and Pip.

---

## The recurring farce machinery

### The portrait

A portrait of the Witch hangs above the tavern fireplace. It is repeatedly turned, covered, moved and misidentified. Nobody gets a clear look at it until Episode 6.

### The letter

The sealed letter is the central farce prop. It passes between Dave the Barmaid, Dave the Goblin, Bronch, various quest Daves and eventually the Witch. Everyone believes it is something else: a drinks invoice, a permit, a love letter, a warrant or a recipe.

### The three-note knock

The Witch always knocks three notes on a door before entering. Dave the Barmaid recognises it and immediately creates a diversion; Pip initially mistakes his panic for superstition. After Episode 5, the same knock makes Pip freeze. By Episode 6, the sound alone tells the player that the wrong person is about to enter.

### Dave the Barmaid's lie

Dave's original claim to young Pip was simple:

> “Your mother died during Witchseason. The Witch is gone.”

Every episode makes those two sentences harder to keep separate.

### Bronch's misunderstanding

Bronch thinks the Witch is his destined arch-enemy. He also repeatedly befriends a travelling herbalist named Mavis, never realising she is the Witch in an unconvincing shawl.

The disguise fools Bronch because he expects a villain. It also fools Pip, who has no reason to imagine that the feared Witch and her supposedly dead mother are the same woman. It does not fool Dave the Barmaid or Brave Sir Scruffles.

---

## Episode 1 — The Missing Barrel

### Self-contained story

The Barrel King leaves The Crooked Map after twelve years of unthanked service. Bronch and Pip bring him home by listening and making a proper toast.

The Barrel Court lies at the far end of The Underbarrel. The first quest therefore follows:

> Tavern → Crooked Wood → abandoned picnic gate → brewery steps → three-room dungeon → Barrel Court → secret tavern door

The three dungeon rooms teach the complete interaction vocabulary:

1. **Tap Room:** redirect a rolling barrel onto two floor switches.
2. **Cold Store:** dodge apologetic slimes and pull three corks to drain a flooded passage.
3. **Accounts Cellar:** use the wolves' lunch bell to interrupt a moving platform's “working hours.”

All three reuse mechanics already taught outdoors.

Brave Sir Scruffles appears on a perch in every room, always beyond the obstacle. In the Accounts Cellar he is asleep on the moving platform and remains perfectly still while it stops, starts and changes direction.

### Witch backstory seed

Bronch notices the Witch's portrait facing the wall. Pip repeats the village story that the Witch built the fireplace, cursed the western wood and vanished. Dave the Barmaid begins to correct her, then stops himself and blames the fireplace soot.

In Crooked Wood, the Barrel King has preserved an old staff-supper seating card:

> DAVE — BAR  
> DAVE — CELLAR  
> THE WITCH  
> LITTLE P—

The final name is hidden beneath a cider stain. Pip pockets the card before Bronch can inspect it.

### Farce turn

The episode establishes Dave's first visible evasion. Pip notices it but interprets it as grief over her mother's supposed death.

The innocent obstacle is Bronch. He repeats the village's Witch story to everyone as useful quest lore. Every repetition forces Dave to hear the false account he helped create.

The seating card changes hands exactly three times: Pip pockets it, an apologetic slime steals it while apologising, and Bronch retrieves it and gives it to Dave the Goblin as a receipt. Pip solves the immediate problem by claiming it belongs in the official archive, guaranteeing its return in Episode 2.

### End-of-quest shortcut reveal

The Barrel King refuses to take the long route home. He rolls through a cracked cellar wall, down a short passage and knocks open the tavern door marked **DEFINITELY NOT A DUNGEON**.

Before the door opens, Brave Sir Scruffles squeezes through its cat flap from the dungeon side, stretches and walks to the hearth. Pip notices. Bronch does not.

Dave the Barmaid stands on the other side with two bowls of stew.

**DAVE THE BARMAID**  
There you are. I wondered when you'd find the short way.

**PIP**  
You knew this was here?

**DAVE THE BARMAID**  
It says so on the door.

The sign remains unchanged after the shortcut unlocks.

### Echo of the finale

The Barrel King's hurt comes from being valued only for what he provided. Pip understands abandonment faster than she can explain because she grew up believing her mother never came home.

---

## Episode 2 — Permit Mountain

### Self-contained story

Dave the Goblin forgot to stamp his own paperwork. Bronch and Pip climb the vertical bureaucracy, fight paper monsters and face the Bureau Dragon.

### Witch backstory seed

The archives contain the official abolition of Witchseason. A supplementary form identifies the Witch's dependent child, but the name is hidden by a removable **CONFIDENTIAL** sticker.

Dave the Barmaid secretly asks Pip to retrieve the form before it is destroyed. Pip believes it contains evidence that the Witch caused her mother's death. Bronch tries to get it stamped, believing it is their Adventure Licence.

### Farce escalation

- Pip claims she wants the form because the paper is “emotionally dangerous.”
- Bronch gives it to Dave the Goblin for safekeeping.
- Dave the Goblin places it inside Dave the Barmaid's unopened letter.
- The Bureau Dragon swallows the envelope.
- Pip must rescue the very evidence she wanted destroyed.

Run the final climb on an accelerating deadline: the archive automatically files all loose documents at five o'clock. Bells mark each quarter-hour, paper enemies become more numerous and Dave the Goblin grows calmer as Pip grows desperate. The apparently harmless **CONFIDENTIAL** sticker is the trivial object that defeats Pip's plan: it sticks to Bronch, falls onto the wrong form and publicly reclassifies him as the Witch's dependent child.

### Truth revealed

The Witch did not simply curse the region. She prolonged Witchseason while searching for a missing child.

Pip tells Bronch the child was probably “a goat or a municipal infant.”

### Accidental success

To enter the archive unnoticed, the Witch files herself as **Mavis the Herbalist: Minor Seasonal Contractor**. Pip meets Mavis without recognising her. Bronch assumes the dull cover is a brilliant infiltration scheme, and his retelling turns Mavis into a folk hero among junior clerks.

Brave Sir Scruffles already possesses an official Hero Licence. Dave the Goblin accepted his muddy paw print as a signature. Bronch spends the episode trying to discover which quest the cat completed; the relevant line remains hidden beneath a **CLASSIFIED** sticker.

---

## Episode 3 — Mushroom Choir

### Self-contained story

A forest will not stop singing. The heroes collect musical mushrooms and restore the missing harmony while battling aggressive instruments.

### Witch backstory seed

The choir sings a folk memory of the night the child returned:

> The Witch held the season, the Witch barred the snow,  
> Till her little one came where lost children go.

The last verse contains the child's name, but the lead mushroom refuses to sing without written parental consent.

### Farce escalation

- Pip signs as the lost child's surviving representative, believing the child and mother are both dead.
- Dave the Goblin witnesses the signature and assumes Pip is making an unauthorised genealogical claim.
- Bronch assumes Pip is protecting an elderly singer named Dave.
- The travelling herbalist Mavis arrives and signs the same form in the same handwriting.
- The Witch recognises Pip. Pip sees only Mavis, an intrusive stranger who feels inexplicably familiar.

At first Mavis is a magical projection visible only to Pip. The audience sees her; Bronch sees an empty patch of ground. Mavis knows intimate details about Pip and repeatedly disguises them as herbal diagnoses. Consuming a musical mushroom spore makes the projection visible, so perception spreads from character to character in the worst possible order.

They conduct an excruciatingly polite conversation while Bronch stands between them.

**MAVIS**  
You still pull that face when you're frightened.

**PIP**  
We've never met.

**MAVIS**  
No. Of course not.

**BRONCH**  
You two would get on.

This scene should be cold and rhythmic rather than frantic. Mavis speaks with accidental maternal familiarity; Pip responds with mounting suspicion. Mushrooms repeat Mavis's half-swallowed endearments as song while Dave desperately claims they are botanical terminology.

The innocent obstacle is the lead mushroom, which is incapable of lying because it can only repeat what it hears. Pip repeatedly moves it out of earshot; Bronch repeatedly brings it back because “the witness deserves inclusion.”

This borrows *Blithe Spirit*'s selective-perception engine but redirects it from romantic jealousy to mother-daughter estrangement.

Brave Sir Scruffles can see the Witch's projection before Pip does. He follows the “empty” space, providing the first visual clue that somebody is present without requiring a new effect.

### Truth revealed

The Witch found her child, but left immediately afterward. The audience still does not know that exile was the price of Pip's safety.

---

## Episode 4 — The Floating Market

### Self-contained story

A market village drifts through the clouds while a gigantic gull steals everyone's shopping to build a nest.

### Witch backstory seed

A trader owns the original deed to The Crooked Map. It names Dave the Barmaid and the Witch as co-founders. Attached is a tiny bill for “one child's chair.”

The Witch, still disguised as the herbalist, wants the deed. Pip wants it first. Dave the Barmaid sends Bronch to buy it without explaining why.

### Farce acceleration

The deed circulates through a chain of trades:

1. Pip buys it with a Fancy Tankard.
2. Bronch trades for the same tankard and unknowingly buys the deed back.
3. The gull steals it for its nest.
4. Dave the Goblin mistakes it for a flight permit and stamps it.
5. The Witch steals it from Dave the Goblin.
6. Pip steals it from the Witch.
7. Bronch presents it to both women, expecting praise.

Pip and the Witch hide on opposite sides of the same market stall, repeatedly emerging to give Bronch contradictory instructions.

Block this as a spatial farce in miniature. The stall has two curtains, a counter and a trapdoor into the gull's nest. Every trade changes both ownership and position. The player should always understand where the deed is even when no character does.

The gull is the innocent old-lady obstacle: it cannot be intimidated, bribed or persuaded by status. It wants a shiny lining for its nest. Its simple need dismantles four sophisticated plans.

### The deliberately bad pageant

Pip commissions Bronch to perform a painfully dull market-square history called **The Witch: Mostly Gardening**. Her intention is to make the crowd forget the Witch. Bronch adds sword fights, a flying cauldron and an eleven-minute death scene for himself. The show becomes the market's biggest hit.

The failure of Pip's failure-plan has a concrete consequence: by sunset, traders sell witch hats and sing the forbidden three-note melody. This new popularity convinces the real Witch that the village is profiting from a caricature after erasing the woman.

Brave Sir Scruffles sits on the deed whenever Pip needs it and moves whenever somebody else reaches for it. His one paw-swipe animation causes two transfers in the prop chain.

### Truth revealed

The Witch helped build The Crooked Map. She did not merely visit it. Pip's childhood chair was kept there.

### Act break

The Witch sees that her portrait has been cut from a souvenir copy of the deed. She concludes that Pip erased her willingly. She decides to open Witchseason and reclaim every lost thing at once.

---

## Episode 5 — The Sad Dragon Library

### Function in the farce

Episode 5 is the compression chamber. Separate lies and mistaken identities collide. The audience learns the whole backstory; the characters still possess incompatible fragments.

### Setup

Books are escaping from the library because Witchseason is pulling censored stories west. Dave the Librarian hires Bronch and Pip to retrieve **A Complete and Entirely Accurate History of the Crooked Map**.

Dave the Barmaid secretly comes to recover his letter. The Witch comes for the same book. Dave the Goblin comes to arrest whoever forged the signature in Episode 3. None must meet.

The library supplies classic farce doors:

- Reading Room
- Restricted History
- Dragon's Office
- Returns Chute
- Broom Cupboard

The level is a closed-room farce about grief and family secrets. Once the first page is restored, the front entrance locks under a Preservation Order. No new location is introduced afterward; complexity comes from recombining the same five doors, characters and props.

Every door deposits its occupant somewhere unexpected when an escaped geography book is open.

For the shipped build, show only three physical doors: Reading Room, Restricted History and Broom Cupboard. The Dragon's Office and Returns Chute are off-screen destinations represented by sound effects and characters re-entering with changed props.

### Central gameplay mechanic

Opening books changes the rules of adjacent rooms. Players use books to control who can enter which door:

- A romance makes everyone mistake the letter for a love letter.
- A crime novel makes everyone conceal evidence.
- A book of etiquette prevents anyone leaving before introductions are complete.
- A Greek tragedy causes characters to announce true intentions in formal verse.
- A censored history creates literal gaps in rooms and dialogue.

#### One-week implementation

Do not simulate arbitrary books or room rules. Use one pedestal with three fixed states:

1. **Romance:** pink light; the letter receives the LOVE LETTER label.
2. **Etiquette:** blue light; one exit locks until the player performs an introduction.
3. **Censored History:** black light; three platforms and three dialogue lines toggle off.

Each state is one scene-wide variable that activates prepared objects. The crime and tragedy effects survive as dialogue jokes, not separate mechanics.

### Sequence of escalating complications

1. Pip hides Dave the Barmaid in the broom cupboard before the Witch enters.
2. Bronch hides the Witch in the same cupboard because he thinks Dave the Goblin is pursuing an innocent herbalist.
3. Dave the Barmaid and the Witch are trapped together but separated by a shelf of brooms.
4. Neither speaks because each assumes the other does not know who they are.
5. Dave the Goblin arrives with the letter, now inside an evidence envelope.
6. The Sad Dragon eats the envelope to prevent the censored history being restored.
7. The dragon hiccups pages into five different books.
8. Each recovered page reveals another piece of the truth in front of the wrong combination of characters.

### The accidental allies' duel

Bronch believes the herbalist is being held hostage by the Witch. The Witch believes Bronch is helping the Department capture Pip. They challenge each other among the moving shelves.

The “weapons” are quest objects circulating between them:

- Bronch throws the Witch a Temporary Sword Waiver as an insult; it legally permits her to cut a cursed chain.
- The Witch hurls the tavern key at Bronch; it opens the Restricted History door behind him.
- Bronch returns the old seating card; it proves Pip had a childhood place at the tavern.
- The Witch returns his dropped sword; he uses it to cut the letter from the Dragon's evidence bundle.

They spend the entire duel advancing the same rescue while believing they are thwarting one another. Pip watches from the balcony, unable to stop them without revealing that both are trying to protect her.

The sequence must be mechanically exact:

| Beat | Pip's correction | Immediate success | Consequence |
|---|---|---|---|
| 1 | Hides Dave the Barmaid | Mavis sees an empty room | Barmaid overhears Pip accuse him of hiding evidence about her mother |
| 2 | Hides the Witch | Goblin cannot question her | Witch is trapped beside Barmaid |
| 3 | Moves the letter | Bronch cannot read it | Dragon assumes it is censored history |
| 4 | Opens the crime novel | Everyone searches for evidence | Every innocent object becomes suspicious |
| 5 | Opens etiquette book | Stops a chase | Nobody may leave before Mavis explains how she knows Pip |
| 6 | Opens tragedy | Hides ordinary speech in verse | Characters involuntarily announce their motives |
| 7 | Restores final page | Defeats the history | Reveals Mavis's identity to Pip |

Each beat removes one escape route. The laugh comes from inevitability, not randomness.

### Boss — The Sad Dragon and the Accurate History

The sentient history attacks by rewriting characters' roles:

- Bronch becomes “The Celebrated Hero” and cannot interact with mundane objects.
- Pip becomes “The Orphan” and loses her attack action.
- Dave the Barmaid becomes “The Faithful Friend” and can only agree.
- The Witch becomes “The Wicked Witch” and every interaction casts a harmful spell.

The player wins by returning the missing pages, replacing archetypes with complicated truths.

Implementation: these role changes are dialogue labels and temporary input restrictions inside one encounter state machine. Do not create new abilities or AI. Bronch's heroic label disables Interact; Pip's daughter label disables Attack; restoring a page re-enables the button.

### Full backstory reveal

The completed book states:

- The Witch created Witchseason to return lost things.
- A child named Pip vanished during it.
- The Witch held the season open until Pip came home.
- The Department demanded the Witch's exile.
- The Witch accepted so Pip would not inherit public blame.
- Dave the Barmaid promised to deliver her letter when Pip was older.
- He failed to do so.

Pip understands each fact separately but refuses the implication until the final page identifies the Witch's ordinary name as **Mara**—the name Pip knows as her dead mother.

### Episode 5 climax

The Witch finally emerges from the broom cupboard in full view.

Bronch prepares to defend Pip.

**BRONCH**  
Stay behind me. I think that's the Witch.

**PIP**  
I know.

**THE WITCH**  
She ought to. I'm her mother.

Every door opens simultaneously. Dave the Barmaid, Dave the Goblin, Dave the Librarian and several loose books enter.

Silence.

**BRONCH**  
Pip?

**PIP**  
No. My mother died.

**DAVE THE BARMAID**  
Pip—

**PIP**  
You told me she died.

The Sad Dragon hiccups up the sealed letter. Before Pip can take it, a romance book opens. Bronch assumes it is a secret love letter from Dave the Barmaid to the Witch and reads the salutation aloud.

The Witch hears enough to believe Dave the Barmaid wrote to end their friendship. She takes the unopened letter and opens Witchseason.

Every library door blows off its hinges.

Brave Sir Scruffles sleeps on top of the Complete and Entirely Accurate History. Restoring its final page reveals the illustration of him leading young Pip home. When the Witch leaves, he wakes and follows her—the first tavern resident to choose her side openly.

**THE WITCH**  
If nobody can bear the truth, we shall have a season in which nothing can be hidden.

CUT TO BLACK.

---

## Episode 6 — Last Orders

### Function in the farce

Episode 6 is the forced gathering and catastrophic exposure. The entire season's cast converges on The Crooked Map. Every lie becomes physically unsustainable.

Witchseason traps the tavern in one endlessly repeating final evening. Doors now lead to locations from previous episodes. Anyone who exits through one returns through another carrying a new complication.

Implementation: reuse the tavern scene. Three doors send an NPC off-screen, play a sound, then return a pooled character with a different hat or held prop. Previous locations appear as static illustrated backdrops beyond the doorway; they are not loaded levels.

From the first three-note knock onward, the episode unfolds in near real time. A Last Orders clock remains visible. Its hands advance whenever Dave or the Witch evades Pip's questions and reverse whenever somebody tells an unwanted truth. The visual promise is clear: midnight cannot arrive until the truth does.

### Everyone's objective

- **Pip:** get the letter, learn why everyone lied to her and avoid being forced into an instant reconciliation.
- **Bronch:** reconcile Pip and the Witch with a heroic speech he has written himself.
- **The Witch:** recover every erased trace of her life, then leave forever.
- **Dave the Barmaid:** confess that he withheld the letter.
- **Dave the Goblin:** complete an official Hero Licence inspection.
- **The Barrel King:** serve the feast on schedule.
- **The Sad Dragon:** correct every historical inaccuracy aloud.
- **Everyone else:** attend Last Orders.

Nobody can achieve their goal without ruining someone else's.

### Movement One — The perfect evening

At first the repeating tavern feels comforting. Drinks refill, stew never cools and nobody has to say goodbye. Still reeling from the reveal, Pip keeps the Witch in the cellar and Dave the Barmaid in the kitchen so neither can corner her with an explanation.

Bronch repeatedly moves each through the same central room under bad disguises:

- The Witch wears Dave the Barmaid's spare dress.
- Dave the Barmaid wears the Witch's hat.
- Dave the Goblin identifies them entirely by paperwork and therefore accepts both disguises.
- Every other Dave recognises everyone but assumes the deception is part of a ceremony.

#### The odd couple room

Witchseason assigns family members one room until their dispute is resolved. Pip and her mother are locked into the tavern's tiny upstairs quarters between excursions.

Pip divides the room with labelled string: **PIP**, **WITCH**, **NEUTRAL CORRIDOR**. The Witch enchants the labels, which begin enforcing increasingly absurd borders. Pip folds every garment; the Witch's clothes fold themselves into birds. Pip schedules one five-minute interrogation; her mother stops the clock. Both insist their behaviour is practical.

These scenes expose character through incompatible domestic systems. They must remain playable micro-puzzles, not merely cutscenes: the player reorganises animated belongings to create a route to the door.

The disguises must not be credible. Their effectiveness comes from social rigidity: Dave the Goblin trusts forms over faces; Bronch trusts narrative roles over evidence; the guests are too polite to contradict their host.

### Movement Two — Doors, lies and returns

The five tavern doors connect to earlier episodes. Solving each returning crisis brings another group into the tavern:

- The Barrel Court arrives through the pantry.
- Permit Mountain's paper monsters pour from the privy.
- The Mushroom Choir emerges from the fireplace.
- The Floating Market docks at an upstairs window.
- The library books march through the cellar.

Only three doors exist in gameplay. The five arrivals are a timed dialogue sequence distributed across those doors. Each “group” is represented by one foreground character, off-screen voices and static silhouettes.

Past collectibles become props in the farce and tools in the puzzles. Fancy Tankards mark who has already heard which lie. Official stamps alter door permissions. Musical mushrooms reproduce overheard dialogue at disastrous moments.

The Department issues an **Acting Witch** certificate to Bronch because he portrayed her in the successful market pageant. The clerk mistakes “acting” for temporarily holding the magical office. Spells, accusations and centuries of back pay are assigned to Bronch while the actual Witch stands beside him correcting every detail. The error cannot be resolved until Dave the Goblin produces a form distinguishing theatrical performance from professional sorcery.

After the private Episode 5 reveal, Pip tries to prevent the entire tavern learning about it before she has processed it. Her improvised cover stories accumulate:

- Mavis and the Witch are separate women.
- “Mother” was a magical rank, not a relationship.
- Pip was adopted by the tavern.
- The portrait resembles her because old portraits are “notoriously approximate.”
- Dave the Barmaid wore the witch's hat first.

Each lie is disproved immediately by a new entrance.

#### The real-time anxiety curve

Escalate the sound and blocking in controlled layers:

1. Fire crackle, quiet conversation, one unresolved knock.
2. Kitchen bell and paper rustling.
3. Mushroom harmony and barrels rolling overhead.
4. Market traders calling through the windows.
5. Dragon correcting dialogue from the cellar.
6. Every door knocking with the Witch's three-note rhythm.
7. Sudden silence when the portrait turns around.

Pip begins the episode able to control entrances. By the midpoint she can only delay them. By the climax, every door opens without her.

### Movement Three — Public catastrophe

Bronch gathers everyone for his reconciliation speech. Pip forbids him to give it. Dave the Goblin mistakes it for Pip's Hero Licence testimony and orders him to proceed.

At the same moment:

- The Sad Dragon reads the true history.
- The mushrooms sing Pip's childhood name.
- The Barrel King produces the old seating card.
- The gull drops the original tavern deed.
- The portrait swings around above the fire.
- The Witch removes her disguise.

Pip and the Witch stand beneath the portrait. The resemblance is undeniable. The tavern learns what Pip only discovered in the library.

**BRONCH**  
In retrospect, the hats were a clue.

The family secret—and Dave the Barmaid's lie—is exposed to the whole tavern.

Nobody attacks her. Dave the Fisherman asks whether this changes the pudding arrangements.

Pip's imagined catastrophe fails to occur, leaving her with the more difficult task of speaking honestly.

This is the innocent-obstacle reversal: Pip has built a vast defensive machine against public condemnation, but the public is mainly concerned with supper. Her dignity collapses; her belonging does not.

### Final showdown — Mother and daughter

The Witch offers Pip control of Witchseason. Together they could preserve The Crooked Map exactly as it is: nobody leaving, nobody being lost, no painful future.

Pip is tempted. Her practicality has always been an attempt to prevent chaos and abandonment.

The boss meter reads:

> **THINGS LEFT UNSAID**

There is no attack phase. The player navigates a tavern packed with simultaneous arguments, retrieves the correct props and reconstructs the truth in order:

1. The child's chair proves Pip had a home in the tavern.
2. The abolition form proves the Witch accepted exile.
3. The song proves Pip was found.
4. The deed proves the Witch helped build the tavern.
5. The letter proves neither woman chose silence.

Implementation: this is a five-step interaction chain in the existing tavern. Each correct prop advances one integer, changes two dialogue portraits and places one decoration on the table. There is no dynamic argument simulation.

Each prop must arrive through a consequence established earlier, never coincidence:

- The Barrel King preserved the chair because management inventories furniture.
- Dave the Goblin archived the abolition form because Pip surrendered the seating card in Episode 1.
- The mushrooms know the song because Pip signed consent in Episode 3.
- The gull returns the deed because its egg has hatched and the nest is being cleared.
- The Sad Dragon coughs up the letter because it swallowed it in Episode 5.

The season's “perfect plan undone by a child's toy” is the tiny chair. Pip's mother sees it still set at the tavern table and loses control of Witchseason for one second. That small failure makes honest conversation possible.

Treat the chair in the quieter mode of a memory play. Noise drops away. The tavern briefly appears as Pip remembers it rather than as it objectively was: enormous hearth, unreachable table, her mother's coat hanging like a night sky. The sequence supplies emotional truth without claiming perfect factual memory.

### The community pageant

Dave the Goblin determines that the abolition of Witchseason cannot be reversed until the village formally records its role in the exile. Bronch proposes a pageant because his last one was “historically adjacent.”

Each returning Dave performs a humiliating part:

- Dave the Barmaid plays the official who chose silence.
- Dave the Goblin plays the frightened public.
- The Barrel King plays the Department furniture used as a witness stand.
- Bronch plays Pip, despite vigorous objections from Pip.
- Pip begins by refusing to participate, then interrupts Bronch's terrible impersonation to tell her own part.

The performance is funny because it is amateur, tactless and administratively mandatory. It matters because public embarrassment becomes chosen accountability. The village does not merely welcome the Witch; it admits what it did.

Implementation: present the pageant as six dialogue portraits over the tavern stage, using accessory swaps on the reusable face assets. One idle pose, one bow animation and one curtain transition are sufficient.

Dave the Barmaid admits he withheld the letter because he thought both of them were safer apart.

**DAVE THE BARMAID**  
I kept a chair for her. I should have opened the door.

The Witch finally gives Pip the letter. Pip does not read it aloud. She reads it silently, then returns it.

**PIP**  
You should have come back angry.

**THE WITCH**  
I have.

**PIP**  
Good. Stay for stew.

The Witch releases the repeating night. Morning begins.

### Resolution

Dave the Goblin discovers that Bronch and Pip have accidentally completed every requirement for an official Hero Licence.

**DAVE THE GOBLIN**  
Congratulations. You may now legally call yourselves heroes.

Bronch uses his licence to steady a wobbling table.

**BRONCH**  
Heroism.

Everyone gathers for the feast. The Witch sits near the door. Pip sits at the other end of the table. They are not instantly reconciled, but neither leaves.

The Mushroom Choir begins the restored song. Dave the Barmaid serves stew. The Barrel King serves the new drink. The tavern is crowded with evidence that strange things were brought home and remembered.

The almanac retains **WITCH** as a legitimate fifth season:

> **WITCHSEASON**  
> A short season for returning lost things.  
> Usually followed by breakfast.

Nobody saves the world. Tomorrow is simply allowed to happen.

Brave Sir Scruffles abandons his usual hearth cushion and curls up first on the Witch's empty chair, then in the space between her and Pip. The Witch scratches his chin. Pip quietly recognises the butter-knife nick in his old collar. It is the first time her mother smiles without disguise.

Dave the Goblin adds one final stamp to the cat's licence:

> **HEROISM CONFIRMED: EXTREMELY BRAVE, PROBABLY**

---

## Farce guardrails

- Every lie must solve the immediate problem and worsen the next one.
- Every prop must change hands at least three times before paying off.
- Entrances should occur at the worst plausible moment, never randomly.
- Characters must remain sincere; nobody thinks they are in a comedy.
- Bronch may be foolish, but his choices should occasionally reveal emotional intelligence.
- Before Episode 5, Pip must never knowingly conceal her relationship to the Witch; she does not know it exists.
- Pip's secrecy after the private Episode 5 reveal must arise from shock and a need for time, not shame or cruelty.
- The Witch must be funny, dangerous and genuinely hurt—not a misunderstood saint.
- Dave the Barmaid's kindness does not excuse his mistake.
- The Episode 5 identity reveal must genuinely shock Pip; clues may create unease or audience suspicion, never prior recognition.
- The Episode 6 public reveal should be socially anticlimactic and emotionally difficult: the crowd accepts the relationship quickly, but that does not oblige Pip to forgive either her mother or Dave.
- The final reconciliation opens a door; it does not repair the entire relationship in one scene.
- Treat geography as syntax: every door, hiding place and sightline must carry story information.
- Give the audience superior knowledge whenever possible. Suspense comes from knowing who is behind the door Pip is about to open.
- Do not confuse speed with escalation. A scene may be slow if pressure is increasing.
- Preserve a traceable chain of custody for every major prop.
- Make the official system ridiculous, but let its consequences remain real.
- End public hysteria with an individual choice: Pip invites her mother to stay for stew.

---

## Staging and gameplay verification checklist

Before scripting a farce sequence, answer:

1. What does each person want in this minute?
2. What truth must not be revealed?
3. Who has the dangerous prop?
4. Who does the audience believe is behind each door?
5. Which action fixes the immediate problem?
6. What worse problem does that action create?
7. What status or dignity is lost?
8. What changes mechanically for the player?
9. Can the next entrance be predicted in retrospect?
10. Does the sequence end in a genuinely different situation?

If the answers are unclear, the sequence needs rebuilding before dialogue polish.
