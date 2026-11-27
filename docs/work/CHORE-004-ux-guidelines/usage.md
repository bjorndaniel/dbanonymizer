# Token usage: CHORE-004-ux-guidelines

Every agent run on this work item: the model it used, its tokens, and the estimated
API cost in USD at the prices in the DevAgents config. Rows are added automatically.
The PM refreshes the totals when the item is committed (`node .devagents/devagents.mjs usage CHORE-004-ux-guidelines --write`).

<!-- devagents:usage-totals -->
**Total: $0.82** · 2 runs · 388.6k input (incl. cache) · 20.5k output

| Agent | Role | Model | Runs | Input | Cache write | Cache read | Output | Cost |
|---|---|---|---|---|---|---|---|---|
| Nora | ux-reviewer | claude-opus-5-5 | 1 | 16 | 50.7k | 274.8k | 14.2k | $0.59 |
| Mavis | ux-reviewer | claude-opus-5-5 | 1 | 6 | 19.1k | 44.0k | 6.3k | $0.23 |
<!-- /devagents:usage-totals -->

## Runs

| Time | Agent | Role | Run | Tier | Model | Input | Cache write | Cache read | Output | Cost USD | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 2026-11-27 20:19 | Nora | ux-reviewer | r1 | balanced | claude-opus-5-5 | 16 | 50707 | 274801 | 14212 | 0.5928 | claude |
| 2026-11-27 20:28 | Mavis | ux-reviewer | r1 | balanced | claude-opus-5-5 | 6 | 19130 | 43954 | 6334 | 0.2311 | claude |
