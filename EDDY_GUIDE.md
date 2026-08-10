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
