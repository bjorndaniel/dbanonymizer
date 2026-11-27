# Token usage: CHORE-001-architecture

Every agent run on this work item: the model it used, its tokens, and the estimated
API cost in USD at the prices in the DevAgents config. Rows are added automatically.
The PM refreshes the totals when the item is committed (`node .devagents/devagents.mjs usage CHORE-001-architecture --write`).

<!-- devagents:usage-totals -->
**Total: $0.18** · 2 runs · 142.7k input (incl. cache) · 5.2k output

| Agent | Role | Model | Runs | Input | Cache write | Cache read | Output | Cost |
|---|---|---|---|---|---|---|---|---|
| Theo | planner | claude-sonnet-5-5 | 1 | 8 | 24.4k | 59.3k | 3.0k | $0.10 |
| Marian | planner | claude-sonnet-5-5 | 1 | 6 | 22.1k | 36.9k | 2.2k | $0.08 |
<!-- /devagents:usage-totals -->

## Runs

| Time | Agent | Role | Run | Tier | Model | Input | Cache write | Cache read | Output | Cost USD | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 2026-11-27 20:12 | Theo | planner | r1 | fast | claude-sonnet-5-5 | 8 | 24389 | 59258 | 3027 | 0.0972 | claude |
| 2026-11-27 20:23 | Marian | planner | r1 | fast | claude-sonnet-5-5 | 6 | 22112 | 36923 | 2192 | 0.0809 | claude |
