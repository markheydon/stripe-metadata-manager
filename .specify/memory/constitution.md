<!--
Sync Impact Report
- Version change: 1.0.0 → 1.1.0
- Modified principles: none
- Added sections: Core Principles — VII. Warnings as Errors
- Removed sections: none
- Follow-up TODOs: none
-->

# Stripe Metadata Manager Constitution

## Core Principles

### I. Security by Design

- Secrets and credentials MUST NOT appear in source code, committed configuration, or
  logs.
- Access to external systems MUST be authenticated and authorized before any operation
  executes.
- User-supplied input MUST be validated at system boundaries before use.
- Sensitive data MUST be excluded from logs, error messages, and user-visible output
  unless explicitly required and approved in the feature spec.

**Rationale**: The utility manages third-party account metadata; compromise of credentials
or data leakage is unacceptable.

### II. Separation of Concerns

- Each component MUST have a single, clearly defined responsibility.
- Presentation, business logic, and external integration MUST reside in separate units;
  no unit MAY combine two of these concerns.
- Business rules MUST NOT depend on presentation or transport details.
- Dependencies MUST flow inward; outer layers MUST NOT contain logic belonging to inner
  layers.

**Rationale**: Clear boundaries enable independent testing, safer changes, and
predictable architecture.

### III. Explicit Error Handling

- Every operation MUST define expected outcomes for both success and failure.
- Errors MUST NOT be swallowed, ignored, or replaced with silent defaults without
  explicit handling documented in the spec.
- Failure states MUST be observable to callers, operators, or users as appropriate to
  the context.
- Recovery or retry behavior MUST be specified when transient failures are possible.

**Rationale**: Metadata operations against external systems fail predictably; silent
failure causes data corruption and untraceable incidents.

### IV. Testability

- Every behavior described in a feature specification MUST have corresponding automated
  verification before the change merges.
- Business logic MUST be exercisable without live external services or user interface
  interaction.
- New or changed behavior MUST be covered by tests that fail before implementation when
  following spec-driven delivery.

**Rationale**: Untested metadata changes are high-risk; automated verification is the
primary quality gate.

### V. Traceability

- Every implementation change MUST trace to a documented requirement in a feature
  specification or an approved amendment to that specification.
- Every specification requirement MUST map to at least one task and one verification
  method.
- Pull requests MUST identify the specification and tasks they fulfill.

**Rationale**: Metadata utilities require auditability; orphaned code cannot be reviewed
or safely maintained.

### VI. Documented Behavior

- Public interfaces and non-obvious behavior MUST be documented.
- Documentation MUST be updated in the same change when observable behavior changes.
- Documentation MUST describe purpose, inputs, outputs, and failure modes sufficient for
  a reviewer to verify correctness without reading implementation details.

**Rationale**: Undocumented behavior cannot be reviewed, tested, or operated reliably.

### VII. Warnings as Errors

- Compiler, analyzer, and linter warnings MUST be treated as errors.
- Builds and quality checks MUST fail when warnings are present.
- Changes that introduce new warnings MUST resolve them before merge.
- Warning suppressions MUST be explicit, narrowly scoped, and justified in the pull
  request or feature specification; blanket or project-wide suppressions are not
  permitted without an approved constitution amendment.

**Rationale**: Warnings signal latent defects and accumulating debt; tolerating them
weakens quality gates and allows regressions to pass unnoticed.

## Scope Discipline

- Changes MUST be limited to the stated scope of the feature, fix, or amendment.
- Unrelated refactoring, formatting-only churn, or speculative capability MUST NOT be
  bundled with scoped work.
- New capabilities MUST originate from an approved feature specification; implementation
  MUST NOT precede specification.

**Rationale**: Scope creep obscures review, increases regression risk, and erodes
traceability.

## Compliance Verification

- Specifications, plans, tasks, and pull requests MUST be reviewable against each
  principle in this constitution with a yes/no determination.
- A pull request MUST NOT merge when any applicable principle receives a "no" without
  an approved constitution amendment or explicit spec exception recorded in the feature
  specification.
- Complexity beyond what the specification requires MUST be justified in the plan or
  pull request description before merge.
- Build and static-analysis output MUST report zero warnings for the change to pass
  compliance review.

**Rationale**: Principles without enforcement decay; every artifact is a compliance
checkpoint.

## Governance

- This constitution is the highest-order project governance document. It supersedes
  informal practice when they conflict.
- Technology choices, libraries, frameworks, coding conventions, and tooling belong in
  `docs/tech-stack.md`, guidelines, or decision logs — not in this constitution.
- Amendments require: (1) a documented rationale, (2) identification of affected
  principles, (3) a semantic version bump per policy below, and (4) update of
  `LAST_AMENDED_DATE`.
- Versioning policy: MAJOR for backward-incompatible principle removals or redefinitions;
  MINOR for new principles or materially expanded guidance; PATCH for clarifications and
  non-semantic wording.
- Compliance review is expected at specification, planning, task generation, and pull
  request stages.

**Version**: 1.1.0 | **Ratified**: 2026-07-31 | **Last Amended**: 2026-07-31
