<p align="center">
  <img src="docs/brand/heron-readme-banner.png" alt="Heron AI - Design Automate Deliver" width="520">
</p>

<p align="center">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licence-Apache%202.0-0F0F10?style=flat-square" alt="Licence: Apache 2.0"></a>
  <a href="https://github.com/Ajmalpshaik/Heron-AI/actions/workflows/gates.yml"><img src="https://github.com/Ajmalpshaik/Heron-AI/actions/workflows/gates.yml/badge.svg?branch=main" alt="Gates on main"></a>
  <a href="#status"><img src="https://img.shields.io/badge/compiles%20for%20Revit-2020%20to%202027-FD641A?style=flat-square" alt="Compiles for Revit 2020 to 2027"></a>
  <a href="#status"><img src="https://img.shields.io/badge/status-in%20development-FD641A?style=flat-square" alt="Status: in development"></a>
</p>

<p align="center">
  <a href="#what-it-is">What it is</a> ·
  <a href="#how-it-fits-together">How it fits together</a> ·
  <a href="#install">Install</a> ·
  <a href="#where-to-go-next">Where to go next</a> ·
  <a href="docs/README.md">Documentation</a> ·
  <a href="CONTRIBUTING.md">Contributing</a>
</p>

# Heron AI

> [!NOTE]
> **Modellers: Heron can be installed now.** It is an early build and it is **not signed yet**, so
> Windows warns you the first time. What has been checked and what has not is under [Install](#install).
>
> **Programmers and AI engineers, your thoughts are very welcome.** Read the code and share your
> suggestions, ideas or corrections through an Issue or a Discussion.

**A modular, agent-based AI engineering platform for BIM.**

> The user focuses on BIM. Heron AI focuses on everything behind the BIM work.

## What it is

Heron AI lets a BIM Modeler, BIM Coordinator or engineer **drive Revit by describing the work in
plain words** — *"select all ducts"*, *"which views have no template?"*, *"lay out sprinklers in these
rooms"*.

Claude Code works out what you meant. Heron finds the right tool, runs it inside Revit, checks the
result and keeps a record. You never need to know C#, the Revit API or anything else behind it.

It is **not** a chatbot, a coding assistant, or a plain MCP server.

### Three things you can ask

| You type | What Heron does |
|---|---|
| *"Which views have no view template?"* | Reads the model and lists them. A read changes nothing, so it always runs |
| *"Total duct length by size"* | Reads every duct and gives the length for each size |
| *"Select all ducts on Level 2"* | Selects them in Revit, so you can see them and carry on by hand |

A change to the model - placing, renaming, setting a value - waits until you turn **Changes** on, and
is one entry in Revit's Undo list. More on what you can ask: [**Using Heron**](docs/guide/using-heron.md).

## How it fits together

```mermaid
flowchart LR
    M(["<b>You, the modeller</b><br/><i>select all ducts</i>"])
    C["<b>Claude Code</b><br/>works out what you meant"]
    H["<b>Heron</b><br/>finds the right tool<br/>checks the rules"]
    S{{"<b>Changes switch</b><br/>off until you turn it on"}}
    R[("<b>Revit</b><br/>your model")]

    M -->|plain words| C
    C -->|MCP| H
    H -->|"read · always allowed"| R
    H -->|change| S
    S -->|"on · one Undo entry"| R
    R -.->|the answer| M

    classDef person fill:#F7F5F2,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef host fill:#FFFFFF,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef heron fill:#FD641A,stroke:#0F0F10,stroke-width:2px,color:#0F0F10
    classDef guard fill:#F5A524,stroke:#0F0F10,stroke-width:1.5px,color:#0F0F10
    classDef revit fill:#1B1B1F,stroke:#FD641A,stroke-width:2px,color:#F7F5F2
    class M person
    class C host
    class H heron
    class S guard
    class R revit
```

<details>
<summary>Same thing as plain text</summary>

```text
You, the modeller   "select all ducts"
     |  plain words
Claude Code         works out what you meant
     |  MCP
Heron               finds the right tool, checks the rules
     |-- read ------------------------------------> Revit  (always allowed)
     |-- change -> Changes switch, off by default -> Revit  (one Undo entry)
Revit -> the answer comes back to you
```

</details>

**Heron reads your model freely and changes nothing until you turn the Changes switch on.** Every change
it makes is one entry in Revit's Undo list. The full picture, part by part:
[**How Heron works**](docs/guide/how-heron-works.md).

## Install

The latest release is **[v0.5.0](https://github.com/Ajmalpshaik/Heron-AI/releases/latest)**: one file,
`HeronSetup-0.5.0-unsigned.exe`. It puts Heron into every Revit on your PC, 2020 to 2027, for your own
Windows user, with **no administrator rights**. Step by step, with troubleshooting, updating and
removing: [**Installing Heron**](docs/guide/install.md).

**Modellers: use the Setup file.** Downloading or cloning this repository is for developers - it has
no Revit add-in, and Heron answers only in a Claude Code chat opened in the Heron folder.

1. **Install Python once.** In Windows Terminal: `winget install Python.Python.3.12 --scope user`
2. **Close Revit**, and close Claude too if you want Heron added to Claude Code in the same go.
3. **Double-click `HeronSetup-0.5.0-unsigned.exe`.** Windows says *"Windows protected your PC"*
   because it is not signed yet: **More info**, then **Run anyway**.
4. In the **Heron Installer** window, leave the Revit years and both ticks on (*Set up Heron's AI
   side too* and *Add Heron to Claude Code*), press **Install**, wait for the report, then **Close**.
5. **Open Revit** and press **Heron** on the Heron tab. Then open Claude, **Code**, **This computer**,
   and ask, for example, *"total duct length by size"*.

**To update:** close Revit and every Claude chat, then run the newer Setup over the old one. **To
remove it:** Settings › Apps › Installed apps › Heron AI › Uninstall. Your own Heron settings and
history stay.

**What has been checked, and what has not** (the release notes say the same, for that exact file):

| | |
|---|---|
| **v0.5.0's Setup** | Its release notes say how it was built and checked, and what was run with that exact file |
| **A published Setup's own build in a Revit** | **Not seen loading yet.** v0.4.0's Setup was built from that release's own files, each checked against `checksums.txt`, and not run on any PC - its release notes say so; v0.3.0's was checked file by file and not installed into a Revit; an earlier Setup build loaded in Revit 2020 on 2026-11-16. Heron's add-in deployed from a build ran in Revit 2020 and 2024 for every tool proved there |
| **Run on the owner's PC with v0.2.0's Setup, 2026-11-16** | Installed Heron into Revit 2020, 2024, 2026 and 2027, its Python side said `READY`, and Uninstall took everything back out |
| **Never run** | Revit 2021, 2022, 2023 and 2025 |
| **Not signed** | No code-signing certificate yet ([D-190](docs/DECISIONS.md)). Every file on the release page is listed with its SHA-256 in `checksums.txt`, and the Setup's own SHA-256 is in the release notes |

Heron starts **read-only**: it changes nothing until you turn **Changes** on in its Settings window.
**What each tool does, and how to reach it:** [**the Revit tool catalogue**](docs/guide/revit-tool-catalogue.md) ·
**what changed:** [**CHANGELOG**](CHANGELOG.md) · everything a PC needs, and what is optional:
[**What to install**](docs/WHAT-TO-INSTALL.md) · the disk cost of each piece:
[**System requirements**](docs/guide/system-requirements.md).
Something wrong? Please [open an Issue](https://github.com/Ajmalpshaik/Heron-AI/issues).

## Where to go next

| You are… | Go to | You will find |
|---|---|---|
| **a BIM modeller** | [**Using Heron**](docs/guide/using-heron.md) · [**Revit tool catalogue**](docs/guide/revit-tool-catalogue.md) | What you can ask, every tool by job, and what keeps your model safe |
| **installing Heron** | [**Installing Heron**](docs/guide/install.md) · [**CHANGELOG**](CHANGELOG.md) | Download to first request, troubleshooting, updating, and what changed in each version |
| **setting up a PC** | [**What to install**](docs/WHAT-TO-INSTALL.md) · [**System requirements**](docs/guide/system-requirements.md) | Everything a PC needs, Python first, what is optional, and what each piece costs on disk |
| **office IT** | [**Privacy**](docs/guide/privacy.md) | What stays on the PC and what does not, every connection Heron makes, and where it keeps files |
| **changing Heron** | [**Changing Heron**](docs/guide/changing-heron.md) | Where each kind of code lives, the rules, and the checks before a pull request |
| **checking what is proven** | [**What is proven**](docs/guide/what-is-proven.md) | Built versus proven, item by item, and the commands that count it |

**Anyone else:** the owner starts at [FOR-THE-OWNER](docs/FOR-THE-OWNER.md) · an AI agent at
[AGENTS.md](AGENTS.md) · a BIM manager at [16 — Version Support](docs/16-version-support-strategy.md)
and [12 — Security & Permissions](docs/12-security-and-permissions.md). **Every document:**
[the documentation front door](docs/README.md).

## In short

Each card is the one-line version of a page. Click through for the whole of it.

### Four parts

**Heron Revit** (the add-in, in `revit/`) · **Heron MCP** (the bridge to the AI, in `mcp/`) ·
**Heron Brain** (the library and the calculations, in `brain/`) · **Heron Platform** (install,
update, settings, in `platform/`).
→ [How Heron works — Four parts](docs/guide/how-heron-works.md#four-parts)

### One request, step by step

You type; Claude Code asks Heron which tool fits; Heron runs it inside Revit in one named
`TransactionGroup`; the change is **one** entry in Revit's Undo list.
→ [How Heron works — One request, step by step](docs/guide/how-heron-works.md#one-request-step-by-step)

### What keeps the model safe

Heron only reads until **Changes** is on ([D-19](docs/DECISIONS.md)). Revit asks **Keep or Discard**
first while **Ask to Keep** is on ([D-126](docs/DECISIONS.md)), and Ctrl+Z takes the whole change back.
One exception: Revit may not bring back a deleted view, type or family, and Heron says so in that reply.
A tool's status - `DRAFT` or `PROVEN` - is a label and changes none of this
([D-249](docs/decisions/D-249.md)).
→ [What keeps the model safe](docs/guide/safety.md)

### Status

**Built and proven are different words here, on purpose.** The bridge — Phase 0 — is proven in Revit
2020 and 2024 ([HANDOVER §3](docs/handover-archive/2026-11-24-the-long-handover-kept-whole-when-handover-was-cut-to-one-page.md#3-what-has-been-witnessed-at-a-real-revit), [field notes](docs/00e-field-notes-proven-bridge.md));
most other parts are built and still owed a real Revit. No count is typed on these pages: how many
fragments are `PROVEN`, `DRAFT` or `DEPRECATED` comes from
`grep -h '^heron-status:' brain/fragments/*/fragment.yaml | sort | uniq -c`, and
`python tools/check-gaps.py` derives what is unfinished.
→ [What is proven](docs/guide/what-is-proven.md)

---

**Licence:** [Apache 2.0](LICENSE) · [Disclaimer](DISCLAIMER.md) · [Security](SECURITY.md) · [Privacy](docs/guide/privacy.md) ·
**Owner:** Ajmal PS · **Domain:** BIM / Revit engineering automation
