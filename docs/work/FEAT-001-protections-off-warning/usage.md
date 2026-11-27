# Token usage: FEAT-001-protections-off-warning

Every agent run on this work item: the model it used, its tokens, and the estimated
API cost in USD at the prices in the DevAgents config. Rows are added automatically.
The PM refreshes the totals when the item is committed (`node .devagents/devagents.mjs usage FEAT-001-protections-off-warning --write`).

<!-- devagents:usage-totals -->
**Total: $7.57** · 27 runs · 14.93M input (incl. cache) · 126.9k output

| Agent | Role | Model | Runs | Input | Cache write | Cache read | Output | Cost |
|---|---|---|---|---|---|---|---|---|
| Alan | pm | claude-opus-5-5 | 13 | 47 | 50.0k | 9.18M | 16.2k | $2.56 |
| Marian | planner | claude-opus-5-5 | 1 | 46 | 101.6k | 1.43M | 27.8k | $1.35 |
| Agnes | qa-reviewer | claude-opus-5-5 | 2 | 32 | 79.1k | 475.9k | 18.3k | $0.86 |
| Elizebeth | plan-reviewer | claude-opus-5-5 | 1 | 46 | 54.2k | 1.00M | 14.4k | $0.76 |
| Gordon | code-reviewer | claude-opus-5-5 | 2 | 28 | 66.5k | 383.9k | 8.3k | $0.58 |
| Mavis | ux-reviewer | claude-opus-5-5 | 2 | 30 | 48.0k | 385.6k | 7.2k | $0.46 |
| Bruce | security-reviewer | claude-opus-5-5 | 2 | 20 | 57.8k | 231.3k | 5.9k | $0.45 |
| Tommy | implementer | claude-sonnet-5-5 | 1 | 32 | 51.3k | 660.2k | 16.1k | $0.36 |
| Joan | tester | claude-sonnet-5-5 | 2 | 26 | 35.7k | 302.6k | 6.6k | $0.19 |
| Tommy | implementer | claude-haiku-5-5 | 1 | 20 | 39.6k | 288.7k | 6.0k | $0.01 |
<!-- /devagents:usage-totals -->

## Runs

| Time | Agent | Role | Run | Tier | Model | Input | Cache write | Cache read | Output | Cost USD | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 2026-11-27 21:00 | Alan | pm | turn (1/10) |  | claude-opus-5-5 | 1 | 1564 | 166590 | 1173 | 0.0693 | claude |
| 2026-11-27 21:06 | Marian | planner | r1 | balanced | claude-opus-5-5 | 46 | 101579 | 1428427 | 27819 | 1.3501 | claude |
| 2026-11-27 21:06 | Alan | pm | turn (1/4) |  | claude-opus-5-5 | 2 | 3120 | 217593 | 677 | 0.0820 | claude |
| 2026-11-27 21:09 | Elizebeth | plan-reviewer | r1 | balanced | claude-opus-5-5 | 46 | 54162 | 1000823 | 14442 | 0.7600 | claude |
| 2026-11-27 21:14 | Alan | pm | turn (1/6) |  | claude-opus-5-5 | 4 | 9085 | 727067 | 3010 | 0.2783 | claude |
| 2026-11-27 21:14 | Tommy | implementer | WP1 r1 | fast | claude-sonnet-5-5 | 32 | 51285 | 660249 | 16078 | 0.3551 | claude |
| 2026-11-27 21:16 | Alan | pm | turn (1/2) |  | claude-opus-5-5 | 7 | 5607 | 1285652 | 2347 | 0.3489 | claude |
| 2026-11-27 21:17 | Joan | tester | r1 | fast | claude-sonnet-5-5 | 16 | 21114 | 205551 | 3449 | 0.1079 | claude |
| 2026-11-27 21:18 | Alan | pm | turn |  | claude-opus-5-5 | 4 | 5509 | 753430 | 2170 | 0.2382 | claude |
| 2026-11-27 21:18 | Bruce | security-reviewer | r1 | deep | claude-opus-5-5 | 12 | 41368 | 159244 | 3777 | 0.3143 | claude |
| 2026-11-27 21:19 | Alan | pm | turn (1/2) |  | claude-opus-5-5 | 3 | 4393 | 576777 | 1385 | 0.1782 | claude |
| 2026-11-27 21:19 | Gordon | code-reviewer | r1 | balanced | claude-opus-5-5 | 18 | 48321 | 281702 | 5478 | 0.4076 | claude |
| 2026-11-27 21:19 | Alan | pm | turn |  | claude-opus-5-5 | 4 | 2786 | 782929 | 288 | 0.1846 | claude |
| 2026-11-27 21:19 | Mavis | ux-reviewer | r1 | balanced | claude-opus-5-5 | 22 | 34021 | 311058 | 5671 | 0.3458 | claude |
| 2026-11-27 21:19 | Alan | pm | turn |  | claude-opus-5-5 | 4 | 2754 | 788458 | 435 | 0.1884 | claude |
| 2026-11-27 21:20 | Agnes | qa-reviewer | r1 | balanced | claude-opus-5-5 | 16 | 54684 | 262373 | 12424 | 0.5744 | claude |
| 2026-11-27 21:21 | Alan | pm | turn |  | claude-opus-5-5 | 2 | 4292 | 402073 | 1490 | 0.1446 | claude |
| 2026-11-27 21:22 | Tommy | implementer | WP1 r2 | light | claude-haiku-5-5 | 20 | 39579 | 288743 | 5993 | 0.0108 | claude |
| 2026-11-27 21:22 | Alan | pm | turn |  | claude-opus-5-5 | 2 | 1255 | 417164 | 806 | 0.1096 | claude |
| 2026-11-27 21:23 | Joan | tester | r2 | fast | claude-sonnet-5-5 | 10 | 14553 | 97045 | 3118 | 0.0773 | claude |
| 2026-11-27 21:23 | Alan | pm | turn |  | claude-opus-5-5 | 4 | 2298 | 868343 | 1820 | 0.2285 | claude |
| 2026-11-27 21:24 | Mavis | ux-reviewer | r2 | balanced | claude-opus-5-5 | 8 | 14012 | 74502 | 1563 | 0.1163 | claude |
| 2026-11-27 21:24 | Alan | pm | turn |  | claude-opus-5-5 | 4 | 4165 | 874600 | 300 | 0.2143 | claude |
| 2026-11-27 21:24 | Gordon | code-reviewer | r2 | balanced | claude-opus-5-5 | 10 | 18165 | 102207 | 2814 | 0.1676 | claude |
| 2026-11-27 21:24 | Alan | pm | turn |  | claude-opus-5-5 | 6 | 3145 | 1323378 | 322 | 0.2963 | claude |
| 2026-11-27 21:25 | Agnes | qa-reviewer | r2 | balanced | claude-opus-5-5 | 16 | 24430 | 213552 | 5911 | 0.2831 | claude |
| 2026-11-27 21:25 | Bruce | security-reviewer | r2 | deep | claude-opus-5-5 | 8 | 16456 | 72072 | 2094 | 0.1386 | claude |
