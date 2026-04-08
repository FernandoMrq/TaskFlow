# GENAI workflow notes

This file expands the AI section from [README.md](./README.md) Part 2.
It is intentionally narrow: only verified, real uses from this delivery are documented.

## Scope and boundaries

AI support is documented only in these six categories:

1. Separate task SDD generation.
2. Commit message and naming assistance.
3. Pattern-adherence review.
4. Repeated-code problem context.
5. Date validation reasoning (past vs "today").
6. Demo seeder data shaping from author-defined users.

Out of scope for this file: architecture auto-generation claims, RAG/embedding narratives, and fictional bug stories.

## Canonical uses with optional prompts/workflows

### 1) Separate task SDD generation
- **How AI was used:** Drafting workstream/task structure under `.tasks/` as a starting point.
- **Human verification:** Slice boundaries, dependencies, and acceptance criteria were reviewed and corrected by hand.
- **Optional prompt snippet:**
  - "Generate a phased task breakdown for this spec, with one executable slice per phase and explicit dependencies."

### 2) Commit messages and naming
- **How AI was used:** Proposing concise commit-message text and naming options for slices/branches.
- **Human verification:** Final wording was chosen manually to match actual diffs and repository style.
- **Optional prompt snippet:**
  - "Draft a commit message that explains why these docs/build changes were made, not only what changed."

### 3) Pattern-adherence review
- **How AI was used:** Cross-checking implementation against established project patterns (layering, auth boundaries, Orleans usage).
- **Human verification:** Recommendations were accepted only when confirmed in code and by build/test outcomes.
- **Optional workflow:**
  - Ask for a pattern check -> compare with current code -> keep only actionable, verifiable findings.

### 4) Repeated-code problem context
- **How AI was used:** Suggesting consistent structure where similar handlers/wiring repeated patterns.
- **Human verification:** Reuse decisions were applied only after local code review and compatibility checks.
- **Optional prompt snippet:**
  - "Given these repeated blocks, suggest one consistent pattern that keeps current behavior unchanged."

### 5) Date validation reasoning (past vs "today")
- **How AI was used:** Assisting reasoning about due-date validation with timezone-offset context.
- **Human verification:** Domain rules and request-header behavior remained the source of truth.
- **Optional prompt snippet:**
  - "Review this date-validation flow considering client timezone offset and 'today' boundaries."

### 6) Demo seeder data from author-defined users
- **How AI was used:** Helping shape idempotent seed data from predefined demo users/ids.
- **Human verification:** Final SQL values, identifiers, and constraints were checked against repository rules.
- **Optional prompt snippet:**
  - "Propose idempotent seed rows for these fixed demo users without inventing new personas."

## Tooling and policy notes

| Item | What was used in this workstream | Notes |
| --- | --- | --- |
| Editor/IDE | Cursor IDE | AI assistance used as drafting/review aid, not autonomous authority. |
| AI models/providers | Assistant models available through Cursor during implementation sessions | This repository does not claim a fixed single-provider setup for all steps. |
| Policy | Human-reviewed outputs only | No secrets/PII in prompts; accepted changes must match spec, codebase constraints, and validations. |

## Validation posture for AI-assisted output

- AI suggestions were treated as proposals.
- Accepted outcomes were validated through normal engineering checks (build/tests/review), with human sign-off.
- If README Part 2 and this file differ, README Part 2 is the canonical summary and this file must be updated to match it.
