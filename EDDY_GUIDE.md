# EDDY Guide

EDDY is Crooked Map's offline episode authoring tool. It keeps a browser-local draft and
can save an episode JSON file directly into Unity. Nothing is uploaded.

## Open EDDY

Double-click `Tools/EpisodeEditor/Open EDDY.cmd`.

## Normal workflow

1. Edit Locations, Characters, Dialogue, Quests, Items, or other content sections.
2. Use **Check episode** to resolve broken IDs and references.
3. Choose **Save to Unity**.
4. On first save, select `Assets/Resources/Episodes/EP01.json`.
5. Return to Unity and allow the asset database to import the JSON before entering Play mode.

Use **Save a copy** for a portable backup. **Import** replaces the browser draft only after
the selected JSON parses successfully.

## Source of truth

EDDY's JSON is the source for NPC dialogue, Pip/Bramble wording variants, quest wording,
and dialogue choices. Scene `NPCDialogue` components are authored presentation and
collision components: the NPC must exist in the scene and have `NPCDialogue`, but story
text should be changed in EDDY rather than duplicated in the Inspector.

Each character's **Unity scene object** must exactly match its authored GameObject name.
Each character's **Default dialogue** points to a Dialogue record by stable ID.

## Feature examples

### 1. Location and exit

Create a Location record:

```text
Stable ID: EP01_PUB
Name shown to players: THE CROOKED MAP
Unity scene object: LOCATION_PUB
```

Add an **Exit** row on that location:

```text
To: EP01_VILLAGE_SQUARE
Portal: EXIT_PUB_TO_SQUARE
Entrance: EP01_SQUARE_FROM_PUB
```

The room artwork, `LocationPortal`, `LocationEntrance`, and colliders are still authored
on those named Unity objects. EDDY records the episode design and checks the IDs; it does
not generate rooms.

### 2. NPC binding

Create a Character record for Vetch:

```text
Stable ID: VETCH
Display name: VETCH
Unity scene object: VETCH
Default dialogue: VETCH_RAT_KING
```

The scene object `VETCH` needs an authored `NPCDialogue`, `Rigidbody2D`, and solid
collider. EDDY supplies the words; Unity supplies the actor and collision.

### 3. Single replayable dialogue

For a poster or sleeping NPC, make one Dialogue record with one line:

```text
Stable ID: LOTTERY_POSTER
Speaker: LOTTERY_POSTER
Shared text: LOTTERY OPEN. ONE GROAT PER TICKET. ASK AT THE BAR.
```

Every bump replays the same line. No quest or choice is required.

### 4. NPC → Current Player → NPC conversation

Use several lines in one Dialogue record:

```text
Speaker: VETCH
Shared text: FORM W42. FILL IT IN WITH A PENCIL MADE OF REGRET.

Speaker: player
Pip version: I ONLY BROUGHT A SWORD.
Bramble version: I HAVE A PENCIL. IT IS ALSO REGRET.

Speaker: VETCH
Shared text: THEN YOU ARE OVERQUALIFIED.
```

`player` always means the player who opened the conversation. Pip/Bramble versions
override Shared text only for that line.

## Dialogue

A Dialogue record can be a single replayable line or a sequence of lines. Set the line
speaker to `player` when the active player speaks. Use **Pip version** and **Bramble
version** only when the line differs by character; otherwise use Shared text.

For one or two answers at the end of an exchange, add **Player choices**:

```text
Label: SURE.
Next: DAVE_AFTER_AGREEMENT
Effects: startQuest:FIND_RAKE
```

`Next` is optional. When present, it points to another Dialogue ID. This is how routes
rejoin: write a small follow-up dialogue and direct both choices to the same later
dialogue when the story should converge.

### 5. Choice, consequence, and rejoin

Vetch can offer the Rat King job with two answers:

```text
Dialogue: VETCH_RAT_KING
Choice 1
  Label: SURE. WE LOVE RATS.
  Effects: startQuest:RAT_KING
  Next: VETCH_ACCEPTS_HELP

Choice 2
  Label: I SEE NO RATS.
  Next: VETCH_REFUSES_HELP
```

`VETCH_ACCEPTS_HELP` and `VETCH_REFUSES_HELP` can have different jokes, then each can
point to the same later dialogue such as `VETCH_WAITING_FOR_CROWN`. The episode remains
tight while the player owns the embarrassment.

### 6. Quest

Create the quest separately, then link it to its giver and dialogue:

```text
Stable ID: RAT_KING
Quest title: CLAIM THE RAT KING'S CROWN
Quest giver: VETCH
Required item: RAT_KING_CROWN
Quest icon resource path: QuestIcons/RatCrown
Offer dialogue: VETCH_RAT_KING
Reminder dialogue: VETCH_WAITING_FOR_CROWN
Completion dialogue: VETCH_CROWN_RETURNED
```

Use Objectives for what is tracked and Rewards for the payout. The stable ID is what
effects such as `startQuest:RAT_KING` use.

### 7. Item and icon

Create an Item record:

```text
Stable ID: RAT_RING
Display name: RAT RING
Description: THIS RING REALLY SMELLS OF... CHEESE?
Icon resource path: InventoryIcons/RatRing
```

Put the matching sprite at `Assets/Resources/InventoryIcons/RatRing.png`. Do not include
the file extension in the EDDY resource path.

### 8. Comic complication: Rat Ring

The lottery ticket is a player-caused shortcut toward easy money. Winning it gives the
Rat Ring instead, making rats follow its wearer. Author optional response scenesâ€”trying
to sell it back, blaming the companion, or pretending the rat swarm is deliberateâ€”but
keep the mandatory outcome: the rats must be led into the Dungeon. The variation is in
the farce, not in whether the episode has an ending.

### 9. Check episode before saving

Use **Check episode** before every Unity save. Fix errors first:

- an NPC has no scene object or default dialogue;
- a dialogue/quest/item ID is missing or duplicated;
- a quest points at a missing giver, item, location, or reward; or
- a choice's `Next` dialogue does not exist.

Warnings identify things worth reviewing, such as a character not assigned to a location.

## Comic complication

Choices should change the player's embarrassment, optional gags, and local reactions;
they should not create large exclusive plot branches. A player-caused desire for an easy
win, shortcut, or profit can create an escalating nuisance with a required resolution.
Episode 1's Rat Ring is the reference: winning the ring brings rats to the wearer, and
the players must ultimately lead them into the Dungeon.

## Content rules

- Use uppercase stable IDs with underscores, such as `RAT_KING`.
- Keep dialogue paths short and explicitly rejoin them.
- Put quest icons in `Assets/Resources/QuestIcons/` and use their resource path in EDDY.
- Keep scene layout, colliders, sprite references, and location geometry authored in Unity.
- Update this guide and `IMPLEMENTATION.md` whenever the EDDY data model changes.
