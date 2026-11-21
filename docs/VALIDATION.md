# Validation evidence

Updated 2026-11-21. User reports, repository metadata and fresh execution are distinct. See [roadmap](ROADMAP.md) and [compatibility matrix](COMPATIBILITY.md).

## Repository observations

PRs [#12](https://github.com/imtekcs/COD-BO3-T7-PATCH-INSTALLER/pull/12) and [#13](https://github.com/imtekcs/COD-BO3-T7-PATCH-INSTALLER/pull/13) are merged into main. [#16](https://github.com/imtekcs/COD-BO3-T7-PATCH-INSTALLER/pull/16) merged into the migration branch before integration. Their descriptions record historical tests as summarized in ROADMAP.md; those logs were not independently rerun here. global.json selects SDK 10.0.100 with latestFeature roll-forward and no prerelease.

For documentation commit c4f5f2514d26a8dac344878df3358fa1501d8e26, [run 44910893355](https://github.com/imtekcs/COD-BO3-T7-PATCH-INSTALLER/actions/runs/44910893355) returned successful Linux x64, Windows x64 and Windows x86 checks; release skipped. Later commits require their own check review. This does not prove interactive GUI use or an x86 test-process architecture.

## User-reported Linux sandbox results

Synthetic game only; no live BO3 changes or game launch reported.

- [x] Scroptss v3.09 preview: four root-level files, one configuration overwrite, no destination changes.
- [x] Install with backup: t7patch.conf, t7patchloader.dll, dsound.dll and t7patch.dll.
- [x] Backup configuration exactly matched the synthetic original; manifest recorded installed files/backup.
- [x] Redirected XDG data/temp isolated state; temporary folder empty after successful installation.
- [x] Restore returned exact original configuration while retaining DLLs and manifest.
- [x] Uninstall removed DLLs/manifest, preserved original configuration, backup directory and zone/players directories.

The user provided cmp/find output for Restore/Uninstall. Earlier conversation also reported CLI help/version, GUI detection, both-source previews and Core tests. These are not fresh execution in this documentation session. Prior Windows source/Core tests are not published Windows application validation.

## Attribution and outstanding validation

Commit cce592c5f9fcbfa8109379487ddf0eba1cf12384 and run 44790794258 were previously associated with the local artifact. Exact local-artifact provenance and that run association remain unverified.

- [ ] Link artifact identity, commit, relevant workflow and redacted evidence.
- [ ] Complete both-source and supported-platform lifecycle/failure tests in ROADMAP.md.
- [ ] Test clean-machine runtime independence and published Windows applications.
- [ ] Populate COMPATIBILITY.md with exact BO3/patch/AAE-or-Lite/map/environment and launch/gameplay results.
- [ ] Review final-commit checks, links, safety findings and release requirements.

No actual AAE/AAE Lite compatibility, all-map support, power-loss recovery, signing or release readiness is certified.

For each future record include date, tester, OS/architecture, artifact/commit, source/release/asset, target/game/mod/map where relevant, expected/actual outcome, logs, before/after evidence, limitations and PR links. Redact private paths/secrets; never upload game files or private backups/config by default.
