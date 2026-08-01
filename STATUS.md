# Crooked Map Checkpoint Status

**Checkpoint:** Episode 1 pre-production foundation  
**Date:** 1 August 2026

## Overall status

The project is ready to begin implementing the first authored scene of Episode 1.
Core movement, combat, health, tasks, inventory, pickups, NPC conversations, and
data-driven episode progression compile together as one playable foundation.

## Implemented

- Four-direction Player movement, facing, attack timing, health, death, and restart.
- Enemy damage, death, optional patrol, and task progress on death.
- Toggleable task list with counted objectives.
- Toggleable Minit-inspired full-screen inventory with item names and descriptions.
- Quest-item pickup, retention, automatic handoff, and consumption.
- Finding the Rake before unlocking its quest is supported: it remains in inventory
  and is handed over when the relevant NPC later unlocks the task.
- Multi-line NPC/Player conversations advanced by the Dialogue UI Button, keyboard,
  or gamepad south button.
- Data-driven episode stages with task gates and inventory requirements.
- Shared task state: one action can independently advance dialogue for any number
  of NPC sequences watching the same task ID.
- Doofus proof conversation and saved Dialogue Button hookup.
- Episode 1 scene content, Rake sprite, Cast source art, and Bronch/Pip script drafts.
- Living implementation and authoring documentation in `IMPLEMENTATION.md`.

## Controls

- Move: WASD/arrows or left stick/D-pad.
- Attack/dialogue advance: E/Space or gamepad south.
- Toggle tasks: Tab or D-pad up.
- Toggle inventory: I or gamepad north.
- Close inventory: Escape or gamepad east.
- Select inventory item: A/D, arrows, brackets, D-pad left/right, or shoulders.

## Validation

- `dotnet build CrookedMap.sln --no-restore`: passes with 0 warnings and 0 errors.
- Git diff whitespace check only reports Unity-authored empty YAML scalar spacing in
  `Assets/Scenes/Episode 1.unity`; no source-code whitespace errors are present.

## Known limitations / next checks

- A Unity Play Mode pass is still required for visual layout, input feel, collision
  timing, Dialogue Button interaction, and inventory scaling at target resolutions.
- Runtime progress is currently session-local; save/load persistence is not built.
- Inventory selection is presentational and does not yet equip or actively use items.
- Shared NPC reactions require the watched task to be unlocked before action progress
  is counted.
- Episode 1 dialogue/task content beyond the current proof setup still needs authoring.

## Recommended next step

Build the first Episode 1 scene from the authored Bronch/Pip scripts, defining the
scene's task IDs and shared world actions first, then author each NPC's conversations
against those IDs in the Episode definition.
