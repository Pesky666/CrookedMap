# Crooked Map Episode Workshop

An entirely offline authoring tool for Crooked Map episodes. It uses ordinary browser
forms and stores drafts in that browser's local storage. Nothing is uploaded.

## Open the editor

Double-click `Open Episode Editor.cmd`. The current Episode 1 content is preloaded.

## Normal workflow

1. Choose Locations, Characters, Dialogue, Quests, Items, or another section.
2. Edit through the forms and dropdowns. Draft changes save automatically on this device.
3. Open **Check episode** and resolve missing references.
4. Press **Save to Unity**.
5. On first use, select the existing file in `Assets/Resources/Episodes/` and approve
   replacement. The editor remembers that file and writes directly to it thereafter.

**Save a copy** remains available for backups or moving an episode elsewhere. Direct
saving requires Microsoft Edge or Google Chrome because other browsers may not expose
the necessary offline file permission.

Use **Import** to continue from any previously exported episode file. Importing replaces
the current browser draft only after the selected file parses successfully.

## Quest authoring

Each quest can define:

- quest giver;
- offer, reminder, and completion dialogues;
- a quest icon resource path;
- a required item;
- one or more typed objectives;
- gold or item rewards;
- completion effects or an authored sequence.

The episode check validates quest references against existing characters, dialogue,
locations, and items.

## Extending the content model

Prefer composing episodes from existing building blocks. Add a new type only for a new
kind of gameplay data. A new type needs:

1. an array in the episode file, such as `puzzles`;
2. a stable ID and writer-facing name;
3. a field definition in `TYPES` and `FIELD_MAP` in `app.js`;
4. reference dropdowns wherever it points to existing records;
5. validation rules in `validate()`;
6. a generic Unity runtime handler for that type.

`location_character` should normally remain a relationship rather than a separate
content type: add a character through the Location editor's **Characters here** list.
Likewise, a `trigger_event` is usually a row on a location or sequence containing an
event, action, and target. Promote either to its own section only when it gains enough
unique fields to justify one.
