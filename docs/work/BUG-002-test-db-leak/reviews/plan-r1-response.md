# Planner response to plan review round 1: BUG-002 Integration tests leak LocalDB databases

**Planner:** Marian
**Review answered:** `reviews/plan-r1.md`
**Plan revised in round:** 2

| Finding | Severity | Response | What changed, or why not |
|---------|----------|----------|--------------------------|
| P1 | major | accepted | Step 1 reproduces with 3-4 parallel runs and records SQL error numbers; step 2 retries 1205, 5061, 3702 with bounded backoff. |
| P2 | major | accepted | Manual cleanup removed from step 1; Tests check the run's own databases via `DB_ID` and file existence; plain count only when no other run is active. |
| P3 | minor | accepted | Automated regression test in `SqlServerFixtureTests.cs` (Tests table); manual Ctrl+C check in step 4. |
| P4 | minor | accepted | Step 2: SINGLE_USER, never OFFLINE, `DB_ID` guards; step 3 catches follow CG20/CG21 and exclude `OperationCanceledException`. |
| P5 | minor | accepted | Step 5: run only while no tests run, names target server, "databases" plural. |
| P6 | nit | accepted | Plan trimmed. |
