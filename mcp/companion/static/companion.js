// Heron Companion page - Phase 1: shows what Revit is doing. Changes nothing.
// Model text (names of models, views, categories) is DATA: it is only ever
// put on the page with textContent, never as HTML (Golden Rule 19).
"use strict";

const HEADER = { "X-Heron-Companion": "1" };

// SWITCHED OFF by the owner (Ajmal PS, 2026-10-04), KEPT for later (docs/40
// s21.6): the Companion shows the HVAC Load Calculation. What is selected in
// Revit, and the Changes tables with the colour books that paint them, are
// kept below and in index.html's templates - nothing here calls them while
// these are false.
const SHOW_SELECTION = false;
const SHOW_CHANGES = false;
let paired = false;
let failures = 0;

function $(id) { return document.getElementById(id); }

function set(id, text) {
  const shown = text == null || text === "" ? "—" : String(text);
  $(id).textContent = shown;
  $(id).title = shown === "—" ? "" : shown;     // the bar clips a long model name; the full one is here
}

function pill(text, kind) {
  const el = $("link");
  el.textContent = text;
  el.className = "pill " + kind;
}

function notice(text, bad) {
  const el = $("notice");
  if (!text) { el.hidden = true; return; }
  el.hidden = false;
  el.className = "notice" + (bad ? " bad" : "");
  el.textContent = text;
}

function ago(seconds) {
  if (seconds == null) return "—";
  if (seconds < 5) return "just now";
  if (seconds < 60) return seconds + " seconds ago";
  const m = Math.round(seconds / 60);
  return m + (m === 1 ? " minute ago" : " minutes ago");
}

function clearRevit() {
  ["f-version", "f-model", "f-view", "f-updated"].forEach(id => set(id, null));
  // No Revit: one plain line in the bar, not four dashes (docs/40 s21.21).
  $("revit").classList.add("off");
  if (!SHOW_SELECTION) return;
  set("s-count", null);
  $("s-categories").replaceChildren();
  $("s-note").textContent = "";
}

function show(state) {
  const r = state.revit;
  if (!r) {
    clearRevit();
    if (state.choice === "several") {
      notice(state.others + " Revits are connected and this chat has not chosen one yet. " +
             "Tell the chat which one to use, and this page will follow it.");
    } else if (state.choice === "bound-gone") {
      notice("The Revit this chat was using is no longer connected. " +
             "Press the Heron button in that Revit to connect it again.", true);
    } else {
      notice("Revit is not connected to Heron. Press the Heron button in Revit.");
    }
    pill("Waiting for Revit", "wait");
    return;
  }

  notice(state.choice === "only" && state.others === 0
    ? "" : (state.others > 0 ? "Other Revits are connected too; this page shows the one this chat uses." : ""));
  pill("Connected", "ok");
  $("revit").classList.remove("off");

  set("f-version", "Revit " + r.revitVersion);
  set("f-model", r.document ? r.document.title : "No model open");
  set("f-view", r.view ? r.view.name + "  (" + r.view.type + ")" : null);
  set("f-updated", ago(r.updatedSecondsAgo));
  if (SHOW_SELECTION) showSelection(r);
}

// What is selected in Revit - switched off (SHOW_SELECTION), kept for later.
function showSelection(r) {
  const sel = r.selection || { count: 0, categories: {} };
  set("s-count", sel.count);
  const list = $("s-categories");
  const rows = Object.entries(sel.categories || {}).sort((a, b) => b[1] - a[1]);
  const most = rows.length ? Math.max(1, rows[0][1]) : 1;
  list.replaceChildren(...rows.map(([name, n]) => {
    const li = document.createElement("li");
    const a = document.createElement("span");
    const b = document.createElement("span");
    a.textContent = name;
    b.textContent = n;
    // A bar showing each category's share of the largest - drawn only.
    const share = document.createElement("span");
    share.className = "share";
    const bar = document.createElement("i");
    bar.style.setProperty("--share", Math.round(100 * Number(n) / most) + "%");
    share.append(bar);
    li.append(a, b, share);
    return li;
  }));
  $("s-note").textContent = sel.count === 0 ? "Nothing is selected in Revit."
    : (sel.countCapped ? "Only the first 5,000 were sorted into categories." : "");
}

let lastSeq = 0;
// handed_back: the chat's words settled no one capability, so the candidates
// went back to the chat and nothing was sent to Revit - not a refusal (5b-274).
const WORDS = { ok: "OK", refused: "refused", failed: "failed", handed_back: "handed back" };

// The activity list sits in a small button in the corner, like a chat
// bubble, and opens into the full list when clicked (the owner's idea,
// 2026-09-29). Closed, it shows the newest action and how many arrived since
// it was last open. Open or closed is remembered in this browser only.
let fresh = false;          // false while the first batch is being drawn
let unseen = 0;

function dockOpen() { return !$("a-panel").hidden; }

function dockLatest(item, counts) {
  const last = $("a-last");
  const chip = document.createElement("span");
  chip.className = "chip " + item.outcome;
  chip.textContent = WORDS[item.outcome] || item.outcome;
  const tool = document.createElement("span");
  tool.className = "dock-tool";
  tool.textContent = item.tool;
  last.replaceChildren(chip, tool);
  if (counts && !dockOpen()) {
    unseen += 1;
    const badge = $("a-new");
    badge.hidden = false;
    badge.textContent = unseen + " new";
  }
}

function dockSet(open) {
  $("a-panel").hidden = !open;
  $("activity").classList.toggle("open", open);
  const toggle = $("a-toggle");
  toggle.setAttribute("aria-expanded", String(open));
  toggle.title = open ? "Make it small again" : "What the chat asked Heron to do - click to open";
  if (open) { unseen = 0; $("a-new").hidden = true; }
  try { localStorage.setItem("heron-companion-activity", open ? "open" : "small"); } catch (e) { /* not kept */ }
}

function dock() {
  let saved = null;
  try { saved = localStorage.getItem("heron-companion-activity"); } catch (e) { /* not kept */ }
  dockSet(saved === "open");
  $("a-toggle").addEventListener("click", () => dockSet(!dockOpen()));
  $("a-close").addEventListener("click", () => { dockSet(false); $("a-toggle").focus(); });
  document.addEventListener("keydown", e => {
    if (e.key === "Escape" && dockOpen()) { dockSet(false); $("a-toggle").focus(); }
  });
}

async function activity() {
  try {
    const res = await fetch("/api/activity?since=" + lastSeq, { headers: HEADER, credentials: "same-origin" });
    if (!res.ok) return;
    const body = await res.json();
    const list = $("a-list");
    for (const item of body.items) {
      // Two polls that overlap bring the same action twice; it is shown once.
      if (item.seq <= lastSeq) continue;
      lastSeq = item.seq;
      const li = document.createElement("li");
      const cells = [
        ["when", item.at],
        ["tool", item.tool],
        ["what", item.summary],
      ];
      for (const [cls, text] of cells) {
        const span = document.createElement("span");
        span.className = cls;
        span.textContent = text;
        li.append(span);
      }
      // How it ended, as a chip that says it in words, then how long it took.
      const end = document.createElement("span");
      end.className = "end " + item.outcome;
      const chip = document.createElement("span");
      chip.className = "chip " + item.outcome;
      chip.textContent = WORDS[item.outcome] || item.outcome;
      end.append(chip, item.seconds + " s");
      li.append(end);
      list.prepend(li);
      dockLatest(item, fresh);
    }
    fresh = true;
    $("a-empty").hidden = list.children.length > 0;
  } catch (e) { /* the state poll reports a closed page */ }
}

// ---------------------------------------------------------------- Phase 3
// The after-change tables (docs/40 section 21.1). A value is edited in place;
// a colour - three whole numbers 0-255, the form every Heron colour takes -
// also gets a colour picker; an override string such as
// "projection-line-colour=255,0,0; surface-foreground-colour=255,0,0" is split
// into one row per setting and put back together on Apply. Model text only
// ever reaches the page as text.

const RGB = /^ *([0-9]{1,3}) *, *([0-9]{1,3}) *, *([0-9]{1,3}) *$/;
const shown = new Map();   // card id -> { el, key }

function isRgb(v) {
  const m = RGB.exec(v);
  return !!m && [m[1], m[2], m[3]].every(n => Number(n) <= 255);
}

function toHex(v) {
  const m = RGB.exec(v);
  return "#" + [m[1], m[2], m[3]].map(n => Number(n).toString(16).padStart(2, "0")).join("");
}

function fromHex(h) {
  return [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)).join(",");
}

function isOverrides(v) {
  return v.includes("=") && v.split(";").every(p => p.trim() === "" || p.includes("="));
}

// Drag one colour onto another to copy it (the owner's idea, 2026-09-29).
// A press that moves more than a few pixels is a drag; one that does not is
// a click and opens the picker as before. Dropping only fills in the other
// row's box - nothing is sent until Apply again is pressed.
function colourUnder(x, y, from) {
  const el = document.elementFromPoint(x, y);
  const pair = el && el.closest(".change .pair");
  const pick = pair && pair.querySelector("input[type=color]");
  return pick && pick !== from ? pick : null;
}

function dragColour(pick) {
  let start = null, ghost = null, over = null, dragged = false;
  const mark = target => {
    if (over) over.closest(".pair").classList.remove("drop-here");
    over = target;
    if (over) over.closest(".pair").classList.add("drop-here");
  };
  const end = () => {
    if (ghost) ghost.remove();
    mark(null);
    document.body.classList.remove("dragging-colour");
    start = ghost = null;
  };
  pick.addEventListener("pointerdown", e => {
    if (e.button !== 0) return;
    start = { x: e.clientX, y: e.clientY };
    dragged = false;
    try { pick.setPointerCapture(e.pointerId); } catch (err) { /* the drag still works without it */ }
  });
  pick.addEventListener("pointermove", e => {
    if (!start) return;
    if (!ghost) {
      if (Math.abs(e.clientX - start.x) + Math.abs(e.clientY - start.y) < 6) return;
      dragged = true;
      ghost = document.createElement("div");
      ghost.className = "colour-ghost";
      ghost.style.setProperty("background-color", pick.value);
      document.body.append(ghost);
      document.body.classList.add("dragging-colour");
    }
    ghost.style.setProperty("left", e.clientX + "px");
    ghost.style.setProperty("top", e.clientY + "px");
    mark(colourUnder(e.clientX, e.clientY, pick));
  });
  pick.addEventListener("pointerup", e => {
    if (!start) return;
    const target = ghost ? colourUnder(e.clientX, e.clientY, pick) : null;
    end();
    if (target) {
      target.value = pick.value;
      target.dispatchEvent(new Event("input"));
      const pair = target.closest(".pair");
      pair.classList.add("dropped");
      setTimeout(() => pair.classList.remove("dropped"), 900);
    }
  });
  pick.addEventListener("pointercancel", end);
  // A drag is not a click: keep the picker closed after one.
  pick.addEventListener("click", e => { if (dragged) { e.preventDefault(); dragged = false; } });
}

// The colour books and the paint button (the owner's idea, 2026-09-29). Five
// fixed books of seven colours, a column of colours picked from the screen or
// mixed by hand, and a round paint button in the top-right corner that holds
// the colour chosen. Dragging the button onto a colour in a change paints it;
// let go, the button springs back to its corner. Like any drop, it only fills
// in the box - nothing is sent until Apply again.
const BOOKS = [
  ["Basic",  ["255,0,0", "255,128,0", "255,255,0", "0,128,0", "0,0,255", "128,0,128", "0,0,0"]],
  ["Neon",   ["255,20,147", "255,95,31", "224,255,0", "57,255,20", "0,255,255", "31,81,255", "188,19,254"]],
  ["Pastel", ["255,179,186", "255,223,186", "255,255,186", "186,255,201", "186,225,255", "204,186,255", "255,186,243"]],
  ["Light",  ["255,204,204", "255,229,204", "255,255,204", "204,255,204", "204,229,255", "229,204,255", "224,224,224"]],
  ["Dark",   ["139,0,0", "139,69,0", "128,128,0", "0,100,0", "0,0,139", "75,0,130", "64,64,64"]],
];
const PICKED_MAX = 7;
let paintRgb = "30,79,184";
let picked = [];

function paintSave() {
  try { localStorage.setItem("heron-companion-paint", JSON.stringify({ now: paintRgb, picked })); } catch (e) { /* not kept */ }
}

function paintUse(rgb) {
  paintRgb = rgb;
  const root = document.documentElement;
  root.style.setProperty("--paint", "rgb(" + rgb + ")");
  const [r, g, b] = rgb.split(",").map(Number);
  $("p-toggle").classList.toggle("light-paint", 0.299 * r + 0.587 * g + 0.114 * b > 170);
  $("p-rgb").textContent = rgb;
  document.querySelectorAll(".paint-chip").forEach(c => c.classList.toggle("on", c.dataset.rgb === rgb));
  paintSave();
}

function paintChip(rgb, name) {
  const chip = document.createElement("button");
  chip.type = "button";
  chip.className = "paint-chip";
  chip.dataset.rgb = rgb;
  chip.style.setProperty("background-color", "rgb(" + rgb + ")");
  chip.title = name + " " + rgb;
  chip.setAttribute("aria-label", name + " " + rgb);
  chip.addEventListener("click", () => paintUse(rgb));
  return chip;
}

function paintBook(name, colours, slots) {
  const book = document.createElement("div");
  book.className = "paint-book";
  const head = document.createElement("h3");
  head.textContent = name;
  const list = document.createElement("ol");
  for (let i = 0; i < slots; i++) {
    const li = document.createElement("li");
    if (colours[i]) li.append(paintChip(colours[i], name));
    else { const gap = document.createElement("div"); gap.className = "paint-empty"; li.append(gap); }
    list.append(li);
  }
  book.append(head, list);
  return book;
}

function paintBooks() {
  const box = $("p-books");
  box.replaceChildren(...BOOKS.map(([name, colours]) => paintBook(name, colours, 7)),
                      paintBook("Picked", picked, PICKED_MAX));
  paintUse(paintRgb);
}

function paintPicked(rgb) {
  picked = [rgb].concat(picked.filter(c => c !== rgb)).slice(0, PICKED_MAX);
  paintBooks();
  paintUse(rgb);
}

function paintOpen() { return !$("p-panel").hidden; }

function paintSet(open) {
  $("p-panel").hidden = !open;
  $("p-toggle").setAttribute("aria-expanded", String(open));
}

// The button follows the pointer while dragged; elementsFromPoint looks
// underneath it, since the button itself is what the pointer is over.
function paintTarget(x, y) {
  const under = document.elementsFromPoint(x, y).find(el => !$("paint").contains(el));
  const pair = under && under.closest(".change .pair");
  return pair && pair.querySelector("input[type=color]");
}

function paintDrag() {
  const button = $("p-toggle");
  let start = null, over = null, dragged = false;
  const mark = target => {
    if (over) over.closest(".pair").classList.remove("drop-here");
    over = target;
    if (over) over.closest(".pair").classList.add("drop-here");
  };
  const home = () => {
    mark(null);
    button.classList.remove("dragging");
    button.style.removeProperty("transform");
    document.body.classList.remove("dragging-colour");
    start = null;
  };
  button.addEventListener("pointerdown", e => {
    if (e.button !== 0) return;
    start = { x: e.clientX, y: e.clientY };
    dragged = false;
    try { button.setPointerCapture(e.pointerId); } catch (err) { /* the drag still works without it */ }
  });
  button.addEventListener("pointermove", e => {
    if (!start) return;
    const dx = e.clientX - start.x, dy = e.clientY - start.y;
    if (!dragged) {
      if (Math.abs(dx) + Math.abs(dy) < 6) return;
      dragged = true;
      button.classList.add("dragging");
      document.body.classList.add("dragging-colour");
    }
    button.style.setProperty("transform", "translate(" + dx + "px," + dy + "px)");
    mark(paintTarget(e.clientX, e.clientY));
  });
  button.addEventListener("pointerup", e => {
    if (!start) return;
    const target = dragged ? paintTarget(e.clientX, e.clientY) : null;
    home();
    if (target) {
      target.value = toHex(paintRgb);
      target.dispatchEvent(new Event("input"));
      const pair = target.closest(".pair");
      pair.classList.add("dropped");
      setTimeout(() => pair.classList.remove("dropped"), 900);
    }
  });
  button.addEventListener("pointercancel", home);
  button.addEventListener("click", e => {
    if (dragged) { e.preventDefault(); dragged = false; return; }
    paintSet(!paintOpen());
  });
}

function paint() {
  try {
    const saved = JSON.parse(localStorage.getItem("heron-companion-paint") || "null");
    if (saved && isRgb(saved.now)) paintRgb = saved.now;
    if (saved && Array.isArray(saved.picked)) picked = saved.picked.filter(isRgb).slice(0, PICKED_MAX);
  } catch (e) { /* start from the defaults */ }
  paintBooks();
  paintDrag();
  $("p-close").addEventListener("click", () => { paintSet(false); $("p-toggle").focus(); });
  document.addEventListener("keydown", e => {
    if (e.key === "Escape" && paintOpen()) { paintSet(false); $("p-toggle").focus(); }
  });
  $("p-own").addEventListener("change", e => paintPicked(fromHex(e.target.value)));
  // Picking from the screen is Chrome and Edge's EyeDropper; where the
  // browser has none, the button stays hidden and Mix your own still works.
  if ("EyeDropper" in window) {
    const eye = $("p-eye");
    eye.hidden = false;
    eye.addEventListener("click", async () => {
      try {
        const got = await new window.EyeDropper().open();
        paintPicked(fromHex(got.sRGBHex));
      } catch (e) { /* the modeller pressed Esc */ }
    });
  }
}

// A true / false value is a tick box (the owner's idea, 2026-09-29), with
// the word beside it. It sends back the same word in the same case it came
// with - "true" stays lower case, "True" stays capitalised.
const BOOL = /^(true|false)$/i;

function tickEditor(value) {
  const box = document.createElement("label");
  box.className = "pair tick";
  const tick = document.createElement("input");
  tick.type = "checkbox";
  tick.checked = value.toLowerCase() === "true";
  const word = document.createElement("span");
  const capital = value[0] === value[0].toUpperCase();
  const read = () => {
    const w = tick.checked ? "true" : "false";
    return capital ? w[0].toUpperCase() + w.slice(1) : w;
  };
  word.textContent = read();
  tick.addEventListener("change", () => { word.textContent = read(); });
  box.append(tick, word);
  return { box, read };
}

function valueEditor(value) {
  if (BOOL.test(value.trim())) return tickEditor(value.trim());
  const box = document.createElement("div");
  box.className = "pair";
  const text = document.createElement("input");
  text.type = "text";
  text.value = value;
  if (isRgb(value)) {
    const pick = document.createElement("input");
    pick.type = "color";
    pick.value = toHex(value);
    pick.addEventListener("input", () => { text.value = fromHex(pick.value); });
    text.addEventListener("input", () => { if (isRgb(text.value)) pick.value = toHex(text.value); });
    pick.title = "Click to pick a colour, or drag it onto another colour to copy it there";
    dragColour(pick);
    box.append(pick);
  }
  box.append(text);
  return { box, read: () => text.value.trim() };
}

function rowsFor(row, table) {
  // One table row per setting inside an override string; one row otherwise.
  if (isOverrides(row.value)) {
    const parts = row.value.split(";").map(p => p.trim()).filter(p => p);
    const readers = parts.map(part => {
      const at = part.indexOf("=");
      const key = part.slice(0, at).trim();
      const tr = document.createElement("tr");
      const name = document.createElement("td");
      name.className = "name";
      name.textContent = row.name + " › " + key;
      const cell = document.createElement("td");
      const editor = valueEditor(part.slice(at + 1).trim());
      cell.append(editor.box);
      tr.append(name, cell);
      table.append(tr);
      return () => key + "=" + editor.read();
    });
    return () => readers.map(r => r()).join("; ");
  }
  const tr = document.createElement("tr");
  const name = document.createElement("td");
  name.className = "name";
  name.textContent = row.name;
  const cell = document.createElement("td");
  const editor = valueEditor(row.value);
  cell.append(editor.box);
  tr.append(name, cell);
  table.append(tr);
  return editor.read;
}

// CTRL+Z TAKES BACK WHATEVER IS LAST, and the page is told only "applied" -
// not that the change made an entry, nor that it is still the last one.
const TAKE_IT_BACK = "To take it back, look at the top of Revit's undo list first: " +
  "Ctrl+Z undoes what is there.";

function showResult(el, last) {
  el.className = "result " + last.outcome;
  const first = String(last.reply).split("\n").slice(0, 4).join("\n");
  el.textContent = last.at + " · " + (last.outcome === "ok" ? "Applied. " : "") + first +
    (last.outcome === "ok" ? "\n" + TAKE_IT_BACK : "");
}

function buildCard(card) {
  const box = document.createElement("div");
  box.className = "change";
  const head = document.createElement("header");
  const cap = document.createElement("span");
  cap.className = "cap";
  cap.textContent = card.capability;
  const where = document.createElement("span");
  where.className = "where";
  where.textContent = (card.document || "") + " · " + card.at;
  head.append(cap, where);

  const table = document.createElement("table");
  const readers = card.rows.map(row => ({ name: row.name, read: rowsFor(row, table) }));

  const foot = document.createElement("footer");
  const button = document.createElement("button");
  button.className = "btn";
  button.textContent = "Apply again";
  const result = document.createElement("span");
  result.className = "result";
  if (card.last) showResult(result, card.last);
  button.addEventListener("click", async () => {
    button.disabled = true;
    result.className = "result";
    result.textContent = "Sending to Revit - it waits if the chat is using Revit right now…";
    try {
      const res = await fetch("/api/change/apply", {
        method: "POST",
        headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
        credentials: "same-origin",
        body: JSON.stringify({ id: card.id, values: readers.map(r => ({ name: r.name, value: r.read() })) }),
      });
      const body = await res.json();
      if (body.ok) showResult(result, { at: "now", outcome: body.outcome, reply: body.reply });
      else { result.className = "result failed"; result.textContent = body.error || "Not applied."; }
    } catch (e) {
      result.className = "result failed";
      result.textContent = "The page lost the answer, so it cannot say whether Revit made the " +
        "change. Look at the model, and at Revit's undo list, before pressing Apply again.";
    }
    button.disabled = false;
  });
  foot.append(button, result);
  box.append(head, table, foot);
  // Unsent edits: any box that no longer holds what the card was built with.
  const built = readers.map(r => r.read());
  box.values = () => readers.map(r => r.read());
  box.edited = () => box.values().some((v, i) => v !== built[i]);
  return box;
}

// What a card holds on the server; when it changes - an Apply from another
// tab, or a newer change by the chat - the card on screen is redrawn.
function cardKey(card) {
  return card.id + "|" + JSON.stringify(card.rows) + "|" +
    (card.last ? card.last.at + "/" + card.last.outcome : "");
}

function changedElsewhere(el) {
  if (el.querySelector(".elsewhere")) return;
  const note = document.createElement("p");
  note.className = "elsewhere";
  note.textContent = "Changed elsewhere - press Apply again only after checking.";
  el.querySelector("header").after(note);
}

function replacedHere(el, gone) {
  const note = document.createElement("p");
  note.className = "elsewhere";
  note.textContent = "The chat has made a newer change to this - it is the card above. " +
    "Your unsent values stay here to copy across; this one can no longer be applied.";
  el.querySelector("header").after(note);
  el.querySelectorAll("button.btn").forEach(b => { b.disabled = true; });
  const dismiss = document.createElement("button");
  dismiss.className = "btn";
  dismiss.textContent = "Dismiss";
  dismiss.addEventListener("click", () => { el.remove(); gone(); });
  note.after(dismiss);
}

async function changes() {
  try {
    const res = await fetch("/api/changes", { headers: HEADER, credentials: "same-origin" });
    if (!res.ok) return;
    const body = await res.json();
    const list = $("c-list");
    const ids = new Set(body.cards.map(c => c.id));
    for (const [id, item] of shown) {
      if (ids.has(id) || item.replaced) continue;
      // A card the chat replaced while the modeller had unsent values in it
      // stays, saying so, so nothing typed is lost (Codex review of PR 362).
      if (item.el.edited()) { replacedHere(item.el, () => shown.delete(id)); item.replaced = true; continue; }
      item.el.remove(); shown.delete(id);
    }
    body.cards.slice().reverse().forEach(card => {
      const key = cardKey(card);
      const item = shown.get(card.id);
      if (!item) {
        const el = buildCard(card);
        list.prepend(el);
        shown.set(card.id, { el, key });
      } else if (item.key !== key) {
        // Never throw away what the modeller is typing: a card with unsent
        // edits keeps them and says it changed elsewhere; one being typed in
        // waits for the next poll.
        const same = item.el.values().every((v, i) => card.rows[i] && v === card.rows[i].value);
        if (item.el.edited() && !same) { changedElsewhere(item.el); return; }
        if (item.el.contains(document.activeElement)) return;
        const el = buildCard(card);
        item.el.replaceWith(el);
        shown.set(card.id, { el, key });
      }
    });
    $("c-empty").hidden = shown.size > 0;
  } catch (e) { /* the state poll reports a closed page */ }
}

// ---------------------------------------------------------------- Phase 3
// The element table (docs/40 section 8): one row per element, one column per
// parameter the chat asked for. An editable cell is a text box; a cell Heron
// marked not editable is plain text with the reason on hover. Only changed
// cells are sent, and the old value is taken from Heron's own copy, never
// from this page - so nothing here can claim a value Revit did not show.

let tableShown = null;     // "<id>/<last.at>" of what is on screen
// Edits the modeller typed that Revit has NOT taken - kept when a stale row
// refuses the whole Apply, so the table redraws with them still in it and
// the stale cells marked (Codex review of PR 362). {id, map}, or null.
let keptEdits = null;

function tableCell(row, name, cell, edits, count) {
  const td = document.createElement("td");
  if (!cell) return td;
  // A one-line box joins the lines of a value that has several, and an edit would
  // write them back joined - so such a cell is read only here.
  const lines = /[\r\n]/.test(cell.value == null ? "" : String(cell.value));
  if (!cell.editable || lines) {
    td.className = "fixed";
    td.textContent = cell.value == null ? "" : cell.value;
    td.title = cell.why || (lines ? "This value has more than one line - change it in Revit, or ask in the chat" : "");
    return td;
  }
  const input = document.createElement("input");
  input.type = "text";
  input.value = cell.value == null ? "" : cell.value;
  const key = row.id + "/" + name;
  if (edits.has(key)) { input.value = edits.get(key).value; td.classList.add("edited"); }
  input.addEventListener("input", () => {
    if (input.value === (cell.value == null ? "" : cell.value)) edits.delete(key);
    else edits.set(key, { id: row.id, name: name, value: input.value });
    td.classList.toggle("edited", edits.has(key));
    count();
  });
  td.append(input);
  if (!NO_COPY.test(name) && !cell.noCopy) {
    td.classList.add("copyable");
    input.title = "Drag this cell onto another cell in the column to copy its value there";
    input.addEventListener("dragstart", e => e.preventDefault());   // not the browser's text drag
    const handle = document.createElement("span");
    handle.className = "fill";
    handle.title = "Drag up or down to fill the cells you pass over with this value (like Excel)";
    td.append(handle);
  }
  return td;
}

// Drag a cell onto another cell in its column to copy its value there, the
// way a colour swatch is dragged (the owner's idea, 2026-09-29). A press
// that stays inside its own cell is ordinary typing and selecting; leaving
// the cell with the button held starts the drag. The cell dropped on becomes
// an edit like typing makes it - nothing is sent until Apply. Read-only
// cells take nothing. Mark and Type Mark are never copied (docs/40 section
// 21.1): a Mark copied onto another would stop being unique.
const NO_COPY = /^ *(type +)?mark *$/i;

function dragCells(tbody) {
  let from = null, start = null, ghost = null, over = null;
  const target = (x, y) => {
    const el = document.elementFromPoint(x, y);
    const td = el && el.closest("td");
    return td && td !== from && td.parentElement.parentElement === tbody &&
      td.cellIndex === from.cellIndex && td.classList.contains("copyable") ? td : null;
  };
  const mark = td => {
    if (over) over.classList.remove("drop-here");
    over = td;
    if (over) over.classList.add("drop-here");
  };
  const move = e => {
    if (!ghost) {
      const el = document.elementFromPoint(e.clientX, e.clientY);
      if ((el && el.closest("td")) === from ||
          Math.abs(e.clientX - start.x) + Math.abs(e.clientY - start.y) < 6) return;
      const input = from.querySelector("input");
      input.setSelectionRange(input.selectionStart, input.selectionStart);
      ghost = document.createElement("div");
      ghost.className = "cell-ghost";
      ghost.textContent = input.value === "" ? "(empty)" : input.value;
      document.body.append(ghost);
      document.body.classList.add("dragging-cell");
    }
    e.preventDefault();
    ghost.style.setProperty("left", e.clientX + "px");
    ghost.style.setProperty("top", e.clientY + "px");
    mark(target(e.clientX, e.clientY));
  };
  const up = e => {
    const td = ghost ? target(e.clientX, e.clientY) : null;
    if (td) {
      const input = td.querySelector("input");
      input.value = from.querySelector("input").value;
      input.dispatchEvent(new Event("input"));
      td.classList.add("dropped");
      setTimeout(() => td.classList.remove("dropped"), 900);
    }
    if (ghost) ghost.remove();
    mark(null);
    document.body.classList.remove("dragging-cell");
    from = start = ghost = null;
    document.removeEventListener("pointermove", move);
    document.removeEventListener("pointerup", up);
    document.removeEventListener("pointercancel", up);
  };
  tbody.addEventListener("pointerdown", e => {
    const td = e.button === 0 && e.target.closest && e.target.closest("td.copyable");
    if (!td || from || e.target.closest(".fill")) return;
    from = td;
    start = { x: e.clientX, y: e.clientY };
    document.addEventListener("pointermove", move);
    document.addEventListener("pointerup", up);
    document.addEventListener("pointercancel", up);
  });
}

// Fill like Excel: the square that shows only at a cell's bottom-right
// corner. Dragged up or down its column, every cell passed over takes the
// value - as edits, sent only by Apply. Read-only cells are passed over and
// left alone; Mark and Type Mark have no square (NO_COPY above).
function fillDown(tbody) {
  let from = null, range = [];
  const paint = td => {
    range.forEach(c => c.classList.remove("fill-range"));
    range = [];
    if (!td || td.parentElement.parentElement !== tbody || td.cellIndex !== from.cellIndex) return;
    const a = from.parentElement.sectionRowIndex, b = td.parentElement.sectionRowIndex;
    for (let i = Math.min(a, b); i <= Math.max(a, b); i++) {
      // A row the search hides is never filled: what is changed is what is seen.
      if (tbody.rows[i].hidden) continue;
      const c = tbody.rows[i].cells[from.cellIndex];
      c.classList.add("fill-range");
      range.push(c);
    }
  };
  const move = e => {
    e.preventDefault();
    const el = document.elementFromPoint(e.clientX, e.clientY);
    paint(el && el.closest("td"));
  };
  const up = () => {
    const value = from.querySelector("input").value;
    range.forEach(c => {
      const input = c !== from && c.classList.contains("copyable") && c.querySelector("input");
      if (!input || input.value === value) return;
      input.value = value;
      input.dispatchEvent(new Event("input"));
    });
    range.forEach(c => c.classList.remove("fill-range"));
    range = [];
    from = null;
    document.body.classList.remove("filling");
    document.removeEventListener("pointermove", move);
    document.removeEventListener("pointerup", up);
    document.removeEventListener("pointercancel", up);
  };
  tbody.addEventListener("pointerdown", e => {
    const handle = e.button === 0 && e.target.closest && e.target.closest(".fill");
    if (!handle || from) return;
    e.preventDefault();
    from = handle.closest("td");
    document.body.classList.add("filling");
    paint(from);
    document.addEventListener("pointermove", move);
    document.addEventListener("pointerup", up);
    document.addEventListener("pointercancel", up);
  });
}

function renderTable(t) {
  const box = $("t-box");
  box.replaceChildren();
  $("t-empty").hidden = !!t;
  if (!t) return;

  const head = document.createElement("p");
  head.className = "where";
  [t.rows.length + " element(s) in " + (t.document || ""), "opened " + t.at]
    .concat(t.truncated ? [t.truncated + " more were left out"] : [])
    .forEach(text => {
      const span = document.createElement("span");
      span.textContent = text;
      head.append(span);
    });
  box.append(head);
  // THE ACTION BAR (docs/40 s21.21): find a row, see how many cells you changed,
  // Apply or Discard - pinned under the top bar, so Apply is never a long scroll away.
  const bar = document.createElement("div");
  bar.className = "t-bar";
  const find = document.createElement("input");
  find.type = "search";
  find.className = "t-find";
  find.placeholder = "Find rows - an element id or any value";
  find.setAttribute("aria-label", "Find rows in the table");
  const shownCount = document.createElement("span");
  shownCount.className = "t-count";
  const discard = document.createElement("button");
  discard.type = "button";
  discard.className = "btn-lite";
  discard.textContent = "Discard edits";
  discard.title = "Put every cell back to what Revit holds - nothing is sent to Revit";

  const stale = new Map((t.last && t.last.stale || []).map(s => [s.id + "/" + s.name, s.why]));
  const edits = keptEdits && keptEdits.id === t.id ? new Map(keptEdits.map) : new Map();
  keptEdits = null;
  const button = document.createElement("button");
  button.className = "btn";
  const count = () => {
    button.textContent = edits.size ? "Apply " + edits.size + " change(s)" : "Apply";
    button.disabled = edits.size === 0;
    discard.disabled = edits.size === 0;
    bar.classList.toggle("t-bar-dirty", edits.size > 0);
  };

  const wrap = document.createElement("div");
  wrap.className = "grid";
  // How a column is drawn: right-aligned when every value in it is a number,
  // marked as editable when any of its cells is. Presentation only.
  const NUM = /^ *-?[0-9]+(?:[.,][0-9]+)? *$/;
  const cellsOf = name => t.rows.map(r => (r.cells || {})[name]).filter(c => c);
  const numeric = {}, editable = {};
  for (const name of t.columns) {
    const cells = cellsOf(name);
    const values = cells.map(c => c.value).filter(v => v != null && v !== "");
    numeric[name] = values.length > 0 && values.every(v => NUM.test(String(v)));
    editable[name] = cells.some(c => c.editable);
  }

  // A fixed column no row fills (no category, family or type read) is left out:
  // an empty column is only something to scroll past. The element id always shows.
  const FIXED = [["Element", "id"], ["Category", "category"], ["Family", "family"], ["Type", "type"]]
    .filter(([, key], i) => i === 0 || t.rows.some(r => r[key] != null && r[key] !== ""));
  const table = document.createElement("table");
  const thead = document.createElement("thead");
  const hr = document.createElement("tr");
  FIXED.map(f => f[0]).concat(t.columns).forEach((c, i) => {
    const th = document.createElement("th");
    th.scope = "col";
    th.textContent = c;
    if (i === 0) th.className = "num";
    if (i >= FIXED.length) {
      const name = t.columns[i - FIXED.length];
      if (numeric[name]) th.classList.add("num");
      if (editable[name]) { th.classList.add("edit"); th.title = "You can edit this column"; }
    }
    hr.append(th);
  });
  thead.append(hr);
  const tbody = document.createElement("tbody");
  for (const row of t.rows) {
    const tr = document.createElement("tr");
    FIXED.map(f => row[f[1]]).forEach((v, i) => {
      const td = document.createElement("td");
      td.className = i === 0 ? "fixed id num" : "fixed";
      td.textContent = v == null ? "" : v;
      tr.append(td);
    });
    for (const name of t.columns) {
      const td = tableCell(row, name, (row.cells || {})[name], edits, count);
      if (numeric[name]) td.classList.add("num");
      const why = stale.get(row.id + "/" + name);
      if (why) { td.classList.add("stale"); td.title = why; }
      tr.append(td);
    }
    tbody.append(tr);
  }
  dragCells(tbody);
  fillDown(tbody);
  table.append(thead, tbody);
  wrap.append(table);
  // FIND: hides the rows whose id and values do not hold the words. Nothing is
  // read or changed; an edit in a hidden row is kept and still applied.
  const rowsOf = Array.from(tbody.rows);
  const filter = () => {
    const words = find.value.trim().toLowerCase();
    let shown = 0;
    rowsOf.forEach(tr => {
      const text = (tr.textContent + " " + Array.from(tr.querySelectorAll("input")).map(i => i.value).join(" ")).toLowerCase();
      tr.hidden = !!words && !text.includes(words);
      if (!tr.hidden) shown++;
    });
    shownCount.textContent = words ? shown + " of " + rowsOf.length + " row(s)" : rowsOf.length + " row(s)";
  };
  find.addEventListener("input", filter);
  filter();
  discard.addEventListener("click", () => {
    if (!edits.size || !confirm("Put back the " + edits.size + " cell(s) you changed? Nothing is sent to Revit.")) return;
    keptEdits = null;
    tableShown = null;
    renderTable(t);
  });
  box.append(bar, wrap);

  const legend = document.createElement("p");
  legend.className = "legend";
  [["l-edit", "You can edit"], ["l-fixed", "Read-only - point at it for why"],
   ["l-edited", "Edited, not applied yet"],
   ["l-copy", "Drag a cell onto another in its column to copy it"],
   ["l-fill", "Or drag the square at a cell's bottom-right corner to fill up or down (not Mark or Type Mark)"]].concat(stale.size ? [["l-stale", "Changed in Revit since it was read"]] : [])
    .forEach(([cls, text]) => {
      const span = document.createElement("span");
      span.className = cls;
      span.textContent = text;
      legend.append(span);
    });
  box.append(legend);

  const foot = document.createElement("footer");
  foot.className = "actions";
  const result = document.createElement("span");
  result.className = "result";
  if (t.last) {
    result.className = "result " + t.last.outcome;
    result.textContent = t.last.at + " · " + (t.last.outcome === "ok"
      ? "Applied - the values shown are what Revit now holds. " + TAKE_IT_BACK
      : String(t.last.reply).split("\n").slice(0, 4).join("\n"));
  }
  count();
  button.addEventListener("click", async () => {
    button.disabled = true;
    result.className = "result";
    result.textContent = "Sending to Revit - it waits if the chat is using Revit right now…";
    try {
      const res = await fetch("/api/table/apply", {
        method: "POST",
        headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
        credentials: "same-origin",
        body: JSON.stringify({ id: t.id, changes: Array.from(edits.values()) }),
      });
      const body = await res.json();
      if (!body.ok) { result.className = "result failed"; result.textContent = body.error || "Not applied."; count(); return; }
      // Not applied (a row changed in Revit): redraw with the edits kept.
      if (!body.applied) keptEdits = { id: t.id, map: new Map(edits) };
      tableShown = null;   // re-read: Heron's copy now holds what Revit holds
      await table_();
    } catch (e) {
      result.className = "result failed";
      result.textContent = "The page lost the answer, so it cannot say whether Revit made the " +
        "change. Look at the model, and at Revit's undo list, before pressing Apply again.";
      count();
    }
  });
  // The bar: find on the left, the changes and the two buttons on the right; the
  // answer from Revit under the table, where it was.
  const right = document.createElement("div");
  right.className = "t-bar-right";
  right.append(discard, button);
  bar.append(find, shownCount, right);
  count();
  foot.append(result);
  box.append(foot);
}

async function table_() {
  try {
    const res = await fetch("/api/table", { headers: HEADER, credentials: "same-origin" });
    if (!res.ok) return;
    const t = (await res.json()).table;
    const key = t ? t.id + "/" + (t.last ? t.last.at + t.last.outcome : "") : "none";
    if (key === tableShown) return;
    tableShown = key;
    renderTable(t);
  } catch (e) { /* the state poll reports a closed page */ }
}

// ---------------------------------------------------------------- loads
// The HVAC Load Calculation panel (docs/44 section 7). Every number on it was
// worked out by Heron's brain; the page only shows them, collects typed
// inputs, and posts them back. Model text goes on the page with textContent
// only. The look (2026-10-04): the four steps first, the building's figures,
// the checks and the 3D take-off, then the inputs above the results.

let loadsShown = null;
let loadsBusy = false;

// A Space's own values: its type's eight, and the set points one Space may
// have of its own (docs/44 s5.3). [name, what it is, its unit]
const SET_POINT_FIELDS = [
  ["room_dry_bulb_c", "Room, cooling", "°C"], ["room_rh_pct", "Room humidity", "% RH"],
  ["heating_room_dry_bulb_c", "Room, heating", "°C"], ["supply_dry_bulb_c", "Supply air", "°C"],
];
const PROFILE_FIELDS = [
  ["people_per_m2", "People", "per m²"], ["sensible_w_each", "Sensible heat", "W per person"],
  ["latent_w_each", "Latent heat", "W per person"], ["lighting_w_per_m2", "Lighting", "W/m²"],
  ["equipment_w_per_m2", "Equipment", "W/m²"], ["infiltration_ach", "Infiltration", "air changes/h"],
  ["outdoor_air_ls_per_person", "Outdoor air", "L/s per person"],
  ["outdoor_air_ls_per_m2", "Outdoor air", "L/s per m²"],
];
const SPACE_FIELDS = PROFILE_FIELDS.concat(SET_POINT_FIELDS);

// WHAT IS TYPED AND NOT SENT YET OUTLIVES A REDRAW. A panel is drawn again after
// Report, Confirm, Finalize or Apply, and after a Recalculate that was refused; the
// values waiting in it are kept as long as it is the same run on the page. A new run
// or a new read starts from what Heron holds.
const drafts = {};
function draftFor(panel, key, make) {
  if (!drafts[panel] || drafts[panel].key !== key) drafts[panel] = { key: key, state: make(), from: null };
  return drafts[panel].state;
}
// Called once the panel is drawn: a line saying the page holds values nobody has
// worked out yet - the report and Finalize use the last run, never these.
function draftNote(panel, press) {
  const d = drafts[panel];
  const now = JSON.stringify(d.state);
  if (d.from == null) d.from = now;
  return el("p", "small warn", now === d.from ? "" : "You typed values that are not worked out yet - press " + press + " to use them.");
}

function el(tag, cls, text) {
  const e = document.createElement(tag);
  if (cls) e.className = cls;
  if (text != null) e.textContent = String(text);
  return e;
}

function fixed(v, places) { return v == null || v === "" ? "—" : Number(v).toFixed(places); }

// A Space as "101 Office" - its number once. Revit's own name ends with the number
// ("Office 101"), so only that ending is left out, as space_label in
// brain/heron_takeoff.py does for the reports; the two rules are one, and
// tests/test_building_loads.py holds them together.
function spaceLabel(s) {
  const number = String(s.number || "").trim();
  let name = String(s.name || "").trim();
  if (number && (name === number || name.endsWith(" " + number)))
    name = name.slice(0, -number.length).trimEnd();
  return (number + " " + name).trim();
}

// A number as the brain gave it, its thousands grouped - formatting only, never arithmetic.
function num(v, places) {
  if (v == null || v === "" || isNaN(Number(v))) return "—";
  return Number(v).toLocaleString("en-US", { minimumFractionDigits: places, maximumFractionDigits: places });
}

function valueOf(entry) { return entry && typeof entry === "object" ? entry.value : entry; }
function sourceOf(entry) { return entry && typeof entry === "object" ? (entry.source || "instruction") : "instruction"; }

// Where a value came from, in one word; the whole source is in its tooltip.
function sourceWord(source) {
  const s = String(source || "instruction");
  if (s.startsWith("standard")) return "standard";
  if (s.startsWith("model")) return "model";
  if (s.startsWith("assum")) return "assumed";
  return "you";
}

// Icons are SVG made here, in the page's own SVG namespace - no emoji, no file.
const ICONS = {
  edit: ["M4 20h4L19 9l-4-4L4 16v4z", "M14 6l4 4"],
  check: ["M5 12.5l4.5 4.5L19 7"],
  refresh: ["M20 11a8 8 0 1 0-2.4 5.7", "M20 4v7h-7"],
  eye: ["M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z", "M12 9.2a2.8 2.8 0 1 0 0 5.6 2.8 2.8 0 0 0 0-5.6z"],
  file: ["M7 3h7l5 5v13H7z", "M14 3v5h5", "M10 13h6M10 17h6"],
  open: ["M14 4h6v6", "M20 4l-9 9", "M18 14v6H4V6h6"],
  revit: ["M12 15V4", "M7.5 8.5L12 4l4.5 4.5", "M4 15v5h16v-5"],
};

function icon(paths) {
  const ns = document.querySelector("svg.ico").namespaceURI;
  const svg = document.createElementNS(ns, "svg");
  svg.setAttribute("class", "ico");
  svg.setAttribute("viewBox", "0 0 24 24");
  svg.setAttribute("aria-hidden", "true");
  svg.setAttribute("focusable", "false");
  paths.forEach(d => {
    const p = document.createElementNS(ns, "path");
    p.setAttribute("d", d);
    svg.append(p);
  });
  return svg;
}

function button(label, cls, paths, title) {
  const b = el("button", cls);
  b.type = "button";
  if (paths) b.append(icon(paths));
  b.append(document.createTextNode(label));
  if (title) b.title = title;
  return b;
}

async function loadsPost(path, body, said) {
  loadsBusy = true;
  const restoreButtons = holdButtons("#loads button");
  said.className = "result";
  said.textContent = path.endsWith("finalize") ? "Writing into Revit - it waits if the chat is using Revit right now…"
    : (path.endsWith("report") && body && body.ask)
      ? "Choose where to save the report in the folder window that opened - look behind this page if you cannot see it…"
      : "Working…";
  try {
    const res = await fetch(path, {
      method: "POST",
      headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
      credentials: "same-origin",
      body: JSON.stringify(body || {}),
    });
    const answer = await res.json();
    said.className = answer.ok ? "result ok" : "result failed";
    said.textContent = answer.said || answer.error || (answer.ok ? "Done." : "Not done.");
  } catch (e) {
    said.className = "result failed";
    said.textContent = path.endsWith("finalize")
      ? "The page lost the answer, so it cannot say whether Revit took the values. Look at the model, and at Revit's undo list, before pressing Finalize again."
      : "The page could not reach Heron. Nothing was changed.";
  }
  loadsBusy = false;
  // The panel is drawn again, but not its tabs or the 3D view's own buttons: those
  // are put back as they were, or they would stay off until the page is reopened.
  restoreButtons();
  loadsShown = null;
  await loads_();
  const after = $("l-said");
  if (after && said.textContent) { after.className = said.className; after.textContent = said.textContent; }
}

// Model, when it was read, the run - one quiet line under the title.
function loadsMeta(L) {
  const meta = el("div", "l-meta");
  const item = (label, value) => {
    const s = el("span", "l-meta-item");
    s.append(el("span", "l-meta-label", label), el("span", "l-meta-value", value));
    meta.append(s);
  };
  item("Model", L.document || "—");
  item("Read from Revit", L.read_at || L.at || "—");
  item("Calculated", L.run_id ? (L.at || "") + " · run " + L.run_id : "not yet");
  meta.append(el("span", "l-meta-note", "Recalculate reads nothing from Revit. Finalize reads the model again and stops if it changed."));
  return meta;
}

// The four steps, each with its own button: calculate, check the take-off,
// report, and write into Revit. Gate 1 (docs/44 s6): the report is a draft
// and Finalize stays shut until the modeller has checked the take-off.
function loadsSteps(L, project, profiles, overrides, said) {
  const spaces = L.spaces || [];
  const ok = spaces.filter(s => s.status === "ok");
  const terminals = ok.reduce((n, s) => n + (s.terminals || []).length, 0);
  const steps = el("ol", "l-steps");
  steps.setAttribute("aria-label", "The four steps");
  const step = (n, title, state, done, current, controls) => {
    const li = el("li", "l-step" + (done ? " done" : "") + (current ? " current" : ""));
    const mark = el("span", "l-step-n");
    if (done) mark.append(icon(ICONS.check)); else mark.textContent = String(n);
    const text = el("div", "l-step-text");
    text.append(el("span", "l-step-title", title), el("span", "l-step-state", state));
    const act = el("div", "l-step-act");
    controls.filter(Boolean).forEach(c => act.append(c));
    li.append(mark, text, act);
    steps.append(li);
  };

  const recalc = button("Recalculate", "btn-lite", ICONS.refresh,
    "Works out the loads again with the inputs below. Nothing in Revit changes.");
  recalc.addEventListener("click", () => loadsPost("/api/loads/recalculate",
    { project: project, profiles: profiles, overrides: overrides }, said));
  step(1, "Calculate",
       L.run_id ? ok.length + " of " + spaces.length + " Spaces calculated" : "Answer the questions, then Recalculate",
       !!L.run_id && ok.length > 0, !L.run_id || !ok.length, [recalc]);

  const sure = button(L.confirmed ? "Confirmed" : "The take-off is right", "btn-lite", ICONS.eye,
    "I have looked at the 3D view and the checks on the model, and the faces are right.");
  sure.disabled = !L.run_id || !!L.confirmed;
  sure.addEventListener("click", () => {
    if (confirm("Confirm that the faces in the 3D view - walls, roofs, windows, what is beyond each - " +
                "are the building's? The report stops being a draft and Finalize opens.")) {
      loadsPost("/api/loads/confirm", {}, said);
    }
  });
  step(2, "Check the take-off",
       L.confirmed ? "Confirmed - the report is final" : "Look at the 3D view and the checks, then confirm",
       !!L.confirmed, !!L.run_id && ok.length > 0 && !L.confirmed, [sure]);

  const report = button("Report…", "btn-lite", ICONS.file,
    "Asks where to save it, then writes the HVAC load calculation sheet - HTML, PDF and CSV. Nothing in Revit changes.");
  report.disabled = !L.run_id;
  report.addEventListener("click", () => loadsPost("/api/loads/report", { ask: true }, said));
  // Where the sheet went, and the sheet itself in a tab of its own - through a
  // key only this page holds (docs/44 s12.7).
  const opens = [];
  if (L.report && L.report.token) {
    [["html", "Open report"], ["pdf", "Open PDF"]].forEach(([kind, label]) => {
      if (!L.report[kind]) return;
      const a = el("a", "btn-lite");
      a.append(icon(ICONS.open), document.createTextNode(label));
      a.href = "/report/" + encodeURIComponent(L.report.token) + "/" + kind;
      a.target = "_blank";
      a.rel = "noopener";
      opens.push(a);
    });
  }
  step(3, "Report",
       L.report ? "Saved in " + (L.report.folder || "the usual place") + (L.report.pdf ? "" : " - no PDF, the page is the report")
                : (L.confirmed ? "Write the calculation sheet" : "A draft until the take-off is confirmed"),
       !!L.report, !!L.confirmed && !L.report, [report].concat(opens));

  const finalize = button("Finalize to Revit", "btn", ICONS.revit);
  finalize.disabled = !ok.length || !L.confirmed;
  finalize.title = L.confirmed
    ? "Reads the model again, then writes the loads and airflows into " + ok.length + " Spaces and " +
      terminals + " diffusers - one undo entry in Revit for all of it (D-195)."
    : "Confirm the take-off first - check the 3D view, then press 'The take-off is right'.";
  finalize.addEventListener("click", () => {
    if (confirm(finalize.title + " Go ahead?")) loadsPost("/api/loads/finalize", {}, said);
  });
  step(4, "Write into Revit",
       L.finalized ? "Written at " + L.finalized.at
                   : (L.confirmed ? ok.length + " Spaces and " + terminals + " diffusers" : "Opens once the take-off is confirmed"),
       !!L.finalized, !!L.confirmed && !!L.report && !L.finalized, [finalize]);
  return steps;
}

// The building's figures, as the brain added them up - the page sums nothing.
function loadsFigures(L) {
  const b = L.building || {};
  const spaces = L.spaces || [];
  const refused = spaces.filter(s => s.status === "refused").length;
  const wrap = el("div", "l-figures");
  const fig = (cls, label, value, unit, sub) => {
    const d = el("div", "l-fig " + cls);
    const v = el("div", "l-fig-value");
    v.append(el("span", "l-fig-num", value), el("span", "l-fig-unit", unit));
    d.append(el("div", "l-fig-label", label), v, el("div", "l-fig-sub", sub));
    wrap.append(d);
  };
  fig("cool", "Cooling (AC) load", num(b.block_w, 0), "W",
      num(b.block_tr, 2) + " TR · rooms' block · " + (b.block_when || "—"));
  fig("cool", "At the coil, with outdoor air", num(b.coil_block_w, 0), "W",
      num(b.coil_block_tr, 2) + " TR · " + (b.coil_block_when || "—"));
  fig("heat", "Heating load", num(b.heating_w, 0), "W", "the Spaces' heat losses");
  fig("air", "Supply air", num(b.supply_ls, 0), "L/s", "outdoor air " + num(b.outdoor_air_ls, 0) + " L/s");
  fig("plain", "Cooling per floor area", num(b.block_w_per_m2, 0), "W/m²",
      "over " + num(b.calculated_area_m2, 1) + " m² calculated");
  fig(b.calculated != null && b.calculated < spaces.length ? "bad" : "plain", "Spaces calculated",
      b.calculated == null ? "—" : String(b.calculated), "of " + spaces.length,
      refused ? refused + " refused - see why below" : "none refused");
  return wrap;
}

function loadsChecks(L) {
  const qa = L.qa || [];
  const wrap = el("section", "l-sec l-qa");
  const head = el("h3", null, "Checks on the model");
  ["FAIL", "WARN", "INFO"].forEach(level => {
    const n = qa.filter(f => f.level === level).length;
    if (n) head.append(el("span", "badge " + level.toLowerCase(), n + " " + level));
  });
  wrap.append(head);
  const list = el("ul", "l-qa-list");
  qa.forEach(f => {
    const level = String(f.level);
    const li = el("li", "qa-" + level.toLowerCase());
    li.append(el("span", "badge " + level.toLowerCase(), level), el("span", "qa-text", f.text));
    list.append(li);
  });
  if (!qa.length) list.append(el("li", "muted", "Nothing found."));
  wrap.append(list);
  return wrap;
}

// Asked - what Heron still needs; a standard's figure is OFFERED, never filled in.
function loadsAsked(L, project, profiles) {
  const ask = el("section", "l-sec l-asked");
  ask.append(el("h3", null, "Heron needs these before it calculates anything"));
  const scroll = el("div", "l-scroll");
  const tbl = el("table", "l-table");
  const head = el("tr");
  ["For", "Value", "Unit", "Why", "A standard offers", "Your answer"].forEach(h => head.append(el("th", null, h)));
  tbl.append(head);
  (L.asked || []).forEach(a => {
    const tr = el("tr");
    let input;
    if (a.input.startsWith("beyond:")) {
      // What is beyond a face Revit could not see past: one of four words,
      // which the brain lists in the question itself.
      input = el("select");
      const none = el("option", null, "choose…"); none.value = ""; input.append(none);
      String(a.unit).split(",").flatMap(part => part.split(" or ")).map(w => w.trim()).filter(Boolean)
        .forEach(word => { const o = el("option", null, word); o.value = word; input.append(o); });
      input.value = valueOf(project[a.input]) || "";
      input.addEventListener("change", () => { project[a.input] = input.value || null; });
    } else {
      input = el("input");
      input.type = "text";
      const waiting = valueOf((a.for === "project" ? project : profiles[a.for] || {})[a.input]);
      input.value = waiting == null ? "" : String(waiting);
      input.addEventListener("input", () => {
        const raw = input.value.trim();
        const v = raw === "" ? null : (isNaN(Number(raw)) ? raw : Number(raw));
        if (a.for === "project") project[a.input] = v;
        else { profiles[a.for] = profiles[a.for] || {}; profiles[a.for][a.input] = v; }
      });
    }
    input.setAttribute("aria-label", a.input + " " + a.for);
    tr.append(el("td", null, a.for === "project" ? "project" : a.for),
              el("td", "id", a.input), el("td", "muted", a.unit),
              el("td", null, a.why), el("td", "small muted", a.offer || "no standard figure held"));
    const cell = el("td"); cell.append(input); tr.append(cell);
    tbl.append(tr);
  });
  scroll.append(tbl);
  ask.append(scroll, el("p", "small muted", "Answer, then press Recalculate in step 1."));
  return ask;
}

// Inputs - one row per Space type, each value editable, where it came from beside it.
function loadsInputs(L, profiles) {
  const wrap = el("section", "l-sec l-inputs");
  wrap.append(el("h3", null, "Inputs per Space type"));
  const scroll = el("div", "l-scroll");
  const tbl = el("table", "l-table l-input-table");
  const head = el("tr");
  head.append(el("th", null, "Space type"));
  PROFILE_FIELDS.forEach(([, label, unit]) => {
    const th = el("th", "num");
    th.append(el("span", "th-main", label), el("span", "th-unit", unit));
    head.append(th);
  });
  tbl.append(head);
  Object.keys(profiles).sort().forEach(key => {
    const tr = el("tr");
    tr.append(el("td", "l-type", key));
    PROFILE_FIELDS.forEach(([name, label, unit]) => {
      const td = el("td", "num");
      const word = sourceWord(sourceOf(profiles[key][name]));
      const input = el("input", "src-" + word);
      input.type = "text";
      input.inputMode = "decimal";
      input.value = valueOf(profiles[key][name]) == null ? "" : valueOf(profiles[key][name]);
      input.setAttribute("aria-label", key + " - " + label + " " + unit);
      input.title = "From: " + sourceOf(profiles[key][name]);
      input.addEventListener("input", () => {
        const raw = input.value.trim();
        profiles[key][name] = raw === "" ? null : (isNaN(Number(raw)) ? raw : Number(raw));
      });
      td.append(input, el("span", "tag src-" + word, word));
      tr.append(td);
    });
    tbl.append(tr);
  });
  scroll.append(tbl);
  const key = el("p", "l-key");
  key.append(el("span", "l-key-title", "Where each value comes from:"));
  [["you", "you said it"], ["standard", "a standard"], ["model", "the Revit model"], ["assumed", "an assumption"]]
    .forEach(([word, text]) => key.append(el("span", "l-key-item src-" + word, text)));
  wrap.append(scroll, key);
  return wrap;
}

// Results - per Space, then zones and the building: block AND sum of peaks.
// Which load each column is (Ajmal, 2026-10-04: "which load - AC load or
// heating load?"): the cooling (AC) load and its peak hour, the heating load,
// then the air it needs.
function loadsResults(L, project, profiles, overrides) {
  const results = el("section", "l-sec l-results");
  results.append(el("h3", null, "Results per Space"));
  const scroll = el("div", "l-scroll");
  const rtbl = el("table", "l-table l-result-table");
  const thead = el("thead");
  const groups = el("tr", "groups");
  [["", 3, ""], ["Cooling (AC) load", 6, "g cool"], ["Heating load", 1, "g heat"], ["Air", 3, "g air"], ["", 1, ""]]
    .forEach(([h, span, cls]) => {
      const th = el("th", cls || null, h);
      th.colSpan = span;
      groups.append(th);
    });
  const rh = el("tr", "cols");
  [["Space", ""], ["Zone", ""], ["m²", "num"], ["Sensible W", "num g"], ["Latent W", "num"], ["Total W", "num"],
   ["W/m²", "num"], ["TR", "num"], ["Peak at", ""], ["W", "num g"], ["Supply L/s", "num g"],
   ["Outdoor air L/s", "num"], ["ACH", "num"], ["Status", "g"]]
    .forEach(([h, cls]) => rh.append(el("th", cls || null, h)));
  thead.append(groups, rh);
  rtbl.append(thead);
  const tbody = el("tbody");
  (L.spaces || []).forEach(s => {
    const v = s.shown || {};
    const tr = el("tr", s.status === "ok" ? null : "off");
    // The Space's name opens it alone in the 3D view, every other ghosted.
    const name = el("td", "l-space");
    const go = el("button", "linkish", spaceLabel(s));
    go.type = "button";
    go.title = "Show this Space alone in the 3D view";
    go.addEventListener("click", () => { tabGo("loads", "3d"); if (window.HeronLoads3D) window.HeronLoads3D.focus(String(s.id)); });
    // This Space's own values - its people, lights, equipment, outdoor air and
    // set points - beside its Space type's, kept as a change for this Space only.
    const sid = String(s.id);
    const edit = el("button", "icon-btn");
    edit.type = "button";
    edit.append(icon(ICONS.edit));
    edit.title = "Change this Space's own values - kept for this Space only";
    edit.setAttribute("aria-label", "Change the own values of " + spaceLabel(s));
    const own = el("tr", "own");
    own.hidden = !overrides[sid];
    const ownCell = el("td");
    ownCell.colSpan = 14;
    const ownBox = el("div", "own-box");
    SPACE_FIELDS.forEach(([field, label, unit]) => {
      const lab = el("label", "own-field");
      const input = el("input");
      input.type = "text";
      input.inputMode = "decimal";
      const mine = overrides[sid] && valueOf(overrides[sid][field]);
      input.value = mine == null ? "" : mine;
      const shared = (profiles[s.profile] && valueOf(profiles[s.profile][field])) ?? valueOf(project[field]);
      input.placeholder = shared == null ? "" : String(shared);
      input.setAttribute("aria-label", sid + " " + field);
      input.addEventListener("input", () => {
        const raw = input.value.trim();
        overrides[sid] = overrides[sid] || {};
        // Blank is sent as nothing, which CLEARS this Space's own value, so its
        // type's value applies again - never left out, which would keep the old one.
        overrides[sid][field] = raw === "" ? null : (isNaN(Number(raw)) ? raw : Number(raw));
      });
      lab.append(el("span", "small muted", label + " (" + unit + ")"), input);
      ownBox.append(lab);
    });
    ownCell.append(el("p", "small muted", "This Space only - blank keeps its Space type's value (shown faint). Press Recalculate."), ownBox);
    own.append(ownCell);
    edit.addEventListener("click", () => {
      own.hidden = !own.hidden;
      edit.setAttribute("aria-expanded", String(!own.hidden));
    });
    edit.setAttribute("aria-expanded", String(!own.hidden));
    name.append(go, edit);
    const status = el("td", "g");
    status.append(el("span", "badge " + (s.status === "ok" ? "ok" : s.status === "refused" ? "fail" : "warn"), s.status));
    if ((s.why || []).length) status.title = s.why.join("\n");
    tr.append(name,
              el("td", "muted", s.zone || "—"), el("td", "num", num(s.area_m2, 1)),
              el("td", "num g", num(v.sensible_w, 0)), el("td", "num", num(v.latent_w, 0)),
              el("td", "num strong", num(v.total_w, 0)), el("td", "num", num(v.w_per_m2, 1)),
              el("td", "num", num(v.tr, 2)), el("td", "muted", v.peak || "—"),
              el("td", "num g strong", num(v.heating_w, 0)),
              el("td", "num g", num(v.supply_ls, 1)), el("td", "num", num(v.outdoor_air_ls, 1)),
              el("td", "num", num(v.ach, 1)), status);
    tbody.append(tr, own);
    if (s.status !== "ok" && (s.why || []).length) {
      const why = el("tr", "why");
      const td = el("td", "small", s.why.join(" · "));
      td.colSpan = 14;
      why.append(td);
      tbody.append(why);
    }
  });
  rtbl.append(tbody);
  const tfoot = el("tfoot");
  const total = (label, z, cls) => {
    const tr = el("tr", "sum" + (cls ? " " + cls : ""));
    // The sum of peaks is not a sensible or a latent figure: it spans both
    // columns, beside the block load it is NOT (the Total W column).
    const peaks = el("td", "num g small muted", "sum of peaks " + num(z.sum_of_peaks_w, 0) + " W");
    peaks.colSpan = 2;
    tr.append(el("td", null, label), el("td", null, ""), el("td", "num", num(z.area_m2, 1)), peaks,
              el("td", "num strong", num(z.block_w, 0)), el("td", "num", num(z.block_w_per_m2, 1)),
              el("td", "num", num(z.block_tr, 2)), el("td", "muted", z.block_when || "—"),
              el("td", "num g strong", num(z.heating_w, 0)),
              el("td", "num g", num(z.supply_ls, 1)), el("td", "num", num(z.outdoor_air_ls, 1)),
              el("td", null, ""), el("td", "g small muted",
                "coil " + num(z.coil_block_w, 0) + " W, " + (z.coil_block_when || "—")));
    tfoot.append(tr);
  };
  (L.zones || []).forEach(z => total("Zone " + z.name, z));
  if (L.building) total("Building", L.building, "building");
  rtbl.append(tfoot);
  scroll.append(rtbl);
  results.append(scroll, el("p", "small muted",
    "Total W in a zone or building row is its block load - the largest hour of the Spaces added together, " +
    "not their peaks added up. Coil: with the outdoor air at the coil. Click a Space to see it alone in the 3D view; " +
    "the pencil gives it values of its own."));
  return results;
}

// Glass by the way it faces - added up by the brain from the take-off.
function loadsGlass(L) {
  const glass = el("section", "l-sec l-glass");
  glass.append(el("h3", null, "Glass to outside, by the way it faces"));
  const gt = el("table", "l-table");
  const gh = el("tr");
  ["Facing", "Outside wall m²", "Glass m²", "Glass % of wall"].forEach((h, i) => gh.append(el("th", i ? "num" : null, h)));
  gt.append(gh);
  ["N", "E", "S", "W"].forEach(q => {
    const g = L.summary.glass_by_facing[q] || {};
    const tr = el("tr");
    tr.append(el("td", null, q), el("td", "num", num(g.wall_m2, 1)), el("td", "num", num(g.glass_m2, 1)),
              el("td", "num", num(g.glass_pct_of_wall, 1)));
    gt.append(tr);
  });
  glass.append(gt, el("p", "small muted", "Glass is " + num(L.summary.glass_pct_of_floor, 1) +
    " % of the " + num(L.summary.floor_m2, 1) + " m² of floor placed."));
  return glass;
}

// What the run is and is not, what Revit holds after Finalize, earlier runs.
function loadsMore(L) {
  const more = el("section", "l-sec l-more");
  const notes = el("details", "l-notes");
  notes.append(el("summary", null, "What this calculation is, and what it is not"));
  (L.notes || []).forEach(n => notes.append(el("p", "small", n)));
  more.append(notes);
  if (L.finalized) {
    const d = el("details", "l-back");
    d.open = true;
    d.append(el("summary", null, "Written into Revit at " + L.finalized.at));
    d.append(el("p", "small", L.finalized.said || ""));
    // What Revit holds now, read back after the write - beside what was calculated.
    ((L.finalized.values && L.finalized.values.read_back_text) || []).forEach(t => d.append(el("pre", "small", t)));
    more.append(d);
  }
  // Runs - every Recalculate is kept; an earlier one opens read-only.
  const runs = el("details", "l-runs");
  runs.append(el("summary", null, "Earlier runs"));
  runs.addEventListener("toggle", async () => {
    if (!runs.open || runs.dataset.read) return;
    runs.dataset.read = "1";
    try {
      const res = await fetch("/api/loads/runs", { headers: HEADER, credentials: "same-origin" });
      const list = (await res.json()).runs || [];
      if (!list.length) runs.append(el("p", "small muted", "No run is kept for this project yet."));
      list.forEach(r => runs.append(el("p", "small", r.run_id + " · " + (r.when || "") +
        " · block " + num(r.block_w, 0) + " W" + (r.run_id === L.run_id ? " (this one)" : ""))));
    } catch (e) { runs.append(el("p", "small muted", "The runs could not be read.")); }
  });
  more.append(runs);
  return more;
}

function renderLoads(L) {
  const box = $("l-box");
  const below = $("l-box2");
  box.replaceChildren();
  below.replaceChildren();
  $("l-empty").hidden = !!L;
  if (!L) return;
  const copy = v => JSON.parse(JSON.stringify(v || {}));
  const { project, profiles, overrides } = draftFor("loads", [L.document, L.run_id, L.at].join("/"),
    () => ({ project: copy(L.project), profiles: copy(L.profiles), overrides: copy(L.overrides) }));
  const said = el("p", "result");
  said.id = "l-said";
  said.setAttribute("role", "status");
  said.setAttribute("aria-live", "polite");
  box.append(loadsMeta(L), loadsSteps(L, project, profiles, overrides, said), said);
  if ((L.asked || []).length) box.append(loadsAsked(L, project, profiles));
  box.append(loadsFigures(L), loadsChecks(L));
  if (L.has_view) box.append(el("h3", "l-3d-title", "3D take-off - the faces these loads were worked out from"));
  below.append(loadsInputs(L, profiles), loadsResults(L, project, profiles, overrides));
  const extra = el("div", "l-extra");
  if (L.summary && L.summary.glass_by_facing) extra.append(loadsGlass(L));
  extra.append(loadsMore(L));
  below.append(extra);
  said.after(draftNote("loads", "Recalculate"));
}

async function loads_() {
  if (loadsBusy) return;
  // An input being typed is never wiped by the poll.
  if (document.activeElement && document.activeElement.closest && document.activeElement.closest("#loads")) return;
  try {
    const res = await fetch("/api/loads", { headers: HEADER, credentials: "same-origin" });
    if (!res.ok) return;
    const L = (await res.json()).loads;
    const key = L ? (L.run_id || "") + "/" + L.at + "/" + (L.report ? "r" : "") + (L.confirmed ? "c" : "") +
      (L.finalized ? L.finalized.at : "") : "none";
    if (key === loadsShown) return;
    loadsShown = key;
    renderLoads(L);
    // The 3D view keeps its own camera across redraws; it reloads only for a new run.
    if (window.HeronLoads3D) window.HeronLoads3D.update($("l-3d"), L && L.has_view ? (L.run_id || "") + "/" + L.at : null,
                                                        L ? (L.document || "") + "/" + L.read_at : null);
  } catch (e) { /* the state poll reports a closed page */ }
}

// ---------------------------------------------------------------- dashboard
// The Model Dashboard (docs/40 s21.10). Every tile, bar, colour and line was
// made by Heron's brain (heron_model_dashboard); the page only draws them.
// Refresh is the modeller's own press - the page never reads Revit by itself.
// Model text goes on the page with textContent only. Nothing here writes to
// the model: Copy IDs puts the ids on the clipboard for Revit's Select by ID,
// and Select / Isolate change only what is on screen (docs/40 s21.11).

let dashShown = null;
let dashBusy = false;
const HEX = /^#[0-9a-fA-F]{6}([0-9a-fA-F]{2})?$/;

// A colour the brain sent, checked. INK IS THE TEXT COLOUR (D-149): the brand
// draws text in Ink on a light page and Mist on a dark one, so Ink - with any
// see-through - becomes the theme's own text colour at that strength.
function dashColour(c, fallback) {
  const text = String(c || "");
  if (!HEX.test(text)) return fallback;
  if (/^#0f0f10/i.test(text)) {
    const alpha = text.length === 9 ? Math.round(parseInt(text.slice(7), 16) / 2.55) : 100;
    return "color-mix(in srgb, var(--ink) " + alpha + "%, transparent)";
  }
  return text;
}

async function dashRefresh(button, said, parameters, board) {
  if (dashBusy) return;
  dashBusy = true;
  button.disabled = true;
  said.className = "result";
  said.textContent = "Reading the model in Revit…";
  try {
    const res = await fetch("/api/dashboard/refresh", {
      method: "POST",
      headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
      credentials: "same-origin",
      body: JSON.stringify(Object.assign({}, parameters == null ? {} : { parameters: parameters },
                                         board == null ? {} : { board: board })),
    });
    const answer = await res.json();
    said.className = answer.ok ? "result ok" : "result failed";
    said.textContent = answer.said || answer.error || (answer.ok ? "Read." : "Not read.");
  } catch (e) {
    said.className = "result failed";
    said.textContent = "The page could not reach Heron. Nothing was read or changed.";
  }
  const kept = { cls: said.className, text: said.textContent };
  dashBusy = false;
  dashShown = null;
  await dashboard_();
  const after = $("d-said");
  if (after) { after.className = kept.cls; after.textContent = kept.text; }
}

// Switch every button under a selector off while a request is out, and hand back
// the function that puts each one back AS IT WAS: a button that was off on purpose
// (Material when the read has no materials, Refresh while a read runs, Run with no
// checklist) stays off - setting them all to false would turn those on
// (FRAGMENT-ISSUES 5b-2104).
function holdButtons(selector) {
  const was = new Map();
  document.querySelectorAll(selector).forEach(b => { was.set(b, b.disabled); b.disabled = true; });
  return () => { was.forEach((off, b) => { b.disabled = off; }); };
}

// A row's Select in Revit / Isolate in view, or Reset isolate. On screen only:
// the selection and the active view's Temporary Hide/Isolate - never the model.
// The page sends the row's key, never ids: Heron uses the ids its own read found.
async function dashShow(action, row, button, bar, element) {
  if (dashBusy) return;
  dashBusy = true;
  const said = $("d-said");
  const restoreButtons = holdButtons("#dashboard button");
  if (said) { said.className = "result"; said.textContent = "Asking Revit…"; }
  try {
    const res = await fetch("/api/dashboard/show", {
      method: "POST",
      headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
      credentials: "same-origin",
      body: JSON.stringify(element ? { action: action, element: String(element) }
                           : bar ? { action: action, bar: bar } : { action: action, row: row }),
    });
    const answer = await res.json();
    if (said) {
      said.className = answer.ok ? "result ok" : "result failed";
      said.textContent = answer.said || answer.error || (answer.ok ? "Done." : "Not done.");
    }
  } catch (e) {
    if (said) {
      said.className = "result failed";
      said.textContent = "The page lost Heron's answer, so it cannot say whether Revit did it. This only changes " +
        "what is shown on screen - nothing in the model changed.";
    }
  }
  restoreButtons();
  dashBusy = false;
  if (button && said) said.scrollIntoView({ block: "nearest" });
}

async function copyIds(ids, button) {
  // Semicolons: what Revit's Manage > Inquiry > Select by ID takes.
  const text = ids.join(";");
  let done = false;
  try {
    if (navigator.clipboard && window.isSecureContext) {
      await navigator.clipboard.writeText(text);
      done = true;
    }
  } catch (e) { done = false; }
  if (!done) {
    const area = el("textarea");
    area.value = text;
    area.setAttribute("readonly", "");
    area.style.position = "fixed";
    area.style.opacity = "0";
    document.body.append(area);
    area.select();
    try { done = document.execCommand("copy"); } catch (e) { done = false; }
    area.remove();
  }
  // Its own words are kept once: a second press must not take "Copied" for them.
  if (!button.dataset.was) button.dataset.was = button.textContent;
  button.textContent = done ? "Copied - paste in Select by ID" : "Could not copy";
  clearTimeout(button.backTimer);
  button.backTimer = setTimeout(() => { button.textContent = button.dataset.was; delete button.dataset.was; }, 2200);
}

function dashTiles(D, colours) {
  const grid = el("div", "d-tiles");
  (D.tiles || []).forEach(t => {
    const tile = el("div", "d-tile");
    tile.style.borderLeftColor = dashColour(colours[t.state], "#0f0f108c");
    tile.title = t.state === "not read" ? "Not read from the model" : "";
    tile.append(el("span", "d-tile-label", t.label),
                el("span", "d-tile-value", t.value == null ? "—" : num(t.value, 0)),
                el("span", "d-tile-note", t.note || ""));
    grid.append(tile);
  });
  return grid;
}

function dashChart(c) {
  const box = el("figure", "d-chart");
  box.append(el("figcaption", "d-chart-title", c.title));
  const most = Math.max(1, ...(c.bars || []).map(b => Number(b.value) || 0));
  const list = el("ol", "d-bars");
  (c.bars || []).forEach(b => {
    const li = el("li", "d-bar");
    const label = el("span", "d-bar-label", b.label);
    label.title = b.label;
    const track = el("span", "d-bar-track");
    const fill = el("i", "d-bar-fill");
    fill.style.width = Math.max(1, Math.round(100 * (Number(b.value) || 0) / most)) + "%";
    fill.style.background = dashColour(b.colour, "#0f0f10b8");
    track.append(fill);
    li.append(label, track, el("span", "d-bar-value", num(b.value, 0)));
    list.append(li);
  });
  box.append(list);
  return box;
}

// The fill-rate: each parameter asked for, by category - filled, empty and
// missing kept apart, as the brain sent them.
function dashFill(F, colours) {
  const sec = el("section", "d-fill");
  sec.append(el("h3", "d-sub", "Parameters filled"));
  (F.parameters || []).forEach(p => {
    const box = el("figure", "d-chart");
    box.append(el("figcaption", "d-chart-title",
      p.parameter + " - " + num(p.populated, 0) + " filled · " + num(p.empty, 0) + " empty · " +
      num(p.absent, 0) + " without it" +
      (p.doubled ? " · " + num(p.doubled, 0) + " with two of that name - Heron will not guess which" : "")));
    const table = el("table", "d-fill-table");
    const head = el("tr");
    ["Category", "", "Filled", "Empty", "Without it"].forEach(h => head.append(el("th", null, h)));
    const thead = el("thead");
    thead.append(head);
    const body = el("tbody");
    (p.rows || []).forEach(r => {
      const tr = el("tr");
      tr.style.borderLeft = "4px solid " + dashColour(colours[r.state], "#0f0f108c");
      const track = el("span", "d-bar-track");
      const fill = el("i", "d-bar-fill");
      fill.style.width = Math.max(0, Math.min(100, Number(r.share) || 0)) + "%";
      fill.style.background = dashColour(colours.ok, "#3ecf8e");
      track.append(fill);
      const bar = el("td");
      bar.append(track);
      tr.append(el("td", null, r.category), bar, el("td", "d-num", num(r.share, 0) + "%"),
                el("td", "d-num", num(r.empty, 0)), el("td", "d-num", num(r.absent, 0)));
      body.append(tr);
    });
    if (!(p.rows || []).length) {
      const tr = el("tr");
      const td = el("td", "muted", "No counted element was found with it or without it.");
      td.colSpan = 5;
      tr.append(td);
      body.append(tr);
    }
    table.append(thead, body);
    box.append(table);
    sec.append(box);
  });
  return sec;
}

// What moved since the last read of this project - the brain compared them;
// the page only lists the rows it sent.
function dashSince(S) {
  const sec = el("section", "d-since");
  sec.append(el("h3", "d-sub", "Since the last read" + (S.when ? " (" + S.when + ")" : "")));
  if (!(S.rows || []).length) {
    sec.append(el("p", "muted small", "Nothing counted here has changed."));
    return sec;
  }
  const table = el("table", "d-fill-table");
  const head = el("tr");
  ["", "Was", "Now", "Change"].forEach(h => head.append(el("th", null, h)));
  const thead = el("thead");
  thead.append(head);
  const body = el("tbody");
  S.rows.forEach(r => {
    const tr = el("tr");
    const change = Number(r.change) || 0;
    tr.append(el("td", null, r.label), el("td", "d-num", num(r.was, 0)), el("td", "d-num", num(r.now, 0)),
              el("td", "d-num", (change > 0 ? "+" : "") + num(change, 0)));
    body.append(tr);
  });
  table.append(thead, body);
  sec.append(table);
  return sec;
}

// The CSV is made here, from what the brain sent - nothing is read from Revit
// and nothing leaves this PC. A cell starting with = + - @ is prefixed with a
// quote mark, so a spreadsheet shows model text and never runs it as a formula.
function dashCsv(D) {
  const cell = v => {
    let t = v == null ? "" : String(v);
    if (/^[=+\-@\t\r]/.test(t)) t = "'" + t;
    return '"' + t.replace(/"/g, '""') + '"';
  };
  const lines = [["Section", "Item", "Count", "State", "Why", "In Revit", "Element ids"].map(cell).join(",")];
  (D.tiles || []).forEach(t => lines.push(["Tile", t.label, t.value, t.state, t.note, "", ""].map(cell).join(",")));
  (D.look || []).forEach(r => lines.push(["Worth a look", r.title, r.count, r.state, r.why, r.where,
                                          (r.ids || []).join(";")].map(cell).join(",")));
  ((D.fill && D.fill.parameters) || []).forEach(p => (p.rows || []).forEach(r =>
    lines.push(["Parameters filled", p.parameter + " - " + r.category, r.populated, r.state,
                r.empty + " empty, " + r.absent + " without it", "", (r.emptyIds || []).join(";")]
               .map(cell).join(","))));
  (D.charts || []).forEach(c => (c.bars || []).forEach(b =>
    lines.push([c.title, b.label, b.value, "", "", "", ""].map(cell).join(","))));
  const blob = new Blob(["\ufeff" + lines.join("\r\n")], { type: "text/csv;charset=utf-8" });
  const a = el("a");
  a.href = URL.createObjectURL(blob);
  const name = String(D.document || "model").replace(/[^A-Za-z0-9 _.-]+/g, "_").slice(0, 60);
  a.download = "Heron dashboard - " + name + " - " + String(D.at || "").replace(/:/g, "") + ".csv";
  document.body.append(a);
  a.click();
  setTimeout(() => { URL.revokeObjectURL(a.href); a.remove(); }, 1000);
}

// A board's charts. A bar with ids is a button: it selects those elements in
// Revit - the page names the chart and the bar, Heron uses its own ids.
function dashBoard(B) {
  const sec = el("section", "d-board");
  sec.append(el("h3", "d-sub", B.title));
  const grid = el("div", "d-charts");
  (B.charts || []).forEach(c => {
    const box = el("figure", "d-chart");
    box.append(el("figcaption", "d-chart-title", c.title + (c.unit ? " (" + c.unit + ")" : "")));
    if (!c.bars) {
      box.append(el("p", "muted small", "Not read from the model - see the notes above."));
      grid.append(box);
      return;
    }
    if (!c.bars.length) box.append(el("p", "muted small", "None in this model."));
    const most = Math.max(1, ...c.bars.map(b => Number(b.value) || 0));
    const list = el("ol", "d-bars");
    c.bars.forEach(b => {
      const li = el("li", "d-bar");
      const label = el((b.ids || []).length ? "button" : "span", "d-bar-label", b.label);
      if ((b.ids || []).length) {
        label.type = "button";
        label.classList.add("d-bar-pick");
        label.title = "Select these " + b.count + " element(s) in Revit - nothing in the model changes";
        label.addEventListener("click", () => {
          // With the 3D view loaded, the bar's elements light up there too.
          if (window.HeronModel3D && !$("d-3d").hidden) window.HeronModel3D.highlight(b.ids);
          dashShow("select", null, label, [c.key, b.label]);
        });
      } else label.title = b.label;
      const track = el("span", "d-bar-track");
      const fill = el("i", "d-bar-fill");
      fill.style.width = Math.max(1, Math.round(100 * (Number(b.value) || 0) / most)) + "%";
      fill.style.background = dashColour(b.colour, "#0f0f10b8");
      track.append(fill);
      li.append(label, track, el("span", "d-bar-value", num(b.value, c.unit ? 1 : 0)));
      list.append(li);
    });
    box.append(list);
    grid.append(box);
  });
  sec.append(grid);
  return sec;
}

// Colour Revit's active view by a parameter, or clear the colours (docs/40
// s21.14). A CHANGE to the view's graphics: the page asks first, Revit's Keep
// or Discard asks again while Ask to Keep is on, and it is one entry in
// Revit's undo list. Nothing in any element's data changes.
function dashColourBox() {
  const sec = el("section", "d-colour");
  sec.append(el("h3", "d-sub", "Colour Revit's active view"));
  const row = el("div", "d-tools");
  const name = el("input", "d-params");
  name.type = "text";
  name.placeholder = "A parameter as Revit shows it - System Type, Fire Rating, Level";
  name.setAttribute("aria-label", "Parameter to colour the active view by");
  const said = el("p", "result");
  said.setAttribute("role", "status");
  const send = async body => {
    if (dashBusy) return;
    dashBusy = true;
    const restoreButtons = holdButtons("#dashboard button");
    said.className = "result";
    said.textContent = "Asking Revit… if Revit asks Keep or Discard, answer it there.";
    try {
      const res = await fetch("/api/dashboard/colour", {
        method: "POST",
        headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
        credentials: "same-origin",
        body: JSON.stringify(body),
      });
      const answer = await res.json();
      said.className = answer.ok ? "result ok" : "result failed";
      said.textContent = answer.said || answer.error || (answer.ok ? "Done." : "Not done.");
    } catch (e) {
      said.className = "result failed";
      said.textContent = "The page could not reach Heron. Look at Revit's undo list before trying again.";
    }
    restoreButtons();
    dashBusy = false;
  };
  const colour = el("button", "btn-lite", "Colour the view");
  colour.type = "button";
  colour.title = "Give every value of the parameter its own colour in Revit's active view - a change to the view's graphics";
  colour.addEventListener("click", () => {
    const p = name.value.trim();
    if (!p) { said.className = "result failed"; said.textContent = "Name the parameter first."; return; }
    if (!confirm("Colour everything Revit's active view shows by '" + p + "'?\n\nThis changes the view's " +
                 "graphics - one entry in Revit's undo list. No element's data changes.")) return;
    send({ parameter: p });
  });
  const clear = el("button", "btn-lite", "Clear colours");
  clear.type = "button";
  clear.title = "Take the per-element colours off everything Revit's active view shows - a change to the view's graphics";
  clear.addEventListener("click", () => {
    if (!confirm("Clear the per-element colours on everything Revit's active view shows?\n\n" +
                 "One entry in Revit's undo list. A category's own colour is not touched.")) return;
    send({ clear: true });
  });
  row.append(name, colour, clear, said);
  sec.append(row, el("p", "muted small", "Every value gets its own colour, the same each time. " +
    "Undo in Revit takes it back in one step."));
  return sec;
}

function dashFilter(text, state) {
  const words = String(text || "").trim().toLowerCase();
  document.querySelectorAll("#dashboard .d-look-row").forEach(n => {
    const byWords = !words || n.textContent.toLowerCase().includes(words);
    const byState = !state || n.dataset.state === state;
    n.hidden = !(byWords && byState);
  });
  // A filter that asks for the rows that found nothing, or words, opens their fold.
  const quiet = document.querySelector("#dashboard .d-look-quiet");
  if (quiet && (state === "ok" || words)) quiet.open = true;
}

function dashLook(D, colours) {
  const sec = el("section", "d-look");
  sec.append(el("h3", "d-sub", "Worth a look"));
  const rows = D.look || [];
  const tally = { look: 0, info: 0, ok: 0, "not read": 0 };
  rows.forEach(r => { if (r.state in tally) tally[r.state]++; });
  // ONE LINE FIRST: how many rows are worth a look, how many are counts, how
  // many found nothing - counts of rows, never a verdict on the model.
  const sum = el("p", "d-look-sum");
  [["look", "worth a look"], ["info", "counts only"], ["not read", "not read"], ["ok", "found nothing"]]
    .forEach(([k, t]) => {
      if (!tally[k]) return;
      // A chip is also a filter: a press shows only those rows; a second, all.
      const chip = el("button", "d-chip");
      chip.type = "button";
      chip.title = "Show only the rows that are " + t + " - press again for every row";
      chip.style.borderLeftColor = dashColour(colours[k], "#0f0f108c");
      chip.append(el("b", null, num(tally[k], 0)), el("span", null, " " + t));
      chip.addEventListener("click", () => {
        const states = document.querySelector("#dashboard .d-filter select");
        const words = document.querySelector("#dashboard .d-filter input");
        if (!states) return;
        states.value = states.value === k ? "" : k;
        dashFilter(words ? words.value : "", states.value);
        sum.querySelectorAll(".d-chip").forEach(c => c.setAttribute("aria-pressed", "false"));
        chip.setAttribute("aria-pressed", states.value === k ? "true" : "false");
      });
      sum.append(chip);
    });
  sec.append(sum);
  const list = el("ol", "d-look-list");
  // Rows that found nothing fold away under one line; the filter opens them.
  const quiet = el("details", "d-look-quiet");
  quiet.append(el("summary", null, num(tally.ok, 0) + " check(s) found nothing - show them"));
  const quietList = el("ol", "d-look-list");
  quiet.append(quietList);
  rows.forEach(r => {
    const li = el("li", "d-look-row");
    li.dataset.state = r.state || "";
    li.style.borderLeftColor = dashColour(colours[r.state], "#0f0f108c");
    const head = el("div", "d-look-head");
    head.append(el("span", "d-look-title", r.title),
                el("span", "d-look-count", r.count == null ? "not read" : num(r.count, 0)));
    li.append(head, el("p", "d-look-why", r.why));
    if (r.where) li.append(el("p", "d-look-where", "In Revit: " + r.where));
    const tools = el("div", "d-look-tools");
    if ((r.ids || []).length) {
      const sel = el("button", "btn-lite", "Select in Revit");
      sel.type = "button";
      sel.title = "Select these " + r.ids.length + " element(s) in Revit - nothing in the model changes";
      sel.addEventListener("click", () => dashShow("select", r.key, sel));
      const iso = el("button", "btn-lite", "Isolate in view");
      iso.type = "button";
      iso.title = "Revit's Temporary Isolate in the active view - nothing in the model changes";
      iso.addEventListener("click", () => dashShow("isolate", r.key, iso));
      tools.append(sel, iso);
      if (D.view3d) {
        const in3d = el("button", "btn-lite", "Show in 3D");
        in3d.type = "button";
        in3d.title = "Light these elements up in the 3D view - every other one fades";
        in3d.addEventListener("click", () => {
          const found = window.HeronModel3D ? window.HeronModel3D.highlight(r.ids) : 0;
          const s3 = $("d-3d-said");
          if (s3) { s3.className = "result"; s3.textContent = found + " of " + r.ids.length + " shown in the 3D view" +
            (found < r.ids.length ? " - the rest are not in what the 3D read covers." : "."); }
          tabGo("dashboard", "3d");
        });
        tools.append(in3d);
      }
      const copy = el("button", "btn-lite", "Copy " + r.ids.length + " ID(s)");
      copy.type = "button";
      copy.title = "Copy the element ids for Manage > Inquiry > Select by ID in Revit";
      copy.addEventListener("click", () => copyIds(r.ids, copy));
      tools.append(copy);
    }
    if ((r.names || []).length) {
      const more = el("details", "d-look-names");
      more.append(el("summary", null, r.names.length + " name(s)"));
      const ul = el("ul");
      r.names.slice(0, 50).forEach(n => ul.append(el("li", null, n)));
      if (r.names.length > 50) ul.append(el("li", "muted", "… and " + (r.names.length - 50) + " more"));
      more.append(ul);
      tools.append(more);
    }
    if (tools.childNodes.length) li.append(tools);
    (r.state === "ok" ? quietList : list).append(li);
  });
  sec.append(list);
  if (tally.ok) sec.append(quiet);
  return sec;
}

function renderDashboard(D) {
  const box = $("d-box");
  box.replaceChildren();
  // BELOW THE 3D VIEW (docs/40 s21.18): the counts and charts come first, then
  // the 3D view, then the colour box, the parameters filled and Worth a look.
  const below = $("d-box3");
  below.replaceChildren();
  $("d-empty").hidden = !!D;
  if (!D) return;
  const colours = {};
  (D.states || []).forEach(s => { colours[s.key] = s.colour; });
  if (D.demo) box.append(el("p", "d-notread ws-keep", "DEMO - an invented model, for trying the dashboard. " +
    "Nothing here is from your model, and Select and Isolate are off. Ask the chat for a model dashboard to read yours."));
  // THE HEADER (docs/40 s21.20): which model, when, and the actions for the whole
  // dashboard - always in sight, whichever tab is open.
  const meta = el("div", "l-meta ws-keep");
  [["Model", D.document || (D.model && D.model.title) || "—"], ["Read from Revit", D.at || "—"]]
    .forEach(([k, v]) => {
      const item = el("span", "l-meta-item");
      item.append(el("span", "l-meta-label", k), el("span", "l-meta-value", v));
      meta.append(item);
    });
  const tools = el("div", "d-tools d-head-tools ws-keep");
  const refresh = el("button", "btn", D.busy ? "Reading…" : "Refresh");
  refresh.type = "button";
  refresh.disabled = !!D.busy;
  refresh.title = "Read the model in Revit again - nothing in it changes";
  const said = el("p", "result");
  said.id = "d-said";
  said.setAttribute("role", "status");
  said.setAttribute("aria-live", "polite");
  const params = el("input", "d-params");
  params.id = "d-params-in";
  params.type = "text";
  params.value = D.parameters || "";
  params.placeholder = "Parameters to check filled, e.g. Mark, Fire Rating";
  params.setAttribute("aria-label", "Parameters to check filled, comma separated");
  const pick = el("select", "d-states");
  pick.id = "d-board";
  pick.setAttribute("aria-label", "Board");
  const none = el("option", null, "No board");
  none.value = "";
  pick.append(none);
  (D.boards || []).forEach(b => {
    const o = el("option", null, "Board: " + b.title);
    o.value = b.key;
    if (b.key === D.board_key) o.selected = true;
    pick.append(o);
  });
  pick.title = "Pick a board - the model is read again with its charts. Nothing in the model changes";
  // Choosing a board is the modeller's own press: it reads the model again at once.
  pick.addEventListener("change", () => dashRefresh(refresh, said, params.value, pick.value));
  params.addEventListener("keydown", e => { if (e.key === "Enter") dashRefresh(refresh, said, params.value, pick.value); });
  refresh.addEventListener("click", () => dashRefresh(refresh, said, params.value, pick.value));
  const check = el("button", "btn-lite", "Check these");
  check.type = "button";
  check.title = "Read the model again, counting how many elements have each of these parameters filled";
  check.addEventListener("click", () => dashRefresh(refresh, said, params.value, pick.value));
  const reset = el("button", "btn-lite", "Reset isolate");
  reset.type = "button";
  reset.title = "End the Temporary Hide/Isolate in Revit's active view";
  reset.addEventListener("click", () => dashShow("reset", null, reset));
  const print = el("button", "btn-lite", "Print / PDF");
  print.type = "button";
  print.title = "Print the dashboard, or choose Save as PDF in the print window";
  print.addEventListener("click", () => {
    document.body.classList.add("printing-dashboard");
    window.print();
    document.body.classList.remove("printing-dashboard");
  });
  const csv = el("button", "btn-lite", "Download CSV");
  csv.type = "button";
  csv.title = "The rows worth a look and the parameters filled, as a spreadsheet file - made on this PC";
  csv.addEventListener("click", () => dashCsv(D));
  tools.append(refresh, reset, print, csv, said);
  // THE FILTER is the page's own: it hides rows and bars whose words do not
  // match, on what the brain already sent - nothing is read from Revit.
  const filterBox = el("div", "d-filter");
  const filter = el("input", "d-params");
  filter.type = "search";
  filter.placeholder = "Search the rows - a word, a category, a level";
  filter.setAttribute("aria-label", "Search the rows worth a look");
  const states = el("select", "d-states");
  states.setAttribute("aria-label", "Show rows");
  [["", "Every row"], ["look", "Worth a look only"], ["info", "Counts only"], ["ok", "None found"],
   ["not read", "Not read"]].forEach(([v, t]) => {
    const o = el("option", null, t);
    o.value = v;
    states.append(o);
  });
  const apply = () => dashFilter(filter.value, states.value);
  filter.addEventListener("input", apply);
  states.addEventListener("change", apply);
  filterBox.append(filter, states);
  box.append(meta, tools, dashTiles(D, colours));
  // THE BOARD - which extra charts the Overview shows - beside the charts it adds.
  const boardRow = el("div", "d-tools d-board-pick");
  boardRow.append(el("span", "d-seg-label", "Extra charts"), pick);
  if ((D.notRead || []).length) {
    const nr = el("div", "d-notread");
    nr.append(el("strong", null, "Not read from the model: "));
    nr.append(el("span", null, D.notRead.join(" · ")));
    box.append(nr);
  }
  if ((D.capped || []).length) {
    const cut = el("div", "d-notread");
    cut.append(el("strong", null, "Lists cut short: "));
    cut.append(el("span", null, D.capped.join(" · ")));
    box.append(cut);
  }
  if (D.since) box.append(dashSince(D.since));
  const charts = el("div", "d-charts");
  (D.charts || []).forEach(c => charts.append(dashChart(c)));
  box.append(charts, boardRow);
  if (D.board) box.append(dashBoard(D.board));
  // PARAMETERS: which parameters are filled, and colour the view by one.
  const paramBox = el("section", "d-param-pick");
  paramBox.append(el("h3", "d-sub", "Check parameters are filled"));
  const prow = el("div", "d-tools");
  prow.append(params, check);
  paramBox.append(prow, el("p", "muted small", "Type the parameters as Revit shows them, commas between - Mark, Fire Rating. " +
    "Heron counts, per category, how many elements have each one filled, left empty, or do not have it at all."));
  below.append(paramBox);
  if (D.fill) below.append(dashFill(D.fill, colours));
  if (!D.demo) below.append(dashColourBox());
  // ISSUES: the search sits with the rows it searches.
  below.append(filterBox, dashLook(D, colours));
  const legend = el("ul", "d-legend");
  (D.states || []).forEach(s => {
    const li = el("li");
    const sw = el("i", "d-swatch");
    sw.style.background = dashColour(s.colour, "#0f0f108c");
    li.append(sw, el("span", null, s.means));
    legend.append(li);
  });
  below.append(legend);
  dash3dControls(D);
}

// The 3D view's controls (docs/40 s21.13). The canvas lives in #d-3d, outside
// what each redraw replaces, so turning the model survives a Refresh; these
// buttons, the legend and the picked element go in #d-box2.
let dashPicked = null;
let dashPickScope = null;   // the document and 3D read dashPicked was picked on
let dashRooms = true;

function dash3dControls(D) {
  const box = $("d-box2");
  // The canvas keeps its WebGL drawing across redraws: park it beside the box
  // before the box is emptied, then put it back under the 3D view's buttons.
  const canvasBox = $("d-3d");
  if (canvasBox && box.contains(canvasBox)) box.after(canvasBox);
  box.replaceChildren();
  if (!D) return;
  const sec = el("section", "d-3d-tools");
  sec.append(el("h3", "d-sub", "3D view"));
  const row = el("div", "d-tools");
  const said = el("p", "result");
  said.id = "d-3d-said";
  said.setAttribute("role", "status");
  const load = (whole, button) => async () => {
    if (dashBusy) return;
    dashBusy = true;
    const restoreButtons = holdButtons("#dashboard button");
    said.className = "result";
    said.textContent = "Reading the model's shapes in Revit… a big model can take a minute.";
    try {
      const res = await fetch("/api/dashboard/load3d", {
        method: "POST",
        headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
        credentials: "same-origin",
        body: JSON.stringify({ whole: whole, rooms: !!(roomsBox && roomsBox.checked) }),
      });
      const answer = await res.json();
      said.className = answer.ok ? "result ok" : "result failed";
      said.textContent = answer.said || answer.error || (answer.ok ? "Read." : "Not read.");
    } catch (e) {
      said.className = "result failed";
      said.textContent = "The page could not reach Heron. Nothing was read.";
    }
    const kept = { cls: said.className, text: said.textContent };
    restoreButtons();
    dashBusy = false;
    dashShown = null;
    await dashboard_();
    const after = $("d-3d-said");
    if (after) { after.className = kept.cls; after.textContent = kept.text; }
  };
  const active = el("button", "btn-lite", D.view3d ? "Read again - active 3D view" : "Load 3D - active 3D view");
  active.type = "button";
  active.title = "Read the shapes of what Revit's active 3D view shows - section box and hidden elements respected. Nothing in the model changes";
  active.addEventListener("click", load(false, active));
  const whole = el("button", "btn-lite", "Load 3D - whole model");
  whole.type = "button";
  whole.title = "Read the shapes of the whole model, coarse - slower on a big model. Nothing in the model changes";
  whole.addEventListener("click", load(true, whole));
  // ROOMS AS VOLUMES (docs/40 s21.18): asked for with the read, drawn see-through.
  const roomsLabel = el("label", "d-check");
  const roomsBox = el("input");
  roomsBox.type = "checkbox";
  roomsBox.checked = dashRooms;
  roomsBox.addEventListener("change", () => { dashRooms = roomsBox.checked; });
  roomsLabel.title = "Read placed rooms and spaces too, and draw them as see-through volumes. Nothing in the model changes";
  roomsLabel.append(roomsBox, el("span", null, "Rooms and spaces as volumes"));
  row.append(active, whole, roomsLabel);
  if (D.view3d) {
    const clear = el("button", "btn-lite", "Clear highlight");
    clear.type = "button";
    clear.addEventListener("click", () => { if (window.HeronModel3D) window.HeronModel3D.highlight(null); });
    row.append(clear);
  }
  row.append(said);
  sec.append(row);
  // A VIEWER'S LAYOUT (docs/40 s21.20): the drawing takes the room, its controls
  // sit in a panel beside it - colour, categories, what was picked.
  const layout = el("div", "d-3d-layout");
  const side = el("aside", "d-3d-side");
  const facts = [];
  if (canvasBox) layout.append(canvasBox);
  layout.append(side);
  sec.append(layout);
  if (D.demo) {
    side.append(el("p", "muted small", "The DEMO has no shapes - ask the chat for a model dashboard to read your model, then load the 3D view."));
  } else if (!D.view3d) {
    side.append(el("p", "muted small", "Drag to turn, right-drag (or Shift) to pan, wheel to zoom, click an element to see what it is. " +
      "Open a 3D view in Revit first; a section box keeps the read small."));
  } else {
    const V = D.view3d;
    facts.push(el("p", "muted small", (V.scope || "") + " · " + num(V.drawn, 0) + " element(s), " + num(V.triangles, 0) +
      " triangle(s)" + (V.leftOut ? " · " + num(V.leftOut, 0) + " left out - " +
        (V.stopped === "time" ? "the read stopped itself before Revit's time limit" : "the triangle limit") : "") +
      (V.noGeometry ? " · " + num(V.noGeometry, 0) + " with nothing to draw" : "")));
    ((V.notRead || []).concat(V.capped || [])).forEach(n => facts.push(el("p", "d-notread", n)));
    // COLOUR BY (docs/40 s21.18): category, or each face's material with the
    // shading colour Revit's Shaded view uses. Both arrive from the brain.
    const by = el("div", "d-seg");
    by.setAttribute("role", "group");
    by.setAttribute("aria-label", "Colour the 3D view by");
    by.append(el("span", "d-seg-label", "Colour by"));
    const byCat = el("button", "d-seg-btn", "Category");
    const byMat = el("button", "d-seg-btn", "Material");
    [byCat, byMat].forEach(b => { b.type = "button"; });
    byMat.disabled = !V.hasMaterials;
    byMat.title = V.hasMaterials ? "Each face in its material's shading colour - as Revit's Shaded view shows it"
      : "This read has no materials - press Read again (the add-in needs this release of Heron)";
    byCat.addEventListener("click", () => { if (window.HeronModel3D) window.HeronModel3D.setMode("category"); });
    byMat.addEventListener("click", () => { if (window.HeronModel3D) window.HeronModel3D.setMode("material"); });
    by.append(byCat, byMat);
    side.append(by);
    const matBox = el("div", "d-matlegend");
    const matList = el("ul", "d-legend");
    (V.materialLegend || []).forEach(m => {
      const li = el("li");
      const sw = el("i", "d-swatch");
      sw.style.background = dashColour(m.colour, "#c9c9c9");
      li.title = m.name + (m.transparency ? " - " + m.transparency + "% transparent" : "");
      li.append(sw, el("span", null, m.name + (m.transparency ? " (see-through)" : "")));
      matList.append(li);
    });
    matBox.append(matList);
    if (V.materialsMore) matBox.append(el("p", "muted small", "… and " + num(V.materialsMore, 0) + " more material(s)."));
    if (V.unknownTriangles) matBox.append(el("p", "muted small", "Grey: faces with no material Heron could read a colour from."));
    side.append(matBox);
    // The legend is also the 3D view's category switch (docs/40 s21.17): a
    // click hides or shows that category on the page, Only shows it alone.
    // Nothing is read from Revit and nothing in Revit changes.
    side.append(el("h4", "d-side-title", "Categories"), el("p", "muted small", "Click one to hide or show it; Only shows it alone."));
    const legend = el("ul", "d-legend d-legend-switch");
    const names = (V.legend || []).map(c => c.name);
    const hiddenNow = () => new Set(window.HeronModel3D ? window.HeronModel3D.hidden() : []);
    const paint = () => {
      const m = window.HeronModel3D ? window.HeronModel3D.mode() : "category";
      byCat.setAttribute("aria-pressed", m === "category" ? "true" : "false");
      byMat.setAttribute("aria-pressed", m === "material" ? "true" : "false");
      matBox.hidden = m !== "material";
      const off = hiddenNow();
      legend.querySelectorAll("button.d-cat").forEach(b => {
        const on = !off.has(b.dataset.name);
        b.setAttribute("aria-pressed", on ? "true" : "false");
        b.classList.toggle("d-cat-off", !on);
      });
      all.hidden = off.size === 0;
    };
    (V.legend || []).forEach(c => {
      const li = el("li");
      const sw = el("i", "d-swatch");
      sw.style.background = dashColour(c.colour, "#9e9e9e");
      const b = el("button", "d-cat");
      b.type = "button";
      b.dataset.name = c.name;
      b.title = "Hide or show " + c.name + " in the 3D view";
      b.append(sw, el("span", null, c.name + " (" + num(c.count, 0) + ")" + (c.volume ? " · see-through" : "")));
      b.addEventListener("click", () => {
        if (!window.HeronModel3D) return;
        const off = hiddenNow();
        if (off.has(c.name)) off.delete(c.name); else off.add(c.name);
        window.HeronModel3D.setHidden([...off]);
      });
      const only = el("button", "d-cat-only", "Only");
      only.type = "button";
      only.title = "Show only " + c.name + " in the 3D view";
      only.addEventListener("click", () => {
        if (window.HeronModel3D) window.HeronModel3D.setHidden(names.filter(n => n !== c.name));
      });
      li.append(b, only);
      legend.append(li);
    });
    const all = el("button", "btn-lite", "Show all categories");
    all.type = "button";
    all.addEventListener("click", () => { if (window.HeronModel3D) window.HeronModel3D.setHidden([]); });
    if (window.HeronModel3D) window.HeronModel3D.onTools(paint);
    const picked = el("div", "d-picked");
    picked.id = "d-picked";
    side.append(legend, all, el("h4", "d-side-title", "Picked"), picked);
    facts.forEach(n => side.append(n));
    paint();
  }
  box.append(sec);
  dashPick(dashPicked);
}

// What a click in the 3D view picked - its id and category, and Select in Revit
// by that id (the panel checks the id is one its own 3D read found).
function dashPick(p) {
  dashPicked = p;
  const box = $("d-picked");
  if (!box) return;
  box.replaceChildren();
  if (!p) {
    box.append(el("span", "muted small", "Click an element in the 3D view to see what it is."));
    return;
  }
  box.append(el("span", null, p.category + " · element " + p.id + " "));
  const sel = el("button", "btn-lite", "Select in Revit");
  sel.type = "button";
  sel.addEventListener("click", () => dashShow("select", null, sel, null, p.id));
  const copy = el("button", "btn-lite", "Copy ID");
  copy.type = "button";
  copy.addEventListener("click", () => copyIds([p.id], copy));
  box.append(sel, copy);
  if (window.HeronModel3D) window.HeronModel3D.highlight([p.id]);
}

// THE MODEL HAS CHANGED (D-147): the add-in counts every committed change to
// the model in front and writes the count to its live file; the panel kept the
// count at its read. Higher now, same model - the note shows. Nothing is read
// from Revit for it, and nothing is refreshed by itself.
let dashLast = null;

function dashChanged(state) {
  const note = $("d-changed");
  if (!note) return;
  const r = state && state.revit;
  const now = r && typeof r.changes === "number" ? r.changes : null;
  const was = dashLast && typeof dashLast.changes_at_read === "number" ? dashLast.changes_at_read : null;
  const same = r && r.document && dashLast && (r.document.title || "") === (dashLast.document || "");
  note.hidden = !(now != null && was != null && same && now > was && !dashLast.demo);
}

async function dashboard_() {
  if (dashBusy) return;
  try {
    const res = await fetch("/api/dashboard", { headers: HEADER, credentials: "same-origin" });
    if (!res.ok) return;
    const D = (await res.json()).dashboard;
    dashLast = D;
    const key = D ? D.at + "/" + (D.document || "") + "/" + (D.busy ? "b" : "") + "/" +
                    ((D.view3d && D.view3d.key) || "") : "none";
    if (key === dashShown) return;
    dashShown = key;
    // A PICK BELONGS TO THE MODEL AND 3D READ IT WAS MADE ON: another document, or
    // another 3D read, and the old element id and its Select in Revit go
    // (FRAGMENT-ISSUES 5b-2104).
    const pickScope = D ? (D.document || "") + "/" + ((D.view3d && D.view3d.key) || "") : "none";
    if (pickScope !== dashPickScope) dashPicked = null;
    dashPickScope = pickScope;
    renderDashboard(D);
    if (!D) dash3dControls(null);
    if (window.HeronModel3D) window.HeronModel3D.update($("d-3d"), D && D.view3d ? D.view3d.key : null, dashPick);
  } catch (e) { /* the state poll reports a closed page */ }
}

// ---------------------------------------------------------------- QA checklist
// The QA Checklist workspace (docs/50). The saved checklists and every row of
// a run - its words, rule, value, result and colour - were made by Heron's
// brain; the page draws them, sends the name of the checklist to run, and a
// row's number for Select in Revit. Model text goes on the page with
// textContent only. A run only reads the model.

let qaShown = null;
let qaBusy = false;
let qaPick = "";
let qaSaid = { cls: "result", text: "" };

async function qaPost(path, body, waiting) {
  qaSaid = { cls: "result", text: waiting };
  const said = $("q-said");
  if (said) { said.className = qaSaid.cls; said.textContent = qaSaid.text; }
  try {
    const res = await fetch(path, {
      method: "POST",
      headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
      credentials: "same-origin",
      body: JSON.stringify(body),
    });
    const answer = await res.json();
    qaSaid = { cls: answer.ok ? "result ok" : "result failed",
               text: answer.said || answer.error || (answer.ok ? "Done." : "Not done.") };
  } catch (e) {
    qaSaid = { cls: "result failed", text: "The page could not reach Heron. Nothing was read or changed." };
  }
  const after = $("q-said");
  if (after) { after.className = qaSaid.cls; after.textContent = qaSaid.text; }
}

async function qaRun(name) {
  if (qaBusy || !name) return;
  qaBusy = true;
  document.querySelectorAll("#qa .q-run").forEach(b => { b.disabled = true; });
  await qaPost("/api/checklist/run", { name: name }, "Running the checks in Revit, one read at a time…");
  qaBusy = false;
  qaShown = null;
  await checklist_();
}

// A failing check's Select in Revit - the Model Dashboard's own route. The page
// sends the row's number, never ids: Heron uses the ids its own run found.
async function qaSelect(row, run) {
  if (qaBusy) return;
  qaBusy = true;
  const restoreButtons = holdButtons("#qa button");
  await qaPost("/api/checklist/show", { action: "select", row: row, run: run }, "Asking Revit…");
  restoreButtons();
  qaBusy = false;
}

// The CSV is made here, from what the brain sent - nothing is read from Revit
// and nothing leaves this PC. A cell starting with = + - @ is prefixed with a
// quote mark, as the dashboard's is, so a spreadsheet never runs model text.
function qaCsv(R) {
  const cell = v => {
    let t = v == null ? "" : String(v);
    if (/^[=+\-@\t\r]/.test(t)) t = "'" + t;
    return '"' + t.replace(/"/g, '""') + '"';
  };
  // "Since last run" is never blank for a check: NOT COMPARED and "met both
  // times" are two different things (row 5b-1617), and "Compared with" is the
  // run's own sentence - which run it was compared with, or why it was not.
  const compared = (R.history || {}).said || "";
  const lines = [["#", "Check", "Capability", "Rule", "Value", "Result", "Coverage", "Since last run",
                  "Compared with", "Severity", "Clause", "Why", "To fix", "Element ids"].map(cell).join(",")];
  (R.rows || []).forEach(r => lines.push([r.n, r.sentence, r.capability, r.rule, r.shown, r.label,
                                           r.coverageShown || "", qaSince(r), compared,
                                           r.severity || "", r.clause || "",
                                           [r.why, r.changeWhy].filter(Boolean).join(" "), r.advice || "",
                                           (r.ids || []).join(";")].map(cell).join(",")));
  const blob = new Blob(["﻿" + lines.join("\r\n")], { type: "text/csv;charset=utf-8" });
  const a = el("a");
  a.href = URL.createObjectURL(blob);
  const name = String(R.name || "checklist").replace(/[^A-Za-z0-9 _.-]+/g, "_").slice(0, 60);
  a.download = "Heron QA checklist - " + name + " - " + String(R.at || "").replace(/:/g, "") + ".csv";
  document.body.append(a);
  a.click();
  setTimeout(() => { URL.revokeObjectURL(a.href); a.remove(); }, 1000);
}

function qaBadge(state, label) {
  const cls = state === "pass" ? "ok" : state === "fail" ? "fail" : "warn";
  return el("span", "badge " + cls, label);
}

// What changed since the last run on this model - the brain's words and key;
// the page only picks the badge's colour: new is a failure, fixed a pass, and
// still open or not compared need a look. A row the brain compared and found
// unchanged has no label, and reads "met both times" in words - never a dash
// a row that was not compared at all could also show (row 5b-1617).
const QA_SAME = "met both times";

function qaSince(r) {
  if (r.changeLabel) return r.changeLabel;
  return r.change === "" && r.state === "pass" ? QA_SAME : "";
}

function qaChange(r, why) {
  if (!r.changeLabel) return el("span", "muted small", qaSince(r));
  const cls = r.change === "new" ? "fail" : r.change === "fixed" ? "ok" : "warn";
  const badge = el("span", "badge " + cls, r.changeLabel);
  if (r.changeWhy || why) badge.title = r.changeWhy || why;
  return badge;
}

function qaResult(R) {
  const sec = el("section", "q-result");
  const colours = {};
  (R.states || []).forEach(s => { colours[s.key] = s.colour; });
  const meta = el("div", "q-meta");
  [["Checklist", R.name || "—"], ["Model", R.document || "—"], ["Run at", R.at || "—"]].forEach(([k, v]) => {
    const item = el("span", "q-meta-item");
    item.append(el("span", "q-meta-label", k), el("span", "q-meta-value", v));
    meta.append(item);
  });
  sec.append(meta);
  const sum = el("p", "q-sum");
  (R.states || []).forEach(s => {
    const chip = el("span", "q-chip");
    chip.style.borderLeftColor = dashColour(s.colour, "#0f0f108c");
    chip.title = s.means;
    chip.append(el("b", null, num((R.counts || {})[s.key] || 0, 0)), el("span", null, " " + s.label));
    sum.append(chip);
  });
  // COVERAGE BESIDE THE COUNTS (D-165): how many checks the run decided, of
  // how many - the brain's numbers, so a run that decided little never reads
  // as a clean one.
  if (R.coverage) {
    const cov = el("span", "q-chip");
    cov.title = R.coverage.said || "";
    cov.append(el("b", null, num(R.coverage.checked || 0, 0) + " of " + num(R.coverage.applicable || 0, 0)),
               el("span", null, " decided"));
    sum.append(cov);
  }
  sec.append(sum, el("p", "muted small", R.said || ""));
  if (R.running) sec.append(el("p", "q-running", "Running - the rows below are the checks done so far."));
  (R.findings || []).forEach(f => sec.append(el("p", "q-finding", f)));
  const table = el("table", "q-table");
  const head = el("tr");
  ["#", "Check", "Rule", "Value", "Result", "Since last run", "Why", ""].forEach(t => head.append(el("th", null, t)));
  const thead = el("thead");
  thead.append(head);
  const body = el("tbody");
  (R.rows || []).forEach(r => {
    const tr = el("tr");
    tr.dataset.state = r.state;
    const first = el("td", "q-num", r.n);
    first.style.borderLeftColor = dashColour(colours[r.state], "#0f0f108c");
    const check = el("td", "q-check");
    check.append(el("span", null, r.sentence));
    check.append(el("span", "q-cap", r.capability));
    if ((r.selection || []).length) check.append(el("span", "q-cap", "reads the selection in Revit"));
    if (r.coverageShown) check.append(el("span", "q-cap", "Coverage: " + r.coverageShown));
    if (r.severity) check.append(el("span", "q-cap", "Severity: " + r.severity));
    if (r.clause) check.append(el("span", "q-cap", "Clause: " + r.clause));
    const result = el("td");
    result.append(qaBadge(r.state, r.label));
    const change = el("td");
    change.append(qaChange(r, (R.history || {}).said));
    const why = el("td", "q-why");
    if (r.why) why.append(el("span", null, r.why));
    if (r.changeWhy) why.append(el("span", "q-cap", r.changeWhy));
    if (r.advice && r.state === "fail") why.append(el("span", "q-cap", "To fix: " + r.advice));
    const tools = el("td", "q-tools-cell");
    if (r.select && (r.ids || []).length) {
      const sel = el("button", "btn-lite", r.select);
      sel.type = "button";
      sel.title = r.select + " - the failing element(s) of this check, selected in Revit; nothing in the model changes";
      sel.addEventListener("click", () => qaSelect(r.n, R.run));
      const copy = el("button", "btn-lite", "Copy " + r.ids.length + " ID(s)");
      copy.type = "button";
      copy.title = "Copy the element ids for Manage > Inquiry > Select by ID in Revit";
      copy.addEventListener("click", () => copyIds(r.ids, copy));
      tools.append(sel, copy);
    }
    tr.append(first, check, el("td", "q-rule", r.rule), el("td", "q-num", r.shown), result,
              change, why, tools);
    body.append(tr);
  });
  table.append(thead, body);
  sec.append(table);
  const legend = el("ul", "q-legend");
  (R.states || []).forEach(s => {
    const li = el("li");
    li.append(qaBadge(s.key, s.label), el("span", null, " " + s.means));
    legend.append(li);
  });
  (R.changes || []).forEach(c => {
    const li = el("li");
    li.append(qaChange({ change: c.key, changeLabel: c.label }), el("span", null, " " + c.means));
    legend.append(li);
  });
  if ((R.changes || []).length) {
    const same = el("li");
    same.append(el("span", "muted small", QA_SAME),
                el("span", null, " compared with the last run on this model, and met the value checked both times"));
    legend.append(same);
  }
  sec.append(legend);
  return sec;
}

function qaLists(C) {
  const sec = el("section", "q-lists");
  sec.append(el("h3", "q-sub", "Saved checklists"));
  const list = el("ul", "q-list");
  (C.lists || []).forEach(l => {
    const li = el("li");
    const more = el("details");
    more.append(el("summary", null, l.name + " - " + l.checks + " check(s)" + (l.description ? ": " + l.description : "")));
    const ol = el("ol");
    (l.sentences || []).forEach(t => ol.append(el("li", null, t)));
    more.append(ol);
    li.append(more);
    list.append(li);
  });
  sec.append(list);
  return sec;
}

function renderChecklist(C) {
  const box = $("q-box");
  box.replaceChildren();
  const has = !!C && ((C.lists || []).length > 0 || !!C.result);
  $("q-empty").hidden = has;
  if (!has) return;
  const tools = el("div", "q-tools");
  const pick = el("select", "q-pick");
  pick.setAttribute("aria-label", "Checklist to run");
  (C.lists || []).forEach(l => {
    const o = el("option", null, l.name + " (" + l.checks + ")");
    o.value = l.name;
    pick.append(o);
  });
  if (!qaPick && C.result) qaPick = C.result.name || "";
  if ((C.lists || []).some(l => l.name === qaPick)) pick.value = qaPick;
  else if ((C.lists || []).length) qaPick = pick.value;
  pick.addEventListener("change", () => { qaPick = pick.value; });
  const run = el("button", "btn q-run", C.busy || qaBusy ? (C.busyWith === "chat" ? "Running from the chat…" : "Running…") : "Run");
  run.type = "button";
  run.disabled = !!(C.busy || qaBusy) || !(C.lists || []).length;
  run.title = "Run every check of this checklist on the model in Revit, one read at a time - nothing in it changes";
  run.addEventListener("click", () => qaRun(pick.value));
  const said = el("p", qaSaid.cls, qaSaid.text);
  said.id = "q-said";
  said.setAttribute("role", "status");
  said.setAttribute("aria-live", "polite");
  tools.append(pick, run);
  if (C.result && !C.result.running) {
    const print = el("button", "btn-lite", "Print / PDF");
    print.type = "button";
    print.title = "Print the results, or choose Save as PDF in the print window";
    print.addEventListener("click", () => {
      document.body.classList.add("printing-qa");
      window.print();
      document.body.classList.remove("printing-qa");
    });
    const csv = el("button", "btn-lite", "Download CSV");
    csv.type = "button";
    csv.title = "The results as a spreadsheet file - made on this PC";
    csv.addEventListener("click", () => qaCsv(C.result));
    tools.append(print, csv);
  }
  tools.append(said);
  box.append(tools);
  if ((C.broken || []).length) box.append(el("p", "q-broken", "Could not read these saved files: " + C.broken.join(", ")));
  if (C.result) box.append(qaResult(C.result));
  if ((C.lists || []).length) box.append(qaLists(C));
}

// THE FAILING IDS COME ONCE PER FINISHED RUN (row 5b-1624). The page keeps
// the ids of the run it shows and names that run's token on the poll; Heron
// then leaves them out and says so (idsHeld), and the page puts its own back.
let qaIds = null;

function qaKeepIds(R) {
  if (!R || !R.run) return;
  if (R.idsHeld) {
    if (qaIds && qaIds.run === R.run) (R.rows || []).forEach(r => { r.ids = qaIds.rows[r.n] || []; });
    return;
  }
  const rows = {};
  (R.rows || []).forEach(r => { if ((r.ids || []).length) rows[r.n] = r.ids; });
  qaIds = { run: R.run, done: !R.running, rows: rows };
}

async function checklist_() {
  try {
    const have = qaIds && qaIds.done ? "?have=" + encodeURIComponent(qaIds.run) : "";
    const res = await fetch("/api/checklist" + have, { headers: HEADER, credentials: "same-origin" });
    if (!res.ok) return;
    const C = (await res.json()).checklist;
    const R = C && C.result;
    qaKeepIds(R);
    const key = C ? JSON.stringify([(C.lists || []).map(l => [l.name, l.checks, l.description]), C.broken, C.busy,
                                    C.busyWith, R ? [R.run, R.at, R.name, R.running, (R.rows || []).length] : null]) : "none";
    if (key === qaShown) return;
    qaShown = key;
    renderChecklist(C);
  } catch (e) { /* the state poll reports a closed page */ }
}

// ---------------------------------------------------------------- sprinkler
// The Sprinkler panel (docs/46 section 7). Every number, question, offer and
// colour on it was worked out by Heron's brain; the page only shows them,
// collects typed inputs and ticks, and posts them back. Model text goes on
// the page with textContent only. Nothing here writes to Revit.

let sprinklerShown = null;
let sprinklerBusy = false;

async function sprinklerPost(path, body, said, keep) {
  sprinklerBusy = true;
  const restoreButtons = holdButtons("#sprinkler button");
  said.className = "result";
  said.textContent = (path.endsWith("report") && body && body.ask)
    ? "Choose where to save the sheet in the folder window that opened - look behind this page if you cannot see it…"
    : "Working…";
  let answer = null;
  try {
    const res = await fetch(path, {
      method: "POST",
      headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
      credentials: "same-origin",
      body: JSON.stringify(body || {}),
    });
    answer = await res.json();
    said.className = answer.ok ? "result ok" : "result failed";
    said.textContent = answer.said || answer.error || (answer.ok ? "Done." : "Not done.");
  } catch (e) {
    said.className = "result failed";
    said.textContent = "The page could not reach Heron. Nothing was changed.";
  }
  sprinklerBusy = false;
  restoreButtons();             // the tabs and the 3D view's buttons are not drawn again below
  // Suggest changes only the ticks on the page: the panel is not redrawn, so
  // what the modeller typed and ticked stays as it is.
  if (keep) return answer;
  sprinklerShown = null;
  await sprinkler_();
  const after = $("k-said");
  if (after && said.textContent) { after.className = said.className; after.textContent = said.textContent; }
  return answer;
}

// The inputs as the page holds them while the modeller types: plain values,
// and "" for a field emptied on purpose (the brain then asks it again).
function sprinklerState(S) {
  const inputs = S.inputs || {};
  const plain = part => {
    const out = {};
    Object.entries(inputs[part] || {}).forEach(([k, v]) => { out[k] = valueOf(v); });
    return out;
  };
  const deep = v => JSON.parse(JSON.stringify(v || {}));
  return { criteria: plain("criteria"), k: plain("k"), fittings: plain("fittings"),
           standards: Object.assign({}, inputs.standards || {}),
           spacing: deep(inputs.spacing), water: deep(inputs.water),
           operating: (inputs.operating || []).slice(), suggested: (inputs.suggested || []).slice(),
           source: inputs.source || S.source || null };
}

function typed(input, put) {
  input.addEventListener("input", () => {
    const raw = input.value.trim();
    put(raw === "" ? "" : (isNaN(Number(raw)) ? raw : Number(raw)));
  });
}

function sprinklerField(value, label, put) {
  const input = el("input");
  input.type = "text";
  input.value = value == null ? "" : String(value);
  input.setAttribute("aria-label", label);
  typed(input, put);
  return input;
}

function offerFor(S, name) {
  const a = (S.asked || []).find(x => x.input === name);
  return a ? (a.offer || "") : "";
}

function sprinklerTable(head, rows) {
  const scroll = el("div", "l-scroll");
  const tbl = el("table", "l-table");
  const tr = el("tr");
  head.forEach(h => tr.append(el("th", null, h)));
  tbl.append(tr);
  rows.forEach(r => {
    const row = el("tr");
    r.forEach(c => { const td = el("td"); if (c instanceof Node) td.append(c); else td.textContent = c == null ? "—" : String(c); row.append(td); });
    tbl.append(row);
  });
  scroll.append(tbl);
  return scroll;
}

function sprinklerSteps(S, state, said) {
  const solved = S.status === "ok";
  const steps = el("ol", "l-steps");
  const step = (n, title, text, done, current, controls) => {
    const li = el("li", "l-step" + (done ? " done" : "") + (current ? " current" : ""));
    const mark = el("span", "l-step-n");
    if (done) mark.append(icon(ICONS.check)); else mark.textContent = String(n);
    const t = el("div", "l-step-text");
    t.append(el("span", "l-step-title", title), el("span", "l-step-state", text));
    const act = el("div", "l-step-act");
    controls.filter(Boolean).forEach(c => act.append(c));
    li.append(mark, t, act);
    steps.append(li);
  };
  const calc = button("Calculate", "btn-lite", ICONS.refresh,
    "Solves the system with the inputs below. Nothing in Revit changes.");
  calc.addEventListener("click", () => sprinklerPost("/api/sprinkler/calculate", state, said));
  step(1, "Calculate", solved ? "Solved - " + (state.operating || []).length + " heads in the remote area"
       : ((S.asked || []).length ? (S.asked || []).length + " thing(s) to answer below" : "Press Calculate"),
       solved, !solved, [calc]);
  const sure = button(S.confirmed ? "Confirmed" : "The network is right", "btn-lite", ICONS.eye,
    "I have looked at the 3D view, the checks and the K-factors, and the system is right.");
  sure.disabled = !solved || !!S.confirmed;
  sure.addEventListener("click", () => {
    if (confirm("Confirm that the pipes and heads in the 3D view, and the K-factors, are the system's? " +
                "The sheet stops being a draft.")) sprinklerPost("/api/sprinkler/confirm", {}, said);
  });
  step(2, "Check the network", S.confirmed ? "Confirmed - the sheet is final" : "Look at the 3D view and the checks, then confirm",
       !!S.confirmed, solved && !S.confirmed, [sure]);
  const report = button("Report…", "btn-lite", ICONS.file,
    "Asks where to save it, then writes the hydraulic calculation sheet - HTML, PDF and CSV. Nothing in Revit changes.");
  report.disabled = !solved;
  report.addEventListener("click", () => sprinklerPost("/api/sprinkler/report", { ask: true }, said));
  const opens = [];
  if (S.report && S.report.token) {
    [["html", "Open sheet"], ["pdf", "Open PDF"]].forEach(([kind, label]) => {
      if (!S.report[kind]) return;
      const a = el("a", "btn-lite");
      a.append(icon(ICONS.open), document.createTextNode(label));
      a.href = "/report/" + encodeURIComponent(S.report.token) + "/" + kind;
      a.target = "_blank";
      a.rel = "noopener";
      opens.push(a);
    });
  }
  step(3, "Report", S.report ? "Saved in " + (S.report.folder || "the usual place")
       : (S.confirmed ? "Write the calculation sheet" : "A draft until the network is confirmed"),
       !!S.report, !!S.confirmed && !S.report, [report].concat(opens));
  return steps;
}

function sprinklerFigures(S) {
  const d = (S.answer && S.answer.data) || {};
  const wrap = el("div", "l-figures");
  const fig = (cls, label, value, unit, subText) => {
    const box = el("div", "l-fig " + cls);
    const v = el("div", "l-fig-value");
    v.append(el("span", "l-fig-num", value), el("span", "l-fig-unit", unit));
    box.append(el("div", "l-fig-label", label), v, el("div", "l-fig-sub", subText));
    wrap.append(box);
  };
  fig("air", "Total demand", num(d.total_lpm, 1), "L/min", "sprinklers " + num(d.demand_lpm, 1) + " + hose " + num(d.hose_lpm, 0));
  fig("cool", "Pressure at the source", num(d.supply_bar, 3), "bar", "at " + (d.source || "—") + ", with device losses");
  fig("plain", "Governing head", d.governing || "—", "", "runs at exactly what it needs");
  if (d.supply) {
    const margin = d.supply.at_demand_bar - d.supply_bar;
    fig(margin < 0 ? "bad" : "plain", "Supply margin", num(margin, 3), "bar", "flow test gives " + num(d.supply.at_demand_bar, 3) + " bar at the demand");
  } else {
    fig("plain", "Supply margin", "—", "", "no flow test given");
  }
  return wrap;
}

function sprinklerChecks(S) {
  const list = (S.qa || []).map(f => [f.level, f.text]).concat(((S.answer && S.answer.checks) || []).map(c => [c[0], c[1]]));
  const wrap = el("section", "l-sec l-qa");
  const head = el("h3", null, "Checks");
  ["FAIL", "WARN", "OK", "INFO"].forEach(level => {
    const n = list.filter(f => f[0] === level).length;
    if (n) head.append(el("span", "badge " + level.toLowerCase(), n + " " + level));
  });
  wrap.append(head);
  const ul = el("ul", "l-qa-list");
  (S.refused || []).forEach(t => { const li = el("li", "qa-fail"); li.append(el("span", "badge fail", "NOT SOLVED"), el("span", "qa-text", t)); ul.append(li); });
  list.forEach(([level, text]) => {
    const li = el("li", "qa-" + String(level).toLowerCase());
    li.append(el("span", "badge " + String(level).toLowerCase(), level), el("span", "qa-text", text));
    ul.append(li);
  });
  wrap.append(ul);
  return wrap;
}

function sprinklerInputs(S, state) {
  const wrap = el("div");
  // The standard, once per project.
  const std = el("section", "l-sec");
  std.append(el("h3", null, "Standard"));
  std.append(sprinklerTable(["Which standard governs the sprinklers", "Your answer", "Offered"], [[
    "asked once and kept for the project",
    sprinklerField(state.standards.sprinkler_standard, "sprinkler standard", v => { state.standards.sprinkler_standard = v; }),
    offerFor(S, "standards.sprinkler_standard") || "kept for the project"]]));
  wrap.append(std);
  // The criteria.
  const crit = el("section", "l-sec");
  crit.append(el("h3", null, "Design criteria"));
  crit.append(sprinklerTable(["Criterion", "Unit", "Why", "Your value", "A standard offers"],
    (S.fields || []).map(([name, unit, why, required]) => [
      name + (required ? "" : " (optional)"), unit, why,
      sprinklerField(state.criteria[name], name, v => { state.criteria[name] = v; }),
      offerFor(S, "criteria." + name) || ""])));
  wrap.append(crit);
  // K per sprinkler type - confirmed, never taken from Revit's stored value.
  const k = el("section", "l-sec");
  k.append(el("h3", null, "Sprinkler K-factors - confirm each type"));
  k.append(sprinklerTable(["Type", "Heads", "Revit holds", "K (L/min/bar^0.5)"],
    Object.entries(S.types || {}).map(([key, t]) => [t.name, (t.heads || []).length,
      [t.parameter, t.connector == null ? null : "connector value " + t.connector + " (unit not known)"].filter(Boolean).join("; ") || "nothing",
      sprinklerField(state.k[key], "K of " + t.name, v => { state.k[key] = v; })])));
  wrap.append(k);
  // Fittings and valves.
  const f = el("section", "l-sec");
  f.append(el("h3", null, "Fittings and valves - equivalent length of one"));
  f.append(el("p", "small muted", "The chart Heron holds has few cells, so most rows are asked on the first run - that is expected. A figure is offered only where the chart holds it."));
  f.append(sprinklerTable(["Fitting", "Size", "Count", "Equivalent length (m)", "Offered"],
    Object.entries(S.fittings || {}).map(([key, row]) => [row.kind, row.size || "size not read", row.count,
      sprinklerField(state.fittings[key], "equivalent length of " + key, v => { state.fittings[key] = v; }),
      offerFor(S, "fittings." + key) || ""])));
  wrap.append(f);
  // Where the demand is reported.
  const src = el("section", "l-sec");
  src.append(el("h3", null, "Source - where the demand is reported"));
  const pick = el("select");
  pick.setAttribute("aria-label", "source");
  const none = el("option", null, "choose…"); none.value = ""; pick.append(none);
  (S.sources || []).forEach(c => { const o = el("option", null, c.id + " - " + c.what); o.value = c.id; pick.append(o); });
  pick.value = state.source || "";
  pick.addEventListener("change", () => { state.source = pick.value || null; });
  src.append(pick);
  wrap.append(src);
  return wrap;
}

function sprinklerRemote(S, state, said) {
  const sec = el("section", "l-sec");
  sec.append(el("h3", null, "Remote area - the heads that flow"));
  const heads = [];
  Object.values(S.types || {}).forEach(t => (t.heads || []).forEach(h => heads.push([h, t.name])));
  const count = el("p", "small muted");
  const boxes = new Map();
  const recount = () => { count.textContent = state.operating.length + " of " + heads.length + " heads ticked."; };
  const suggest = button("Suggest", "btn-lite", ICONS.refresh,
    "Ticks the heads farthest from the source along the pipe, as many as the design area holds. You check and change the ticks.");
  suggest.addEventListener("click", async () => {
    const got = await sprinklerPost("/api/sprinkler/suggest", state, said, true);
    if (got && got.ok) {
      state.operating = (got.heads || []).slice();
      state.suggested = (got.heads || []).slice();
      boxes.forEach((box, id) => { box.checked = state.operating.includes(id); });
      recount();
    }
  });
  sec.append(suggest, count);
  const grid = el("div", "l3d-ticks");
  heads.forEach(([id, name]) => {
    const lab = el("label", "l3d-tick");
    const box = el("input"); box.type = "checkbox"; box.checked = state.operating.includes(id);
    box.addEventListener("change", () => {
      state.operating = state.operating.filter(x => x !== id);
      if (box.checked) state.operating.push(id);
      recount();
    });
    boxes.set(id, box);
    lab.append(box, el("span", null, id + " · " + name));
    grid.append(lab);
  });
  sec.append(grid);
  recount();
  return sec;
}

// One place in a nested input map, made on the way: state.water.pump.rated_flow_lpm.
function put(root, path, value) {
  let here = root;
  path.slice(0, -1).forEach(k => { if (!here[k] || typeof here[k] !== "object") here[k] = {}; here = here[k]; });
  here[path[path.length - 1]] = value;
}
function got(root, path) {
  let here = root;
  for (const k of path) { if (!here || typeof here !== "object") return null; here = here[k]; }
  return here == null ? null : valueOf(here);
}

function statusBadge(status) {
  const level = { ok: "ok", fail: "fail", refused: "fail", asked: "warn", missing: "warn", warn: "warn", check: "warn" }[status] || "info";
  return el("span", "badge " + level, status || "—");
}

// Spacing: every Space with a head, its class, its branch angle and its result -
// all worked out in brain/ (heron_sprinkler_spacing). The page offers the
// classes the brain sent and the figures the brain offered.
function sprinklerSpacing(S, state) {
  const sp = S.spacing || {};
  const sec = el("section", "l-sec");
  sec.append(el("h3", null, "Spacing in each Space"));
  sec.append(el("p", "small muted", "Give each Space its hazard class - the engineer's, never assumed - and the limits of each class; then Calculate. A Space with no class is not checked."));
  if (sp.status === "not read" || sp.status === "refused") {
    sec.append(el("p", "small warn", sp.why || "The spacing was not checked."));
    return sec;
  }
  const rows = (sp.spaces || []).map(row => {
    const pick = el("select");
    pick.setAttribute("aria-label", "hazard class of " + row.label);
    const none = el("option", null, "not given"); none.value = ""; pick.append(none);
    (S.hazard_classes || []).forEach(c => { const o = el("option", null, c); o.value = c; pick.append(o); });
    pick.value = got(state.spacing, ["hazard", row.id]) || row.hazard || "";
    pick.addEventListener("change", () => put(state.spacing, ["hazard", row.id], pick.value));
    const angle = sprinklerField(got(state.spacing, ["angle_deg", row.id]), "branch angle of " + row.label,
                                 v => put(state.spacing, ["angle_deg", row.id], v));
    angle.placeholder = row.model_angle_deg == null ? "give it" : String(row.model_angle_deg);
    const read = row.model_angle_deg == null ? (row.model_angle_how || "no level pipe found")
      : row.model_angle_deg + "° - " + (row.model_angle_how || "");
    const why = el("div");
    if (row.why) why.append(el("div", null, row.why));
    (row.warns || []).filter(t => t !== row.why).forEach(t => why.append(el("div", "small warn", t)));
    if (row.farthest) why.append(el("div", "small muted", "Farthest from any head: " + row.farthest.distance_m.toFixed(2) +
      " m, at x " + row.farthest.x_m + " y " + row.farthest.y_m + " m in the model"));
    return [row.label, row.level || "—", (row.heads || []).length, pick, angle, statusBadge(row.status), why, read];
  });
  sec.append(sprinklerTable(["Space", "Level", "Heads", "Hazard class", "Branch lines (degrees)", "Result", "Why", "Branch lines read from the model"], rows));
  if ((sp.loose || []).length) sec.append(el("p", "small warn", "In no Space, so not checked: " + sp.loose.join(", ")));
  const classes = [...new Set(Object.values((state.spacing || {}).hazard || {}).filter(Boolean))];
  if (classes.length) {
    sec.append(el("h3", null, "Limits for each class"));
    const offer = (c, name) => ((S.spacing_offers || {})[c] || {})[name] || "";
    const lrows = [];
    classes.forEach(c => (S.spacing_fields || []).forEach(([name, unit, why, required]) => {
      lrows.push([c, why + (required ? "" : " (optional)"), unit,
                  sprinklerField(got(state.spacing, ["limits", c, name]), c + " " + name,
                                 v => put(state.spacing, ["limits", c, name], v)),
                  offer(c, name)]);
    }));
    sec.append(sprinklerTable(["Class", "Limit", "Unit", "Your value", "The standard offers"], lrows));
  }
  return sec;
}

// Fire water: the standpipes, hose reels, tank and pump, put together with the
// sprinkler demand in brain/ (heron_sprinkler_water). Each part's questions are the
// engine's own, sent by the brain.
function sprinklerWater(S, state) {
  const w = S.water || {};
  const sec = el("section", "l-sec");
  sec.append(el("h3", null, "Fire water - what the source must give"));
  sec.append(el("p", "small muted", "Tick what the fire water serves. A part not ticked is said on the sheet as not included. The pressure is the highest any included demand needs at the source; each part's path is not solved together with the others."));
  const total = w.total || {};
  if (w.status && w.status !== "not solved") {
    sec.append(sprinklerTable(["Total flow at the source", "Pressure the source must give"],
      [[num(total.flow_lpm, 1) + " L/min", num(total.pressure_bar, 3) + " bar"]]));
  } else {
    sec.append(el("p", "small muted", "Worked out once the sprinkler system is solved."));
  }
  (S.water_parts || []).forEach(([key, label]) => {
    const part = el("div", "l-sec");
    const head = el("h3", null, label);
    const answer = (w.parts || {})[key];
    if (answer) head.append(statusBadge(answer.status));
    part.append(head);
    const include = el("label", "l3d-tick");
    const box = el("input"); box.type = "checkbox"; box.checked = !!got(state.water, ["include", key]);
    box.addEventListener("change", () => put(state.water, ["include", key], box.checked));
    include.append(box, el("span", null, "Included"));
    part.append(include);
    if (key === "standpipe" || key === "hose_reels") {
      const same = el("label", "l3d-tick");
      const b2 = el("input"); b2.type = "checkbox"; b2.checked = !!got(state.water, ["simultaneous", key]);
      b2.addEventListener("change", () => put(state.water, ["simultaneous", key], b2.checked));
      same.append(b2, el("span", null, "Runs at the same time as the sprinklers"));
      part.append(same);
      if (key === "standpipe") part.append(el("p", "small muted", "The sprinkler hose allowance and a standpipe running at the same time may be the same water - Heron counts both; whether one serves for the other is the engineer's and the authority's call."));
    }
    const asked = name => (w.asked || []).find(a => a.input === "water." + key + "." + name);
    part.append(sprinklerTable(["Input", "Your value", "Unit", "Why", "Offered"],
      ((S.water_fields || {})[key] || []).map(f => [f.input + (f.required ? "" : " (optional)"),
        sprinklerField(got(state.water, [key, f.input]), label + " " + f.input,
                       v => put(state.water, [key, f.input], v)),
        f.unit, f.why, f.offer || (asked(f.input) || {}).offer || ""])));
    if (answer && answer.status === "ok") {
      (answer.results || []).forEach(r => part.append(el("p", "small", r[0] + ": " + r[1])));
      (answer.checks || []).forEach(c => {
        const p = el("p", "small");
        p.append(statusBadge(String(c[0]).toLowerCase() === "fail" ? "fail" : String(c[0]).toLowerCase()), document.createTextNode(" " + c[1]));
        part.append(p);
      });
    } else if (answer && answer.status === "refused") {
      part.append(el("p", "small warn", (answer.refused || []).join("; ")));
    }
    sec.append(part);
  });
  const once = (w.asked || []).filter(a => a.input.startsWith("standards."));
  if (once.length) {
    sec.append(el("h3", null, "Asked once for the project"));
    sec.append(sprinklerTable(["Input", "Your value", "Why", "Offered"], once.map(a => {
      const name = a.input.slice("standards.".length);
      return [name, sprinklerField(state.standards[name], name, v => { state.standards[name] = v; }),
              a.why || "", a.offer || ""];
    })));
  }
  (w.notes || []).forEach(t => sec.append(el("p", "small muted", t)));
  return sec;
}

function sprinklerResults(S) {
  const wrap = el("div");
  ((S.answer && S.answer.tables) || []).forEach(t => {
    const sec = el("section", "l-sec");
    sec.append(el("h3", null, t.title));
    sec.append(sprinklerTable(t.columns, t.rows));
    wrap.append(sec);
  });
  (S.notes || []).forEach(n => wrap.append(el("p", "small muted", n)));
  return wrap;
}

function renderSprinkler(S) {
  const box = $("k-box");
  const below = $("k-box2");
  box.replaceChildren();
  below.replaceChildren();
  $("k-empty").hidden = !!S;
  if (!S) return;
  const state = draftFor("sprinkler", [S.document, S.run_id, S.at].join("/"), () => sprinklerState(S));
  const said = el("p", "result");
  said.id = "k-said";
  said.setAttribute("role", "status");
  said.setAttribute("aria-live", "polite");
  const meta = el("div", "l-meta");
  [["System", (S.system && S.system.name) || "—"], ["Model", S.document || "—"],
   ["Read from Revit", S.read_at || S.at || "—"],
   ["Run", S.status === "ok" ? S.run_id : "not solved yet"]].forEach(([k, v]) => {
    const item = el("span", "l-meta-item");
    item.append(el("span", "l-meta-label", k), el("span", "l-meta-value", v));
    meta.append(item);
  });
  meta.append(el("span", "l-meta-note", "Calculate reads nothing from Revit, and nothing here writes to Revit."));
  box.append(meta, sprinklerSteps(S, state, said), said);
  if (S.status === "ok") box.append(sprinklerFigures(S));
  box.append(sprinklerChecks(S));
  if (S.has_view) box.append(el("h3", "l-3d-title", "3D - the pipes and heads the calculation solved"));
  below.append(sprinklerInputs(S, state), sprinklerRemote(S, state, said), sprinklerResults(S),
               sprinklerSpacing(S, state), sprinklerWater(S, state));
  said.after(draftNote("sprinkler", "Calculate"));
}

async function sprinkler_() {
  if (sprinklerBusy) return;
  if (document.activeElement && document.activeElement.closest && document.activeElement.closest("#sprinkler")) return;
  try {
    const res = await fetch("/api/sprinkler", { headers: HEADER, credentials: "same-origin" });
    if (!res.ok) return;
    const S = (await res.json()).sprinkler;
    const key = S ? (S.run_id || "") + "/" + S.at + "/" + (S.report ? "r" : "") + (S.confirmed ? "c" : "") : "none";
    if (key === sprinklerShown) return;
    sprinklerShown = key;
    renderSprinkler(S);
    if (window.HeronSprinkler3D) window.HeronSprinkler3D.update($("k-3d"), S && S.has_view ? (S.run_id || "") + "/" + S.at : null,
                                                                S ? (S.document || "") + "/" + S.read_at : null);
  } catch (e) { /* the state poll reports a closed page */ }
}

// --- The Sprinkler Layout panel (docs/47 s7). Every room's layout, status
// and plan comes from brain/ (heron_sprinkler_layout); the page holds the
// answers while they are typed and draws what it is given.

let layoutShown = null;
let layoutBusy = false;

async function layoutPost(path, body, said) {
  layoutBusy = true;
  const restoreButtons = holdButtons("#layout button");
  said.className = "result";
  said.textContent = path.endsWith("place") ? "Placing in Revit, then reading the rooms back…" : "Working…";
  let answer = null;
  try {
    const res = await fetch(path, {
      method: "POST",
      headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
      credentials: "same-origin",
      body: JSON.stringify(body || {}),
    });
    answer = await res.json();
    said.className = answer.ok ? "result ok" : "result failed";
    said.textContent = answer.said || answer.error || (answer.ok ? "Done." : "Not done.");
  } catch (e) {
    said.className = "result failed";
    said.textContent = path.endsWith("place")
      ? "The page lost Heron's answer. Look at Revit's undo list to see whether anything was placed."
      : "The page could not reach Heron. Nothing was changed.";
  }
  layoutBusy = false;
  restoreButtons();
  layoutShown = null;
  await layout_();
  const after = $("y-said");
  if (after && said.textContent) { after.className = said.className; after.textContent = said.textContent; }
  return answer;
}

function layoutState(Y) {
  const deep = v => JSON.parse(JSON.stringify(v || {}));
  const inputs = Y.inputs || {};
  const plainMap = m => { const out = {}; Object.entries(m || {}).forEach(([k, v]) => { out[k] = valueOf(v); }); return out; };
  const nested = m => { const out = {}; Object.entries(m || {}).forEach(([k, v]) => { out[k] = plainMap(v); }); return out; };
  return { standards: plainMap(inputs.standards), job: plainMap(inputs.job),
           limits: nested(inputs.limits), rooms: nested(deep(inputs.rooms)) };
}

// A room's plan, drawn to scale in SVG made here - the outline, its holes, the
// heads already there in grey, each new head green when it passed, red when not.
function layoutPlan(v) {
  const ns = document.querySelector("svg.ico").namespaceURI;
  const svg = document.createElementNS(ns, "svg");
  svg.setAttribute("class", "y-plan");
  svg.setAttribute("role", "img");
  if (!v || !v.outline || v.outline.length < 3) return svg;
  const xs = v.outline.map(p => p[0]), ys = v.outline.map(p => p[1]);
  const x0 = Math.min(...xs), x1 = Math.max(...xs), y0 = Math.min(...ys), y1 = Math.max(...ys);
  const span = Math.max(x1 - x0, y1 - y0, 1);
  const pad = span * 0.04;
  svg.setAttribute("viewBox", [x0 - pad, -(y1 + pad), (x1 - x0) + 2 * pad, (y1 - y0) + 2 * pad].join(" "));
  const r = span * 0.012;
  const poly = (pts, cls) => {
    const p = document.createElementNS(ns, "polygon");
    p.setAttribute("points", pts.map(q => q[0] + "," + (-q[1])).join(" "));
    p.setAttribute("class", cls);
    p.setAttribute("stroke-width", String(span * 0.004));
    svg.append(p);
  };
  poly(v.outline, "y-room");
  (v.holes || []).forEach(h => poly(h, "y-hole"));
  const dot = (x, y, cls, title) => {
    const c = document.createElementNS(ns, "circle");
    c.setAttribute("cx", String(x));
    c.setAttribute("cy", String(-y));
    c.setAttribute("r", String(r));
    c.setAttribute("class", cls);
    const t = document.createElementNS(ns, "title");
    t.textContent = title;
    c.append(t);
    svg.append(c);
  };
  (v.existing || []).forEach(p => dot(p[0], p[1], "y-old", "already in the model"));
  (v.points || []).forEach(p => dot(p[0], p[1], p[2] ? "y-ok" : "y-fail", p[2] ? "passes" : "breaks a limit"));
  return svg;
}

function layoutSteps(Y, state, said) {
  const steps = el("ol", "l-steps");
  const step = (n, title, text, done, current, controls) => {
    const li = el("li", "l-step" + (done ? " done" : "") + (current ? " current" : ""));
    const mark = el("span", "l-step-n");
    if (done) mark.append(icon(ICONS.check)); else mark.textContent = String(n);
    const t = el("div", "l-step-text");
    t.append(el("span", "l-step-title", title), el("span", "l-step-state", text));
    const act = el("div", "l-step-act");
    controls.filter(Boolean).forEach(c => act.append(c));
    li.append(mark, t, act);
    steps.append(li);
  };
  const ready = Y.status === "ok";
  const prev = button("Preview", "btn-lite", ICONS.refresh,
    "Lays every room out with the answers below. Nothing in Revit changes.");
  prev.addEventListener("click", () => layoutPost("/api/layout/preview", state, said));
  step(1, "Preview", ready ? "Laid out - check each room's plan below"
       : ((Y.asked || []).length ? (Y.asked || []).length + " thing(s) to answer below" : "Press Preview"),
       ready, !ready, [prev]);
  const applies = [];
  Object.entries(Y.levels || {}).forEach(([level, lv]) => {
    const placed = (Y.placed || {})[level];
    const b = button(placed ? (placed.running ? "Placing on " : "Placed on ") + level : "Apply " + level, "btn-lite", ICONS.revit,
      "Places the heads of every room on " + level + " that passed - one undo entry in Revit. Needs the Changes switch on.");
    b.disabled = !ready || !lv.heads || !!placed;
    b.addEventListener("click", () => {
      if (confirm("Place " + lv.heads + " sprinkler(s) in " + lv.ok + " room(s) on " + level +
                  " in Revit? It is one undo entry. Heron then reads them back.")) {
        layoutPost("/api/layout/place", { level: level }, said);
      }
    });
    applies.push(b);
  });
  const anyPlaced = Object.values(Y.placed || {}).some(p => !p.running);
  step(2, "Apply, one level at a time", anyPlaced ? "Placed and read back - see below"
       : (ready ? "Check the plans, then Apply" : "After Preview"), anyPlaced, ready && !anyPlaced, applies);
  return steps;
}

function layoutJob(Y, state) {
  const sec = el("section", "l-sec");
  sec.append(el("h3", null, "The job - asked once"));
  const std = sprinklerField(state.standards.sprinkler_standard, "sprinkler standard", v => { state.standards.sprinkler_standard = v; });
  std.className = "y-wide";
  const pick = el("select");
  pick.setAttribute("aria-label", "sprinkler type");
  pick.className = "y-wide";
  const none = el("option", null, "— choose a sprinkler type —");
  none.value = "";
  pick.append(none);
  (Y.types || []).forEach(t => {
    const o = el("option", null, t.name + (t.usable ? "" : " (cannot be placed)"));
    o.value = t.name;
    o.disabled = !t.usable;
    if (t.why) o.title = t.why;
    if (t.name === state.job.type) o.selected = true;
    pick.append(o);
  });
  pick.addEventListener("change", () => { state.job.type = pick.value; });
  const defl = sprinklerField(state.job.deflector_mm, "deflector distance", v => { state.job.deflector_mm = v; });
  const ask = name => ((Y.asked || []).find(a => a.input === name) || {}).why || "";
  sec.append(sprinklerTable(["Question", "Your value", "Why"], [
    ["Sprinkler standard", std, "which standard governs - its figures are offered, never applied"],
    ["Sprinkler type", pick, ask("job.type") || "a level-based type - a face-based one needs a face Heron does not pick"],
    ["Deflector below the ceiling (mm)", defl, ask("job.deflector_mm") || "the family's insertion point, measured down from the ceiling"]]));
  return sec;
}

function layoutLimits(Y, state) {
  const sec = el("section", "l-sec");
  sec.append(el("h3", null, "Spacing limits - for each hazard class used"));
  const fields = (Y.fields && Y.fields.limits) || [];
  const offers = (Y.fields && Y.fields.limit_offers) || {};
  const used = new Set(Object.values(state.rooms).map(r => r.hazard).filter(Boolean));
  if (!used.size) {
    sec.append(el("p", "small muted", "Choose a hazard class for a room below; its limits are asked here."));
    return sec;
  }
  used.forEach(cls => {
    state.limits[cls] = state.limits[cls] || {};
    const rows = fields.map(([name, unit, label, required]) => {
      const f = sprinklerField(state.limits[cls][name], label, v => { state.limits[cls][name] = v; });
      const off = ((offers[cls] || {})[name]) || "";
      return [label + " (" + unit + ")" + (required ? "" : " - optional"), f, off];
    });
    sec.append(el("p", "small", cls));
    sec.append(sprinklerTable(["Limit", "Your value", "The standard's figure - offered, never applied"], rows));
  });
  return sec;
}

function layoutRooms(Y, state) {
  const sec = el("section", "l-sec");
  sec.append(el("h3", null, "The rooms"));
  // ONE CARD A ROOM (docs/40 s21.21): its plan beside its own answers and its
  // result, so nothing has to be matched up by name between a table and a row of
  // drawings. Every field, and what it is bound to, is as it was.
  const classes = (Y.fields && Y.fields.hazard_classes) || [];
  const views = {};
  (Y.view || []).forEach(v => { views[v.key] = v; });
  const grid = el("div", "y-cards");
  (Y.rooms || []).forEach(r => {
    const mine = state.rooms[r.key] = state.rooms[r.key] || {};
    const card = el("article", "y-card");
    card.dataset.status = r.status || "";
    const head = el("header", "y-card-head");
    const title = el("div", "y-card-title");
    title.append(el("strong", null, r.label),
                 el("span", "small muted", (r.level || "no level") + " · " + (r.heads || []).length + " head(s) there"));
    const result = el("div", "y-card-result");
    result.append(statusBadge(r.status));
    if (r.status === "ok" || r.status === "fail") result.append(el("span", "small", r.count + " new head(s)"));
    head.append(title, result);
    card.append(head);
    const body = el("div", "y-card-body");
    const v = views[r.key];
    const fig = el("figure", "y-fig");
    if (v && v.outline) {
      fig.append(layoutPlan(v));
      if (r.z_from) fig.title = "height: " + r.z_from;
    } else fig.append(el("p", "small muted", "No outline read for this room."));
    const fields = el("div", "y-fields");
    const haz = el("select");
    haz.setAttribute("aria-label", "hazard class of " + r.label);
    haz.className = "y-mid";
    const blank = el("option", null, "—");
    blank.value = "";
    haz.append(blank);
    classes.forEach(c => { const o = el("option", null, c); o.value = c; if (c === mine.hazard) o.selected = true; haz.append(o); });
    haz.addEventListener("change", () => { mine.hazard = haz.value; });
    const ceil = sprinklerField(mine.ceiling_mm, "ceiling height of " + r.label, v2 => { mine.ceiling_mm = v2; });
    const ceilings = (r.ceilings || []).map(c => (c.type || "ceiling") + " at " + num(c.height_mm, 0) + " mm").join("; ");
    const ang = sprinklerField(mine.angle_deg, "branch angle of " + r.label, v2 => { mine.angle_deg = v2; });
    const field = (label, input, hint) => {
      const f = el("label", "y-field");
      f.append(el("span", "y-field-label", label), input);
      if (hint) f.append(el("span", "small muted", hint));
      fields.append(f);
    };
    field("Hazard class", haz, "");
    field("Ceiling (mm)", ceil, ceilings ? "model: " + ceilings : "no ceiling read - a ceiling in a link is not read");
    field("Branch angle (°)", ang, r.angle_offer_deg == null ? "" : "longest wall: " + num(r.angle_offer_deg, 1) + "°");
    body.append(fig, fields);
    card.append(body);
    if (r.why) card.append(el("p", "small y-card-why", r.why));
    // Every head's S, L, area and walls, and the engine's own checks - what the
    // modeller reads before Apply (docs/47 s7), made in brain/.
    if (r.measured || (r.checks || []).length) {
      const more = el("details", "y-more");
      more.append(el("summary", "small", "Each head, as NFPA 13 measures it"));
      (r.checks || []).forEach(c => {
        const p = el("p", "small");
        p.append(statusBadge(String(c[0]).toLowerCase() === "ok" ? "ok" : String(c[0]).toLowerCase()), document.createTextNode(" " + c[1]));
        more.append(p);
      });
      if (r.measured) more.append(sprinklerTable(r.measured.columns, r.measured.rows));
      card.append(more);
    }
    grid.append(card);
  });
  sec.append(grid);
  return sec;
}

function renderLayout(Y) {
  const box = $("y-box");
  box.replaceChildren();
  $("y-empty").hidden = !!Y;
  if (!Y) return;
  const state = draftFor("layout", [Y.document, Y.at].join("/"), () => layoutState(Y));
  const said = el("p", "result");
  said.id = "y-said";
  said.setAttribute("role", "status");
  said.setAttribute("aria-live", "polite");
  const meta = el("div", "l-meta");
  [["Model", Y.document || "—"], ["Read from Revit", Y.read_at || Y.at || "—"],
   ["Rooms", String((Y.rooms || []).length)]].forEach(([k, v]) => {
    const item = el("span", "l-meta-item");
    item.append(el("span", "l-meta-label", k), el("span", "l-meta-value", v));
    meta.append(item);
  });
  meta.append(el("span", "l-meta-note", "Preview reads nothing from Revit and changes nothing. Apply places one level, as one undo entry."));
  box.append(meta, layoutSteps(Y, state, said), said);
  Object.entries(Y.placed || {}).forEach(([level, p]) => {
    if (p && p.said) box.append(el("p", "small", level + ": " + p.said));
  });
  (Y.findings || []).forEach(f => box.append(el("p", "small muted", f)));
  box.append(layoutJob(Y, state), layoutLimits(Y, state), layoutRooms(Y, state));
  said.after(draftNote("layout", "Preview"));
}

async function layout_() {
  if (layoutBusy) return;
  if (document.activeElement && document.activeElement.closest && document.activeElement.closest("#layout")) return;
  try {
    const res = await fetch("/api/layout", { headers: HEADER, credentials: "same-origin" });
    if (!res.ok) return;
    const Y = (await res.json()).layout;
    const key = Y ? Y.at + "/" + Object.entries(Y.placed || {}).map(([l, p]) => l + (p.running ? "…" : "")).join(",") : "none";
    if (key === layoutShown) return;
    layoutShown = key;
    renderLayout(Y);
  } catch (e) { /* the state poll reports a closed page */ }
}

async function pair(code) {
  const res = await fetch("/api/pair", {
    method: "POST",
    headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
    body: JSON.stringify({ code: code }),
    credentials: "same-origin",
  });
  return res.ok;
}

async function poll() {
  try {
    const res = await fetch("/api/state", { headers: HEADER, credentials: "same-origin" });
    if (res.status === 403) {
      pill("Not opened from the chat", "bad");
      notice("Open this page with the Companion button in Revit, or ask the chat to \"open the Heron Companion\".", true);
      return;
    }
    const body = await res.json();
    failures = 0;
    document.body.classList.remove("closed");
    show(body.state);
    dashChanged(body.state);
    activity();
    if (SHOW_CHANGES) changes();
    dashboard_();
    table_();
    loads_();
    sprinkler_();
    layout_();
    checklist_();
  } catch (e) {
    failures += 1;
    if (failures >= 3) {
      document.body.classList.add("closed");
      pill("Closed", "bad");
      notice("This page has stopped: the Companion was switched off in Revit, or the chat " +
             "that opened it has closed. Heron itself is not affected. To open it again, " +
             "press the Companion button in Revit.", true);
    }
  }
  setTimeout(poll, 1000);
}

// The light / dark switch. It starts from Windows' own setting; a choice made
// with the button is remembered in this browser only.
function theme() {
  const system = window.matchMedia("(prefers-color-scheme: dark)");
  let saved = null;
  try { saved = localStorage.getItem("heron-companion-theme"); } catch (e) { /* not kept */ }
  const button = $("theme");
  const use = mode => {
    document.documentElement.dataset.theme = mode;
    const next = mode === "dark" ? "light" : "dark";
    button.title = "Switch to " + next;
    button.setAttribute("aria-label", "Switch to " + next);
  };
  use(saved === "dark" || saved === "light" ? saved : (system.matches ? "dark" : "light"));
  system.addEventListener("change", e => { if (!saved) use(e.matches ? "dark" : "light"); });
  button.addEventListener("click", () => {
    saved = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
    try { localStorage.setItem("heron-companion-theme", saved); } catch (e) { /* not kept */ }
    use(saved);
  });
}

// ---------------------------------------------------------------- workspaces
// One workspace is shown at a time (docs/40 s21.16). The sidebar says which of
// them holds something; a workspace that gets its first data while the open
// one is empty is opened for you; otherwise it is only marked "New", never
// pulled in front of what you are working on. All of it reads the page's own
// elements - nothing here asks Heron or Revit for anything.
const WORKSPACES = [
  ["dashboard", "d-empty"], ["loads", "l-empty"], ["sprinkler", "k-empty"],
  ["layout", "y-empty"], ["table", "t-empty"], ["qa", "q-empty"],
];
let wsNow = "dashboard";
const wsHad = {};
const wsNew = {};
let wsLooked = false;
const wsBorn = Date.now();       // data that arrives in the first moments is not "new" - it was just not fetched yet

function wsHas(id) {
  const pair = WORKSPACES.find(w => w[0] === id);
  return !!pair && $(pair[1]).hidden;
}

function wsShow(id) {
  if (!WORKSPACES.some(w => w[0] === id)) return;
  wsNow = id;
  wsNew[id] = false;
  document.body.dataset.ws = id;
  document.querySelectorAll(".nav-item").forEach(b => {
    const on = b.dataset.ws === id;
    if (on) b.setAttribute("aria-current", "page"); else b.removeAttribute("aria-current");
  });
  // A 3D view drawn while its workspace was hidden had no size to draw into; once the workspace
  // shows, tell it to draw again (the three views redraw on a window resize).
  requestAnimationFrame(() => window.dispatchEvent(new Event("resize")));
  const main = document.getElementById("main");
  if (main && main.scrollTo) main.scrollTo(0, 0);
  window.scrollTo(0, 0);
  wsSync();
}

function wsSync() {
  WORKSPACES.forEach(([id]) => {
    const has = wsHas(id);
    const was = wsHad[id];
    if (has && !was) {
      if (wsLooked && id !== wsNow && Date.now() - wsBorn > 5000) wsNew[id] = true;
      if (!wsHas(wsNow) && id !== wsNow) wsShow(id);
    }
    wsHad[id] = has;
    const chip = document.querySelector('.nav-state[data-for="' + id + '"]');
    if (chip) {
      const word = id === wsNow && has ? "Open" : wsNew[id] ? "New" : has ? "Ready" : "Empty";
      if (chip.textContent !== word) chip.textContent = word;
      chip.title = word === "Empty" ? "Nothing here yet" : word === "New" ? "Heron put something new here" : word === "Open" ? "You are here" : "Holds something";
      chip.dataset.state = word.toLowerCase();
    }
  });
  wsLooked = true;
  tabsSync();
}

// ---------------------------------------------------------------- tabs
// TABS INSTEAD OF ONE LONG PAGE (docs/40 s21.20). A workspace full of data was
// one scroll of thousands of pixels with a "Jump to" row. Now its header - the
// model, the steps, the key figures and the main buttons - stays, and the rest
// is split into tabs, one job each. The tabs only show and hide what the panel
// already drew: nothing is read from Heron or Revit, and each panel's own code
// is unchanged. Which tab is open is remembered per workspace, in this browser.
const q = (root, sel) => Array.from(root.querySelectorAll(sel));
const headWords = el => { const h = el && (el.tagName === "H3" ? el : el.querySelector("h3")); return h ? h.textContent : ""; };
// A heading's badge ("1 FAIL", "2 INFO") becomes the tab's - only what needs a look.
const badgeOf = sel => sec => {
  const h = sec.querySelector(sel + " h3");
  const words = h ? Array.from(h.querySelectorAll("span, b, i")).map(n => n.textContent.trim()).join(" ") : "";
  const bad = words.match(/(\d+)\s*(FAIL|WARN|ERROR)/i);
  return bad ? { text: bad[1], tone: "bad" } : null;
};
const TABS = {
  dashboard: [
    { key: "overview", label: "Overview", pick: sec => q(sec, "#d-box > :not(.ws-keep)") },
    { key: "issues", label: "Issues", pick: sec => q(sec, "#d-box3 > .d-filter, #d-box3 > .d-look, #d-box3 > .d-legend"),
      badge: sec => { const n = q(sec, '.d-look-row[data-state="look"]').length; return n ? { text: String(n), tone: "warn" } : null; } },
    { key: "3d", label: "3D view", pick: sec => q(sec, "#d-box2") },
    { key: "params", label: "Parameters", pick: sec => q(sec, "#d-box3 > .d-param-pick, #d-box3 > .d-fill, #d-box3 > .d-colour") },
  ],
  loads: [
    { key: "results", label: "Results", pick: sec => q(sec, "#l-box2 > .l-results, #l-box2 > .l-extra") },
    { key: "3d", label: "3D take-off", pick: sec => q(sec, "#l-box > .l-3d-title, #l-3d") },
    { key: "inputs", label: "Inputs", pick: sec => q(sec, "#l-box2 > .l-inputs") },
    { key: "checks", label: "Checks", pick: sec => q(sec, "#l-box > .l-qa"), badge: badgeOf("#l-box > .l-qa") },
  ],
  sprinkler: [
    { key: "design", label: "Design inputs", pick: sec => q(sec, "#k-box2 > div:first-child") },
    { key: "remote", label: "Remote area & spacing",
      pick: sec => q(sec, "#k-box2 > :not(:first-child)").filter(n => !/^Fire water/.test(headWords(n).trim())) },
    { key: "water", label: "Fire water", pick: sec => q(sec, "#k-box2 > :not(:first-child)").filter(n => /^Fire water/.test(headWords(n).trim())) },
    { key: "3d", label: "3D", pick: sec => q(sec, "#k-box > .l-3d-title, #k-3d") },
    { key: "checks", label: "Checks", pick: sec => q(sec, "#k-box > .l-qa"), badge: badgeOf("#k-box > .l-qa") },
  ],
};
const tabNow = {};
const tabBars = {};
try { Object.assign(tabNow, JSON.parse(localStorage.getItem("heron-companion-tabs") || "{}")); } catch (e) { /* not kept */ }

function tabGo(ws, key) {
  tabNow[ws] = key;
  try { localStorage.setItem("heron-companion-tabs", JSON.stringify(tabNow)); } catch (e) { /* not kept */ }
  if (wsNow !== ws) wsShow(ws); else tabsSync();
  // A 3D view shown after being hidden draws again at its new size.
  requestAnimationFrame(() => window.dispatchEvent(new Event("resize")));
  const bar = tabBars[ws];
  if (bar && bar.getBoundingClientRect().top < 0) bar.scrollIntoView({ block: "start" });
}

function tabsSync() {
  Object.keys(TABS).forEach(ws => {
    const sec = $(ws);
    const tabs = TABS[ws];
    const empty = !wsHas(ws);
    // The bar sits among the parts it switches: never count it as one of them.
    const groups = tabs.map(t => t.pick(sec).filter(n => !n.classList.contains("ws-tabs")));
    const any = groups.some(g => g.length);
    let bar = tabBars[ws];
    if (!bar) {
      bar = document.createElement("div");
      bar.className = "ws-tabs";
      bar.setAttribute("role", "tablist");
      bar.setAttribute("aria-label", "Parts of this workspace");
      tabBars[ws] = bar;
    }
    if (empty || !any) { bar.remove(); groups.flat().forEach(n => n.classList.remove("tab-off")); return; }
    let now = tabNow[ws];
    if (!tabs.some(t => t.key === now)) now = tabs[0].key;
    groups.forEach((g, i) => g.forEach(n => n.classList.toggle("tab-off", tabs[i].key !== now)));
    // The bar goes just before the first part a tab holds, wherever the panel drew it.
    const first = groups.flat().sort((a, b) => (a.compareDocumentPosition(b) & Node.DOCUMENT_POSITION_FOLLOWING) ? -1 : 1)[0];
    if (first && bar.nextSibling !== first) first.before(bar);
    // Redraw the buttons only when what they say has changed.
    const key = tabs.map((t, i) => {
      const b = t.badge ? t.badge(sec) : null;
      return t.key + ":" + (t.key === now ? 1 : 0) + ":" + (groups[i].length ? 1 : 0) + ":" + (b ? b.text + b.tone : "");
    }).join("|");
    if (bar.dataset.key === key) return;
    bar.dataset.key = key;
    bar.replaceChildren();
    tabs.forEach((t, i) => {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "ws-tab";
      btn.setAttribute("role", "tab");
      btn.setAttribute("aria-selected", t.key === now ? "true" : "false");
      btn.textContent = t.label;
      if (!groups[i].length) { btn.classList.add("ws-tab-empty"); btn.title = "Nothing here yet"; }
      const b = t.badge ? t.badge(sec) : null;
      if (b) {
        const pill = document.createElement("span");
        pill.className = "ws-tab-badge " + b.tone;
        pill.textContent = b.text;
        btn.append(pill);
      }
      btn.addEventListener("click", () => tabGo(ws, t.key));
      bar.append(btn);
    });
  });
}

function workspaces() {
  document.querySelectorAll(".nav-item").forEach(b => b.addEventListener("click", () => wsShow(b.dataset.ws)));
  // A panel that redraws gets its tabs back before the next paint, not at the
  // next 400 ms check - so a hidden part never flashes into view.
  let tabPending = false;
  Object.keys(TABS).forEach(ws => new MutationObserver(() => {
    if (tabPending) return;
    tabPending = true;
    requestAnimationFrame(() => { tabPending = false; tabsSync(); });
  }).observe($(ws), { childList: true, subtree: true }));
  document.addEventListener("keydown", e => {
    if (!e.altKey || e.ctrlKey || e.metaKey || !/^[1-9]$/.test(e.key)) return;
    const hit = document.querySelector('.nav-item[data-key="' + e.key + '"]');
    if (hit) { e.preventDefault(); wsShow(hit.dataset.ws); }
  });
  // The example sentences: one press copies it, to paste into the chat.
  document.addEventListener("click", e => {
    const b = e.target.closest ? e.target.closest(".ask-copy") : null;
    if (!b) return;
    const text = b.dataset.copy || "";
    const done = () => {
      b.textContent = "Copied";
      setTimeout(() => { b.textContent = "Copy"; }, 1500);
    };
    if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(text).then(done, () => {});
    else {
      const t = document.createElement("textarea");
      t.value = text;
      document.body.append(t);
      t.select();
      try { document.execCommand("copy"); done(); } catch (err) { /* the sentence is on screen to type */ }
      t.remove();
    }
  });
  wsShow("dashboard");
  const loop = () => { wsSync(); setTimeout(loop, 400); };
  loop();
}

async function start() {
  theme();
  dock();
  workspaces();
  if (SHOW_CHANGES) paint();
  const code = new URLSearchParams(location.search).get("pair");
  if (code) {
    // The one-time code leaves the address bar at once, whatever happens next.
    history.replaceState(null, "", "/");
    paired = await pair(code).catch(() => false);
    if (!paired) {
      pill("Link expired", "bad");
      notice("This link has already been used or is too old. Press the Companion button " +
             "in Revit to open a fresh one.", true);
    }
  }
  poll();
}

// The Load and Clear buttons: the page asks Heron itself - never the chat -
// to READ the active view and put its filters or category colours here as
// tables, or to forget every table. Neither changes anything in Revit.
async function tableTool(button, path, body) {
  const said = $("c-said");
  document.querySelectorAll(".c-tools button").forEach(b => { b.disabled = true; });
  said.className = "result";
  said.textContent = path.endsWith("clear") ? "Clearing..." : "Reading Revit's active view...";
  try {
    const res = await fetch(path, {
      method: "POST",
      headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
      credentials: "same-origin",
      body: JSON.stringify(body || {}),
    });
    const answer = await res.json();
    if (!answer.ok) { said.className = "result failed"; said.textContent = answer.error || "Not done."; }
    else said.textContent = answer.reply || "Every table was removed. Nothing in Revit changed.";
  } catch (e) {
    said.className = "result failed";
    said.textContent = "The page could not reach Heron. Nothing was read or changed.";
  }
  document.querySelectorAll(".c-tools button").forEach(b => { b.disabled = false; });
  changes();
}

$("d-demo").addEventListener("click", async () => {
  try {
    await fetch("/api/dashboard/demo", {
      method: "POST",
      headers: Object.assign({ "Content-Type": "application/json" }, HEADER),
      credentials: "same-origin",
      body: "{}",
    });
  } catch (e) { /* the state poll reports a closed page */ }
  dashShown = null;
  dashboard_();
});

if (SHOW_CHANGES) {
  $("c-load-filters").addEventListener("click", () => tableTool(null, "/api/changes/load", { kind: "filters" }));
  $("c-load-categories").addEventListener("click", () => tableTool(null, "/api/changes/load", { kind: "categories" }));
  $("c-clear").addEventListener("click", () => tableTool(null, "/api/changes/clear"));
}

start();
