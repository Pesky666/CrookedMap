# Crooked Map — Implementation Guide

This is the living implementation guide for the Unity 6 prototype. Update it whenever gameplay architecture, controls, scene requirements, or authoring workflows change.

## Version Status

**MVP checkpoint — 31 July 2026**

This checkpoint contains the playable movement/combat loop, health and death, enemies, bump dialogue, task tracking, data-driven episodes, and the first inventory/automatic quest-item handoff workflow.

## Design Direction

- Minimal lo-fi 2D presentation inspired by *Minit*, without a time limit.
- Short, episodic quests parodying classic fantasy RPG and rogue tropes.
- Rooms are authored manually in Unity. Runtime scripts must not generate scenes or room layouts.
- Prefer small components with one clear responsibility. Gameplay content should be configured in the Inspector or ScriptableObject assets rather than hard-coded.

## Controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | WASD or arrow keys | Left stick or D-pad |
| Prepare/attack | Hold and release E or Space | Hold and release south button |
| Toggle tasks | Tab | D-pad up |
| Toggle inventory | I | North button (Y/Triangle) |
| Close inventory | Escape | East button (B/Circle) |
| Previous inventory item | A, left arrow, or `[` | D-pad left or left shoulder |
| Next inventory item | D, right arrow, or `]` | D-pad right or right shoulder |
| Restart after death | Attack, after one second | Attack, after one second |

Movement stops while preparing an attack, attacking, recovering, viewing the task list,
holding a conversation, or viewing the inventory.

## Runtime Components

### PlayerController

Owns player movement, facing, attack timing, health, contact damage, death, restarting, and heart presentation.

- Maximum health: 3 by default.
- Attacks occur when the attack button is released.
- The normal sword sprite is followed briefly by `SwordGone.png`.
- Enemy collision blocks movement and causes contact damage.
- Death displays the Canvas child named `Death`.

### EnemyBehaviour

Owns enemy health and damage feedback.

- Health: 3 by default.
- `TakeDamage(int)` reduces health.
- Flashes when hit and disappears on death.
- May progress a configured task on death.

### InventoryManager

Owns the player's collected quest items, current selection, and inventory overlay.

- Items have a stable ID, display name, and short description.
- Duplicate item IDs are rejected.
- Selection currently has no gameplay action.
- `HasItem`, `AddItem`, and `RemoveItem` provide the inventory API.
- The inventory is hidden during play and toggled with I or gamepad north.
- Opening it locks movement/combat. The same toggle, Escape, or gamepad east closes it.
- Its full-screen 320x180 virtual layout is inspired by *Minit*: black background,
  white `ITEMS` heading, a centered horizontal row of bordered slots, selected-item
  name, and a short description. The layout scales uniformly to the game view.
- The overlay can open while empty and displays an explicit empty-state message.
- Blocking overlays are mutually exclusive: inventory cannot open while another
  system has locked Player input, and the task list cannot open over inventory.

The Player prefab requires one `InventoryManager` component.

### QuestItemPickup

Represents an item placed manually in a scene.

- Converts its Collider2D to a trigger.
- Adds its ID, name, and description to `InventoryManager` when touched by the Player.
- Can complete a task when collected.
- Disables its GameObject after successful collection.

### NPCDialogue

Owns collision-based NPC interaction and dialogue presentation.

- NPC and Player speaker names come from their current GameObject names.
- Display format is `GameObjectName: dialogue`.
- Dialogue opens when the Player bumps the NPC and closes after its final line or
  when the Player and NPC stop colliding.
- Dialogue stages support ordered conversations containing both NPC and Player lines.
- The first line appears on contact. Press gamepad A (button south), E, or Space to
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
- An Inspector Quest can unlock a task, require an inventory item, consume it automatically, and switch to completed dialogue.
- When `Unlocks Task` is enabled, the Inspector Quest takes priority over an Episode asset for that NPC.

### TaskListManager

Owns task state and the authored task-list UI.

- Uses Canvas child `TaskList` and its TMP child also named `TaskList`.
- Does not modify `TextHeader`.
- Empty state is `NO TASKS`.
- Tasks display without numbering.
- Counted tasks show progress on the next line, for example:

```text
KILL RATS
2 / 10
```

### EpisodeDefinition and EpisodeManager

Provide data-driven, multi-stage episode progression through ScriptableObject assets under `Assets/Resources/Episodes`.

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

## Creating the Rake Quest on NPC_1

### 1. Configure NPC_1

Select `NPC_1` and configure its `NPCDialogue` component:

```text
Dialogue: FIND MY RAKE. IT HAS IMPORTANT LEAVES TO MOVE.
Completed Dialogue: MY RAKE! NOW I CAN RETURN TO DOING NOTHING.

Unlocks Task: enabled
Unlock Task Id: FIND_RAKE
Unlock Task Title: FIND THE RAKE
Unlock Task Target: 1
Advance After Task Id: FIND_RAKE
Required Item Id: RAKE
Consume Required Item: enabled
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

1. Bump `NPC_1`; `FIND THE RAKE` is unlocked.
2. Touch the Rake; it enters the inventory and completes the find task.
3. Bump `NPC_1` again; the Rake is removed automatically.
4. The NPC displays its completed dialogue.

The player does not need to open or select the Rake before handing it over.

## Tags and Physics

- Player GameObject: tag `Player`, dynamic `Rigidbody2D`, non-trigger `CircleCollider2D`.
- Enemies: tag `Enemy`, collider and `Rigidbody2D`.
- NPCs: non-trigger `BoxCollider2D`, kinematic `Rigidbody2D`.
- Quest pickups: trigger Collider2D; the Player Rigidbody2D drives trigger callbacks.

## Relevant Files

- `Assets/Scripts/PlayerController.cs`
- `Assets/Scripts/EnemyBehaviour.cs`
- `Assets/Scripts/InventoryManager.cs`
- `Assets/Scripts/QuestItemPickup.cs`
- `Assets/Scripts/NPCDialogue.cs`
- `Assets/Scripts/TaskListManager.cs`
- `Assets/Scripts/EpisodeDefinition.cs`
- `Assets/Scripts/EpisodeManager.cs`
- `Assets/Editor/PrototypeSceneSetup.cs`

## Current Architectural Notes

- Manager singletons provide a lightweight prototype-level service locator. Replace these with injected references or a small game-session composition root if the project grows.
- Avoid adding quest-specific branches to player, NPC, or inventory scripts. Add reusable data fields and typed component APIs instead.
- Runtime state is currently session-only. Saving/loading has not yet been implemented.
