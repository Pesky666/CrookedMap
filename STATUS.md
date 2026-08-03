# Crooked Map Checkpoint Status

**Checkpoint:** ALPHA 2 — Episode 1 systems checkpoint  
**Date:** 3 August 2026

## Overall status

The project is parked as an Alpha 2 checkpoint. Episode 1 has a playable authored scene
with title selection, local one/two-player support, location boundaries/transitions,
combat, quest conversations, per-player gold, location music, and the first mini-game.

## Alpha 2 version notes

- Authored Bronch/Pip UI now supplies health hearts and gold counters; collecting `COIN`
  awards gold to the collecting Player and plays a replaceable CC0 pickup sound.
- Authored Sword children now drive combat presentation: the sword lunges from its
  authored start offset, mirrors correctly by direction, flashes `SwordGone`, and plays
  `SwordSwipe` without creating a runtime sword object.
- Location music is data-driven through `Theme Tune`, loops on `MUSIC`, continues when
  adjacent locations share a clip, and switches to the ending theme on either death.
- Forest Shrine is a linked location with first-entry dialogue support and a two-way
  Woods portal connection.
- OldBill's reusable arm-wrestle supports Dialogue choices, power bars, three escalating
  bouts per Player, fatigue, gold stakes, and Disco Cat/Hit6/coin feedback.
- Split screen now includes a black centre divider.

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
- Existing authored title Buttons now directly select one-player Bronch, one-player
  Pip, or two players without changing any title text/layout. The generic Options/Back
  hookup is ready when an `OPTIONS_SCREEN` panel is authored.
- Two local Players have separate controls, health HUD placement, and inventories.
- Player colliders ignore one another, preventing co-op pushing.
- Generic location-volume markup provides room boundaries, fixed-size player-following
  cameras, location-name arrival banners, and red exit/white location outlines.
- Generic entrances and portals link authored locations by stable IDs, with a four-room
  branching proof: Village Square independently links to Shop and Woods.
- Living implementation and authoring documentation in `IMPLEMENTATION.md`.
- Project asset audit completed: duplicate runtime artwork, unused templates, the
  unused Input Actions asset/UI Toolkit theme, and the obsolete editor bootstrap
  have been removed without leaving serialized GUID references.

## Controls

- Player 1: WASD, E/Space, Tab, I, and brackets.
- Player 2: arrows, Enter/Right Ctrl, `/`, O, comma, and period.
- Each gamepad: stick/D-pad, south action, D-pad-up tasks, north inventory,
  east close, and shoulders/D-pad-left/right inventory selection.

## Validation

- `dotnet build CrookedMap.sln --no-restore`: passes with 0 warnings and 0 errors.
- `TitleFlowProof`: passes title selection, player ownership/input, no pushing,
  independent inventories, split/shared camera behaviour without zoom changes,
  location/exit outlines, 2.5-second arrival-banner expiry, and hidden startup dialogue.
- `LocationTransitionProof`: passes the generic branching four-room link proof.
- `LocationSceneMarkupProof`: passes the saved Episode 1 location hierarchy and IDs.

## Known limitations / next checks

- A manual Unity visual/play-feel pass is still required for target-resolution layout,
  exact room/doorway marker placement, two-device assignment, and Dialogue Button feel.
- Runtime progress is currently session-local; save/load persistence is not built.
- Inventory selection is presentational and does not yet equip or actively use items.
- Shared NPC reactions require the watched task to be unlocked before action progress
  is counted.
- Episode 1 dialogue/task content beyond the current proof setup still needs authoring.

## Recommended next step

Build the first Episode 1 scene from the authored Bronch/Pip scripts, defining the
scene's task IDs and shared world actions first, then author each NPC's conversations
against those IDs in the Episode definition.
