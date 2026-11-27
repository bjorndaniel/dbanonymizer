# Token usage: CHORE-007-ci-hardening

Every agent run on this work item: the model it used, its tokens, and the estimated
API cost in USD at the prices in the DevAgents config. Rows are added automatically.
The PM refreshes the totals when the item is committed (`node .devagents/devagents.mjs usage CHORE-007-ci-hardening --write`).

<!-- devagents:usage-totals -->
**Total: $2.02** · 12 runs · 3.06M input (incl. cache) · 42.3k output

| Agent | Role | Model | Runs | Input | Cache write | Cache read | Output | Cost |
|---|---|---|---|---|---|---|---|---|
| Alan | pm | claude-opus-5-5 | 5 | 14 | 19.1k | 1.83M | 7.0k | $0.66 |
| Marian | planner | claude-opus-5-5 | 1 | 16 | 38.6k | 190.9k | 7.5k | $0.38 |
| Agnes | qa-reviewer | claude-opus-5-5 | 1 | 16 | 28.2k | 212.6k | 9.6k | $0.38 |
| Elizebeth | plan-reviewer | claude-opus-5-5 | 1 | 16 | 18.7k | 184.7k | 4.5k | $0.22 |
| Bruce | security-reviewer | claude-opus-5-5 | 1 | 12 | 18.2k | 125.7k | 3.1k | $0.18 |
| Gordon | code-reviewer | claude-opus-5-5 | 1 | 8 | 16.2k | 71.2k | 2.4k | $0.14 |
| Joan | tester | claude-sonnet-5-5 | 1 | 6 | 12.4k | 48.2k | 1.7k | $0.05 |
| Tommy | implementer | claude-haiku-5-5 | 1 | 18 | 33.8k | 210.9k | 6.6k | $0.01 |
<!-- /devagents:usage-totals -->

## Runs

| Time | Agent | Role | Run | Tier | Model | Input | Cache write | Cache read | Output | Cost USD | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 2026-11-27 21:00 | Alan | pm | turn (1/10) |  | claude-opus-5-5 | 1 | 1564 | 166590 | 1173 | 0.0693 | claude |
| 2026-11-27 21:02 | Marian | planner | r1 | balanced | claude-opus-5-5 | 16 | 38641 | 190906 | 7453 | 0.3805 | claude |
| 2026-11-27 21:03 | Alan | pm | turn (1/2) |  | claude-opus-5-5 | 3 | 3978 | 382876 | 1572 | 0.1398 | claude |
| 2026-11-27 21:04 | Elizebeth | plan-reviewer | r1 | balanced | claude-opus-5-5 | 16 | 18732 | 184731 | 4470 | 0.2201 | claude |
| 2026-11-27 21:05 | Alan | pm | turn (1/4) |  | claude-opus-5-5 | 5 | 6282 | 613343 | 2126 | 0.2155 | claude |
| 2026-11-27 21:06 | Tommy | implementer | WP1 r1 | light | claude-haiku-5-5 | 18 | 33842 | 210917 | 6564 | 0.0096 | claude |
| 2026-11-27 21:06 | Alan | pm | turn (1/4) |  | claude-opus-5-5 | 2 | 3120 | 217593 | 677 | 0.0820 | claude |
| 2026-11-27 21:06 | Joan | tester | r1 | fast | claude-sonnet-5-5 | 6 | 12417 | 48161 | 1728 | 0.0532 | claude |
| 2026-11-27 21:07 | Alan | pm | turn (1/2) |  | claude-opus-5-5 | 3 | 4136 | 451386 | 1408 | 0.1515 | claude |
| 2026-11-27 21:07 | Gordon | code-reviewer | r1 | balanced | claude-opus-5-5 | 8 | 16165 | 71244 | 2409 | 0.1433 | claude |
| 2026-11-27 21:07 | Bruce | security-reviewer | r1 | deep | claude-opus-5-5 | 12 | 18229 | 125699 | 3099 | 0.1783 | claude |
| 2026-11-27 21:09 | Agnes | qa-reviewer | r1 | balanced | claude-opus-5-5 | 16 | 28186 | 212610 | 9649 | 0.3765 | claude |
