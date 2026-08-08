(function () {
  "use strict";

  const STORAGE_KEY = "crooked-map-episode-workshop-v1";
  const FILE_HANDLE_DATABASE = "crooked-map-episode-files";
  const FILE_HANDLE_STORE = "handles";
  const TYPES = {
    locations: { title: "Locations", singular: "Location", subtitle: "Rooms, residents, contents, exits and entry triggers." },
    characters: { title: "Characters", singular: "Character", subtitle: "People, creatures and interactive scene actors." },
    dialogues: { title: "Dialogue", singular: "Dialogue", subtitle: "Shared lines, Pip/Bramble variants, choices and quest effects." },
    quests: { title: "Quests", singular: "Quest", subtitle: "Quest dialogue, icons, objectives, items, rewards and completion effects." },
    items: { title: "Items", singular: "Item", subtitle: "Inventory objects, quest items, rewards and icons." },
    shops: { title: "Shops", singular: "Shop", subtitle: "Sellers, prices, purchases and redemption rewards." },
    activities: { title: "Activities", singular: "Activity", subtitle: "Reusable fishing, puzzles, games and other interactions." },
    encounters: { title: "Encounters", singular: "Encounter", subtitle: "Enemies, drops and scene bindings." },
    sequences: { title: "Sequences", singular: "Sequence", subtitle: "Authored cutscenes and trigger-driven set pieces." }
  };

  const FIELD_MAP = {
    locations: [
      ["id", "Stable ID", "text", "Used by quests and exits; uppercase with underscores is safest."],
      ["displayName", "Name shown to players", "text"], ["sceneObject", "Unity scene object", "text"],
      ["description", "Writer notes", "textarea"]
    ],
    characters: [
      ["id", "Stable ID", "text"], ["displayName", "Display name", "text"],
      ["sceneObject", "Unity scene object", "text"], ["sceneBinding", "Optional special binding", "text", "For player companions; ordinary NPCs should leave this blank."],
      ["interactionDialogue", "Default dialogue", "dialogue"],
      ["shop", "Shop", "shop"], ["notes", "Writer notes", "textarea"]
    ],
    items: [
      ["id", "Stable ID", "text"], ["displayName", "Display name", "text"],
      ["description", "Inventory description", "textarea"], ["icon", "Icon resource path", "text"]
    ],
    encounters: [
      ["id", "Stable ID", "text"], ["displayName", "Display name", "text"],
      ["location", "Location", "location"], ["sceneObject", "Unity scene object or tag", "text"],
      ["defeatDrops", "Item dropped on defeat", "item"], ["notes", "Behaviour notes", "textarea"]
    ],
    sequences: [
      ["id", "Stable ID", "text"], ["displayName", "Display name", "text"],
      ["trigger", "Trigger event", "text", "For example questCompleted:RAT_KING"],
      ["sceneObject", "Unity scene object", "text"], ["notes", "Sequence notes", "textarea"]
    ],
    shops: [
      ["id", "Stable ID", "text"], ["displayName", "Display name", "text"],
      ["seller", "Seller", "character"], ["notes", "Shop notes", "textarea"]
    ],
    activities: [
      ["id", "Stable ID", "text"], ["displayName", "Display name", "text"],
      ["type", "Activity type", "text"], ["location", "Location", "location"],
      ["notes", "Activity notes", "textarea"]
    ]
  };

  let state = loadState();
  let currentView = "overview";
  let selected = {};
  let deleteTarget = null;
  const main = document.getElementById("main");
  const saveState = document.getElementById("saveState");
  const confirmDialog = document.getElementById("confirmDialog");

  function clone(value) { return JSON.parse(JSON.stringify(value)); }
  function loadState() {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      const loaded = migrateEpisode(saved ? JSON.parse(saved) : clone(window.EPISODE_SEED));
      localStorage.setItem(STORAGE_KEY, JSON.stringify(loaded));
      return loaded;
    } catch (_) { return migrateEpisode(clone(window.EPISODE_SEED)); }
  }

  function migrateEpisode(episode) {
    const collections = ["locations","characters","dialogues","quests","items","shops","activities","encounters","sequences"];
    collections.forEach(key => { if (!Array.isArray(episode[key])) episode[key] = []; });

    const maps = {};
    collections.forEach(key => {
      maps[key] = {};
      episode[key].forEach(record => {
        if (!record.id) return;
        const safe = slug(record.id);
        maps[key][record.id] = safe;
        record.id = safe;
      });
    });
    const map = (type, value) => value && maps[type][value] ? maps[type][value] : value;

    episode.locations.forEach(location => {
      location.characters = (location.characters || []).map(value => map("characters", value));
      location.items = (location.items || []).map(value => map("items", value));
      location.encounters = (location.encounters || []).map(value => map("encounters", value));
      location.activities = (location.activities || []).map(value => map("activities", value));
      (location.exits || []).forEach(exit => { exit.to = map("locations", exit.to); });
    });
    episode.characters.forEach(character => {
      character.interactionDialogue = map("dialogues", character.interactionDialogue);
      character.shop = map("shops", character.shop);
      if (!character.interactionDialogue) {
        const key = slug(character.displayName || character.sceneObject || character.id);
        const candidates = episode.dialogues.filter(dialogue => slug(dialogue.displayName || dialogue.id).startsWith(key));
        if (candidates.length === 1) character.interactionDialogue = candidates[0].id;
      }
    });
    episode.quests.forEach(quest => {
      quest.questGiver = map("characters", quest.questGiver);
      quest.requiredItem = map("items", quest.requiredItem);
      ["offerDialogue","activeDialogue","completionDialogue"].forEach(field => { quest[field] = map("dialogues", quest[field]); });
      quest.completionSequence = map("sequences", quest.completionSequence);
      (quest.objectives || []).forEach(objective => {
        if (objective.type === "enterLocation") objective.target = map("locations", objective.target);
        if (["collectItem","turnInItem","useItem"].includes(objective.type)) objective.target = map("items", objective.target);
      });
      (quest.rewards || []).forEach(reward => { if (reward.type === "item") reward.target = map("items", reward.target); });
    });
    episode.dialogues.forEach(dialogue => (dialogue.choices || []).forEach(choice => { choice.next = map("dialogues", choice.next); }));
    episode.encounters.forEach(encounter => { encounter.location = map("locations", encounter.location); encounter.defeatDrops = map("items", encounter.defeatDrops); });
    episode.shops.forEach(shop => { shop.seller = map("characters", shop.seller); });
    episode.activities.forEach(activity => { activity.location = map("locations", activity.location); });

    // Migration for drafts created before location membership became mandatory.
    const littleLordMuck = episode.characters.find(character => character.sceneObject === "LittleLordMuck");
    const village = episode.locations.find(location => location.id === "EP01_VILLAGE_SQUARE");
    if (littleLordMuck && village) {
      village.characters ||= [];
      if (!village.characters.includes(littleLordMuck.id)) village.characters.push(littleLordMuck.id);
    }
    return episode;
  }
  function save() {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
    saveState.textContent = "Draft saved locally";
    saveState.classList.add("saved");
    setTimeout(() => saveState.classList.remove("saved"), 700);
    updateCounts();
  }
  function esc(value) {
    return String(value ?? "").replace(/[&<>'"]/g, ch => ({"&":"&amp;","<":"&lt;",">":"&gt;","'":"&#39;",'"':"&quot;"}[ch]));
  }
  function slug(value) {
    return String(value || "NEW_RECORD").trim()
      .replace(/([a-z0-9])([A-Z])/g, "$1_$2")
      .toUpperCase().replace(/[^A-Z0-9]+/g, "_").replace(/^_|_$/g, "");
  }
  function records(type) { return Array.isArray(state[type]) ? state[type] : (state[type] = []); }
  function getRecord(type, index) { return records(type)[index]; }
  function label(record) { return record.displayName || record.title || record.id || "Untitled"; }
  function refOptions(type, value, allowBlank = true) {
    const singularToPlural = { location:"locations", character:"characters", dialogue:"dialogues", quest:"quests", item:"items", shop:"shops", activity:"activities", encounter:"encounters", sequence:"sequences" };
    const list = records(singularToPlural[type] || type);
    return `${allowBlank ? '<option value="">None</option>' : ""}${list.map(r => `<option value="${esc(r.id)}" ${r.id === value ? "selected" : ""}>${esc(label(r))} · ${esc(r.id)}</option>`).join("")}`;
  }
  function updateCounts() {
    document.querySelectorAll("[data-count]").forEach(el => el.textContent = records(el.dataset.count).length);
    const issues = validate();
    const badge = document.getElementById("issueBadge");
    badge.textContent = issues.length || "✓";
    badge.style.background = issues.length ? "#9c4438" : "#4b694c";
    badge.style.color = "white";
  }

  document.querySelectorAll(".nav-item").forEach(button => button.addEventListener("click", () => {
    document.querySelectorAll(".nav-item").forEach(b => b.classList.remove("active"));
    button.classList.add("active");
    currentView = button.dataset.view;
    render();
  }));
  document.getElementById("importButton").addEventListener("click", () => document.getElementById("fileInput").click());
  document.getElementById("fileInput").addEventListener("change", importFile);
  document.getElementById("exportButton").addEventListener("click", exportFile);
  document.getElementById("saveUnityButton").addEventListener("click", saveToUnity);
  confirmDialog.addEventListener("close", () => {
    if (confirmDialog.returnValue === "confirm" && deleteTarget) {
      records(deleteTarget.type).splice(deleteTarget.index, 1);
      selected[deleteTarget.type] = Math.max(0, deleteTarget.index - 1);
      save(); renderCollection(deleteTarget.type);
    }
    deleteTarget = null;
  });

  function render() {
    if (currentView === "overview") return renderOverview();
    if (currentView === "validation") return renderValidation();
    if (currentView === "model") return renderModel();
    renderCollection(currentView);
  }

  function renderOverview() {
    main.innerHTML = `
      <div class="page-head"><div><h2>${esc(state.title)}</h2><p>${esc(state.summary)}</p></div><button class="button secondary" id="episodeSettings">Episode settings</button></div>
      <div class="stats">
        ${[["locations","Locations"],["characters","Characters"],["dialogues","Dialogues"],["quests","Quests"]].map(([key,name]) => `<div class="card stat"><b>${records(key).length}</b><span>${name}</span></div>`).join("")}
      </div>
      <section class="card hero-card">
        <p class="eyebrow">CURRENT WORKING EPISODE</p>
        <h3>${esc(state.summary)}</h3>
        <p>Choose a section on the left to edit it. Every change is stored only in this browser until you export a Unity file.</p>
      </section>
      <div class="quick-grid">
        <section class="card quick"><h3>Writer-friendly</h3><p>Use names, dropdowns and guided rows. The editor maintains the structured file behind the scenes.</p><button class="button ghost" data-go="dialogues">Edit dialogue</button></section>
        <section class="card quick"><h3>Catch mistakes early</h3><p>Check IDs, missing references, quest targets, rewards and dialogue links before opening Unity.</p><button class="button ghost" data-go="validation">Check episode</button></section>
      </div>`;
    main.querySelectorAll("[data-go]").forEach(b => b.addEventListener("click", () => navigate(b.dataset.go)));
    document.getElementById("episodeSettings").addEventListener("click", renderEpisodeSettings);
  }

  function navigate(view) {
    const button = document.querySelector(`[data-view="${view}"]`);
    if (button) button.click();
  }

  function renderEpisodeSettings() {
    main.innerHTML = `<div class="page-head"><div><h2>Episode settings</h2><p>Basic identity and Unity scene binding.</p></div><button class="button secondary" id="back">Back</button></div>
      <section class="card editor"><div class="field-grid">
        ${basicField("id", "Episode ID", state.id)}${basicField("title", "Episode title", state.title)}
        ${basicField("scene", "Unity scene", state.scene)}${basicField("summary", "Summary", state.summary, "textarea", true)}
      </div></section>`;
    document.getElementById("back").addEventListener("click", renderOverview);
    main.querySelectorAll("[data-episode-field]").forEach(input => input.addEventListener("input", () => { state[input.dataset.episodeField] = input.value; save(); }));
  }
  function basicField(key, title, value, type="text", full=false) {
    return `<div class="field ${full ? "full" : ""}"><label>${title}</label>${type === "textarea" ? `<textarea data-episode-field="${key}">${esc(value)}</textarea>` : `<input data-episode-field="${key}" value="${esc(value)}">`}</div>`;
  }

  function renderCollection(type) {
    const meta = TYPES[type];
    if (!meta) return;
    const list = records(type);
    let index = selected[type] ?? 0;
    if (index >= list.length) index = Math.max(0, list.length - 1);
    selected[type] = index;
    main.innerHTML = `
      <div class="page-head"><div><h2>${meta.title}</h2><p>${meta.subtitle}</p></div><button class="button primary" id="addRecord">＋ Add ${meta.singular.toLowerCase()}</button></div>
      <div class="content-grid">
        <section class="card record-list">${list.length ? list.map((r,i) => `<button class="record ${i===index?"active":""}" data-index="${i}"><strong>${esc(label(r))}</strong><small>${esc(r.id || "No ID yet")}</small></button>`).join("") : `<div class="empty">No ${meta.title.toLowerCase()} yet.</div>`}</section>
        <section class="card editor" id="recordEditor">${list.length ? editorFor(type, list[index], index) : `<div class="empty"><h3>Add the first ${meta.singular.toLowerCase()}</h3><p>The editor will guide you through its fields.</p></div>`}</section>
      </div>`;
    document.getElementById("addRecord").addEventListener("click", () => addRecord(type));
    main.querySelectorAll(".record").forEach(button => button.addEventListener("click", () => { selected[type] = Number(button.dataset.index); renderCollection(type); }));
    wireEditor(type, index);
  }

  function addRecord(type) {
    const base = { id: `NEW_${TYPES[type].singular.toUpperCase()}_${records(type).length + 1}`, displayName: `New ${TYPES[type].singular}` };
    if (type === "dialogues") Object.assign(base, { lines: [], choices: [], effects: [] });
    if (type === "quests") Object.assign(base, { title: "New quest", description: "", icon: "", questGiver: "", offerDialogue: "", activeDialogue: "", completionDialogue: "", objectives: [], rewards: [], completionEffects: [] });
    if (type === "locations") Object.assign(base, { characters: [], items: [], encounters: [], activities: [], exits: [], triggers: [] });
    if (type === "shops") base.offers = [];
    if (type === "activities") base.outcomes = [];
    records(type).push(base); selected[type] = records(type).length - 1; save(); renderCollection(type);
  }

  function editorFor(type, record, index) {
    if (type === "dialogues") return dialogueEditor(record, index);
    if (type === "quests") return questEditor(record, index);
    let fields = FIELD_MAP[type] || [["id","Stable ID","text"],["displayName","Display name","text"]];
    let html = editorHead(type, record, index) + `<div class="field-grid">${fields.map(f => renderField(record, ...f)).join("")}</div>`;
    if (type === "locations") html += locationSections(record);
    if (type === "shops") html += simpleRows("offers", "Offers", record.offers || [], ["item","price","reward"], {item:"item",reward:"item"});
    if (type === "activities") html += simpleRows("outcomes", "Possible outcomes", record.outcomes || [], ["name","weight","item"], {item:"item"});
    return html;
  }
  function editorHead(type, record, index) {
    return `<div class="editor-head"><div><h3>${esc(label(record))}</h3><p>${esc(record.id)}</p></div><button class="button danger small" data-delete="${index}">Delete</button></div>`;
  }
  function renderField(record, key, title, kind="text", help="") {
    const full = kind === "textarea" ? "full" : "";
    let control;
    if (["location","character","dialogue","quest","item","shop","activity","encounter","sequence"].includes(kind)) control = `<select data-field="${key}">${refOptions(kind, record[key])}</select>`;
    else if (kind === "textarea") control = `<textarea data-field="${key}">${esc(record[key])}</textarea>`;
    else control = `<input data-field="${key}" value="${esc(record[key])}">`;
    return `<div class="field ${full}"><label>${title}</label>${control}${help ? `<p class="help">${help}</p>` : ""}</div>`;
  }

  function locationSections(record) {
    return refChips("characters", "Characters here", record.characters || [], "character") +
      refChips("items", "Items placed here", record.items || [], "item") +
      refChips("encounters", "Encounters", record.encounters || [], "encounter") +
      refChips("activities", "Activities", record.activities || [], "activity") +
      simpleRows("exits", "Exits", record.exits || [], ["to","portal","entrance"], {to:"location"}) +
      simpleRows("triggers", "Trigger events", record.triggers || [], ["event","action","target"], {});
  }
  function refChips(key, title, values, refType) {
    return `<div class="section" data-chip-section="${key}"><div class="section-title"><h4>${title}</h4></div><div class="chipbox">${values.map((v,i) => `<span class="chip">${esc(v)} <button data-remove-chip="${i}">×</button></span>`).join("")}</div><div class="inline-add"><select data-chip-select>${refOptions(refType, "")}</select><button class="button secondary small" data-add-chip>Add</button></div></div>`;
  }
  function simpleRows(key, title, rows, fields, refs={}) {
    return `<div class="section" data-rows="${key}"><div class="section-title"><h4>${title}</h4><button class="button secondary small" data-add-row>Add row</button></div>${rows.map((row,i) => `<div class="subrecord"><div class="subrecord-grid">${fields.map(field => refs[field] ? `<select data-row="${i}" data-row-field="${field}">${refOptions(refs[field], row[field])}</select>` : `<input data-row="${i}" data-row-field="${field}" value="${esc(row[field])}" placeholder="${field}">`).join("")}<button class="remove" data-remove-row="${i}" aria-label="Remove">×</button></div></div>`).join("")}</div>`;
  }

  function dialogueEditor(record, index) {
    record.lines ||= []; record.choices ||= []; record.effects ||= [];
    return editorHead("dialogues", record, index) + `<div class="field-grid">
      ${renderField(record,"id","Stable ID")}${renderField(record,"displayName","Writer-facing name")}${renderField(record,"trigger","Optional trigger event")}
    </div>
    <div class="section"><div class="section-title"><h4>Conversation lines</h4><button class="button secondary small" data-add-line>Add line</button></div>
      <p class="help">Use Shared text when both characters say the same thing. Pip or Bramble text overrides it.</p>
      ${record.lines.map((line,i) => `<div class="subrecord"><div class="subrecord-grid"><input data-line="${i}" data-line-field="speaker" value="${esc(line.speaker)}" placeholder="Speaker"><textarea data-line="${i}" data-line-field="text" placeholder="Shared text">${esc(line.text)}</textarea><div><textarea data-line="${i}" data-line-field="pipText" placeholder="Pip version">${esc(line.pipText)}</textarea><textarea data-line="${i}" data-line-field="brambleText" placeholder="Bramble version">${esc(line.brambleText)}</textarea></div><button class="remove" data-remove-line="${i}">×</button></div></div>`).join("")}
    </div>${simpleRows("choices","Player choices",record.choices,["label","next","effects"],{next:"dialogue"})}${simpleRows("effects","After-dialogue effects",record.effects,["type","target"],{})}`;
  }

  function questEditor(record, index) {
    record.objectives ||= []; record.rewards ||= []; record.completionEffects ||= [];
    return editorHead("quests", record, index) + `<div class="field-grid">
      ${renderField(record,"id","Stable ID")}${renderField(record,"title","Quest title")}
      ${renderField(record,"description","Quest description","textarea")}${renderField(record,"icon","Quest icon resource path")}
      ${renderField(record,"questGiver","Quest giver","character")}${renderField(record,"requiredItem","Required item","item")}
      ${renderField(record,"offerDialogue","Quest-offer dialogue","dialogue")}${renderField(record,"activeDialogue","Reminder dialogue","dialogue")}
      ${renderField(record,"completionDialogue","Completion dialogue","dialogue")}${renderField(record,"completionSequence","Completion sequence","sequence")}
    </div>
    ${simpleRows("objectives","Objectives",record.objectives,["type","target","count"],{})}
    ${simpleRows("rewards","Rewards",record.rewards,["type","target","amount"],{})}
    ${simpleRows("completionEffects","Completion effects",record.completionEffects,["type","target"],{})}`;
  }

  function wireEditor(type, index) {
    const editor = document.getElementById("recordEditor");
    if (!editor || !records(type).length) return;
    const record = getRecord(type, index);
    editor.querySelectorAll("[data-field]").forEach(input => input.addEventListener("input", () => {
      record[input.dataset.field] = input.value;
      if (input.dataset.field === "displayName" || input.dataset.field === "title" || input.dataset.field === "id") {
        const heading = editor.querySelector(".editor-head h3"); if (heading) heading.textContent = label(record);
      }
      save();
    }));
    editor.querySelector("[data-delete]")?.addEventListener("click", () => {
      deleteTarget = {type,index}; document.getElementById("confirmText").textContent = `${label(record)} will be removed from this episode.`; confirmDialog.showModal();
    });
    wireChips(editor, record, type, index);
    wireRows(editor, record, type, index);
    wireDialogue(editor, record, type, index);
  }
  function wireChips(editor, record, type, index) {
    editor.querySelectorAll("[data-chip-section]").forEach(section => {
      const key = section.dataset.chipSection;
      section.querySelector("[data-add-chip]")?.addEventListener("click", () => {
        const value = section.querySelector("[data-chip-select]").value;
        if (value && !record[key].includes(value)) record[key].push(value);
        save(); renderCollection(type);
      });
      section.querySelectorAll("[data-remove-chip]").forEach(button => button.addEventListener("click", () => { record[key].splice(Number(button.dataset.removeChip),1); save(); renderCollection(type); }));
    });
  }
  function wireRows(editor, record, type, index) {
    editor.querySelectorAll("[data-rows]").forEach(section => {
      const key = section.dataset.rows; record[key] ||= [];
      section.querySelector("[data-add-row]")?.addEventListener("click", () => { record[key].push({}); save(); renderCollection(type); });
      section.querySelectorAll("[data-row-field]").forEach(input => input.addEventListener("input", () => { record[key][Number(input.dataset.row)][input.dataset.rowField] = input.type === "number" ? Number(input.value) : input.value; save(); }));
      section.querySelectorAll("[data-remove-row]").forEach(button => button.addEventListener("click", () => { record[key].splice(Number(button.dataset.removeRow),1); save(); renderCollection(type); }));
    });
  }
  function wireDialogue(editor, record, type) {
    editor.querySelector("[data-add-line]")?.addEventListener("click", () => { record.lines.push({speaker:"",text:"",pipText:"",brambleText:""}); save(); renderCollection(type); });
    editor.querySelectorAll("[data-line-field]").forEach(input => input.addEventListener("input", () => { record.lines[Number(input.dataset.line)][input.dataset.lineField] = input.value; save(); }));
    editor.querySelectorAll("[data-remove-line]").forEach(button => button.addEventListener("click", () => { record.lines.splice(Number(button.dataset.removeLine),1); save(); renderCollection(type); }));
  }

  function validate() {
    const issues = [];
    const ids = {};
    Object.keys(TYPES).forEach(type => {
      records(type).forEach((record,index) => {
        if (!record.id) issues.push({level:"error", title:`${TYPES[type].singular} has no ID`, detail:`Record ${index + 1} needs a stable ID.`});
        else {
          const key = `${type}:${record.id}`;
          if (ids[key]) issues.push({level:"error", title:`Duplicate ${record.id}`, detail:`Two ${type} use the same ID.`});
          ids[key] = true;
          if (!/^[A-Z0-9_]+$/.test(record.id)) issues.push({level:"error", title:`Unsafe ID: ${record.id}`, detail:"Use uppercase letters, numbers and underscores. Unity rejects unsafe episode IDs."});
        }
      });
    });
    const check = (type,id,owner,field) => {
      if (id && !records(type).some(r => r.id === id)) issues.push({level:"error",title:`Missing ${type.slice(0,-1)}: ${id}`,detail:`${owner} refers to it in ${field}.`});
    };
    records("characters").forEach(r => {
      if (!r.sceneObject && !r.sceneBinding) issues.push({level:"error",title:`${r.id} has no Unity scene object`,detail:"Interactive characters must identify the exact GameObject to bind."});
      if (!r.interactionDialogue) issues.push({level:"error",title:`${r.id} has no default dialogue`,detail:"Choose a dialogue before exporting; otherwise Unity would use placeholder Inspector text."});
      check("dialogues",r.interactionDialogue,r.id,"default dialogue"); check("shops",r.shop,r.id,"shop");
      const placements = records("locations").filter(location => (location.characters||[]).includes(r.id)).length;
      if (!placements) issues.push({level:"warning",title:`${r.id} is not assigned to a location`,detail:"Add the character through a location's Characters here list."});
      if (placements > 1) issues.push({level:"warning",title:`${r.id} is assigned to ${placements} locations`,detail:"Confirm this is intentional."});
    });
    records("locations").forEach(r => {
      (r.characters||[]).forEach(id=>check("characters",id,r.id,"characters")); (r.items||[]).forEach(id=>check("items",id,r.id,"items"));
      (r.encounters||[]).forEach(id=>check("encounters",id,r.id,"encounters")); (r.activities||[]).forEach(id=>check("activities",id,r.id,"activities"));
      (r.exits||[]).forEach(e=>check("locations",e.to,r.id,"exit"));
    });
    records("quests").forEach(r => {
      check("characters",r.questGiver,r.id,"quest giver"); check("items",r.requiredItem,r.id,"required item");
      ["offerDialogue","activeDialogue","completionDialogue"].forEach(f=>check("dialogues",r[f],r.id,f));
      (r.objectives||[]).forEach(o => {
        if (o.type === "enterLocation") check("locations",o.target,r.id,"objective");
        if (["collectItem","turnInItem","useItem"].includes(o.type)) check("items",o.target,r.id,"objective");
      });
      (r.rewards||[]).forEach(reward => { if (reward.type === "item") check("items",reward.target,r.id,"reward"); });
    });
    records("dialogues").forEach(r => (r.choices||[]).forEach(c=>check("dialogues",c.next,r.id,"choice destination")));
    return issues;
  }

  function renderValidation() {
    const issues = validate();
    main.innerHTML = `<div class="page-head"><div><h2>Episode check</h2><p>References and authoring mistakes that can be checked before Unity.</p></div><button class="button secondary" id="runCheck">Run check again</button></div>
      <section class="card card-pad">${issues.length ? issues.map(i=>`<div class="issue ${i.level === "warning" ? "warning" : ""}"><strong>${esc(i.title)}</strong><span>${esc(i.detail)}</span></div>`).join("") : `<div class="success"><strong>Everything is connected.</strong><p>No missing IDs or broken content references were found.</p></div>`}</section>`;
    document.getElementById("runCheck").addEventListener("click", renderValidation);
  }

  function renderModel() {
    const rows = [
      ["location","A playable room or area","Characters, items, encounters, exits, triggers"],
      ["location_character","A character placed in a location","Character ID + location ID; represented by a location's Characters list"],
      ["trigger_event","Something that happens when a condition is met","Event + action + target; authored under Locations or Sequences"],
      ["dialogue","Lines and player choices","Speaker, shared/Pip/Bramble text, choices and effects"],
      ["quest","A tracked player objective","Quest giver, dialogues, icon, objectives, required items and rewards"],
      ["item","An inventory or world object","Name, description, icon and stable ID"],
      ["encounter","A combat or avoidance challenge","Location, scene binding, drops and behaviour"],
      ["activity","A reusable interaction","Fishing, puzzles, minigames and weighted outcomes"],
      ["sequence","A set piece or ending","Trigger, scene object and authored behaviour"]
    ];
    main.innerHTML = `<div class="page-head"><div><h2>Content model</h2><p>The vocabulary used to build this and future episodes.</p></div></div>
      <section class="card card-pad"><h3>Current building blocks</h3>${rows.map(r=>`<div class="model-row"><code>${r[0]}</code><span><strong>${r[1]}</strong><br><small>${r[2]}</small></span><span>Ready</span></div>`).join("")}</section>
      <section class="card card-pad" style="margin-top:18px"><h3>Adding a new content type</h3><p>Start only when an episode needs a genuinely new mechanic. Define its fields, references, Unity action and validation rule. Existing episodes then remain unchanged, while the editor gains one new guided section.</p></section>`;
  }

  function importFile(event) {
    const file = event.target.files[0]; if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      try { state = migrateEpisode(JSON.parse(reader.result)); save(); currentView = "overview"; document.querySelector('[data-view="overview"]').click(); }
      catch (_) { alert("That file is not valid episode JSON. Nothing was changed."); }
      event.target.value = "";
    };
    reader.readAsText(file);
  }
  function exportFile() {
    if (!canWriteEpisode("Save stopped")) return;
    const blob = new Blob([JSON.stringify(state,null,2)+"\n"], {type:"application/json"});
    const link = document.createElement("a"); link.href = URL.createObjectURL(blob); link.download = `${state.id || "Episode"}.json`; link.click();
    setTimeout(()=>URL.revokeObjectURL(link.href),1000);
  }

  function canWriteEpisode(prefix) {
    const issues = validate().filter(issue => issue.level === "error");
    if (!issues.length) return true;
    alert(`${prefix}: fix ${issues.length} episode error(s) first. Open Check episode for details.`);
    navigate("validation");
    return false;
  }

  async function saveToUnity() {
    if (!canWriteEpisode("Save stopped")) return;
    if (!("showSaveFilePicker" in window)) {
      alert("Direct saving requires Microsoft Edge or Google Chrome. Use Save a copy in this browser.");
      return;
    }

    const expectedName = `${state.id || "Episode"}.json`;
    try {
      let handle = await readStoredFileHandle();
      if (!handle || handle.name !== expectedName || !(await canUseFileHandle(handle))) {
        handle = await window.showSaveFilePicker({
          id: "crooked-map-unity-episode",
          suggestedName: expectedName,
          startIn: "documents",
          types: [{ description: "Crooked Map episode", accept: { "application/json": [".json"] } }]
        });
        await storeFileHandle(handle);
      }

      const writable = await handle.createWritable();
      await writable.write(JSON.stringify(state, null, 2) + "\n");
      await writable.close();
      saveState.textContent = `Saved directly to ${handle.name}`;
    } catch (error) {
      if (error && error.name === "AbortError") return;
      console.error("Episode direct save failed", error);
      alert("Unity save failed. Your browser draft is safe; try Save to Unity again or use Save a copy.");
    }
  }

  async function canUseFileHandle(handle) {
    const options = { mode: "readwrite" };
    if ((await handle.queryPermission(options)) === "granted") return true;
    return (await handle.requestPermission(options)) === "granted";
  }

  function openHandleDatabase() {
    return new Promise((resolve, reject) => {
      const request = indexedDB.open(FILE_HANDLE_DATABASE, 1);
      request.onupgradeneeded = () => request.result.createObjectStore(FILE_HANDLE_STORE);
      request.onsuccess = () => resolve(request.result);
      request.onerror = () => reject(request.error);
    });
  }

  async function readStoredFileHandle() {
    const database = await openHandleDatabase();
    return new Promise((resolve, reject) => {
      const request = database.transaction(FILE_HANDLE_STORE, "readonly").objectStore(FILE_HANDLE_STORE).get("unityEpisode");
      request.onsuccess = () => { database.close(); resolve(request.result || null); };
      request.onerror = () => { database.close(); reject(request.error); };
    });
  }

  async function storeFileHandle(handle) {
    const database = await openHandleDatabase();
    return new Promise((resolve, reject) => {
      const transaction = database.transaction(FILE_HANDLE_STORE, "readwrite");
      transaction.objectStore(FILE_HANDLE_STORE).put(handle, "unityEpisode");
      transaction.oncomplete = () => { database.close(); resolve(); };
      transaction.onerror = () => { database.close(); reject(transaction.error); };
    });
  }

  updateCounts(); render();
})();
