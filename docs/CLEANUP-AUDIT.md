# Cleanup audit

Updated 2026-11-21. No file deletion is authorized by this documentation change. Narrowing scope removes commitments, not working implementation or test files.

## Findings and decisions

| Path | Decision |
| --- | --- |
| README.md | Correct stale SDK instructions; clarify purpose, boundaries and links in this revision. |
| docs/ROADMAP.md | Replace broad active milestones with focused workflow; retain deferred ideas briefly. |
| docs/VALIDATION.md | Preserve Linux evidence; reconcile historical milestones without false compatibility claims. |
| docs/PORTABLE-RELEASES.md | Retain build/signing safeguards; correct obsolete rollout wording. |
| docs/COMPATIBILITY.md | Add an explicitly unverified matrix and upstream references. |
| src/, tests/ | Retain; safety/regression code is not unnecessary because scope narrowed. |
| packaging/ | Retain pending exact reference/distribution review; optional does not mean obsolete. |
| .github/dependabot.yml and workflows/ | Retain; do not duplicate or rewrite working automation for this docs PR. |

Approved deletion: `packaging/T7Setup.iss` was removed on 2026-11-29 with maintainer approval (PR #42); it was stale (version 1.2.0) and nothing in the build, workflows or docs used it. No other tracked file is currently proven safe to delete. Do not create a separate PROJECT-STATUS.md: concise history belongs in roadmap/validation. Dedicated-server/container/export-suite ideas are deferred planning, not evidence of existing files to remove.

## Before any future deletion

- [ ] Enumerate tracked candidates and inspect build/script/workflow/documentation references.
- [ ] Identify authoritative replacements for actual duplicates and update inbound links.
- [ ] Preserve fixtures, rollback tests, licenses, supported packaging and useful evidence.
- [ ] Obtain approval for exact paths, rationale and risk.
- [ ] Validate affected builds/tests and links after approved removal.

Local sandboxes, backups, downloaded artifacts, branches and releases are outside this audit; do not remove them as documentation cleanup.
