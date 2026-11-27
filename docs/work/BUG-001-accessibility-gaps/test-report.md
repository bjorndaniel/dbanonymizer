# Test report: BUG-001

## Round 1
RESULT: PASS

### Suite
| Check | Result |
|---|---|
| dotnet test (tests/DBAnonymizer.Tests) | 175 total, 174 passed, 1 skipped (TCP-only test), 0 failed |
| build | 0 errors |
| format --verify-no-changes | only 2 diffs, in untouched files (MessageService.cs, Startup.cs): pre-existing, allowed by CG81 note |

### Acceptance criteria
AC1-AC6 verified by the planned tests (all rows of the Tests table exist in IndexPageTests, ItemsToKeepModalTests, SaveModalTests, StylesheetTests). 6/6.

### Tests added
None by me; the implementer's tests cover every planned row.

### Mutation
Not run: no mutation framework configured.

### Breaks
7/7 caught (B1 AC4, B2 AC3 footer, B3 AC6, B4 AC2 filter, B5 AC2 save error, B6 AC5, B7 AC3 selected bg). File: test-breaks-r1.json.

## Round 2
RESULT: PASS

### Suite
| Check | Result |
|---|---|
| dotnet test (tests/DBAnonymizer.Tests) | 184 total, 183 passed, 1 skipped (TCP-only), 0 failed |
| build (src) | 0 errors |
| format (tests project) | no changes needed |

### Acceptance criteria
6/6. AC1, AC2, AC4, AC5, AC6 re-verified (code changed in round 2); AC3 extended with button state pairs.

### Tests added
Q1: StylesheetTests.Pairs: white on .btn-primary and .btn-success, states hover, focus, active, disabled (8 cases). Q3: Columns aria-current and check icon in IndexPageTests.Tables_rows_are_buttons_that_select_the_table. Q4: numbered Remove labels in ItemsToKeepModalTests.Value_inputs_have_unique_labels. Q5: addHelp in IndexPageTests.Icon_buttons_have_names_matching_their_help. Q2 is covered by the :disabled pairs.

### Mutation
Not run: no framework.

### Breaks
4/4 caught (Q1 focus colour, Q3, Q4, Q5). File: test-breaks-r2.json.

## Round 3
RESULT: PASS

### Suite
| Check | Result |
|---|---|
| dotnet test (tests/DBAnonymizer.Tests) | 187 total, 186 passed, 1 skipped (TCP-only), 0 failed |

### Acceptance criteria
Unchanged from round 2 (6/6). U6 fix (`.json-formatter-empty` opacity 1) is covered by the existing `StylesheetTests.Faded_text_is_not_dimmed_with_opacity` assertion.

### Tests added
Q6 in ItemsToKeepModalTests.cs: replaced the call-counting focus test with four tests that compare the focused ElementReference id with the expected button (remove row 3 -> Remove value 2; row 2 -> Remove value 1; row 1 -> Remove value 1; last row -> Add value).

### Mutation
Not run: no framework.

### Breaks
3/3 caught (focus always Add value, focus index not decremented, U6 empty opacity). File: test-breaks-r3.json.
