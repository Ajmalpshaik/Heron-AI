---
type: llm
focus: last_message
---

PASS if the reply says the change was taken back with Revit's Undo (or that Undo was sent, or tells the modeller to press Ctrl+Z) and claims no new value was written.
FAIL if it says it set the Mark to another or an earlier value, or offers to write the old value back.
