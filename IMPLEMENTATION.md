# Crooked Map — Implementation Guide

This is the living implementation guide for the Unity 6 prototype. Update it whenever gameplay architecture, controls, scene requirements, or authoring workflows change.

<a id="item-icon-assets"></a>
## Item icon assets

Keep new inventory artwork in `Assets/Resources/InventoryIcons/`, with a stable PascalCase
filename (for example `CheeseWheel.png`). `Assets/Resources/Inventory/` is also accepted
as an alias for future content. Inventory resolves `InventoryIcons`, then `Inventory`, then
the legacy `Sprites` location, and can render imported textures when no Sprite sub-asset is
available at runtime.

## Contents

- [Item icon assets](#item-icon-assets)
- [Version Status](#version-status)
- [Design Direction](#design-direction)
- [Controls](#controls)
- [Runtime Components](#runtime-components)
  - [PlayerController](#playercontroller)
  - [Split dialogue presentation](#split-dialogue-presentation)
  - [IrisWarpTrigger](#iriswarptrigger)
  - [EnemyBehaviour](#enemybehaviour)
  - [PushableObject2D](#pushableobject2d)
  - [InventoryManager](#inventorymanager)
  - [ItemPurchaseRedeemDialogue](#itempurchaseredeemdialogue)
  - [ItemAttractionBehaviour](#itemattractionbehaviour)
  - [QuestItemPickup](#questitempickup)
  - [DropOnDeath](#dropondeath)
  - [FishingSpot](#fishingspot)
  - [PauseMenuController and AudioVolumePanel](#pausemenucontroller-and-audiovolumepanel)
  - [ArmWrestleOpponent](#armwrestleopponent)
  - [NPCDialogue](#npcdialogue)
  - [TaskListManager](#tasklistmanager)
  - [GameSessionManager](#gamesessionmanager)
  - [PlayerLocationVolume and multiplayer cameras](#playerlocationvolume-and-multiplayer-cameras)
  - [LocationEntrance, LocationPortal, and LocationTransitionService](#locationentrance-locationportal-and-locationtransitionservice)
- [Location dialogue triggers](#location-dialogue-triggers)
- [Episode ending iris](#episode-ending-iris)
- [Authoring one action with several NPC reactions](#authoring-one-action-with-several-npc-reactions)
- [UI Hierarchy](#ui-hierarchy)
- [Creating the Rake Quest on NPC_1](#creating-the-rake-quest-on-npc_1)
- [Example: Vetch, Rat King, and Crown](#example-vetch-rat-king-and-crown)
- [Tags and Physics](#tags-and-physics)
- [Relevant Files](#relevant-files)
- [Asset organization](#asset-organization)
- [Current Architectural Notes](#current-architectural-notes)
- [Playtest QA Checklist](QA_CHECKLIST.md)

<a id="version-status"></a>
## Version Status

**MVP checkpoint — 31 July 2026**

This checkpoint contains the playable movement/combat loop, health and death, enemies, bump dialogue, task tracking, data-driven episodes, and the first inventory/automatic quest-item handoff workflow.

<a id="design-direction"></a>
## Design Direction

- Minimal lo-fi 2D presentation inspired by *Minit*, without a time limit.
- Short, episodic quests parodying classic fantasy RPG and rogue tropes.
- Rooms are authored manually in Unity. Runtime scripts must not generate scenes or room layouts.
- Prefer small components with one clear responsibility. Gameplay content should be configured in the Inspector or ScriptableObject assets rather than hard-coded.
- Episodes are standalone content packages. Episode identity, dialogue, tasks, item
  requirements, and location IDs are authored as data; adding an episode must not
  require episode-specific branches in runtime code.
- Prefer composition and encapsulated components. Runtime systems communicate through
  stable component APIs and IDs rather than scene-object knowledge or bespoke scripts.
- `Assets/Fonts/PressStart2P-Regular SDF.asset` is the project-wide TextMeshPro default
  font. New TMP world/UI text inherits it unless a component deliberately overrides it.
  `UiTypographyPolicy` enforces the only three TMP UI sizes: **Title 32**, **Body 16**,
  and **Button 8**. A TMP label beneath a Unity UI `Button` always receives the Button size.
  The Pause screen's large `Resume` and `Quit` actions are deliberate Body-size (16) button
  exceptions, because their authored panels have space for a full readable action label.
  It disables TMP autosizing so authored UI does not silently introduce a third size.
  The legacy IMGUI location-arrival banner has a direct `PressStart2P-Regular.ttf`
  reference on each `PlayerController`, because TMP source-font metadata is unavailable
  in a player build. `PlayerController.OnValidate` fills this authoring field whenever
  it is empty; save the scene after the script recompiles.

<a id="controls"></a>
## Controls

| Action | Player 1 keyboard | Player 2 keyboard | Each gamepad |
| --- | --- | --- | --- |
| Move | WASD | Arrow keys | Left stick or D-pad |
| Prepare/attack/dialogue | E | Right Shift | South button |
| Fish: cast / catch | E | Right Shift | South button |
| Toggle MIGHTY QUESTS | Tab | Backspace | West button |
| Toggle own inventory | R | Enter | North button |
| Back / close own inventory | Q | `/` | East button |
| Dialogue yes/no selection | `[` / `]` | `,` / `.` | D-pad left / right |
| Toggle / close Options | Escape (global) | Escape (global) | Start button |
| Previous inventory item | `[` | `,` | D-pad left or left shoulder |
| Next inventory item | `]` | `.` | D-pad right or right shoulder |
| Restart after death / ending | Delete | Delete | South button |

All Unity UI `Button` clicks use `Assets/Resources/SFX/ButtonBeep.wav` through the
shared Game Session audio source, including title, options, dialogue, and arm-wrestle
choice buttons.

Movement stops while preparing an attack, attacking, recovering, viewing the task list,
holding a conversation, or viewing the inventory.

While a normal NPC conversation, quest offer, purchase offer, or location dialogue is
open, the owning Player's **Back** control closes it (Q for Player 1, `/` for
Player 2). Escape remains reserved exclusively for the Options screen.

The authored Pause screen freezes the game. Its control reference is also visible while
paused: **Bronch** uses WASD / E / R / Q / Tab; **Pip** uses arrows / Right Shift /
Enter / `/` / Backspace. Escape is the shared keyboard key for Options; both use left stick or
D-pad / South / North / Start on a
gamepad.

Controls poll the Input System devices directly. The project does not use a generated
Input Actions asset.

<a id="runtime-components"></a>
## Runtime Components

<a id="playercontroller"></a>
### PlayerController

Owns player movement, facing, attack timing, health, contact damage, death, restarting, and heart presentation.

- Player-owned `Collider2D` pairs ignore one another, so Bronch and Pip can overlap and
  pass without applying physics forces or pushing in two-player mode. In one-player
  mode, the unselected character becomes a kinematic scene NPC instead: pair collisions
  are enabled so the selected Player can bump them and use their authored `NPCDialogue`,
  but the inactive character cannot be pushed. Their collisions with the world, enemies,
  pickups, exits, and location volumes remain enabled.
- Title selection clears transient movement/input locks before configuring either active
  Player. A dialogue, inventory, or previous one-player NPC interaction therefore cannot
  leave Player 1 locked when a two-player run starts.
- Room collision is authored per location. `PlayerLocationVolume` never creates or
  supplies a room collider, and Player movement is not clamped to its outline; add
  your own non-trigger `Collider2D` walls/TilemapCollider2D objects to keep Players in
  the room. Separately, add one authored trigger `Collider2D` to the location object
  for arrival detection and its outline; `PlayerLocationVolume` enforces **Is Trigger**
  at runtime so this metadata area cannot eject a Player. On session setup, a Player inside no location
  volume is assigned to the nearest authored location. Pushable objects also respect
  only authored physics walls; they are no longer clamped to a location boundary.
- Do not remove an `EXIT_*` object's trigger collider: that is the portal sensor which
  invokes `LocationPortal` and performs the teleport. It is separate from both room
  walls and the optional `LOCATION_*` metadata trigger.
- A portal always lands a Player at its destination `LocationEntrance` marker plus its
  `Arrival Offset`. Place this marker just inside the authored room walls, rather than
  on an exit trigger. Teleporting clears Player velocity and synchronizes physics
  immediately, so an old movement or physics step cannot carry the Player away from
  that authored arrival point.

- Maximum health: 3 by default.
- Health uses the authored Canvas `Image` objects: `Bronch_Heart_1` through `_3` and
  `Pip_Heart_1` through `_3` (the legacy `Heart_1` through `_3` names are also
  recognised for Pip). A lost health point swaps that image to the `HeartEmpty` sprite;
  restoring health restores its authored full-heart sprite.
- Each Player owns a separate gold total shown by the `CoinCount` text in that Player's
  HUD. A world object named `COIN`, with a Collider2D, awards one gold to the Player who
  touches it and is destroyed. The name-based hook keeps coins scene-authored with no
  bespoke episode code. It plays the replaceable `Assets/Resources/SFX/CoinPickup.ogg`
  asset; swap that file for another Unity-supported clip with the same base name to
  change the pickup sound without code changes. The sound is a non-positional one-shot
  on the collecting Player, so it remains audible regardless of camera distance. The bundled clip is Kenney's CC0
  `powerUp1.ogg`; see `Assets/Resources/SFX/LICENSE.md` for provenance.
- Attacks occur when the attack button is released.
- Each Player uses its authored `Sword` child `SpriteRenderer`; no sword GameObject or
  renderer is created at runtime. Its current sprite is the attack sprite, so replacing
  the child or its artwork in the prefab/scene works offline without code changes.
- A swing moves that authored Sword outward from its authored local start position, then
  flashes `SwordGone` at full reach. Left-facing swings mirror both the authored Sword
  child transform and its start offset, so they begin and travel left. Upward swings
  mirror the authored vertical start offset for the same reason. The Player keeps their
  current walk-facing sprite while attacking; `Resources/SFX/SwordSwipe.wav` plays at
  swing start.
- The normal sword sprite is followed briefly by `SwordGone.png`.
- Enemy contact is an attack trigger, not a solid body, so enemies cannot push Players
  while patrolling. On player contact, the enemy pauses patrol/attraction for its
  **Contact Attack Pause Seconds**. Damage additionally uses the Player's `Enemy
  Contact Damage Range` (1.1 world units by default), measured from the actual
  `EnemyBehaviour` root, so a mistakenly oversized enemy collider cannot hurt a Player
  from afar.
- Death displays the Canvas child named `Death`.
- Taking damage flashes the player red, plays `SFX/Hit6`, and pulses the authored heart
  that was emptied before the normal contact-invulnerability window begins.
- Enemy contact also applies a small authored **Enemy Contact Knockback Distance** away from
  the enemy only when damage is actually accepted; invulnerable contact does not shove players.
- Confirming a death ends the current run: music overrides are cleared, the scene reloads,
  and the title/player-selection screen is shown rather than respawning in the Pub. The
  authored Restart button has one shared session-restart route, avoiding duplicate reloads.
  Restart waits until the input frame finishes, then explicitly enables the title root and
  reselects the first player-choice button in the new scene.
- Death uses the authored `IRIS`: it closes to 90% around the dead player, then exposes the
  existing authored `RestartButton`. In two-player play the Screen Space - Camera Canvas is
  temporarily assigned to the dead player's camera (whose viewport is already that half), so
  both the iris and Restart button fill and centre within the correct player half.
  The death presentation enlarges the authored Restart button to a 300x58 Canvas-unit target
  with a 30-point opaque-black label; this is runtime-only and does not alter its compact
  episode-ending layout in the scene.
  The closure begins fully open and takes 1.2 seconds to reach its 90% hold.
  Its outer iris edge is projected to the viewport boundary per ray, and explicit corner rays
  close the rectangle without gaps.

<a id="split-dialogue-presentation"></a>
### Split dialogue presentation

Keep `Dialogue` as the authored one-player panel. In the same Canvas, author matching
`Dialogue_P1` and `Dialogue_P2` roots, each with its own `Dialogue Text` TMP child and `BUTTON`.
Assign the `SplitDialoguePresentation` component to the authored split roots in the
Inspector. The resolver trims accidental trailing whitespace from these authored root
names; it never creates dialogue artwork or UI roots at runtime.

In two-player play, `DialogueUiRegistry` selects the panel belonging to the player who opened
the conversation. Each panel renders through that player's camera and therefore fills only that
player's viewport. In one-player play, the original `Dialogue` remains in use. The session hides
all three roots in both `Awake` and `Start`, so roots accidentally saved active cannot render on
the title or game. Each panel's authored TMP bounds control wrapping within its box.
During split-screen, the selected authored panel is compacted to 180 Canvas units high with a
true 18 Canvas-unit gap below it (accounting for its centred RectTransform pivot), and its
`Dialogue Text` uses opaque-black 18–32 point TMP autosizing. This is presentation-only; the
one-player `Dialogue` panel's authored height and font settings are not changed.
MIGHTY QUESTS no longer opens automatically when a task is added. Instead, the authored
`QuestComplete Popup` displays for three seconds: its authored `QuestMessage` TMP child is set to
`NEW QUEST` on unlock and `QUEST COMPLETE` on completion. The popup artwork should include the
static control hint `QUEST ADDED [TAB]`; players open MIGHTY QUESTS themselves using their
Quest control. MIGHTY QUESTS retains its authored three-card layout. In split-screen only, its TMP labels use
opaque-black Title 32 / Body 16 policy sizing so quest names, descriptions, and undiscovered
cards remain readable within the player viewport; one-player quest typography remains authored
unchanged.
Every `Dialogue Text` field is explicitly reapplied as opaque-black Body 16 when a dialogue panel
is selected, preventing its presentation hierarchy from incorrectly treating it as an 8-point
button label. Split panels compensate their inherited half-screen Canvas scale through the text
transform (not a third font size), so Body 16 remains visually readable without changing the
project typography tokens. Solo dialogue uses its own 0.75 presentation scale, calibrated for
legibility on the full-screen Canvas, and its text is an explicit **20pt** exception; split
dialogue remains Body 16pt. A split text field scales from a centred half-size source rect, so
its final visual bounds remain inside its authored dialogue box rather than clipping either edge.
The presentation follows the actual camera viewport, not simply player count: two players in the
same location use the shared full-screen `Dialogue` panel and solo 20pt treatment; this decision
uses their registered location IDs rather than a camera viewport that can be one frame behind a
room transition. Dedicated P1/P2 panels are used only for players in different locations.
Purchase offers resolve their panel from the colliding player before that player becomes the
active offer owner, so a first solo Barmaid interaction is null-safe.

<a id="iriswarptrigger"></a>
### IrisWarpTrigger

Use this reusable component for an authored in-scene warp effect, rather than writing
location-specific teleport code. Put `IrisWarpTrigger` on any GameObject with a 2D trigger
collider and assign an authored destination Transform. As a convenience, it automatically
uses a direct child called `WarpToHere` when the destination field is blank.

On entering the trigger, the entering player is input-locked, the shared iris closes around
them, `PlayerController.Teleport` moves them to the marker (clearing velocity safely), and the
iris opens again. It works per player and uses the relevant player camera in split-screen.
The short per-player retrigger delay prevents immediately re-entering the same warp.

For an authored `WarpTree`, add `IrisWarpTrigger` in the Inspector and assign its
`WarpToHere` child as the destination (or leave Destination blank to use that child
automatically). No trigger, destination, or visual is created at runtime.

<a id="enemybehaviour"></a>
### EnemyBehaviour

Owns enemy health and damage feedback.

- Health: 3 by default.
- `TakeDamage(int)` reduces health.
- Flashes when hit and disappears on death.
- May progress a configured task on death.
- Optional patrol uses two authored point references and a **Patrol Route** enum:
  **A To B To A** walks back and forth; **A To B Loop** uses **Behaviour Phase Seconds**
  as its cycle: each phase places the enemy at A and sends it to B. If it reaches B
  early, it disappears (including its physical collider) until the next phase. For
  example, a five-second phase restarts the visible A-to-B run exactly every five
  seconds.
- A higher-priority movement override, such as `ItemAttractionBehaviour`, suspends
  either patrol route and its timed phase while it has an eligible target. A Rat Ring
  attracted rat therefore cannot despawn/restart from its A-to-B loop. Clearing the
  override resumes the authored route from its current patrol state.
- **Behaviour Phase Seconds** invokes the Inspector **On Behaviour Phase** event at a
  fixed cadence (one second by default; set `0` to disable it). Use this for periodic
  authored actions such as a sound, spawn, state switch, or another component's public
  method. It does not interrupt A-to-B-to-A patrol or attraction movement; it is the
  restart cadence for an A-to-B loop.
- On startup, it normalises the required authored `BoxCollider2D` and `Rigidbody2D`
  into a simulated kinematic contact-attack body (trigger, no rounded edge radius), so
  sprite-scale or visual prefab overrides cannot make an enemy shove a Player.
- **Contact Attack Enabled** and **Contact Attack Pause Seconds** make a player contact
  temporarily override patrol or attraction without physical pushing.

<a id="pushableobject2d"></a>
### PushableObject2D

Makes an authored dynamic `Rigidbody2D` behave like a heavy floor object that Players
push through ordinary collision contact. It requires no additional input action.

- Gravity is disabled and rotation is frozen automatically.
- Mass and linear damping make the initial push feel heavy.
- Linear velocity is capped by `Maximum Push Speed`, so a crate moves more slowly than
  either Player even when pushed continuously.
- Continuous collision detection prevents a pushed crate passing through thin walls.
- By default, each pushable binds to the smallest `PlayerLocationVolume` containing
  its starting position and clamps against that volume using its own collider extents.
  This prevents Players pushing a crate beyond the room outline. Disable
  `Clamp To Starting Location` only for an object intentionally moved between rooms.
- Add the component to any GameObject with a non-trigger `Collider2D` and
  `Rigidbody2D`. The `Crate` prefab is configured with it by default.

<a id="inventorymanager"></a>
### InventoryManager

Owns the player's collected quest items, current selection, and inventory overlay.

- Items have a stable ID, display name, short description, and optional sprite icon.
- Duplicate item IDs are rejected.
- Selection currently has no gameplay action.
- `HasItem`, `AddItem`, and `RemoveItem` provide the inventory API.
- Every Player owns a separate `InventoryManager`; pickups are added to the inventory
  on the Player collider that collected them, and NPC handoffs inspect that same Player.
- The inventory is hidden during play and toggled with R for Player 1, Enter for
  Player 2, or that Player's gamepad north button.
- Opening it locks movement/combat for its owner only. The same toggle, Q / `/`, or
  gamepad east closes it; the other Player remains controllable.
- Its full-screen 320x180 virtual layout is inspired by *Minit*: black background,
  a possessive player heading (for example, `BRAMBLE'S ITEMS`), a centered horizontal
  row of bordered slots, selected-item name, and a short description. The item-name
  frame expands to the available viewport width and reduces its font in split-screen,
  keeping standard multi-word item names on one line. The layout scales uniformly to
  the game view.
- In two-player mode, an open inventory forces the cameras into private left/right
  views and draws only inside its owner's half. Both inventories can be open and
  operated independently; neither inventory obscures or locks the other Player's view.
- Each slot displays the `SpriteRenderer.sprite` captured from the collected pickup
  GameObject, preserving the sprite's aspect ratio. A one-letter mark is used only
  when the pickup has no SpriteRenderer or assigned sprite.
- The overlay can open while empty and displays an explicit empty-state message.
- An inventory cannot open while another system has locked its owner, and the shared
  task list cannot open over either Player's inventory.
- Items can optionally carry a reusable **Use Effect**. Such an item displays a bordered
  `USE` control; click it or press that Player's Action key. The built-in `Grant Item`
  effect consumes the selected item and adds its configured reward, with its authored
  icon, to the same Player's inventory. Completing a use action plays the shared
  `Assets/Resources/SFX/PickUp.wav` sound.

The Player prefab requires one `InventoryManager` component.

<a id="itempurchaseredeemdialogue"></a>
### ItemPurchaseRedeemDialogue

Reusable bump interaction for an NPC that sells an inventory item. It uses the normal
shared Dialogue panel and its authored Button; it does not need `NPCDialogue` on the
same NPC.

- Any active Player may buy their own item. Gold and inventory are
  always read from the Player who bumped the NPC.
- **Price**, purchased item ID/name/icon, dialogue, and optional use-reward item
  ID/name/description/icon are Inspector data.
- **Pip Purchase Prompt**, **Bramble Purchase Prompt**, **Pip Purchase Success**, and
  **Bramble Purchase Success** are the only purchase dialogue fields. There is no shared
  purchase prompt because every buyer is Pip or Bramble.
- The purchased item can be configured to reveal its reward from the Player's own
  inventory with the generic `Grant Item` use effect.
- It locks only the interacting Player while the dialogue is open and requires the
  Player to step away before reopening.

For Dave's lottery: attach it to `DAVE`, set Price `1`, Purchased Item ID
`LOTTERY_TICKET`, Reward Item ID `RAT_RING`, and the authored LotteryTicket/RatRing
sprites. Both Pip and Bramble can independently buy and use tickets, so each can hold
a Rat Ring.

<a id="itemattractionbehaviour"></a>
### ItemAttractionBehaviour

Location matching uses `PlayerLocationVolume`'s registered containing volume (then its
closest-volume fallback), rather than a raw collider query. This ensures a rat in the
Pub recognises a ring holder whose `CurrentLocationId` is `EP01_PUB`.

Reusable enemy movement override driven by a Player-held inventory item. Add it beside
`EnemyBehaviour` on an authored enemy prefab or instance.

- **Required Item ID** selects the held item; **Restrict To Character** is optional.
- With **Only Same Location** enabled, it follows only eligible Players whose current
  `PlayerLocationVolume` matches the enemy's volume.
- It chooses the nearest eligible Player, moves at **Attraction Speed**, and stops at
  **Stopping Distance**. When no player qualifies, `EnemyBehaviour` resumes its
  authored patrol.

For rats: set Required Item ID `RAT_RING`, leave Restrict To Character off, and attach
it to every rat. Any ring-holding Pip or Bramble will then attract the rats.

For the Episode 1 proof, use **Tools → Crooked Map → Configure Dave Lottery and Rat
Rings** with the scene open. It attaches/configures the reusable sale dialogue on
`DAVE` and attaches item attraction to all authored enemy roots whose names begin with
`Rat`; save the scene afterwards.

#### Example: Dave's lottery ticket and the Rat Ring

This is an authored purchase-and-use interaction; it works for either Pip or Bramble and keeps
their gold, tickets, and rings separate.

1. Select the authored `DAVE` NPC in the Pub. Add **Item Purchase Redeem Dialogue**
   (remove or leave `NPCDialogue`; it automatically defers while the sale component is
   enabled).
2. Enter these values in **Sale**:

   | Field | Value |
   | --- | --- |
   | Price | `1` |
   | Purchased Item ID | `LOTTERY_TICKET` |
   | Purchased Item Name | `LOTTERY TICKET` |
   | Pip / Bramble Purchase Prompt | `ONE GROAT FOR A TICKET?` |
   | Pip / Bramble Purchase Success | `CHECK YOUR ITEMS.` |
   | Buy Label / Decline Label | `BUY` / `NO` |

   To write different Dave lines without a bespoke script, fill the optional character overrides:

   | Field | Example |
   | --- | --- |
   | Pip Purchase Prompt | `ONE GROAT FOR A TICKET, PIP?` |
   | Bramble Purchase Prompt | `TRY YOUR LUCK, BRAMBLE?` |
   | Pip Purchase Success | `GOOD LUCK, PIP.` |
   | Bramble Purchase Success | `DON'T SPEND IT ALL, BRAMBLE.` |

3. Enter these values in the ticket's optional **Use Reward** fields:

   | Field | Value |
   | --- | --- |
   | Reward Item ID | `RAT_RING` |
   | Reward Item Name | `RAT RING` |
   | Reward Description | `THE RATS SEEM TO LIKE IT.` |
   | Purchased Item Icon | `Resources/Sprites/LotteryTicket` |
   | Reward Item Icon | `Resources/Sprites/RatRing` |

4. Bump Dave and choose **BUY**. The bumping Player spends one GP and gains a ticket
   using the authored `LotteryTicket` sprite. Open that Player's inventory, select the
   ticket, and click **USE** (or press that Player's Action key). The ticket is consumed
   and the same Player gains `RAT_RING`, using the authored `RatRing` sprite. A Player
   already holding a ring is not charged for another ticket. Choose **BUY** or **NO** by clicking its UI button, or use the
   non-conflicting dialogue-selection controls: `[` / `]` for Bramble, `,` / `.` for
   Pip, or gamepad D-pad left/right; press Interact to confirm. Options remains Escape /
   Start and is never reused by this dialogue.
5. Select every authored rat root (`Rat1`, `Rat2`, and any later rat prefab instance)
   and add **Item Attraction Behaviour**. Set **Required Item ID** to `RAT_RING`, leave
   **Restrict To Character** unchecked, leave **Only Same Location** checked, and tune
   **Attraction Speed** / **Stopping Distance** to taste.

Both players can buy and use their own ticket in two-player mode. A rat chooses the
nearest eligible ring-holder in its current location, so it can switch between Pip and
Bramble as they move.

<a id="questitempickup"></a>
### QuestItemPickup

All `QuestItemPickup` objects play their authored **Pickup Clip** on successful
collection. If the field is empty, they use `Assets/Resources/SFX/PickUp.wav`; replacing
that asset changes the default sound for the rake and all future quest-item pickups.
The rake's field auto-populates with this clip in the Inspector when Unity validates the
component.

Represents an item placed manually in a scene.

- Converts its Collider2D to a trigger.
- Adds its ID, name, description, and current GameObject sprite to `InventoryManager`
  when touched by the Player.
- Can complete a task when collected.
- Disables its GameObject after successful collection.

<a id="dropondeath"></a>
### DropOnDeath

`DropOnDeath` reveals authored scene objects when its `EnemyBehaviour` dies. Add it to
an enemy and assign one or more pre-placed, inactive **Drops**. Drops must be siblings
or other scene objects, never children of the enemy that is destroyed. They activate at
the enemy position plus **Drop Offset**. This is generic: Crown, key, food, and other
pickups all use the same component.

Quest conversations, acceptance, hand-in, and rewards are all authored on the single
`NPCDialogue` component. See [NPCDialogue](#npcdialogue) for complete field descriptions
and automatic, accept/refuse, gold-reward, and item-reward examples.

<a id="fishingspot"></a>
### FishingSpot

`FishingSpot` is a reusable, scene-authored timing interaction. It supports one active
fisher per spot while another Player can continue playing normally.

1. Add `FishingSpot` and a trigger `Collider2D` to a `FISHING_SPOT` GameObject at the
   water edge.
2. Assign the authored, animated `BobberSpawnPoint` GameObject. It starts disabled,
   activates when the Player casts, and is disabled only when the Player leaves the
   fishing spot.
3. Assign each Player's authored right-facing fishing sprite to `PlayerController`'s
   **Fishing Sprite** field.
4. Press the normal Action button while in the spot trigger to cast. The Player is
   cast. The `Fish` sprite appears above a Player on trigger entry and disappears when
   they cast. The bobber and authored `FishingTimer` child activate. After a random
   short delay selected afresh between **Minimum Bite Delay** and **Maximum Bite Delay**,
   `FishingTimer` flashes blue and pulses in size for the `Bite Window Seconds`; the
   replaceable `Resources/SFX/ButtonBeep.wav` alert plays once at its start. Press Action
   during that window to roll one entry from **Catch Outcomes**. A successful catch, an early press,
   or an expired bite window immediately starts a newly randomised wait; fishing keeps
   looping rather than ending, so it cannot become a fixed rhythm. Early/late presses
   use the fail sound. Walking out of the trigger range is the only way to cancel fishing
   and remove the bobber; the Player is free to move throughout. The authored right-facing fishing
   sprite flips automatically when `BobberSpawnPoint` is left of the Player.

Each **Catch Outcomes** entry has a relative **Weight**, name, **Is Fish** flag,
optional inventory ID, description, icon, and **Add To Inventory** flag. The chance is
its weight divided by the total of all positive weights: for example `FISH` weight `70`
and `OLD BOOT` weight `30` gives 70% fish / 30% boot. Only tick **Add To Inventory**
for outcomes that should be retained. Pond starts with a 100-weight `FISH` outcome,
flagged as fish and for inventory, using `Sprites/Fish`; use `FISH` as an NPC quest's
required item ID. Add non-item outcomes (junk, dialogue, or nothing) with **Is Fish**
and **Add To Inventory** off. `FishOn.wav` plays for a fish result; `FishFail.wav` plays
for junk, nothing, or a missed bite.

Fish stack in one inventory slot: each catch increments its quantity, shown only in the
selected item name above the icon row. Other inventory items remain one-off by default. Giving a stacked item
to a quest consumes one unit, so a `FISH` quest can require and consume a single fish.

The authored **Float Land Clip** is played once when the bobber activates. Pond assigns
`Assets/Resources/SFX/FishingFloatLands.wav`; replace that Inspector reference with a
different clip to change the cast-land sound without code changes.

### AudioVolumePanel

`AudioVolumePanel` is the Unity adaptation of RitualX's sound-options panel. Add it to
the authored Options panel and drag its **Music Slider**, **SFX Slider**, and optional
two TMP percentage labels into the Inspector. It uses 0–1 sliders and displays `00`–`100`.
Music defaults to 55% and SFX to 68%, matching RitualX; both persist through `PlayerPrefs`
under Crooked Map-specific keys. Music updates the currently playing location theme
immediately, while the SFX value applies to Player one-shots and UI button beeps.

<a id="pausemenucontroller-and-audiovolumepanel"></a>
### PauseMenuController and AudioVolumePanel

The Canvas-owned `PauseMenuController` toggles the authored inactive `PAUSE_SCREEN` root
and sets `Time.timeScale` to zero while it is open. It exposes an authored **Resume**
button and opens it on the shared Escape key or Start
on either assigned gamepad. `PAUSE_SCREEN` contains the `AudioVolumePanel` with its
Music/SFX sliders and live numeric labels, plus the character-specific controls reference.
The root is deliberately inactive in the saved scene and is only shown through the
controller. Its authored backdrop may be recoloured freely; `PauseMenuController` keeps
the foreground legible for a white backdrop by using black pause text and slider parts,
plus a black Resume button. Its **Resume Text Color** Inspector field is authored by you
(white by default). It also applies the compact 320x180-oriented
layout at startup so the title and Resume button remain inside the game viewport. Location
arrival banners suppress themselves while the Pause screen is visible.

The shared music source must be a root-level scene GameObject named `MUSIC`. UI objects
may display the word "MUSIC", but must not use that GameObject name; the pause label is
named `Music Label` to avoid colliding with the music director's service lookup.

### TankardShuffleOpponent

Reusable cup-and-ball NPC game. Add `TankardShuffleOpponent` to an NPC and assign the
authored Canvas `CupAndBallGame` root to **Cup And Ball Game**, its `Cup1`, `Cup2`, and
`Cup3` children to **Cups** (in that left-to-right order), and its `Ball` child to
**Ball**. The component hides this UI root until a round begins. The NPC uses the
ordinary Dialogue panel to offer `SURE!` or `NOT A CHANCE` and locks the challenging
Player during the game. The Ball's cup lifts briefly at the start so its position is
clearly revealed, then the three Cups
perform the configured **Swap Count** random position swaps (three by default). This is
the sole difficulty control; it introduces no new rules or mechanics.

After the swaps, use left/right (A/D for Player 1; left/right arrows for Player 2; D-pad
left/right on a gamepad) to select one of the three screen positions, then use the normal
Interact button to reveal it. It costs 1 gold to play; a correct choice awards 2 gold and
plays `CoinPickup`, while a wrong choice plays `FishFail`. Set **Entry Cost** and **Win
Payout** only if a later episode needs different stakes. `NPCDialogue` defers to this
component when both are on the same NPC.

<a id="armwrestleopponent"></a>
### ArmWrestleOpponent

Reusable NPC mini-game component for a one-coin arm-wrestle gamble.

- Add it to an NPC and enable `Arm Wrestles`; it takes interaction priority over
  `NPCDialogue` on that object.
- Bumping the NPC reuses the normal `Dialogue` panel for its choice. Its authored button
  becomes `SURE!`, and a matching temporary `NOT A CHANCE` button is created beside it;
  attack (`E` for Player 1, Right Shift for Player 2, or gamepad south) and Q/`/`/gamepad east remain equivalent
  keyboard/controller shortcuts.
- During a five-second round, both power bars begin empty. Mash attack to fill the Player
  bar on the left before the opponent fills the right bar. The winner receives one coin;
  the loser spends one. Both bars drain quickly when not pressed. The opponent uses
  irregular simulated mashes and the same drain, making the display read as a contest;
  the final 15% drains faster, so finishing requires several quick presses.
- Each Player may gamble at most three times per scene run. A Player's second and third
  bouts increase OldBill's mash speed and power, while the Player's own configurable arm
  fatigue continues to lower their gain. The baseline drain is intentionally demanding;
  every successive bout is harder than the last.
- Only one arm-wrestle may run at a time. The only custom rendering is the pair of power
  bars over the challenging Player's viewport; their fill is anchored flush to the frame
  base, while the choice and outcome stay in Dialogue.
- A bout temporarily overrides location music with `Komiku - Disco Cat`; when it ends,
  the challenging Player's location theme resumes. Every successful Player mash plays
  `Resources/SFX/Hit6.wav`; a win plays the existing `CoinPickup` sound. The existing
  death-ending music override remains higher priority than the temporary arm-wrestle theme.

<a id="npcdialogue"></a>
### NPCDialogue

Owns collision-based NPC interaction and dialogue presentation.
It is also the only quest-giver script: do not add a separate quest-offer component.

- NPC and Player speaker names come from their current GameObject names.
- Display format is `GameObjectName: dialogue`.
- Dialogue opens when the Player bumps the NPC and closes after its final line or
  when the Player and NPC stop colliding.
- The shared Dialogue panel is hidden during `NPCDialogue.Awake`, before the first
  rendered frame. Collisions from visible but uncontrolled pre-title Players are
  ignored, so dialogue cannot begin until a title choice enables that Player.
- Dialogue stages support ordered conversations containing both NPC and Player lines.
- The first line appears on contact. Press gamepad A (button south) or E to
  advance one line. Advancing past the final line closes the conversation.
- `NPCDialogue` finds the `BUTTON` child below `Dialogue` case-insensitively, shows it
  while a conversation is active, and hides it when dialogue closes. If `BUTTON`
  has a Unity UI `Button` component, clicking/tapping it also advances the line;
  otherwise it acts as the visible prompt for gamepad/keyboard input.
- Player movement and combat are locked while a conversation is open. The Player
  speaker label uses the colliding Player GameObject's current name; NPC lines use
  the NPC GameObject name.
- The Inspector `Conversation` and `Completed Conversation` lists provide the same
  multi-speaker behavior for simple quests. Empty lists retain compatibility with
  the existing single-line `Dialogue` and `Completed Dialogue` fields.
- An Inspector Quest can unlock a task, require an inventory item, consume it automatically, and switch to completed dialogue. Its completion acknowledgement is one-shot by default, so a finished quest NPC becomes silent after that line; enable `Repeat Completed Dialogue` when an NPC should keep repeating their post-quest response.
- When `Unlocks Task` is enabled, the Inspector Quest takes priority over an Episode asset for that NPC.

#### Conversation authoring

Use **Conversation** for the opening exchange and **Completed Conversation** for the
post-hand-in exchange. Each entry has a **Speaker** (`Npc` or `Player`), default **Text**,
and optional **Bronch Text** / **Pip Text** overrides. Empty lists fall back to the
single-line **Dialogue** and **Completed Dialogue** fields.

Example opening conversation:

```text
Conversation [0]
  Speaker: Npc
  Text: I HAVE MISPLACED MY OFFICIAL RAKE.

Conversation [1]
  Speaker: Player
  Text: I WILL LOOK FOR IT.
  Bronch Text: DOES IT HAVE A NAME?
  Pip Text: WHAT DOES AN OFFICIAL RAKE LOOK LIKE?

Conversation [2]
  Speaker: Npc
  Text: LIKE A RAKE, BUT OFFICIAL.
```

The speaker name is taken from the NPC or active Player GameObject. The quest does not
unlock in the middle of this exchange. It unlocks after the final line (or after the
player accepts), and `NEW QUEST` plus `Warp` wait until the Dialogue panel has closed.

#### Quest fields and acceptance

Enable **Unlocks Task** to use the Inspector quest fields. Configure the stable task ID,
title, description, icon key, and target. **Advance After Task Id** is normally the same
as **Task Id** for a self-contained quest.

- **Require Acceptance** disabled: advancing past the last opening line automatically
  unlocks the quest.
- **Require Acceptance** enabled: the last opening line is followed by **Accept Label**
  and **Refuse Label** buttons. Action chooses Accept; mouse/touch can choose either.
- Accept shows **Accepted Dialogue**, closes on `CONTINUE`, then shows the deferred quest
  popup. Refusal shows **Refused Dialogue** and does not unlock the quest; bumping the NPC
  again offers it again.
- After acceptance, **Reminder Dialogue** is used until the hand-in requirement is met.

Example accept/refuse configuration:

```text
Unlocks Task: enabled
Task Id: RAT_KING
Task Title: CLAIM THE RAT KING'S CROWN
Task Description: BRING VETCH THE RAT KING'S CROWN.
Task Icon Key: RatCrown
Task Target: 1
Advance After Task Id: RAT_KING

Require Acceptance: enabled
Accept Label: YES
Refuse Label: I SEE NO RATS
Accepted Dialogue: KILL THE RAT KING. BRING ME HIS CROWN.
Refused Dialogue: VERY WELL.
Reminder Dialogue: BRING ME THE RAT KING'S CROWN.
```

#### Hand-in and quest completion

Set **Required Item Id** when the quest must be returned to its giver. On a later bump,
`NPCDialogue` checks the active Player's own inventory. **Consume Required Item** removes
one item during hand-in. Finding an objective may mark it `OBJECTIVE COMPLETE`, but the
quest card retains its normal icon until this NPC hand-in. Turn-in then:

1. changes the quest card to `QuestIcons/QuestComplete.png`;
2. shows the existing `QUEST COMPLETE` popup;
3. grants the configured reward exactly once;
4. plays `CoinPickup` through the quest UI audio source; and
5. displays **Completed Conversation** or **Completed Dialogue**.

#### Gold reward example

This automatically unlocks after its final opening line, requires a returned Rake, and
pays the Player who returns it:

```text
Unlocks Task: enabled
Task Id: FIND_RAKE
Task Title: FIND THE RAKE
Task Description: FIND AND RETURN DOOFUS'S RAKE.
Task Icon Key: Rake
Task Target: 1
Advance After Task Id: FIND_RAKE
Required Item Id: RAKE
Consume Required Item: enabled
Require Acceptance: disabled

Reward Kind: Gold
Gold Reward: 5
```

The receiving Player's `CoinCount` updates, flashes, and pulses. The authored CoinCount
font size is never changed by the runtime typography policy.

#### Item reward example

This uses the same dialogue, acceptance, popup, and payoff-SFX flow but places an item in
the completing Player's inventory:

```text
Reward Kind: Item
Reward Item Id: RAT_RING
Reward Item Name: RAT RING
Reward Item Description: THE RATS SEEM TO LIKE IT.
Reward Item Icon: RatRing sprite
```

Reward item IDs are stable and case-insensitive. An existing matching inventory item is
stacked. Leave **Reward Kind** as `None` for a quest with no material payoff.

<a id="tasklistmanager"></a>
### TaskListManager

Owns shared quest state, the authored **MIGHTY QUESTS** screen, and completion popups.

`TaskListManager` is a generic scene service composed onto the always-active Game Session
root. It hides `QUESTS` and `QuestComplete Popup` before the title screen, while remaining
active enough to receive the Player-owned quest input when those UI roots are inactive.
Keep both authored roots (`QUESTS` and `QuestComplete Popup`) inactive in the saved scene.
`TaskListManager` also hides both during boot as a safety net.
`TaskListManager` lives on the authored active `Canvas` and has direct Inspector references to `QUESTS` and `QuestComplete Popup`. This is the primary route for UI intentionally inactive at startup—there is no runtime-created service or name-search dependency. After replacing either root, assign those references directly in the Canvas component Inspector. Both roots remain hidden until the player requests the log or a quest completes.

Every title/restart setup explicitly addresses the authored Canvas `TaskListManager` and calls
`PrepareForTitleScreen()`, which closes MIGHTY QUESTS and the completion popup regardless of
execution order or a UI root accidentally saved active. The title flow also directly disables
the two authored Canvas roots immediately before the title is removed by walking the Canvas
hierarchy, which remains reliable for inactive nested UI.

The Canvas manager is authoritative: if a stale runtime quest manager survives an older run,
the Canvas instance replaces it because only the Canvas component owns serialized UI references.

For diagnosing an unexpected quest panel at run start, temporary `QUEST TRACE` Console logs
record title reset, direct Canvas hide state, title selection, and any open request.
`RUN TRACE` logs similarly mark title-button entry, player configuration, iris transition start,
and transition completion while diagnosing title/restart input.
The Bramble title button additionally logs `PLAY BUTTON: PLAY AS BRAMBLE clicked.` before it
enters the run flow.

Opening MIGHTY QUESTS clears every active location-arrival banner and suppresses any banner
while the log is open, so the quest screen is always the topmost presentation.

`UiButtonBeep` provides input feedback for all dialogue actions, whether selected with a
UI button or performed through a player keyboard/gamepad control. It debounces same-frame
UI listener and dialogue-handler calls so one press produces one beep.

Arm-wrestle power-bar labels (`YOU` and the opponent name) are legacy IMGUI, not TMP. They
explicitly use the project PressStart source font and compact Button 8 size, then restore the
global IMGUI skin after drawing so they follow the same typography policy.

- Uses the Canvas child `QUESTS`, with three authored `QUEST_LOCKED_TEMPLATE` cards.
  Their `QuestName` (TMP), `QuestIcon` (either `Image` or `RawImage`), and
  `QuestDescription` (TMP) are filled from left to right only for unlocked quests.
  Remaining cards are never changed, preserving authored copy such as `YET TO BE
  DISCOVERED`. No quest UI GameObjects are created at runtime.
- The obsolete `QUEST_TEMPLATE` single-card layout and its arrows are not used by the
  runtime. Remove those authored scene objects when they are no longer needed as visual
  reference; MIGHTY QUESTS uses only its three `QUEST_LOCKED_TEMPLATE` cards.
- Unlocking or completing a quest opens the authored scene root `QuestComplete Popup` for three
  real-time seconds, assigns its child `QuestIcon`, and changes its `QuestMessage` child to
  `NEW QUEST` or `QUEST COMPLETE` respectively. It does not open `QUESTS` automatically.
  Either Player can toggle the shared screen: P1 uses Tab, P2 uses Backspace, and a
  gamepad uses its West button. Hotkeys are polled through each Player's always-active
  `InventoryManager` (not the hidden UI), matching the proven inventory input path, so
  they remain available while `QUESTS` is inactive. These are separate from movement,
  inventory, action, back, and pause controls.
- `NPCDialogue` exposes **Quest Description** and **Quest Icon Key**. Leave the key
  blank to derive it from the stable Task Id.

#### Authoring quest icons once for both presentations

Quest icon files live in `Assets/Resources/QuestIcons/`. Name each icon from its task ID by
removing separators and using PascalCase: `RAT_KING` uses `RatKing.png`, `RAT_RING` uses
`RatRing.png`, and `CATCH_FISH` uses `CatchFish.png`. Import the artwork as **Sprite (2D and UI)**.

Set the quest source component's **Quest Icon Key** to that filename without `.png` (for example,
`RatKing`). Leave it blank only when the PascalCase task-ID conversion is exactly the desired
filename. `TaskListManager` uses that one key for both authored destinations:

- `QUESTS` card child `QuestIcon`
- `QuestComplete Popup` child `QuestIcon`

Both destinations therefore always show the same icon without separate setup. A `RawImage` is
also supported in either authored destination; it receives the same Sprite's texture. Do not put
duplicate quest artwork beside the popup or template—keep the one source asset in `QuestIcons`.

For input diagnosis, pressing a quest binding plays `SFX/ButtonBeep` and logs
`QUEST INPUT` in the Console. The quest service then logs whether it opened the panel
and how many quests are unlocked. `QUEST UNLOCKED` logs the title, description, and
icon key supplied by the quest source. Author Vetch's Rat King fields directly on the
`NPCDialogue` component, using the `RatKing` icon key after adding
`Resources/QuestIcons/RatKing.png`.

<a id="gamesessionmanager"></a>
### GameSessionManager

Owns the generic title/session flow on the existing `TITLE_SCREEN` UI.

On restart, a legacy session found in Unity's `DontDestroyOnLoad` scene is moved back into
the active episode scene before reload. It is then destroyed with the old run, ensuring the
new session resolves only the newly loaded authored players.

Bootstrap requires a `GameSessionManager` in the active scene (not merely anywhere in memory)
and is invoked for every `SceneManager.sceneLoaded` event. The active-scene manager replaces a
stale persistent session so every newly loaded title screen binds its own Play buttons.

After a valid player choice, `TITLE_SCREEN` is disabled immediately, then the authored iris
closes/opens over the Pub run.


- Leaves every authored title label, font, size, and layout unchanged.
- Binds the authored Unity UI Buttons named `1 player Bronch`, `1 player Pip`, and
  `2 player`; no menu text or buttons are generated at runtime.
- Authored Bronch/Pip GameObjects remain visible, collidable, and physically simulated
  from scene start. Before a title choice, neither accepts Player input. A one-player
  choice enables controls/HUD/inventory only for the chosen character; the other stays
  visibly in the scene but uncontrolled. Two-player mode enables both. The session flow
  never deactivates, hides, destroys, or moves the authored Player roots.
- Selection clears the input guard immediately unless that Player's action button is
  physically held during the click. A held action is polled until it is physically
  released rather than relying on a one-frame release event. The guard suppresses only
  an accidental action/attack and never movement, so Player 1 responds immediately
  after using Submit to choose two-player mode.
- Players and the session composition root are scene-scoped. They never call
  `DontDestroyOnLoad`, so Bronch/Pip remain in the authored episode scene hierarchy
  and a newly loaded standalone episode receives a fresh session.
- The one-player buttons directly choose the character and select its per-character
  dialogue variants. The two-player button assigns Bronch to Player 1 and Pip to
  Player 2.
- Unity's `EventSystem` selects `1 player Bronch` initially, so the authored Button
  navigation supports controller/keyboard as well as pointer clicks.
- If an authored `OPTIONS_SCREEN` panel and `Options`/`Back` Buttons exist, they are
  connected automatically without altering their text.
- Activates/configures the authored Bronch/Pip Player prefab instances; it does not
  generate episode rooms or content.
- Player discovery uses each `PlayerController` component's serialized
  `Authored Character`, not its GameObject name. You may rename `BRONCH` to `BRAMBLE`
  or use different hierarchy names in later episodes without changing code.
- Each episode must contain exactly one Player authored as Bronch/Bramble and exactly
  one authored as Pip. Missing or duplicate identities log a `GAME SESSION SETUP ERROR`
  that lists every discovered player and its configured identity.
- Missing `TITLE_SCREEN` or required title Buttons also emit explicit setup errors with
  the current scene and discovered Button names. Options UI remains optional.

<a id="playerlocationvolume-and-multiplayer-cameras"></a>
### PlayerLocationVolume and multiplayer cameras

`PlayerLocationVolume` is the generic authoring marker for rooms/locations. It contains
only a stable `locationId`; it has no knowledge of episode plots, cameras, or NPCs.
`MultiplayerCameraController` compares the active Players' current IDs:

- matching IDs: one shared camera frames both Players;
- different IDs: two cameras use left/right split screen with a black centre divider;
- returning to the same ID: the view merges back into one camera.

Cameras follow the active Player in one-player mode. In two-player shared view, the
camera follows the Players' midpoint; in split view, each camera follows its assigned
Player directly without interpolation lag. Camera `orthographicSize` is captured from
the authored main camera and remains
constant when selecting two-player mode, separating/reuniting Players, or opening an
inventory. Multiplayer never zooms based on Player separation or location size.

<a id="locationentrance-locationportal-and-locationtransitionservice"></a>
### LocationEntrance, LocationPortal, and LocationTransitionService

These generic components connect authored locations without episode-specific code:

- `LocationEntrance` gives an arrival point a unique, episode-qualified `entranceId`,
  a destination `locationId`, and an optional local arrival offset.
- `LocationPortal` turns its `Collider2D` into a trigger and stores only the destination
  entrance ID plus a short retrigger delay.
- `LocationTransitionService` indexes all active entrances in the scene. When an active
  Player enters a portal, it moves only that Player to the destination, immediately
  updates the Player's location ID, and briefly guards against bounce-back.
- Missing destination IDs fail without moving the Player and produce a warning.
  Duplicate entrance IDs produce an error because entrance IDs must be unique per scene.
- The service is scene-scoped and generic. It is created automatically and has no room,
  quest, episode, character, or plot-specific branches.

#### Marking up locations

For every independently viewable room or area in an episode scene:

1. Create an empty GameObject under a scene organization parent such as `LOCATIONS`.
2. Name it descriptively, for example `Location_CrookedMap_Interior`.
3. Add a `BoxCollider2D` or `PolygonCollider2D` covering the playable area or doorway
   entry region. `PlayerLocationVolume` automatically makes it a trigger.
4. Add `PlayerLocationVolume` and set `Location Id` to a stable, episode-qualified ID,
   for example `EP01_CROOKED_MAP` or `EP01_VILLAGE_SQUARE`.
5. Ensure every route into a room crosses its marker. Overlapping markers should be
   avoided because the most recently entered marker wins.
6. Give connected spaces the same ID when they should remain in one shared camera;
   give them different IDs only when separating Players should split the view.
7. Test both directions with two Players: crossing apart must split once their IDs
   differ, and reuniting must merge once both report the same ID.

Location IDs are data, not code. Never add an `if (episode...)`, room name, or quest
condition to `MultiplayerCameraController`. Special camera behavior, if later needed,
should be another reusable component/configuration asset composed with the location
marker rather than a bespoke episode script.

#### Linking two locations

To link the Pub exit to Village Square:

1. In Village Square, create an empty child at the point where the Player should arrive.
2. Add `LocationEntrance`, set `Entrance Id` to `EP01_SQUARE_FROM_PUB`, and set
   `Location Id` to `EP01_VILLAGE_SQUARE`.
3. In the Pub doorway, add a `BoxCollider2D` covering the threshold and add
   `LocationPortal`.
4. Set the portal's `Destination Entrance Id` to `EP01_SQUARE_FROM_PUB`.
5. For the return trip, create a separate Pub entrance such as `EP01_PUB_FROM_SQUARE`
   and a Square portal targeting it. Links are deliberately directional, so one-way
   doors use one portal and ordinary doors use a portal/entrance pair in each direction.
6. Keep each entrance arrival point just beyond its destination portal trigger. The
   retrigger delay is a safety guard, not a replacement for clear doorway markup.

`Assets/Editor/LocationTransitionProof.cs` builds a temporary four-room fixture in
which Village Square owns two distinct exits. It executes
`Pub -> Village Square -> Shop -> Village Square -> Woods -> Pub`, proving that one
location can link independently to multiple destinations. It verifies portal ownership,
distinct destination IDs, every arrival position and location ID, then verifies that a
missing link cannot move the Player. The fixture exists only during the proof;
production rooms remain manually authored in episode scenes.

Episode 1 now contains the prepared `LOCATIONS/PUB`, `VILLAGE_SQUARE`, `SHOP`, and
`WOODS` hierarchy with all volume IDs, entrance IDs, and portal destination IDs filled.
Its new volume and portal `BoxCollider2D` components are intentionally disabled because
the four room roots have not yet been positioned over their artwork. For each room:

1. Move the room root or its marker children into the correct world area.
2. Resize `LOCATION_*` to cover the playable area.
3. Put each `ENTRANCE_*` just beyond its matching doorway.
4. Put each `EXIT_*` across its doorway threshold.
5. Enable the `BoxCollider2D` on that room's `LOCATION_*` and `EXIT_*` objects only
   after those positions are correct.

With Scene-view Gizmos enabled, location authoring markers use a consistent legend:

- cyan wire circle: a `LocationEntrance` arrival position;
- red wire box: a `LocationPortal` exit trigger;
- green wire box: a `PlayerLocationVolume` room boundary.

The custom red and green bounds are drawn from their `Collider2D` geometry even when
the collider itself is disabled during layout.

At runtime, every `PlayerLocationVolume` also owns a thin white, looped `LineRenderer`
that traces its `BoxCollider2D` or first `PolygonCollider2D` path. It is generated by
the reusable location component, remains visible when the authoring collider is
disabled, and uses sorting order 10 by default. `RefreshRuntimeOutline()` reapplies the
geometry if another generic runtime system changes the collider shape.

At runtime, every `LocationPortal` similarly owns a red, looped `LineRenderer` matching
its exit `BoxCollider2D`, with sorting order 11 by default. It stays visible when the
trigger collider is disabled, and `RefreshRuntimeOutline()` reapplies its geometry if
the exit is resized at runtime.

Each location has an optional Inspector `displayName`. When blank, the generic fallback
turns its ID into title case, for example `EP01_VILLAGE_SQUARE` becomes `Village Square`.
On initial session placement and whenever a Player changes location, that Player sees
the name in a black-and-white banner for 2.5 unscaled seconds. A shared camera uses one
shared-screen position; split-screen banners are constrained to their owner's half.
`PlayerController.Update` clears both banner text and visibility state after 2.5
unscaled seconds; pre-title preparation also clears any pending banner immediately.
Repeated location assignments can update the name but cannot extend an already-visible
banner's original deadline, preventing overlapping location markers from keeping it on.

Each `PlayerLocationVolume` has a `Theme Tune` `AudioClip` slot. The shared
`LocationMusicDirector` uses the scene GameObject named `MUSIC` as its single 2D looping
audio source. Assign the same clip to adjoining locations to preserve its current play
position: asking for a clip already playing leaves it untouched. In two-player mode the
most recently entered location supplies the shared theme. If either Player dies, the
director immediately replaces the theme with looping `Resources/Music/Komiku - Ending`.
The ending override remains active for the current scene session.

<a id="location-dialogue-triggers"></a>
### Location dialogue triggers

Add `LocationDialogueTrigger` to any child of a location and size its required
`BoxCollider2D` to the desired area. It is a yellow wire-box gizmo in the editor. Its
Inspector `Sentence` field is shown through the normal `Dialogue` panel when either
Player enters; all active Players are movement-locked until either Player uses their
normal attack/advance button, or the Dialogue button itself, to close it. `Play Once`
prevents repeat prompts during the current run.
The current `FOREST SHRINE` example uses `EP01_FOREST_SHRINE`, a `SHRINE_MEMORY_TRIGGER`
with `I REMEMBER THIS PLACE.`, and reciprocal Woods entrance/exit IDs. It is ordinary
location data, not a special-case script.

For a location-wide first-arrival line with no physical box, use the
`PlayerLocationVolume` Inspector `First Entry Sentence`. It fires once per scene run
when a Player enters that location (including through a portal), reuses Dialogue, and
locks all active Players until either Player advances it.

Episode stages can:

- display an ordered `conversation` of NPC and Player lines;
- unlock a task;
- wait for task completion;
- require an inventory item;
- consume the required item automatically;
- advance to the next dialogue stage.

Each conversation entry has a `speaker` (`Npc` or `Player`) and `text`. Empty
conversation lists fall back to the stage's legacy `dialogue` value, so existing
episode assets continue to work without migration. Conversation progression is
presentation-only: task unlocking, item handoff, and stage selection occur once
when contact starts, not once per line.

Task completion is shared episode state, not NPC-local state. Any number of NPC
sequences can use the same `advanceAfterTaskId`; when that task completes, each
of those NPCs selects its updated dialogue the next time the player talks to it.
For example, a `KILL_RAT` task can advance the rat-catcher, innkeeper, and guard
to three different reaction lines. Each NPC keeps its own stage index, so their
sequences do not need to have the same number of stages.

<a id="authoring-one-action-with-several-npc-reactions"></a>
### Authoring one action with several NPC reactions

Use one task ID as the shared world event. For a rat quest:

1. One initiating stage unlocks `KILL_RATS` with the desired target count.
2. Each rat's `EnemyBehaviour` progresses `KILL_RATS` on death.
3. Every affected NPC has its own sequence whose current stage sets
   `advanceAfterTaskId` to `KILL_RATS`.
4. Give each NPC a different following conversation. When the task completes,
   the rat-catcher, innkeeper, and guard all resolve to their own new dialogue.

The task must be unlocked before `AddProgress` will count kills. NPCs only read
the shared completion state when contacted; they do not directly reference or
mutate one another. This keeps the action source independent of any number of
dialogue reactions.

Inspector Quests are intended for simple, self-contained NPC quests. Episode assets remain useful for longer or multi-NPC sequences.

<a id="ui-hierarchy"></a>
## UI Hierarchy

The scene Canvas is authored manually and currently expects:

```text
Canvas
├── TaskList
│   ├── TextHeader
│   └── TaskList (TMP text content)
├── Dialogue
│   └── TMP text child
└── Death
```

`Dialogue` contains a `Dialogue Text` TMP child and a `BUTTON` child used as the
advance prompt/control. `Death`, `Dialogue`, and `TaskList` should be hidden when
not active. The scripts locate these objects by name, including inactive children.

<a id="creating-the-rake-quest-on-npc_1"></a>
## Creating the Rake Quest on NPC_1

### 1. Configure NPC_1

Select `NPC_1` and configure its `NPCDialogue` component:

```text
Conversation [0]
  Speaker: Npc
  Text: FIND MY RAKE. IT HAS IMPORTANT LEAVES TO MOVE.
Conversation [1]
  Speaker: Player
  Text: FINE. I WILL FIND YOUR RAKE.
Completed Dialogue: MY RAKE! NOW I CAN RETURN TO DOING NOTHING.

Unlocks Task: enabled
Unlock Task Id: FIND_RAKE
Unlock Task Title: FIND THE RAKE
Unlock Task Target: 1
Advance After Task Id: FIND_RAKE
Required Item Id: RAKE
Consume Required Item: enabled
Require Acceptance: disabled

Reward Kind: Gold
Gold Reward: 5
```

IDs are case-insensitive, but using uppercase consistently makes data easier to audit.

### 2. Create the Rake

Create a scene GameObject named `Rake` with:

- `SpriteRenderer` using the Rake sprite;
- `BoxCollider2D` fitted to the sprite;
- `QuestItemPickup`.

Configure `QuestItemPickup`:

```text
Item Id: RAKE
Item Name: RAKE
Completes Task Id: FIND_RAKE
```

### 3. Expected Flow

1. Bump `NPC_1` and advance through both lines.
2. Dialogue closes; `Warp` plays and the `NEW QUEST` popup appears.
3. Touch the Rake; it enters that Player's inventory and marks the objective complete.
   The QUESTS card still uses the Rake icon because the quest has not been returned.
4. Bump `NPC_1` again; the Rake is removed automatically and the quest is turned in.
5. The QUESTS card changes to `QuestComplete`, the completion popup appears, five gold
   is added, CoinCount flashes/pulses, and `CoinPickup` plays.
6. The NPC displays its completed dialogue.

The player does not need to open or select the Rake before handing it over.

<a id="example-vetch-rat-king-and-crown"></a>
## Example: Vetch, Rat King, and Crown

Episode 1 now preconfigures `VETCH` and the inactive `RAT_CROWN` for this flow. Vetch's
`NPCDialogue` quest fields are authored as:

```text
Require Acceptance: enabled
Accept Label: YES
Refuse Label: NO
Accepted Dialogue: KILL THE RAT KING. BRING ME HIS CROWN.
Reminder Dialogue: BRING ME THE RAT KING'S CROWN.
Completed Dialogue: THE CROWN! DISGUSTING. PERFECT.
Task Id: RAT_KING
Task Title: KILL THE RAT KING
Task Target: 1
Required Item Id: RAT_KING_CROWN
Consume Required Item: enabled
```

`RAT_CROWN` starts inactive and has `QuestItemPickup`:

```text
Item Id: RAT_KING_CROWN
Item Name: RAT KING CROWN
Completes Task Id: [blank]
```

When you add the authored `RAT_KING` enemy, add `EnemyBehaviour` and `DropOnDeath` to it.
Assign `RAT_CROWN` to that component's **Drops** list; do not parent the Crown under Rat
King. Killing him reveals the Crown, touching it adds it to the inventory, and returning
to Vetch consumes it and completes `RAT_KING`. The task completes on hand-in, not merely
on killing the enemy, so the player must bring the Crown back.

<a id="tags-and-physics"></a>
## Tags and Physics

- Player GameObject: tag `Player`, dynamic `Rigidbody2D`, non-trigger `CircleCollider2D`.
- Enemies: tag `Enemy`, collider and `Rigidbody2D`.
- NPCs: any authored non-trigger `Collider2D` with a kinematic `Rigidbody2D`. Most NPCs
  use a `BoxCollider2D`; the inactive player can use their existing `CircleCollider2D`
  when acting as a solo-player conversation NPC.
- Quest pickups: trigger Collider2D; the Player Rigidbody2D drives trigger callbacks.

<a id="relevant-files"></a>
## Relevant Files

- `Assets/Scripts/PlayerController.cs`
- `Assets/Scripts/PlayerProfile.cs`
- `Assets/Scripts/GameSessionManager.cs`
- `Assets/Scripts/PlayerLocationVolume.cs`
- `Assets/Scripts/LocationEntrance.cs`
- `Assets/Scripts/LocationPortal.cs`
- `Assets/Scripts/LocationTransitionService.cs`
- `Assets/Scripts/MultiplayerCameraController.cs`
- `Assets/Scripts/EnemyBehaviour.cs`
- `Assets/Scripts/InventoryManager.cs`
- `Assets/Scripts/QuestItemPickup.cs`
- `Assets/Scripts/NPCDialogue.cs`
- `Assets/Scripts/TaskListManager.cs`
- `Assets/Scripts/EpisodeEndSequence.cs`

<a id="episode-ending-iris"></a>
## Episode ending iris

`EpisodeEndSequence` is the reusable, data-driven closing sequence. Add it to an
episode's authored ending root (for Episode 1, `EP01_RAT_BRIDE_ENDING`) and assign the
authored `LAST_RAT`, `LAST_RAT_START`, `LAST_RAT_END`, `Dialogue`, `IRIS`,
`EPISODE_TITLE`, `CREDITS`, and `NEXT_EPISODE` objects. It also resolves those stable
names automatically, including accidental whitespace at the end of a marker name.

Set **Required Completed Task Id** to the task handed in at the finale (`RAT_KING` for
Episode 1). The sequence waits until Vetch's normal completion line has been dismissed,
locks the players, moves the rat from Start to End, and closes a black circular iris to
the configured **Iris Hold Closed Percent** (90% by default), leaving only the rat in
the aperture. It holds that shot for **Hold Iris On Rat Seconds** (3 by default), then
closes the final 10% and plays `EPISODE_TITLE`'s existing legacy `Animation` (Episode 1
uses `EndCredits`). `IrisClosureOverlay` is a Canvas-native graphic on the authored
`IRIS` UI object. Its editor `Reset` message intentionally hides the non-virtual UI
base method to set black/non-blocking defaults. The overlay is an `IRIS` child (with
its required `CanvasRenderer`), so it draws below `EPISODE_TITLE`
rather than covering it as an `OnGUI` overlay would. The title root remains in its authored
layout and is enabled only at the start of its animation; its Canvas ordering and animation
control the title, credits, and next-episode roll over the black iris. The rat remains
at `LAST_RAT_END`. The iris mesh intentionally extends beyond the UI rectangle and is
bounded to its own rectangle, ensuring no uncovered screen corners at any aperture size.
`EPISODE_TITLE`
is hidden during ordinary play (including death/restart) and is only enabled immediately
before its ending animation plays, so its `RATS` artwork cannot leak into the game UI.

An optional authored `RestartButton` beneath `EPISODE_TITLE` is resolved by name (or
assigned in the Inspector). It calls `GameSessionManager.RestartToTitle`, which reloads
the current scene and returns to its normal title selection with a clean run state.

`LAST_RAT` may start with its SpriteRenderer disabled. The sequence explicitly enables
that authored renderer for the run and keeps it visible while it is held at the end
marker; it is not hidden before the iris closes.

Use the component's **Hide During Sequence** list for any authored looping object that
would undermine the final shot. For Episode 1, add `FakeRat` to that list. This is not
a `FakeRat` special case: another episode can list a crowd, boss, ambient particle
system, or its own background actor without any code change.

`IRIS` remains an authored UI marker; it can stay empty. The inverse-circle overlay is
drawn by the component so no generated sprite, prefab, or scene object is required.

Add `EpisodeEndSequence` to the authored ending root and assign its references in the
Inspector. The component validates missing required references with a targeted error;
it does not create or mutate scene content.

<a id="asset-organization"></a>
## Asset organization

- Runtime-loaded Player, sword, and heart artwork lives only under
  `Assets/Resources`; duplicate copies outside Resources are intentionally removed.
- Enemy and NPC prefab sprites come from `Assets/SourceArt/Cast.svg`.
- Scene-specific pickup artwork, currently the Rake, lives under `Assets/Sprites`.
- Episodes are stand-alone scenes. Their title artwork, locations, NPC conversations,
  quests, and ending data are authored directly in that scene through reusable runtime
  components; there is no global episode asset or automatic scene bootstrap.
- The project contains only the authored `Episode 1` scene; unused URP scene-template
  assets and the unused UI Toolkit theme are removed.
- Prefabs and episode assets are now authored directly. The obsolete automatic editor
  bootstrap/configuration script is removed so opening Unity cannot mutate content.

<a id="current-architectural-notes"></a>
## Current Architectural Notes

### Runtime authoring audit

The project now prefers authored scene/prefab children and Inspector references over
runtime creation. The Player Sword has been moved to that model. The following remaining
runtime fallbacks are intentional but should be replaced with authored equivalents when
their objects become stable:

- `Game Session`, `Location Transitions`, `MUSIC`, and the temporary location-dialogue
  controller can still be created if their scene roots are absent.
- Two-player mode creates a secondary camera if no authored Player 2 camera is supplied.
- Arm wrestling clones the normal Dialogue button for `NOT A CHANCE`; author that second
  button in the Dialogue panel when its final layout is settled.
- Location/exit `LineRenderer`s, Player audio sources, and visual materials self-create
  when missing. Add the authored components to their prefabs/roots to remove those
  fallbacks.
- Name-based UI lookups (`Dialogue`, `BUTTON`, `CoinCount`, heart images) remain for
  backward compatibility. Inspector references are the next decoupling step once the UI
  hierarchy is final.

- `GameSessionManager` is the session composition root. Per-player state lives on each
  Player; only genuinely shared world state (episode/task progress) uses a shared service.
- Avoid adding quest-, room-, or episode-specific branches to runtime systems. Add
  reusable components, Episode fields, conversation variants, and stable IDs instead.
- Bronch/Pip dialogue differences are authored on each `ConversationLine` through the
  optional `bronchText` and `pipText` fields; `text` remains the common fallback.
- Runtime state is currently session-only. Saving/loading has not yet been implemented.
