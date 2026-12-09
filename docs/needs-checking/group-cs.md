# Needs checking — Group CS

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CS - a nested part made in its own window and brought back into the host family (2026-10-07)

**Tracked as GitHub issue [#902](https://github.com/Ajmalpshaik/Heron-AI/issues/902) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

The owner, 2026-10-07: *"this tire should be separate family ... it will automatically open ... bring to
that family 1 and it will place"*, and *"I can see the families that nested families that you are creating.
So I can suggest that this is OK or not."* The `family-creation` skill's step 11 now makes such a part in
its own window, stops for the modeller to look at it, and brings it back (a to g). Three tools were widened
for it, each PROVEN on 2026-10-07 and signed by Ajmal PS (CS1 to CS3):

- `SAVE_DOCUMENT` version 2 - saves ANOTHER open document named by its file, and closes it when it is not the
  window in front ([row 5b-365](../fragment-issues/section-5b-rows-351-375.md): version 1 could never save).
- `ACTIVATE_DOCUMENT` version 2 - "already in front" judged by the window in front, by its file
  ([row 5b-359](../fragment-issues/section-5b-rows-351-375.md)).
- `LOAD_FAMILY` version 3 - a family open with unsaved changes is refused
  ([row 5b-360](../fragment-issues/section-5b-rows-351-375.md)).

**What has run, 2026-10-07, Revit 2024 session 9240, on scratch families only** - `HeronNest_Car`,
`HeronNest_Tyre`, `HeronNest_Hub` in `%TEMP%\heron-work\nest`, never Family1 (the owner's unsaved split AC).
The whole chain, kept: the tyre made from the car (saved, not opened, `openNext`), opened in its own window,
built (a ring and a hub, Work Plane-Based), saved from the car while in front (`closed false`, Revit still
running), the car brought forward (`wasAlready false`), a load of the unsaved tyre refused, the car's own
save refused, the tyre saved and closed from behind, loaded, and four placed at (+-800, +-1300, 0) mm.
Read back: exactly 4 Generic Models in the car, 0.19362 m3 in all - 48.41 L each, the ring's 36.19 L and the
hub's 12.22 L, so the hub added just before the save-and-close went in. Then one `validate` record each, the
writes rolled back, drafted to `brain/proof-drafts/`. The same evening the session building a parametric
spring REPORTED `SAVE_DOCUMENT` version 2, borrowed into its own tree, saving two of its scratch families
from a run aimed at another document - reported, not measured here.

| # | Run | Look for |
|---|---|---|
| ~~**CS1**~~ | Read brain/proof-drafts/activate-document.yaml, then python brain/heron_validate.py accept… — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | positive: aimed at `HeronNest_Car` with `HeronNest_Tyre` in front, `wasAlready false`… |
| ~~**CS2**~~ | The same for `save-document` — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | positive: `HeronNest_Hub` saved (file 21:29:43 to 21:30:24) and `closed true`; negative… |
| ~~**CS3**~~ | The same for `load-family` - **the owner's call whether to sign before Group CN**: the reload half of version 2 (CN1 to CN9) has not run | positive: a saved family not in the car loaded new; negative: `HeronNest_Hub` open with an unsaved form refused by name; both rolled back. **DONE 2026-10-07 - signed by Ajmal PS on his word; PROVEN.** The reload half stays Group CN's - **Struck 2026-10-18:** done, as it says - `load-family` PROVEN, fingerprint `c8b1a12395f8b156` in its `fragment.yaml`. The reload half stays Group CN's. |
| **CS4** | The whole chain through the CHAT, in the owner's words, on a real job - a car with its tyres - with the host SAVED once | The part opens in its own window; Heron STOPS and shows it before anything goes into the host; at the end the host is in front, the part's window closed, and the host's count of that category equals the number placed |
| **CS5** | The same with a host NEVER SAVED - File > New > Family, nothing saved | Step e skipped and said so; the part saved; loaded and placed in the host BEHIND it; the part's window left open for the owner to close, and nothing lost when he does |
| **CS6** | [Row 5b-361](../fragment-issues/section-5b-rows-351-375.md): open a saved scratch family with `ACTIVATE_DOCUMENT` five times with the Heron Companion page closed, and five times with it open; read the add-in log after each | **RECORD how many opens lose their reply** (`unknown_outcome`, or a second run answering `wasAlready true`) and whether *"A newer connection took the session"* appears within seconds of each. Name the process that connects if it can be told. **Negative** (added 2026-12-03, issue [#932](https://github.com/Ajmalpshaik/Heron-AI/issues/932)): the same ten opens with no second chat and no terminal client running - only the one chat's own connection - lose no reply, and no *"A newer connection took the session"* line appears between them; if one does, the process it names is the cause, not the window opening |
| **CS7** | CS1 to CS3 on **Revit 2020** and **2027** | The same answers. All three compile on 2020, 2024 and 2027 (2026-10-07); the members they call read the same in the 2020, 2024 and 2027 reference XML; not run there |
| **CS8** | The second routes: the same part saved with Ctrl+S and closed with File > Close by hand | No "save changes?" question when closed after `SAVE_DOCUMENT` - the save took; `Manage > Load` of the same file into the host gives the same family and types |

**Ready to run (2026-12-09)** - J7, a cloud session, no Revit; nothing here was run.

Scratch families only - new ones in `%TEMP%\heron-work\j7\nest`, never Family1 or a working family. `HERON_CLIENT_ID=heron-pc` and `< /dev/null` on every command line.

| # | Do | Pass | Fail |
|---|---|---|---|
| CS4 | A new Generic Model family, saved as *Heron CS Car*. In the chat: *"Make the tyre as a separate family, open it in its own window, and when I say OK bring it back and place four tyres in the car."* Look at the tyre when Heron stops; say *"OK"*; press **Keep** for each change | the tyre opens in its own window and Heron STOPS before anything goes in the car; at the end the car is in front, the tyre's window closed, and *"How many Generic Models are in this family?"* answers 4 | anything placed before your OK, or a count other than 4 |
| CS5 | The same with File > New > Family, NEVER saved | Heron says step e is skipped; the tyre saved; loaded and placed in the car behind it; the tyre's window left open, and closing it loses nothing | the car saved without asking, or a lost tyre |
| CS6 | A saved scratch family closed. With the Heron Companion page CLOSED, five times: *"Open and switch to <its path>."* then close it; read `%LOCALAPPDATA%\Heron\logs` after each. Then five times with the page OPEN. Then the negative: ten opens with no second chat and no terminal client running | count the opens that lose their reply (`unknown_outcome`, or a second run answering `wasAlready true`) and every *"A newer connection took the session"* line, with the process it names. Negative: none lost, no such line | a lost reply in the negative - the process named is the cause |
| CS7 | **Revit 2027**: `python tools/batch-prove.py tools/jobs/j7-cs-activate-document-heronnest-2026-12-09.yaml --release 2027 --session <pid>`. `save-document` (PUBLISH, no batch sends it): `python tools/batch-prove.py tools/jobs/ol-en-heronnest-car-revit2024-2026-11-21.yaml --release 2027 --dry-run` prints its `validate --allow-publish ... --write` line - run that line with Changes and Publish on; the same on **Revit 2020** with `--release 2020`. `load-family`'s CS3 case on 2027, by hand (its 2027 record is Group CN's job): `validate --in HeronNest_Car --out "$TEMP/heron-work/j7/cs7-load.json" --write --set "familyPath=<a saved family not in the car>" --negative-set "familyPath=<HeronNest_Hub.rfa, open with an unsaved form>" load-family` | CS1 to CS3's answers: `wasAlready false`; the Hub saved and `closed` as asked; a new family loaded, the unsaved one refused by name | any different answer |
| CS8 | By hand: open *HeronNest_Hub*, change it, Ctrl+S, File > Close. Then in the chat: *"Save HeronNest_Hub and close it."* after another change, and File > Close if it is still open. Then Manage > Load Family of the same file into the car | no *"save changes?"* question after the Heron save; the loaded family and its types are the same as by hand | Revit asks to save after Heron saved |

**Routing, measured 2026-10-07 on a private store, trained model - not proof.** Signing `SAVE_DOCUMENT` PROVEN
tipped *"does this project use daylight saving"* onto it (a PUBLISH tool, `tests/test_routing_phrases.py`): a
coin toss, words #5 and nearness #1 against `REPORT_LOCATION`'s words #1 and nearness #5, decided by the
status nudge. Its card's "SAVING A WORKSHARED MODEL..." was reworded without the word, and the sentence
reaches `REPORT_LOCATION` again; *"save the tyre family and close it"* and *"save my family"* still reach
`SAVE_DOCUMENT` first. Not caused here and not fixed: `REPORT_LOCATION`'s own routing-table line *"is daylight
saving on"* was served by `SAVE_DOCUMENT` on main and is served by `UPDATE_SAVED_SET` (MODIFY) now - a read's
sentence reaching a write either way.

**Scratch files left on the owner's PC:** `%TEMP%\heron-work\nest` holds the three families and Revit's
own backups (`.0001.rfa`, `.0002.rfa`). `HeronNest_Car` and `HeronNest_Tyre` were left open in session 9240;
both can be closed without saving and the folder deleted once CS1 to CS3 are signed.
