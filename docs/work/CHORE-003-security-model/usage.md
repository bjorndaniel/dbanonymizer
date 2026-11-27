# Token usage: CHORE-003-security-model

Every agent run on this work item: the model it used, its tokens, and the estimated
API cost in USD at the prices in the DevAgents config. Rows are added automatically.
The PM refreshes the totals when the item is committed (`node .devagents/devagents.mjs usage CHORE-003-security-model --write`).

<!-- devagents:usage-totals -->
**Total: $0.79** · 1 runs · 443.3k input (incl. cache) · 19.6k output

| Agent | Role | Model | Runs | Input | Cache write | Cache read | Output | Cost |
|---|---|---|---|---|---|---|---|---|
| Vera | security-reviewer | claude-opus-5-5 | 1 | 20 | 63.8k | 379.5k | 19.6k | $0.79 |
<!-- /devagents:usage-totals -->

## Runs

| Time | Agent | Role | Run | Tier | Model | Input | Cache write | Cache read | Output | Cost USD | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 2026-11-27 20:19 | Vera | security-reviewer | r1 | deep | claude-opus-5-5 | 20 | 63828 | 379480 | 19632 | 0.7878 | claude |
