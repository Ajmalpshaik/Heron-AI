---
name: heron-guard
description: Refuses, at the moment it is proposed, an edit that would put the Revit vendor namespace outside revit/ - and, since D-166, a write or shell command that would turn on Changes, Admin or Publish in heron.config or write Heron's registry policy - and, since D-228, a hand edit that writes a card's proof or raises its heron-status to PROVEN with no proof under it - and, since D-253, any write to the sealed file in which Heron remembers a modeller's switches. Wired from .claude/settings.json so it runs in every session opened in this folder. Deny-tier, fails closed, and disabled with HERON_GUARD=off. The boundary rule is for developing Heron and is not part of what a modeller installs; the switch rules guard any Claude Code session opened here, a modeller's included.
allowed-tools:
  - Read
---

# Heron Guard — the adapter boundary, before the edit lands

**Four rules, each checked at the moment it can still be cheap** - the adapter boundary, below, since
2026-11-16 the owner's switches ([the second rule](#the-second-rule--the-owners-switches-d-166)), since
2026-12-03 a card's status and proof ([the third rule](#the-third-rule--a-cards-status-and-proof-d-228)), and
since 2026-12-26 the file Heron remembers the switches in
([the fourth rule](#the-fourth-rule--the-remembered-switches-d-253)).
[`tools/check-structure.py`](../../../tools/check-structure.py) already refuses the Revit vendor
namespace outside `revit/` (and `tools/`, whose scripts talk about the code rather than being it - both
let it through there) — [docs/16 §4](../../../docs/16-version-support-strategy.md), the boundary
that keeps the core testable without Revit. This asks the same question **when the edit is proposed**,
instead of when somebody remembers to run the sweep.

**Why that difference is the whole point.** A gate somebody has to remember is a gate that is skipped on
the day it matters. On 2026-09-09 the author of `brain/heron_context.py` broke that exact boundary
**while writing a comment explaining it** — quoting the namespace in order to say the file did not
contain it — and found out only because the sweep happened to be run afterwards.

## Where it is wired — `.claude/settings.json`, and not this file

**Corrected 2026-09-23.** This skill used to declare the hook in its own frontmatter, gstack's shape
([Q-49](../../../docs/OPEN-QUESTIONS.md)). **A hook declared there is registered only when the skill is
invoked**, so in every session that never loaded `heron-guard` the boundary was not guarded at all.
Proven 2026-09-22 by hand: the script refused a forbidden edit piped into it, and the same edit made
through the editor in a normal session went straight through.

So [`.claude/settings.json`](../../settings.json) wires it now - for `Write`, `Edit` and `MultiEdit`
until 2026-11-16, and since D-166 also for `Bash`, `PowerShell` and the MCP tools that write a file or
run a command (`write_file`, `edit_block`, `start_process`, `interact_with_process`), one anchored
pattern - as
`python` on `.claude/skills/heron-guard/bin/heron_guard.py` in the repository the hook runs in — or, outside
one, under `$CLAUDE_PROJECT_DIR` (OPEN-QUESTIONS Q-81, 2026-11-15: until then the variable came first, and
when it named a second checkout that copy's guard ran and let this one's edits through unchecked;
[`heron-session`](../heron-session/SKILL.md) says more) — every session, whether or not anybody reads
this page. **The frontmatter declares nothing, on purpose:** the host keeps a
skill's copy of a hook separate from the settings' copy, so declaring it in both would run it twice.
[`tests/test_heron_guard.py`](../../../tests/test_heron_guard.py) holds both halves, and runs the exact
command `settings.json` gives.

**Every decision is written down** — each allow, deny, crash and switched-off edit is one line in the
hooks' diary outside this repository ([`heron-session`](../heron-session/SKILL.md) says where, and why
it is never a typed path). `python tools/hook-report.py` then shows from evidence that the guard runs in
every session and how often it refuses. The line is written after the decision is printed, and a diary
that cannot be written is a missing line — never a refusal.

**A hook the host cancels at its timeout blocks the edit since 2026-12-22**, by `"onFailure": "block"` in
`settings.json`. A Claude Code older than 2.1.295 does not know that key: there a timed-out hook still decides
nothing and the edit goes ahead, one more reason `check-structure.py` runs before every push.

**On a Windows PC with no Git Bash** the host gives the command to PowerShell, which cannot read it. That used
to mean no guard; it now means every edit and shell command in this folder is refused, and `HERON_GUARD=off`
cannot help because nothing reads it. Install Git for Windows, or set `"disableAllHooks": true` in your own
`.claude/settings.local.json` with a text editor. From the host's documentation; not yet seen on a PC.

## What it does not do

- **It does not replace the sweep.** It sees one file's proposed content. `check-structure.py` still
  checks the path-manager rule, the layering rules, every part's README, the PowerShell encoding trap,
  and every file that reached disk another way. Run it before you push, as before.
- **It does not reach a model, a fragment, or a user.** Hooks are the **host's** mechanism and
  [D-01](../../../docs/DECISIONS.md) gives the host orchestration. **This is for developing Heron. It is
  not part of what a modeller installs**, and it must never be mistaken for one.
- **It checks four things**, and no more. Not metadata headers, not links, not counts. A hook with false
  positives is a hook somebody turns off, and then the boundary is gone along with the noise. It said
  *"one thing"* until the second rule landed, 2026-11-16, *"two"* until the third, 2026-12-03, and *"three"*
  until the fourth, 2026-12-26.

## The second rule — the owner's switches, D-166

[D-166](../../../docs/decisions/D-166.md) layer 1, accepted by the owner from proposal
[F45](../../../docs/proposals/f45.md). Changes, Admin and Publish were `write.enabled`, `admin.enabled` and
`publish.enabled` in `%APPDATA%\Heron\config\heron.config` - a file every program running as the
modeller can write. **Since D-166's layer 2 (built 2026-11-16) they are held in Revit's memory**, set only
by a click in Heron's Settings window and off at every Revit start (`HeronPermissions.cs`) - since
[D-253](../../../docs/decisions/D-253.md), and for everybody since
[D-254](../../../docs/decisions/D-254.md), a modeller gets them back as he left them at his own press of the
Heron button, from the file [the fourth rule](#the-fourth-rule--the-remembered-switches-d-253)
guards; `HeronConfig`
no longer declares the three keys, so a line naming one is ignored and dropped on the next save. The
hook still refuses the attempt - against an add-in built before that, and because an AI trying it is the
thing to see. So the hook also refuses:

| Refused | Allowed |
|---|---|
| A write to a file named `heron.config`, **anywhere on disk**, that sets one of the three keys to a true word - `true`, `1`, `yes`, `on`, the words `HeronConfig.GetBool` reads | Reading it - `cat`, `grep`, `Get-Content`, the Read tool |
| An Edit that changes only the value, with the key in the text it replaces | Setting a switch to **false** - the safe side |
| A command that names `heron.config` and sets a key on, or names a key and the word *true* - a `sed` or a `-replace` that swaps false for true | `write.askBeforeKeeping`, `companion.enabled` and every other setting |
| A command that writes `SOFTWARE\Policies\Heron` - `reg add`, `Set-ItemProperty` and the like - and a `.reg` file naming that key | Reading the key; a document or test that names it, **written with the editor** - a shell heredoc carrying a `reg add` line for a document is refused like the command itself, as this session found on 2026-11-16 |

**The refusal sends the AI to the modeller** - *turn it on in Heron's Settings (Heron > AI Bridge >
Settings)* - and never names `HERON_GUARD=off`, because the reader of a refusal is the AI it refused. The
hatch is for the person, and is written here.

**It is a tripwire, not a lock.** It does not stop a script that writes the file another way (a `.py` or
`.ps1` written first, then run), a host that does not load this repository's settings - Claude Desktop,
Cowork, Claude Code opened in another folder - or an AI that edits `.claude/settings.json`. D-166 layer
2, the switches leaving `heron.config`, is the lock - built, not yet run in Revit (D-166's status). Every refusal is a line in the hooks' diary, so
`python tools/hook-report.py` shows whether an AI ever tried.

**Seen on a real host, 2026-11-16**, in a cloud session on Linux: the host ran the hook on a real `Bash`
call and a real `Write`, each putting `write.enabled = true` into a scratch `heron.config`, refused both,
wrote nothing, and `hook-report.py` listed the two refusals. **Not yet seen on the owner's Windows PC.**
`tests/test_heron_guard.py` section 9 holds the rule, and holds its keys and true words to
`HeronPermissions.cs` and `heron_config.py`.

## The third rule — a card's status and proof, D-228

[D-228](../../../docs/decisions/D-228.md) item 1, the owner's answer on issue
[#910](https://github.com/Ajmalpshaik/Heron-AI/issues/910), 2026-12-03 ([row 5b-1155](../../../docs/fragment-issues-archive/reading-defects-5b-1151-1175.md#row-5b-1155)),
the same way as D-166's layer 1. A card's `heron-status:` line and its `proof:` block are the label a
person signs (D-30). Since [D-249](../../../docs/decisions/D-249.md) they gate no run - a change from any card is
kept as any change is (D-246 made PROVEN a label first) - but the reply says them, and the next reader trusts
them, so a chat that edits them by hand forges the signature. The proof is written only by Heron's proving tools: `python brain/heron_validate.py
accept`, which a person signs.

| Refused | Allowed |
|---|---|
| A write to a file named `fragment.yaml` that adds a `proof:` block or changes one line of it | Reading either - `grep`, `cat`, the Read tool |
| A write that raises `heron-status:` to PROVEN or PRODUCTION on a card that held **no** proof before the edit - a new card written PROVEN included | Taking a card **down** - DRAFT when its C# changed, DEPRECATED or ARCHIVED when it is retired - and removing a proof: the safe side |
| A shell command that edits a card (`sed -i`, `-replace`, `Set-Content`, `>>`, a script's `.write(`) and whose last-named status is PROVEN or PRODUCTION, or that writes a proof line | Raising a card to PROVEN onto the proof `heron_validate accept` already wrote, unchanged - promotion is a hand edit after the signature ([`check-signatures.py`](../../../tools/check-signatures.py)) |

The hook reads the card on disk and applies the edit to it, so it judges the card as it would be, not the words
of the edit. **Write a command that names a card's status by hand with care:** this session's own heredoc that
built a test fixture naming `fragment.yaml`, a status and `.write(` was refused on 2026-12-03 - write such text
with the editor, or spell the status in parts, as `tests/test_heron_guard.py` section 11 does.

**A tripwire, not a lock**, like the second rule: a script written first and run, or a host that does not load
this repository's settings, passes it. The lock is the proof's fingerprint, which marks a proof stale the moment its
code changes (D-30); since D-249 no run reads it as a gate. Section 11 of `tests/test_heron_guard.py` holds it. Not yet seen on the owner's Windows PC.

## The fourth rule — the remembered switches, D-253

[D-253](../../../docs/decisions/D-253.md) and [D-254](../../../docs/decisions/D-254.md). From a modeller's first press
of one of them in Heron's Settings, Heron keeps Changes, Admin, Publish and Ask to Delete in one file,
`heron-switches.sealed` in the `state` folder under `%LOCALAPPDATA%\Heron`, sealed by Windows for that user
(`HeronSwitchMemory.cs`). **The seal does not stop a program that runs as him, and a chat's shell is one:** an
earlier copy put back would open. So the hook refuses the write by the file's name.

| Refused | Allowed |
|---|---|
| A `Write`, `Edit`, `MultiEdit`, `write_file` or `edit_block` whose target has that name - **whatever the text**, since nobody can read what is in it | Any file that only **mentions** it: this page, a test, the C# that writes it |
| A command line that names the file or its folder, unless **every command in the line** is on a short list that can only read. So `cp`, `rm`, `Copy-Item`, `python -c` are refused, and so are `ls <file> \| xargs rm` and `Get-Item <file> \| Remove-Item`, where the command that deletes never says the name | A line of `ls`, `cat`, `grep`, `rg`, `git grep`, `git log`, `Test-Path`, `Get-Item`, `Select-Object`, `Where-Object` and the like, piped into each other, in a `for` loop, or ended with `\|\| true` |
| The same for **the whole Heron folder** in `%LOCALAPPDATA%`, which holds the file: `rm -rf`, `mv` or `robocopy` of it, unpacking into it, `cp -r kept/Heron ~/AppData/Local/` and `cd ~/AppData/Local && rm -rf Heron`, which name Heron and the folder above it, and a pattern that fits it, `~/AppData/Local/Her*` | A command on another folder inside it - `Heron\logs`, `Heron\cache` - and looking at any of it |
| A line that cannot be read for certain: something sent to a file with `>`, an open quote, a `#` comment, a command inside double quotes, a here-document | A `\|` or a bracket **inside** quotes, which is text: `grep 'a\|<name>' x.md` |

The list is `_LOOKS` in the script. Nothing on it can write, delete or run another program, whatever its options - which
is why `sed`, `less` and `xargs` are not on it. `git`, `rg`, `find` and `sort` can, so their ways of doing it
(`--output`, `-O`, `--ext-diff`, `--textconv`, `--pre`, `-delete`, `-exec`, `-o`) are refused. A `Where-Object`'s
brackets may hold comparisons like `$_.Name -like 'x'`, and nothing else. `Bash` and `PowerShell` lines are read as that shell reads
them; a tool that names no shell has to pass as Bash, as PowerShell and as cmd.

**Deleting it is refused too**, though it only makes Heron forget: what comes back is the modeller's to choose, by how
he leaves the switches in Settings. The refusal sends the AI there, and never names the hatch.

**A command that names the file in some other text is refused as well** - a commit message or a script typed
into a shell heredoc. Write such text with the editor.

**A guard that reads words can never be whole**, and this one is a tripwire, not a lock. What it leaves open:

- a name put together out of pieces, kept in a variable or matched by a pattern that does not spell it
  (`cp kept.bin h*` from inside the folder, `$p + '.sealed'`, two `cd` one after the other, `Heron/logs/../state`,
  `cd ~/AppData/Local && rm -rf Her*`);
- an option of `git`, `rg`, `find` or `sort` that a variable or another command hands over;
- the folder above Heron's in a command that does not say Heron: an archive with another name unpacked there, or
  the whole of `AppData\Local` moved or deleted;
- a script or a program written first and then run, and a program whose own settings make it run another;
- a tool the matcher in `settings.json` does not name - Desktop Commander's `move_file` is one;
- a host that does not load this repository's settings;
- a tool of Heron's: its C# runs inside Revit, where no hook is.

What stands behind it is in D-253: the switches come back only at a press of the Heron button in a Revit where no
chat has had anything run yet, Heron says which ones, and an administrator's policy still wins.
Section 9a of `tests/test_heron_guard.py` holds it. Seen on a real host once, 2026-12-26: it refused this
session's own shell line that carried those test cases as text.

## How it behaves, and why each choice was made

Three of these come from `garrytan/gstack`'s `check-freeze.sh`, read at `c8f0c4e`
([31 research](../../../docs/31-research.md)). The mechanism is **re-authored, not
copied** ([D-25](../../../docs/DECISIONS.md)), and in **Python rather than bash** — Heron is developed on
Windows, where a bash hook simply would not run.

| | |
|---|---|
| **The decision is nested** under `hookSpecificOutput` | A `permissionDecision` at the top level is ignored — *"silently no-ops the block"*. A hook that looks like it works and refuses nothing |
| **A crash denies** | An unexpected exit with nothing on stdout is read as **permission**, so a failure prints a **deny** rather than dying quietly. An **allow prints nothing** — silence is what the host reads as *no objection*, which is what an allow wants. `tests/test_heron_guard.py` pins both halves |
| **A guard that cannot start refuses too** (2026-12-22) | *"A crash denies"* is the script's own promise, so it was true only once Python had started: with Python missing the command ended with 127, and the host lets a call through on any exit but 2. Now the command in `settings.json` turns every such failure into exit 2 with a message that says what to check, and `"onFailure": "block"` (Claude Code 2.1.295 or later) makes the host block a guard that timed out or never ran. `HERON_GUARD=off` is read by the command as well as by the script, so it still works when Python is what broke. Section 7 of the test holds it |
| **Deny-tier, fails closed** | *"A boundary that fails open is not a boundary."* gstack's `careful` is ask-tier and fails the other way, deliberately |
| **The payload is read as UTF-8 bytes** | Because a crash refuses, anything that crashes the hook for a reason unrelated to the boundary refuses a good edit. On Windows a piped stdin is decoded in the ANSI code page, which has no character for five byte values UTF-8 uses constantly — **an edit carrying Arabic was refused for that**, found 2026-09-23. `tests/test_heron_guard.py` section 4a sends Arabic under that code page |
| **`HERON_GUARD=off` turns it off** | Not optional for a fail-closed hook. One bad edit away from a repository nobody can work in, and the person who needs the hatch is the one whose tooling is already broken |

**The pattern is a second copy of `check-structure.py`'s, and
[`tests/test_heron_guard.py`](../../../tests/test_heron_guard.py) asserts the two are identical.**
`check-structure.py` cannot be imported — it runs its whole sweep at import time — so the rule is
restated and a test holds the two together, which is the same answer `tests/test_fragment_imports.py`
already gives for the executor's import list.

**It builds the namespace from parts rather than writing it out**, because `check-structure.py` greps
file text and would otherwise fail this file for containing the string it exists to forbid.

## Trying it

```bash
echo '{"tool_input":{"file_path":"brain/x.py","content":"using Autodesk.Revit.DB;"}}' \
  | python .claude/skills/heron-guard/bin/heron_guard.py
```

A refusal prints a decision. An allowed edit prints nothing at all. The second rule is tried the same
way, with `"tool_name":"Bash"` and a `"command"` that appends a switch line to `heron.config` - from your
own terminal: in a Claude Code session opened here, the hook refuses the command that would pipe it.
