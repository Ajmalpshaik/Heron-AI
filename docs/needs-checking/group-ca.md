# Needs checking — Group CA

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone.
> **The register's rules, and every group's place in it, are on that page.** A new row for this group
> goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads
> it back into the register for every tool that reads the register.

## Group CA - family parameters switched between type and instance, in the order their formulas allow (2026-10-04)

**Tracked as GitHub issue [#976](https://github.com/Ajmalpshaik/Heron-AI/issues/976) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**The owner's PC, Revit 2024, on an UNSAVED scratch family made for the purpose - never on a saved family
of his.** Asked for on 2026-10-04, when his PPR gate valve would not resize to its pipe because its sizes
are type parameters (row [5b-308](../fragment-issues/section-5b-rows-301-325.md)):

- [`add-family-parameters`](../../brain/fragments/add-family-parameters/fragment.yaml) - `ADD_FAMILY_PARAMETERS`, FRG-PAR-022, version 2 (`switchExisting`)

**What is already measured, and it is NOT a signed proof.** Scratch Family17 (Revit 2024, session 8804,
made with CREATE_FAMILY_DOCUMENT from Metric Generic Model and never saved) was built as the gate valve is,
in small: A = 50 mm (type), B = A * 2 and C = B + 1 mm (type formulas), a Domestic Cold Water pipe connector
sized by A, and a dimension between two planes labelled B. Run with `validate --in Family17 --write`, rolled
back: all to instance switched C, B, A and read back as instance with the connector on A and the label on B
kept; A alone was refused naming B. With the family kept as instance and read by REPORT_FAMILY_PARAMETERS
(formulas unchanged), back to type switched A, B, C; C alone was refused naming C. The family was put back
to type afterwards and read again. Compiles on all eight releases (2026-10-04).

| # | Check | Expected |
|---|---|---|
| **CA1** | The run records in `brain/proof-drafts/runs/` read and signed | `accept --by` on the owner's word; until then DRAFT **Proof read 2026-12-03 (R2, a cloud session, no Revit) - still owed.** add-family-parameters is PROVEN at version 4 (signed 2026-11-02, P1102 Family, Revit 2020) but the item asks for the run records of version 2's switchExisting case, which CA2 to CA8 still name as owed - the signature is not struck for that reason. |
| **CA2** | On a COPY of a family whose nested family has a TYPE parameter linked to a host parameter, that host parameter switched to instance | Refused naming the nested family and its type parameter; nothing switched |
| **CA3** | On a COPY of a saved family with a type catalogue (.txt) beside it, a catalogue column switched to instance | Refused naming the column; nothing switched |
| **CA4** | A reporting parameter switched to type | Revit's own refusal quoted first and the whole call rolled back - **record the words**: whether Revit refuses this is not yet measured |
| **CA5** | The first positive case on Revit 2020 | The same order and read-back as on 2024 |
| **CA6** | The gate valve itself, in the session that owns it, `all` to instance | Either switched with the connectors and the nested handwheel's link kept, or refused naming exactly what blocks it - **never touched from this group's runs** |
| **CA7** | A family holding a parameter really called `All`, switched with parameterNames all | Refused as ambiguous, nothing switched (added after review, 2026-10-04; compiled, not yet run) |
| **CA8** | An Image parameter switched to instance | Refused by name before anything changes - Revit's MakeInstance throws on one (added after review; compiled, not yet run) |

### Ready to run (2026-12-09)

Written in a cloud session with no Revit - nothing here has been run. UNSAVED scratch families only; CA6 is the one exception and runs only in the session that owns the gate valve, on the owner's word.

**Job file (Revit 2024):** `python tools/batch-prove.py tools/jobs/switch-family-parameters-ca-revit2024-2026-12-09.yaml --release 2024 --dry-run` - ADMIN, so it prints the `heron_bridge_client.py validate --allow-publish ...` command to type with **Admin** and **Changes** on. It shares the `add-family-parameters@2024` record with Group BS's file: whichever is signed first, the other says ALREADY, and this group's switch case is then by chat below.

**CA1** is the owner's signature on what that run records - nothing to type in chat.

**By chat, Ask to Keep ON, Admin on; Undo after each:**

1. **CA2.** On a COPY of a family whose nested family has a type parameter linked to a host parameter: *"Switch <host parameter> to instance."* **Pass:** refused naming the nested family and its parameter; nothing switched.
2. **CA3.** On a COPY of a saved family with a type catalog (.txt) beside it: *"Switch <a catalog column> to instance."* **Pass:** refused naming the column.
3. **CA4 (record).** *"Switch <a reporting parameter> to type."* **Write down Revit's exact words**; the whole call must roll back.
4. **CA5 (Revit 2020).** The Family17 arrangement: *"Switch all family parameters to instance."* **Pass:** C, B, A switched in that order, read back, the connector on A and the label on B kept - as on 2024.
5. **CA6.** Only in the session that owns *TRG_PLMB_VLV_PPR Gate Valve_GV_R0*, on the owner's word: *"Switch all family parameters to instance."* **Pass:** switched with connectors and the handwheel link kept, or refused naming exactly what blocks it. Press **Discard** unless the owner says Keep.
6. **CA7.** In a scratch family holding a parameter really called *All*: *"Switch parameters all to instance."* **Pass:** refused as ambiguous, nothing switched.
7. **CA8.** In a scratch family with an Image parameter: *"Switch <image parameter> to instance."* **Pass:** refused by name before anything changes.
