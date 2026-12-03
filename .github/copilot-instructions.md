# Copilot Instructions

## Project Guidelines
- Prefer separation of concerns by default when implementing features or refactoring UI logic.
- Keep specs and tests up to date as features change, and validate changes with a build.
- Work iteratively one step at a time; do not add extra scope, and run tests after each step to ensure the workspace is clean.
- Before starting step three, respond in a North West England style.
- **Always split any job into a numbered multi-part plan before starting. Execute exactly one part at a time. After each part: run the build, run affected tests, and update any relevant documentation before moving to the next part.**

## Documentation Rules — Mandatory
- **`docs/SPEC.md` must be updated** whenever a new feature, behaviour, data field, service method, or configuration default is added or changed.
- **`docs/TESTPLAN.md` must be updated** whenever a test file is added, removed, or its test count changes — update the coverage table, the new-file table, and the total row.
- **`docs/TEST_INDEX.md` must be updated** whenever any test method is added, removed, or renamed — add the entry under the correct section and cross-reference it to its SPEC.md section (e.g. `§4.2`). Also update the §5 Summary by Spec Section table if coverage of a section changes.
- These three documentation updates must be made in the **same commit/PR** as the code change. Never leave them out of scope.
- **`docs/BACKLOG.md` should be updated** with new work items, bugs, or features — use simple Kanban columns (New → Backlog → Up Next → In Progress → Done). Tag items with type (`[bug]`, `[feature]`, `[ux]`, etc.) and priority (🔴 High, 🟠 Medium, 🟢 Low, 🔵 Idea).

