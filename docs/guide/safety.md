[Heron AI](../../README.md) › [Documentation](../README.md) › **What keeps the model safe**

# What keeps the model safe

**Heron may read your model and do nothing else until you say so.** Before anything changes, a request
has to pass every check below, and whatever is kept is one entry in Revit's Undo list.

## The checks a change passes

```mermaid
flowchart TD
    A(["You ask for a change in the chat"])
    S{{"<b>1 · Switches</b> — in Settings<br/>Changes on? And Admin or Publish<br/>if the job needs one"}}
    K{{"<b>2 · Ask to Keep</b> on?"}}
    B{{"Revit asks<br/><b>Keep</b> or <b>Discard</b>"}}
    KEEP(["<b>Kept</b> — one Undo entry<br/>named Heron: …"])
    NO["<b>Refused</b>, and it says why<br/>the model is not touched"]
    BACK["<b>Rolled back</b><br/>the model is as it was"]
    T["<b>A new or fixed fragment</b><br/>you are asked first, then a dry run<br/>on your model shows what it would do · D-249"]

    A --> S
    S -->|off| NO
    S -->|on| K
    K -->|"off — the default"| KEEP
    K -->|on| B
    B -->|Keep| KEEP
    B -->|"Discard · Esc · close"| BACK
    T -.->|then| A

    classDef person fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef guard fill:#F5A524,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef good fill:#3ECF8E,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef stop fill:#FF5A4E,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef quiet fill:#F7F5F2,stroke:#0F0F10,stroke-width:1px,color:#0F0F10,stroke-dasharray:4 3
    class A person
    class S,K,B guard
    class KEEP good
    class NO,BACK stop
    class T quiet
```

<details>
<summary>Same thing as plain text</summary>

```text
You ask for a change in the chat
  -> are the switches on, in Settings? Changes, and
     Admin or Publish if the job needs one          off -> refused, says why, model not touched
  -> Ask to Keep on?                                off (the default) -> kept at once
                                                    on  -> Revit asks Keep or Discard
       Keep -> kept          Discard, Esc or close -> rolled back, the model is as it was
Kept = one Undo entry named "Heron: ..."

A fragment's status - DRAFT or PROVEN - changes none of this; the reply says it (D-249).
A new or fixed fragment: the chat asks you first, a dry run on your model shows what it
would change, and then it runs (D-249).
```

</details>

## The guards, one by one

| Guard | What it does | Where |
|---|---|---|
| **Changes** switch | Heron may read the model and nothing else until you turn it on. `write.enabled` defaults to `false`. Since 2026-11-07 this switch, Ask to Keep, Admin and Publish are in Heron's **Settings** window, not on the ribbon | [D-19](../DECISIONS.md) · [D-150](../decisions/D-150.md) · `platform/Heron.Core/HeronConfig.cs` |
| **Ask to Keep** switch | Revit asks Keep or Discard before a change from a chat is kept. Off by default; its box can keep the rest of one job without asking | [D-126](../DECISIONS.md), [D-138](../DECISIONS.md) |
| **The delete box** | Anything a change would delete is shown in Revit first - *Delete N elements?*, by category, with what goes along with them - and nothing goes until you press Delete. Ask to Keep on or off, and never skipped for a job. The **Ask to Delete** switch in Settings, on at every Revit start, is what turns it off; then the chat asks you in words instead. If you left it off, it goes off again when you press **Heron** on the ribbon | [D-142](../DECISIONS.md), [D-197](../decisions/D-197.md) |
| **Admin** and **Publish** switches | Off by default, and only the owner turns them on | [D-106](../DECISIONS.md) |
| **Your switches, kept** | Changes, Admin, Publish and Ask to Delete come back as you left them, only when you press **Heron** on the ribbon in a Revit where no chat has worked yet. Never by themselves when Revit starts. **A harmful program running as you on this PC could fake what is saved**, so look at what Heron says is on: rest the mouse on the Heron button, or open *Bridge Status*. A switch your office holds off stays off. Not yet run in Revit | [D-253](../decisions/D-253.md), Proposed, and [D-254](../decisions/D-254.md), accepted |
| **One request, one Undo** | Every change is one named `TransactionGroup`; on any failure the whole of it rolls back. Revit may not bring back a deleted view, type or family by Undo, and Heron says so in that reply | [Golden Rule 16](../14-golden-rules.md) |
| **The right model** | With more than one Revit open Heron sends nothing until you choose; once bound it stays bound to that document | [Golden Rule 20](../14-golden-rules.md) · [Article 12a](../../HERON_CONSTITUTION.md) |
| **A run that never ends** | A fragment carries a run clock, and the bridge can stop Heron; the stop lasts until Revit restarts | [D-129](../DECISIONS.md), [D-130](../DECISIONS.md) |
| **Never on its own** | No Sync With Central, no publish, no export to a shared place unless you ask | [Article 10](../../HERON_CONSTITUTION.md) |

## How much of this has met a real Revit

The guards above are **rules and code**; whether each one has run in Revit is a separate question, and
its answer lives on [What is proven](what-is-proven.md#where-things-stand). The short version: the
Keep or Discard box and the rails beside it were run by hand in Revit 2024 and 2027 on 2026-10-18
([Group ET](../needs-checking/group-et.md)). The delete box has come up on real runs since 2026-11-15, and
its own checks are still owed ([Group HL](../needs-checking/group-hl.md), [Group PR](../needs-checking/group-pr.md)).

## Read next

| Document | Covers |
|---|---|
| [12 — Security & Permissions](../12-security-and-permissions.md) | Permission levels, where the gate sits, confidentiality, audit |
| [The Constitution](../../HERON_CONSTITUTION.md) | The binding Articles an agent may never break |
| [14 — Golden Rules](../14-golden-rules.md) | The non-negotiables, with the reason for each |
| [25 — Multi-Session & Document Binding](../25-multi-session-and-binding.md) | Why Heron never guesses which Revit, or which project |

---

↑ [Documentation](../README.md) · [Home](../../README.md)
