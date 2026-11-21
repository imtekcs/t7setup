# Cleanup audit

Updated 2026-11-21. No deletions are authorized or performed by this documentation change. See [roadmap](ROADMAP.md).

## Current observations

The main root listing contained .github, .gitignore, README.md, T7PatchInstaller.sln, docs, global.json, packaging, src and tests. The docs listing contained PORTABLE-RELEASES.md. The .github listing contained dependabot.yml and workflows. These listings alone do not establish any file as obsolete.

No exact tracked file has yet been proven safe to delete. Do not manufacture deletion candidates to satisfy a cleanup request.

| Exact path | Finding | Proposed action | Risk / evidence needed |
| --- | --- | --- | --- |
| README.md | SDK requirement says .NET 8 while conversation reports migration | Verify global.json/project targets, then update documentation | Preserve existing instructions; reconcile supported publishing commands |
| docs/PORTABLE-RELEASES.md | Existing release documentation | Retain; review content and cross-link roadmap/validation | Not audited in depth in this session |
| packaging/ | Packaging/signing assets exist | Retain pending reference and supported-distribution review | Directory age or optional use does not imply obsolescence |
| .github/dependabot.yml | Existing dependency-update configuration | Retain; avoid duplicate automation | Configuration effectiveness not assessed |
| src/ and tests/ | Active implementation/test locations per README | Retain | Never delete recovery or regression tests as cleanup |

## Required audit before deletions

- [ ] Enumerate tracked files, build outputs and existing ignore rules.
- [ ] Search solution/project/workflow/script/docs references for each exact candidate.
- [ ] Distinguish generated output from source, fixtures and release assets.
- [ ] Preserve rollback tests, useful validation evidence, licenses and supported packaging.
- [ ] For duplicates, identify the authoritative replacement and update inbound references.
- [ ] List exact deletion paths, rationale, risk and validation plan for user approval.
- [ ] After approved deletion, run appropriate builds/tests and check documentation links.

Local sandbox folders, downloaded artifacts, backup directories and GitHub branches/releases are outside this cleanup scope. Do not remove them based on repository documentation cleanup.
