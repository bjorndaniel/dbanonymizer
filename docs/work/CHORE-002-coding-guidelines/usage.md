# Token usage: CHORE-002-coding-guidelines

Every agent run on this work item: the model it used, its tokens, and the estimated
API cost in USD at the prices in the DevAgents config. Rows are added automatically.
The PM refreshes the totals when the item is committed (`node .devagents/devagents.mjs usage CHORE-002-coding-guidelines --write`).

<!-- devagents:usage-totals -->
**Total: $1.39** · 2 runs · 1.10M input (incl. cache) · 33.3k output

| Agent | Role | Model | Runs | Input | Cache write | Cache read | Output | Cost |
|---|---|---|---|---|---|---|---|---|
| Omar | code-reviewer | claude-opus-5-5 | 1 | 38 | 76.5k | 924.0k | 21.3k | $0.99 |
| Gordon | code-reviewer | claude-opus-5-5 | 1 | 8 | 28.5k | 74.8k | 12.1k | $0.40 |
<!-- /devagents:usage-totals -->

## Runs

| Time | Agent | Role | Run | Tier | Model | Input | Cache write | Cache read | Output | Cost USD | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 2026-11-27 20:16 | Omar | code-reviewer | r1 | balanced | claude-opus-5-5 | 38 | 76530 | 924028 | 21264 | 0.9929 | claude |
| 2026-11-27 20:28 | Gordon | code-reviewer | r1 | balanced | claude-opus-5-5 | 8 | 28458 | 74776 | 12068 | 0.3986 | claude |
