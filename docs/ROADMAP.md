# Project roadmap

Planning baseline: 2026-11-21. Proposals below are not implemented-feature claims. See [validation evidence](VALIDATION.md), [cleanup audit](CLEANUP-AUDIT.md), and [portable releases](PORTABLE-RELEASES.md).

## Status and completion rules

Distinguish proposed, implemented, merged, CI-validated, manually tested, and released. Each completed implementation item must link its PR/commit and appropriate acceptance evidence. Keep detailed history in validation records and linked PRs rather than copying the commit log. Preserve self-contained portable Windows x64/x86 and Linux x64 CLI/GUI builds, shared Core rules and shared Avalonia UI. Major changes require cross-platform parity and published-artifact validation, not compilation alone.

## Foundations and history reconciliation

The current README describes shared Core, CLI, Avalonia GUI, multiple sources, preview, backups, Restore/Uninstall and redacted diagnostics. These descriptions are not independent acceptance tests.

- [ ] Verify rollback-safety milestones and remaining separate safety findings against [PR #12](../../pull/12).
- [ ] Verify .NET 10 migration, publishing and CI milestones against [PR #13](../../pull/13), project files and workflows.
- [ ] Verify Linux payload-root milestone against [PR #16](../../pull/16).
- [ ] Reconcile earlier issues, commits and test runs; link duplicates instead of creating replacement issues.
- [ ] Correct README's .NET 8 SDK requirement after checking global.json, target frameworks and portable release documentation; distinguish build prerequisites from end-user prerequisites.

## P0: safety and release validation

- [ ] Review manifest path confinement, including resolved paths/symlinks; reject operations outside the approved target.
- [ ] Define uninstall ownership rules, preserving unrelated and subsequently modified files.
- [ ] Require explicit destination/effects confirmation for Restore and Uninstall.
- [ ] Add preflight for target validity, permissions, free space, backup destination and conflicting operations.
- [ ] Complete shiversoftdev sandbox install/backup/Restore/Uninstall; verify unrelated sentinel files and paths with spaces.
- [ ] Test cancellation, invalid/unwritable targets and network/download failures in disposable sandboxes.
- [ ] Design isolated published-binary rollback/interruption tests; never use live game files for fault injection.
- [ ] Test Linux published CLI/GUI in a clean desktop VM without separately installed .NET.
- [ ] Test published Windows x64/x86 CLI/GUI startup and full sandbox lifecycle.
- [ ] Gate real-game launch/patch verification behind safety validation; do not infer functionality from copying files.
- [ ] Investigate reported update-check Not Found result and distinguish installer/patch update checks.
- [ ] Make download/checksum wording match checks actually performed.
- [ ] Review release integrity, signing, licensing/third-party notices and release acceptance checklist.

## P1: detection and installed state

- [ ] Inspect actual detection before redesign; cover supported Steam layouts and secondary/custom libraries.
- [ ] Auto-select one validated candidate; require choice for several; retain Browse/Rescan.
- [ ] Label detected, remembered and manual destinations; show full/resolved path and rejection reasons.
- [ ] Inspect installed source/version, manifest validity, missing/modified files and backup availability without guessing ownership.
- [ ] Keep CLI equivalents and stable exit codes/noninteractive behavior; consider JSON output.

## P1: streamlined GUI and documentation

- [ ] Inspect current AXAML/view models/screenshots, then prototype Install, Manage installation, Activity & reports, and Help & diagnostics.
- [ ] Keep destination/state prominent; distinguish patch source/version from installer version.
- [ ] Preview additions/replacements/backups/warnings before explicit approval; invalidate stale plans after inputs change.
- [ ] Show staged progress, completion summary and expandable logs; disable conflicting commands and explain cancellation limits.
- [ ] Separate Restore/Uninstall from Install; explain precise semantics before confirmation.
- [ ] Provide short inline explanations and accessible expanded help for every substantive function.
- [ ] Bundle offline getting-started, safety/recovery and troubleshooting help with curated, validated upstream/project links.
- [ ] Cover detection, access, downloads, dependencies, game/Proton launch, recovery and containers; do not imply unsupported fixes.
- [ ] Test keyboard navigation, accessible names, contrast, scaling, resizing and long paths on Windows/Linux.

## P1: source information for every supported source

- [ ] Provide maintainer, purpose, selected release/asset, documented features, requirements, limitations, official links and last-reviewed date.
- [ ] Explain evidence-based reasons to choose each source; avoid unsupported safer/better/stabler rankings.
- [ ] Compare sources side by side and retain bundled offline descriptions.
- [ ] Separate upstream claims, installer support, platform installation tests and actual game verification.

## P1/P2: all-function reporting

- [ ] Use shared structured operation IDs, parent/child stages, timestamps, duration and persisted final state; do not infer outcomes by parsing log strings.
- [ ] Cover detection, target validation, preview/dry run, download/verification, install, backup, Restore/recovery, uninstall, updates, settings and diagnostics/export for every source and CLI/GUI.
- [ ] Record planned versus actual file changes, backup/rollback evidence, warnings and safe next steps.
- [ ] Distinguish completion, warnings, preview, cancellation before changes, verified cancellation recovery, failure without changes, verified rollback, recovery required and interrupted/unknown state.
- [ ] Never equate installation with a verified working game; never claim rollback without evidence.
- [ ] Persist incrementally; add searchable/filterable history, summary/details, retention and explicit deletion controls.
- [ ] Avoid navigation noise and recursive export history; export errors must not change installation outcome.
- [ ] Add TXT, Markdown, JSON, offline HTML and ZIP support bundles first; PDF next; optional DOCX and CSV later.
- [ ] Keep renderers separate from installer Core; validate dependency licenses, fonts, Unicode and self-contained publishing on all targets.
- [ ] Redact secrets/personal paths; preview exports; exclude game/backup/config contents by default; encode HTML; no automatic uploads.
- [ ] Test privacy at collection and export, interrupted records, outcome consistency and equivalent exports across platforms.

## P2: immutable and container compatibility

- [ ] Test an immutable desktop without changing the base OS; use user-writable state locations and clear native-dependency diagnostics.
- [ ] Refuse read-only game targets clearly; defer overlays/staged copies until recovery semantics are designed.
- [ ] Test rootless Podman and document Docker one-shot CLI with explicit target mounts and persistent backups/logs.
- [ ] Validate UID/GID ownership and SELinux; avoid privileged mode, engine sockets, blanket chown/relabel and broad host mounts.
- [ ] Test Distrobox discovery/permissions; document that shared host files are not an isolation boundary.

## Research / deferred

- [ ] Establish upstream compatibility with the precise dedicated-server executable before claiming support; distinguish client/server/unknown targets.
- [ ] Keep hosting, SteamCMD, ports and service lifecycle separate from installer scope.
- [ ] Consider rootless Quadlets only for a validated use case; no automatic patching at boot/login/server restart by default.

## Follow-up maintenance (separate scope)

- [ ] Review need for CONTRIBUTING, PR/bug templates, private security reporting instructions, architecture overview and release checklist.
- [ ] Keep roadmap, validation evidence, delivered release notes and user instructions distinct.
- [ ] Audit cleanup candidates and obtain exact-path deletion approval before removing files.
