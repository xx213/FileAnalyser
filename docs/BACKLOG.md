# FileVault — Backlog

Lightweight Kanban-style backlog for bugs, features, tech-debt, and ideas.
Maintained by developers and AI assistants in lieu of ADO / Jira.

---

## How to use

| Column | Meaning |
|--------|---------|
| `🆕 New` | Captured but not yet triaged |
| `📋 Backlog` | Triaged, accepted, not yet scheduled |
| `🔜 Up Next` | Prioritised for the next session/sprint |
| `🚧 In Progress` | Actively being worked on |
| `✅ Done` | Completed (move here then archive periodically) |
| `❌ Won't Fix` | Declined / out of scope |

**Priority:** 🔴 High · 🟠 Medium · 🟢 Low · 🔵 Idea

**Type tags:** `[bug]` `[feature]` `[ux]` `[tech-debt]` `[docs]` `[test]` `[perf]`

Add a new item by copying the template at the bottom of this file.

---

## 🆕 New

_Nothing here yet._

---

## 📋 Backlog

_Nothing here yet._

---

## 🔜 Up Next

_Nothing here yet._

---

## 🚧 In Progress

_Nothing here yet._

---

## ✅ Done

| ID | Title | Type | Closed |
|----|-------|------|--------|
| BL-001 | Open CSV/JSON file automatically after export | `[ux]` | 2026 |
| BL-002 | Default export filename derived from scanned folder path (slug) | `[ux]` | 2026 |
| BL-003 | Open destination folder after Copy All Files to Folder | `[ux]` | 2026 |
| BL-004 | Copy All Files to Folder command (preserve structure, no dup detection) | `[feature]` | 2026 |
| BL-005 | Export button lifecycle — enable on scan complete, disable on clear | `[bug]` | 2026 |

---

## ❌ Won't Fix

_Nothing here yet._

---

## Item template

Copy and fill in for each new item.

```markdown
### BL-XXX — <short title>

| Field | Value |
|-------|-------|
| **ID** | BL-XXX |
| **Type** | [bug] / [feature] / [ux] / [tech-debt] / [docs] / [test] / [perf] |
| **Priority** | 🔴 High / 🟠 Medium / 🟢 Low / 🔵 Idea |
| **Status** | 🆕 New |
| **Raised by** | Developer / AI / User |
| **Raised on** | YYYY-MM-DD |
| **Spec ref** | §X.Y (if applicable) |

**Description**
One or two sentences describing the problem or desired behaviour.

**Acceptance criteria**
- [ ] Criterion one
- [ ] Criterion two

**Notes / links**
- Related items: BL-YYY
```
