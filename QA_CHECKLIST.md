# Crooked Map — Playtest QA Checklist

Use a new Play session for each major section. Tick a box only when the observed result
matches the expected result. Record the scene, player count, character, and reproduction
steps for every failure.

## Smoke test

- [x] Unity opens `Episode 1` with no missing-script warnings or Console exceptions.
- [x] Play Mode starts with title UI visible and Dialogue, MIGHTY QUESTS, Quest Complete
      Popup, Inventory, and Pause UI hidden.
- [x] PressStart2P is used by new UI text; no unexpected Arial/default-font UI is visible.
- [x] The game can be stopped and started repeatedly without duplicated managers, UI, music,
      or input responses.
- [ ] Project compiles with no warnings or errors; quest-giver NPCs use only
      `NPCDialogue`.
- [ ] A multi-line NPC/Player conversation reaches its final line before any quest popup appears.
- [ ] Closing the final line of an automatic quest plays `Warp` once and shows `NEW QUEST` once.
- [ ] An acceptance quest shows both authored Accept and Refuse buttons after its opening lines.
- [ ] Refuse closes cleanly and unlocks nothing; returning to the NPC allows the offer again.
- [ ] Accept shows its result, then closing Dialogue plays `Warp` once and shows `NEW QUEST` once.
- [ ] Collecting a required quest item marks only the objective complete; its normal quest icon
      remains visible until the item is returned to the quest giver.
- [ ] Returning the item changes the card to `QuestComplete`, shows `QUEST COMPLETE`, grants the
      configured reward once, and plays `CoinPickup` once.
- [ ] Gold reward updates only the completing Player's CoinCount; it flashes and pulses without
      changing its authored font size.
- [ ] Item reward appears only in the completing Player's inventory with its authored metadata/icon.
- [ ] Heart loss flashes and pulses the changed heart; CoinCount flashes and pulses on both gain
      and spend.
- [ ] Death shows authored `UI > RESTART_DEAD`; its text retains its authored font size.

## Title and player setup

- [ ] Title buttons remain legible and selectable.
- [ ] Starting a run closes the iris from the title, hides the title UI, then opens the iris
      onto the selected player at the Pub start position.
- [ ] Select **Play Bramble**: Bramble is controllable; Pip remains in the scene but is not
      independently controllable.
- [ ] Select **Play Pip**: Pip is controllable; Bramble remains in the scene but is not
      independently controllable.
- [ ] Select two players: both characters are controllable.
- [ ] In single-player, bumping the other player starts their dialogue when it has been authored.
- [ ] In two-player, neither player can push the other around.
- [ ] Same-location two-player play shares the intended camera presentation.
- [ ] Different-location two-player play uses split screen and draws a black vertical divider.

## Controls and UI

- [ ] P1 moves with **WASD**, interacts/advances with **E**, backs out with **Q**, opens
      Inventory with **R**, opens MIGHTY QUESTS with **Tab**, and pauses with **Esc**.
- [ ] P2 moves with arrow keys, interacts/advances with **Right Shift**, backs out with **/**,
      opens Inventory with **Enter**, and opens MIGHTY QUESTS with **Backspace**.
- [ ] Keyboard actions have no duplicate bindings: P1 `I`, P2 `0`, `O`, and Right Ctrl do nothing.
- [ ] **Delete** restarts from the death screen and completed episode ending; Action does not restart
      on keyboard. Gamepad South remains the restart control.
- [ ] `Q` backs out of a dialogue choice; it does not open Options/Pause.
- [ ] UI-button presses play `ButtonBeep` once.
- [ ] Pause opens and closes cleanly, pauses gameplay, and does not let location titles draw over it.
- [ ] Pause controls text is on-screen and legible at the target resolution.
- [ ] Music/SFX sliders work and the Resume text colour remains readable.

## Movement, rooms, and locations

- [ ] Players cannot walk through authored room boundary colliders.
- [ ] Camera behaviour matches the current design: it does not unexpectedly follow/zoom/scale.
- [ ] Each location arrival shows its configured location name briefly, then hides.
- [ ] Location music loops.
- [ ] Moving between locations with the same music does not restart the clip.
- [ ] Every red exit outline corresponds to a usable portal; every outlined room matches its limits.
- [ ] Pub → Village Square arrives at the authored Village Square entrance marker.
- [ ] Village Square → Pub arrives at the authored Pub entrance marker.
- [ ] Woods ↔ Forest Shrine works in both directions.
- [ ] Woods ↔ Pond works in both directions.
- [ ] Any location with two exits reaches the correct entrance for each exit.
- [ ] No portal repeatedly teleports a player while they are standing on its arrival point.

## Dialogue and NPCs

- [ ] Dialogue is hidden on startup and appears only after an intended bump/trigger.
- [ ] A conversation advances one line at a time with the active player’s Interact key.
- [ ] NPC and player lines use the configured speaker/character.
- [ ] Dialogue ends cleanly; no last line repeats after a completed quest unless explicitly configured.
- [ ] Back/cancel choices close a choice dialogue without granting its reward or starting its game.
- [ ] Doofus proves a multi-line conversation.
- [ ] First-entry location dialogue only fires once where `playOnce` is enabled and locks movement
      until closed.
- [ ] Forest Shrine first-entry dialogue is triggered without needing a physical trigger object.

## Inventory, pickups, gold, health

- [ ] Each player has an independent Inventory screen in two-player split screen; one player’s
      Inventory does not block the other player’s view.
- [ ] Inventory title uses the correct possessive name, e.g. `BRAMBLE'S ITEMS`.
- [ ] Item names fit their card without unwanted wrapping.
- [ ] Authored item/gameobject sprites appear as Inventory icons.
- [ ] Duplicate items show a quantity in their description/card without duplicate icon entries.
- [ ] Picking up coin increments only the collecting player’s gold UI and plays pickup SFX.
- [ ] Every pickup, including the rake, plays pickup SFX once.
- [ ] Lottery Ticket has a **USE** action; using it plays pickup SFX, removes/redeems it as designed,
      and reveals/adds Rat Ring.
- [ ] Rat Ring and Lottery Ticket use their authored Inventory sprites.
- [ ] Pip and Bramble hearts use the authored three-heart UI; each health loss swaps the appropriate
      heart to `HeartEmpty`, flashes it, and pulses it.
- [ ] Every gold gain and spend flashes and pulses CoinCount without changing its authored font size.
- [ ] Death occurs only at intended contact range and plays `Komiku - Ending`.
- [ ] In single-player, death closes the iris to 90% around the player and shows the authored
      `UI > RESTART_DEAD` before accepting restart input; its text size remains authored.
- [ ] In two-player, only the dead player’s viewport receives the 90% death iris and Restart button;
      the surviving player remains controllable and visible.
- [ ] Restart clears death/minigame music, returns to title/player selection, and does not respawn
      the player in the Pub.

## Combat, rats, and enemy behaviour

- [ ] Sword attacks work in right, left, down, and up directions; left is horizontally flipped and
      up does not play the down attack.
- [ ] Attack keeps the relevant walk-facing sprite rather than switching to Idle.
- [ ] Sword lunge/flash/SwordGone/SwordSwipe behaviour is correct.
- [ ] Player attacks damage and can kill Rat King.
- [ ] Enemy contact attack takes priority over patrol movement; rats do not push through players due
      to patrol.
- [ ] Rat collider blocks player movement at scale 1 and does not have an oversized damage range.
- [ ] `A to B to A` patrol reverses correctly.
- [ ] `A to B loop` starts at A, runs to B, disappears at B, and restarts at A each configured phase.
- [ ] Behaviour phase uses its configured seconds and optional `On Behaviour Phase` event.
- [ ] Rat Ring attraction overrides patrol, attracting rats to whichever eligible Pip **or** Bramble
      has the ring, only under its configured location/character restrictions.

## Quest log and Episode 1 quest content

- [ ] `Canvas` has a `TaskListManager` whose **Quests Panel** and **Quest Complete Popup** fields
      directly reference the authored UI objects.
- [ ] `QUESTS` and `QuestComplete Popup` are disabled in the saved scene.
- [ ] P1/P2 Quest input opens and closes MIGHTY QUESTS with no Console warnings.
- [ ] MIGHTY QUESTS shows exactly three authored cards; locked cards retain their authored
      `YET TO BE DISCOVERED` content.
- [ ] Quest state unlocks only after the final opening line or explicit acceptance. The `NEW QUEST`
      popup waits for Dialogue to close, plays `Warp` once, and does not automatically open QUESTS.
- [ ] Unlocked card populates title, description, and `Assets/Resources/QuestIcons/<PascalCaseId>.png` icon.
- [ ] Finding an objective can show `OBJECTIVE COMPLETE`, but the card retains its configured icon
      until the player returns to the quest-giver NPC.
- [ ] Turning in a quest shows Quest Complete Popup for three seconds and changes its QUESTS card
      to `Assets/Resources/QuestIcons/QuestComplete.png`.
- [ ] `NPCDialogue` supports ordered NPC/Player opening and completed conversations, including
      Bronch/Pip text variants, without a second quest-offer component.
- [ ] Vetch's opening conversation finishes before Yes/No appears. Yes unlocks `RAT_KING`; No does not.
- [ ] Rat King drops `RAT_CROWN` on death.
- [ ] Crown pickup adds the item but does not use `QuestComplete` or grant the final reward.
- [ ] Returning crown to Vetch consumes it when configured, turns in the quest, grants the configured
      gold/item reward to that Player, plays `CoinPickup` once, and completes his dialogue once;
      bumping him afterwards does not repeat the old final phrase unless authored.
- [ ] A refused quest grants no item, gold, completion icon, completion popup, or payoff SFX.
- [ ] Repeated bumps/hand-in attempts cannot grant the same quest reward twice.
- [ ] Dave ticket dialogue charges one groat, supports No via the configured Back control, and does
      not sell a ticket without enough gold.
- [ ] Ticket can be bought by Pip or Bramble; either can receive and use the Rat Ring.

## Fishing

- [ ] Entering an active `FISHING_SPOT` shows the fishing prompt above the player.
- [ ] Leaving its range hides prompt, float/timer, and ends the minigame.
- [ ] Attack/Interact casts: player uses the fishing sprite facing toward `BobberSpawnPoint`, prompt
      hides, bobber appears, and `FishingFloatLands` plays.
- [ ] The authored `FishingTimer` stays visible and loops during fishing.
- [ ] Each cycle resets to a new random min/max delay; it is not a fixed rhythm.
- [ ] At bite start the timer pulses blue and plays Button SFX.
- [ ] Attacking within `biteWindowSeconds` catches the configured outcome.
- [ ] A fish outcome plays `FishOn` and increments/adds FISH Inventory quantity.
- [ ] A non-fish/failed outcome plays `FishFail` and does not add FISH.

## Arm-wrestle and Tankard Shuffle

- [ ] Bumping Old Bill/Farmer Dave offers Arm-wrestle through normal Dialogue with `SURE!` and
      `NOT A CHANCE.` options.
- [ ] Declining starts no game and changes no gold.
- [ ] Both power bars start empty, remain over normal game view, and the player knows which
      configured attack/interact button mashes.
- [ ] Player and NPC bars decay; NPC appears to contest; final 15% rubber-bands to require faster input.
- [ ] Difficulty increases per bout; each player is limited to three bouts per run.
- [ ] Arm-wrestle plays Disco Cat music, Hit6 per player attack, and coin SFX on win.
- [ ] Win/loss changes gold by the configured amount, never below zero.
- [ ] Tankard Shuffle uses authored CupAndBallGame cups/ball; component is hidden on startup.
- [ ] Ball is shown under its starting cup before the swaps.
- [ ] Left/Right chooses and Interact confirms after the scripted swaps.
- [ ] Difficulty scales through swap count only.
- [ ] It costs 1 GP; win pays 2 GP and Coin SFX; loss plays FishFail.

## Episode ending

- [ ] Completing the required Rat King task starts the data-driven ending sequence once.
- [ ] Any configured looping/fake rat is hidden for the sequence; final rat stays at `LAST_RAT_END`.
- [ ] Final dialogue completes before iris starts.
- [ ] Iris focuses on the final rat, closes to about 90%, holds the rat visible for three seconds,
      then closes fully without uncovered screen corners.
- [ ] `EPISODE_TITLE` animation plays over the fully closed iris without being moved or disabled.
- [ ] Restart button returns to the title screen and begins a clean new run.

## Authoring/regression

- [ ] No missing-script warnings remain.
- [ ] New item icons use `Assets/Resources/Sprites/Items/<PascalCaseName>.png`.
- [ ] New quest icons use `Assets/Resources/QuestIcons/<PascalCaseTaskId>.png`.
- [ ] Each entrance ID is unique per scene; portals target an existing entrance ID.
- [ ] Adding a new location, quest, NPC conversation, pickup, or episode does not require a new
      bespoke runtime script.
- [ ] `IMPLEMENTATION.md` is updated for every intentional system/authoring change.
