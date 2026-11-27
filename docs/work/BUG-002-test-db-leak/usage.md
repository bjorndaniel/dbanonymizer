# Token usage: BUG-002-test-db-leak

Every agent run on this work item: the model it used, its tokens, and the estimated
API cost in USD at the prices in the DevAgents config. Rows are added automatically.
The PM refreshes the totals when the item is committed (`node .devagents/devagents.mjs usage BUG-002-test-db-leak --write`).

<!-- devagents:usage-totals -->
**Total: $8.67** · 34 runs · 21.49M input (incl. cache) · 202.6k output

| Agent | Role | Model | Runs | Input | Cache write | Cache read | Output | Cost |
|---|---|---|---|---|---|---|---|---|
| Alan | pm | claude-opus-5-5 | 17 | 76 | 80.8k | 16.34M | 23.1k | $4.38 |
| Agnes | qa-reviewer | claude-opus-5-5 | 3 | 54 | 112.6k | 835.6k | 37.7k | $1.49 |
| Elizebeth | plan-reviewer | claude-opus-5-5 | 2 | 38 | 66.8k | 511.6k | 25.0k | $0.94 |
| Gordon | code-reviewer | claude-opus-5-5 | 2 | 24 | 67.8k | 294.2k | 17.1k | $0.74 |
| Joan | tester | claude-sonnet-5-5 | 3 | 58 | 80.3k | 816.3k | 24.0k | $0.52 |
| Bruce | security-reviewer | claude-opus-5-5 | 2 | 18 | 38.3k | 173.1k | 5.0k | $0.33 |
| Marian | planner | claude-sonnet-5-5 | 2 | 20 | 39.8k | 204.4k | 10.0k | $0.22 |
| Tommy | implementer | claude-haiku-5-5 | 3 | 84 | 137.4k | 1.70M | 60.7k | $0.06 |
<!-- /devagents:usage-totals -->

## Runs

| Time | Agent | Role | Run | Tier | Model | Input | Cache write | Cache read | Output | Cost USD | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 2026-11-27 21:00 | Alan | pm | turn (1/10) |  | claude-opus-5-5 | 1 | 1564 | 166590 | 1173 | 0.0693 | claude |
| 2026-11-27 21:01 | Marian | planner | r1 | fast | claude-sonnet-5-5 | 14 | 25779 | 149903 | 5685 | 0.1363 | claude |
| 2026-11-27 21:01 | Alan | pm | turn |  | claude-opus-5-5 | 4 | 3278 | 501271 | 858 | 0.1437 | claude |
| 2026-11-27 21:05 | Elizebeth | plan-reviewer | r1 | balanced | claude-opus-5-5 | 30 | 50411 | 432388 | 20759 | 0.7538 | claude |
| 2026-11-27 21:05 | Alan | pm | turn (1/4) |  | claude-opus-5-5 | 5 | 6282 | 613343 | 2126 | 0.2155 | claude |
| 2026-11-27 21:06 | Marian | planner | r2 | fast | claude-sonnet-5-5 | 6 | 14017 | 54532 | 4364 | 0.0841 | claude |
| 2026-11-27 21:06 | Alan | pm | turn (1/4) |  | claude-opus-5-5 | 2 | 3120 | 217593 | 677 | 0.0820 | claude |
| 2026-11-27 21:07 | Elizebeth | plan-reviewer | r2 | balanced | claude-opus-5-5 | 8 | 16434 | 79220 | 4226 | 0.1826 | claude |
| 2026-11-27 21:14 | Alan | pm | turn (1/6) |  | claude-opus-5-5 | 4 | 9085 | 727067 | 3010 | 0.2783 | claude |
| 2026-11-27 21:14 | Tommy | implementer | WP1 r1 | light | claude-haiku-5-5 | 54 | 57598 | 1217000 | 35271 | 0.0370 | claude |
| 2026-11-27 21:16 | Alan | pm | turn (1/2) |  | claude-opus-5-5 | 7 | 5607 | 1285652 | 2347 | 0.3489 | claude |
| 2026-11-27 21:21 | Joan | tester | r1 | fast | claude-sonnet-5-5 | 18 | 24357 | 205678 | 3732 | 0.1188 | claude |
| 2026-11-27 21:21 | Alan | pm | turn (1/2) |  | claude-opus-5-5 | 4 | 5400 | 821211 | 1165 | 0.2308 | claude |
| 2026-11-27 21:22 | Bruce | security-reviewer | r1 | balanced | claude-opus-5-5 | 10 | 18484 | 97068 | 2519 | 0.1623 | claude |
| 2026-11-27 21:22 | Alan | pm | turn |  | claude-opus-5-5 | 6 | 4495 | 1260840 | 437 | 0.2969 | claude |
| 2026-11-27 21:22 | Gordon | code-reviewer | r1 | balanced | claude-opus-5-5 | 8 | 22532 | 72250 | 5984 | 0.2468 | claude |
| 2026-11-27 21:23 | Alan | pm | turn |  | claude-opus-5-5 | 4 | 3327 | 863119 | 335 | 0.2060 | claude |
| 2026-11-27 21:25 | Agnes | qa-reviewer | r1 | balanced | claude-opus-5-5 | 16 | 30429 | 216496 | 13493 | 0.4654 | claude |
| 2026-11-27 21:27 | Alan | pm | turn (1/3) |  | claude-opus-5-5 | 4 | 7223 | 908759 | 2371 | 0.2870 | claude |
| 2026-11-27 21:28 | Tommy | implementer | WP1 r2 | light | claude-haiku-5-5 | 18 | 43995 | 340033 | 20646 | 0.0192 | claude |
| 2026-11-27 21:29 | Alan | pm | turn |  | claude-opus-5-5 | 6 | 4929 | 1426085 | 1286 | 0.3504 | claude |
| 2026-11-27 21:32 | Joan | tester | r2 | fast | claude-sonnet-5-5 | 22 | 32052 | 364856 | 14126 | 0.2579 | claude |
| 2026-11-27 21:33 | Alan | pm | turn (1/2) |  | claude-opus-5-5 | 5 | 4424 | 1222917 | 1677 | 0.3135 | claude |
| 2026-11-27 21:35 | Gordon | code-reviewer | r2 | balanced | claude-opus-5-5 | 16 | 45259 | 221927 | 11146 | 0.4937 | claude |
| 2026-11-27 21:35 | Alan | pm | turn |  | claude-opus-5-5 | 6 | 5399 | 1520600 | 495 | 0.3572 | claude |
| 2026-11-27 21:37 | Agnes | qa-reviewer | r2 | balanced | claude-opus-5-5 | 22 | 43411 | 375005 | 14143 | 0.5750 | claude |
| 2026-11-27 21:37 | Alan | pm | turn |  | claude-opus-5-5 | 4 | 5695 | 1034344 | 1890 | 0.2902 | claude |
| 2026-11-27 21:38 | Tommy | implementer | WP1 r3 | light | claude-haiku-5-5 | 12 | 35786 | 138866 | 4771 | 0.0082 | claude |
| 2026-11-27 21:38 | Alan | pm | turn |  | claude-opus-5-5 | 4 | 2819 | 1053188 | 995 | 0.2531 | claude |
| 2026-11-27 21:40 | Joan | tester | r3 | fast | claude-sonnet-5-5 | 18 | 23904 | 245763 | 6135 | 0.1457 | claude |
| 2026-11-27 21:41 | Alan | pm | turn |  | claude-opus-5-5 | 4 | 2768 | 1082446 | 1176 | 0.2622 | claude |
| 2026-11-27 21:44 | Agnes | qa-reviewer | r3 | balanced | claude-opus-5-5 | 16 | 38796 | 244068 | 10090 | 0.4447 | claude |
| 2026-11-27 21:44 | Alan | pm | turn |  | claude-opus-5-5 | 6 | 5379 | 1633003 | 1047 | 0.3906 | claude |
| 2026-11-27 21:44 | Bruce | security-reviewer | r3 | balanced | claude-opus-5-5 | 8 | 19827 | 76044 | 2454 | 0.1635 | claude |
