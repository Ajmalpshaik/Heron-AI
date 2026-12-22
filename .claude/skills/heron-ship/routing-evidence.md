# Routing evidence: the rules for a sentence set

Beside [SKILL.md](SKILL.md) §3a, moved out of it word for word. **Read this before you measure what a card's
words moved.**

`check-change` says a card whose routing text changed owes `check-routing` and `check-intrusion`. Those
say every capability is still reachable; **what moved, sentence by sentence, is
`score-routing.py --sentences`** ([`tools/README.md`](../../../tools/README.md) has every flag). Rows
5b-481, 5b-485 and 5b-510 each built it by hand in a scratch folder; do not build it again.

```bash
WORK="$(mktemp -d)"     # rough work goes outside Heron's folder, never beside it (AGENTS.md); s.yaml goes here
git worktree add --detach "$WORK/main-wt" origin/main
python tools/score-routing.py --sentences "$WORK/s.yaml" --tree "$WORK/main-wt" --backend lexical --out "$WORK/main.json"
python tools/score-routing.py --sentences "$WORK/s.yaml" --backend lexical --compare "$WORK/main.json"
git worktree remove "$WORK/main-wt"
```

- **Freeze the sentences before you edit the card**, each with `want <CAPABILITY>`, `not-a-write` or
  `neutral`. A set written after the edit measures the edit's own words back.
- **Name the backend.** One: `lexical`, the search every PC, the owner's included, and CI share since
  D-203 removed `model` on 2026-11-26 (row 485 measured `+rerank` too, until D-201 removed the
  re-ranker). `--backend model` exits 2. A `--tree` from before D-203 still holds the trained encoder in
  its code, and a `lexical` run turns it off there, so main-against-branch measures one search on both
  sides.
- **The order of a card's utterances moves nothing.** It did while the re-ranker read a card's identity
  and its first eight (D-134, superseded by D-201); the words and nearness routes read them all.
- **A refused run is the point, not a nuisance.** Row 481's "both backends" were not the backends asked
  for, found later. The tool refuses to write, or to compare against, a run whose answers ran on
  another backend.
- **Every `bad` line is a finding to report**, and it exits 0 (D-100). Never reword a sentence to buy it
  back.
- **Trying wordings for an identity?** Build each in full and run `--sentences` on it. The offline
  re-scoring screen (`--identities`) went with the re-ranker it re-scored for (D-201).
