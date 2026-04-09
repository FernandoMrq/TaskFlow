# GENAI workflow notes

This file expands the AI section from [README.md](./README.md) Part 2.
It is intentionally narrow: only verified, real uses I made in this delivery are documented (first person throughout).

## Scope and boundaries

I document AI support only in these seven categories:

1. Chat-first planning: I debate a goal with the assistant, we co-write a story of what to do, then I validate implementation together with it (pair-style).
2. Commit message and naming assistance.
3. Pattern-adherence review.
4. Repeated-code problem context.
5. Date validation reasoning (past vs "today").
6. Demo seeder data shaping from demo users I defined.
7. Markdown (`.md`) polish: clearer structure, readability, and alignment with specs and repo facts.

Out of scope for this file: architecture auto-generation claims, RAG/embedding narratives, and fictional bug stories.

## Canonical uses with optional prompts/workflows

### 1) Debate in chat → shared story → implement → align (pair-style)
- **How I used AI:** I started sessions with something concrete I wanted (a feature, a constraint, or a direction) and used the assistant to **debate and refine** it—not to receive a finished plan blindly. In the same chat thread, we **built a plain-language story** of what should be done (steps, scope, trade-offs). After I **implemented**, I **came back in the same workflow** to check whether the result **matched what we had agreed** in that story, and to run quick verifications (behavior, edge cases, consistency). That back-and-forth acted as a **lightweight pair** for sanity checks and **time-efficient** iteration rather than a single one-shot generation step.
- **What I verified:** I kept final say on requirements and code; I accepted the assistant’s suggestions only when they matched the spec, builds/tests, and my intent. When something diverged, I resolved it—I did not defer judgment to the model.
- **Optional prompt patterns (illustrative):**
  - "Here’s what I want to achieve: [goal]. Push back if you see risks, then help me turn this into an ordered story of what we should do."
  - "I implemented this; does it still match what we outlined? What should I double-check?"

### 2) Commit messages and naming
- **How I used AI:** I asked for concise commit-message text and naming options for slices/branches.
- **What I verified:** I picked final wording myself so it matched actual diffs and repository style.
- **Optional prompt snippet:**
  - "Draft a commit message that explains why these docs/build changes were made, not only what changed."

### 3) Pattern-adherence review
- **How I used AI:** I had the assistant cross-check implementation against established project patterns (layering, auth boundaries, Orleans usage).
- **What I verified:** I accepted recommendations only after confirming them in code and via build/test outcomes.
- **Optional workflow:**
  - I ask for a pattern check → I compare with current code → I keep only actionable, verifiable findings.

### 4) Repeated-code problem context
- **How I used AI:** I asked for a consistent structure where similar handlers/wiring repeated patterns.
- **What I verified:** I applied reuse decisions only after my own code review and compatibility checks.
- **Optional prompt snippet:**
  - "Given these repeated blocks, suggest one consistent pattern that keeps current behavior unchanged."

### 5) Date validation reasoning (past vs "today")
- **How I used AI:** I used it to reason through due-date validation with timezone-offset context.
- **What I verified:** I treated domain rules and request-header behavior as the source of truth—not the model’s narrative.
- **Optional prompt snippet:**
  - "Review this date-validation flow considering client timezone offset and 'today' boundaries."

### 6) Demo seeder data from users I defined
- **How I used AI:** I used it to help shape idempotent seed data from my predefined demo users/ids.
- **What I verified:** I checked final SQL values, identifiers, and constraints against repository rules myself.
- **Optional prompt snippet:**
  - "Propose idempotent seed rows for these fixed demo users without inventing new personas."

### 7) Markdown documentation polish (readability and adherence)
- **How I used AI:** I used it to improve my Markdown files—structure (headings, lists, tables), flow, and phrasing—so they are easier to scan and look more consistent. I also asked for passes that check **adherence**: wording and claims should match the specs and what the repo actually does, without marketing fluff or invented scope.
- **What I verified:** I kept every factual statement and boundary accurate; I dropped or rewrote suggestions that overstated features, contradicted code, or drifted from evaluator-facing honesty. The final tone and structure are mine.
- **Optional prompt snippet:**
  - "Edit this Markdown for clarity and consistent style with our README; flag anything that doesn’t match [paste spec or section]. Do not add features we didn’t build."

## Tooling and policy notes

| Item | What was used in this workstream | Notes |
| --- | --- | --- |
| Editor/IDE | Cursor IDE | I used AI as a drafting/review aid, not as autonomous authority. |
| AI models/providers | Assistant models available through Cursor during my implementation sessions | I do not claim a fixed single-provider setup for every step. |
| Policy | I reviewed outputs before accepting them | No secrets/PII in prompts; I only accepted changes that matched spec, codebase constraints, and validations. |

## Validation posture for AI-assisted output

- I treated AI suggestions as proposals.
- I validated accepted outcomes through normal engineering checks (build/tests/review) before I considered them done.
- If README Part 2 and this file differ, README Part 2 is the canonical summary and this file must be updated to match it.
