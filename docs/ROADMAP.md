# Focused roadmap

Updated 2026-11-30. Supersedes the earlier broad feature plan. Goal: an understandable, safe, recoverable BO3 patch-installation workflow for nontechnical players, with AAE/AAE Lite Workshop Zombies compatibility treated as a testable target, not a guarantee.

See [compatibility](COMPATIBILITY.md), [validation](VALIDATION.md) and [portable releases](PORTABLE-RELEASES.md).

## Completed foundations

GitHub merge metadata was reviewed; historical test claims below are attributed PR records, not fresh execution. PR #12, #13 and #16, and the run numbers recorded for them, refer to this project's earlier repository, which is no longer available. They do not match pull requests in this repository. PR numbers from #34 onward refer to this repository.

- [x] PR #12 merged: scoped rollback safety, retained recovery data and five regression cases. PR records successful run 44787177028 and earlier owner-reported Windows/.NET 8 build with 14 tests.
- [x] PR #16 merged into migration branch: Linux payload-root normalization and four regression tests. PR records both-source previews and 18 tests.
- [x] PR #13 merged into main: .NET 10, portable CLI/GUI, Windows x64/x86 and Linux x64 CI. PR records successful run 44789707532; release skipped.
- [x] User-reported Scroptss synthetic install/backup/Restore/Uninstall recorded in VALIDATION.md.

Completed foundations do not close separate safety or game-compatibility gaps.

## 1. Establish the correct workflow

- [ ] Record BO3 build, patch source/release/asset, AAE or AAE Lite version, map and Windows/Linux environment.
- [ ] Establish whether installing patch files actually addresses the intended compatibility problem; distinguish it from game rollback or alternative-client installation.
- [ ] Test representative AAE and AAE Lite workflows separately. Do not build an exhaustive map database.
- [ ] Review latest-release selection; design an explicit validated default without silently adopting untested releases. Older compatibility-tested does not mean more secure.
- [ ] Explain every supported source, requirements, limitations, official links, last review date and evidence-based reason for choosing it; keep advanced alternatives secondary.

## 2. Safe installation and recovery

- [ ] Review manifest path confinement including resolved paths, ownership rules, modified/unrelated-file preservation and protected game files.
- [ ] Validate destination, permissions, free space, backup destination and conflicting operations before writes.
- [x] Refuse a real install over an existing install record (dry run warns); skip other-platform archives in the asset fallback; re-check the download URL and cap download and archive size; refuse install destinations under links below the game folder (PR #43, `72dd42e`). Automated tests only; no manual published-application validation yet.
- [x] Add CLI `--uninstall` and `--restore`; make the CLI refuse a reinstall before downloading, with a short message; list a detected patch file once on Windows; stop checkout steps persisting credentials (PRs #45 and #47). The CLI reinstall refusal and uninstall were checked manually against a synthetic Windows folder; automated tests cover only the detection and install-record helper.
- [ ] Confirm destination/effects for Restore/Uninstall; document precise source-specific behavior.
- [ ] Test cancellation, failed downloads, unwritable/invalid destinations and isolated rollback/interruption behavior. Never fault-test live games.
- [x] Record user-reported Windows source-run shiversoftdev clean-install/uninstall and overwrite-backup/Restore/Uninstall-after-Restore tests, including unrelated sentinel preservation and paths with spaces; see VALIDATION.md for evidence and limitations.
- [x] Record a separate user-reported Windows source-run test demonstrating GUI Uninstall restoration without prior Restore; pre-install provenance and before/after hash evidence are described in VALIDATION.md.
- [ ] Complete remaining shiversoftdev lifecycle coverage, including Linux testing; published-app and failure/interruption acceptance remain separate.
- [ ] Investigate update-check Not Found; distinguish download completion, hash recording and trusted checksum verification.

## 3. Streamline the existing interfaces

- [ ] Inspect current detection/UI before redesign; auto-select one validated game candidate, ask for multiple, retain Browse/Rescan and visible full destination.
- [ ] Prototype one guided installation screen with secondary recovery/help and expandable technical details; avoid committing to a large dashboard.
- [ ] Explain purpose, source/version, backup, preview, approval, progress and next steps in plain language.
- [ ] Invalidate previews after relevant inputs change; disable conflicting operations and explain cancellation availability.
- [ ] Bundle short offline walkthrough, recovery help and troubleshooting links; explain Restore versus Uninstall.
- [ ] Test keyboard access, contrast, scaling, resizing and long paths on both desktop platforms.

## 4. Proportionate reporting for all functions

- [ ] Provide consistent outcomes for detection, validation, dry run, download/verification, install, backup, Restore/recovery, uninstall, updates, settings and diagnostics/export across sources and CLI/GUI.
- [ ] Use structured results and staged events: intended versus actual changes, warnings, backup/recovery evidence and safe next steps. Do not log sensitive settings values.
- [ ] Distinguish success, warnings, preview, cancellation, no-change failure, verified rollback, recovery required and interrupted/unknown state.
- [ ] Start with recent-operation summary, expandable log, copy summary, TXT and redacted ZIP export; add JSON only if useful for support/testing.
- [ ] Preserve useful evidence on interruption, redact at collection/export, preview bundle contents and exclude game/config/backup contents by default. No automatic uploads.
- [ ] Avoid navigation noise/recursive export reports; report-export failure must not relabel a successful installation as failed.

## 5. Release acceptance

- [x] Record user-reported locally published Windows x64 CLI preview/install-with-backup and published GUI direct Uninstall restoration; see VALIDATION.md for artifact identities, evidence, findings and limitations. This does not close the broader acceptance gate.
- [x] v1.2.8 published 2026-11-30 from commit `e2be68a`. The Windows x64 and x86 archive hashes matched their checksum files and the x64 CLI reported 1.2.8 (user-reported); see VALIDATION.md. This does not close the broader acceptance gate.
- [ ] Validate published Windows x64/x86 CLI/GUI and Linux x64 CLI/GUI, including clean machines without .NET and sandbox lifecycle.
- [ ] Keep Core business rules, shared Avalonia presentation, CLI equivalents and user documentation aligned; platform-specific behavior still needs testing.
- [ ] Validate target game/mod/map behavior only after safety checks; do not equate CI or copying files with game functionality.
- [ ] Review dependencies, licensing, signatures/checksums and final artifacts; publication remains separate from merge.
- [ ] Record exact artifact/commit, test conditions, results and limitations; review final PR checks and links.

## Deferred / not release commitments

Dedicated servers, hosting/SteamCMD/services, Quadlets, Docker/Podman products, advanced Distrobox integration, read-only-game overlays, general mod/client management, PDF/DOCX/CSV/HTML export suites, searchable history dashboards and exhaustive map catalogs. Reconsider only for demonstrated user needs. Basic permission diagnostics and user-writable state remain relevant on immutable/container environments; do not disable OS immutability or imply Distrobox isolates host files.

## Maintenance rules

Every completed change needs PR/commit and relevant evidence. Distinguish implementation, merge, CI, manual testing and release. Keep useful tests/packaging, avoid duplicate status documents/issues, and require exact-path approval before deletion. Issue forms, a PR template, Dependabot and CodeQL are in place; further contributor, security or automation work is a separate small follow-up, not feature expansion.
