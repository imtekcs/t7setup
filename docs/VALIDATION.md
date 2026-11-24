# Validation evidence

Updated 2026-11-23. User reports, repository metadata and fresh execution are distinct. See [roadmap](ROADMAP.md) and [compatibility matrix](COMPATIBILITY.md).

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

## User-reported Windows shiversoftdev sandbox results

On 2026-11-23, the user supplied local CLI output and PowerShell verification results for two synthetic Windows game folders. No real-game recovery, patch execution or game launch was reported. These are user-executed source-run tests, not independently executed tests or published-application validation.

Environment reported by the installer: Microsoft Windows NT 10.0.26300.0, 64-bit OS. At evidence-recording time, the repository was clean at commit `a461851419ef330daa6ea4133965bac1af29e2b4` and SDK `10.0.404` was selected. Commit/SDK provenance was captured after testing, not independently at each operation; application/test-process architecture was not separately established.

Source: `shiversoftdev/t7patch`; release label: `Current`; asset: `t7patch_2.04.Windows.Only.zip`. The installer reported archive SHA-256 `4F1AA1AD662DDEFC55944134BF2EF5F2F11152CF5004A058BDB68EEFDBBF6A32` across the recorded previews/installations. This records the downloaded content identity; it does not establish verification against a separately trusted publisher checksum.

- [x] Clean-install preview: 25 files, zero overwrites; before/after snapshots matched.
- [x] Clean install: original fixture entries preserved; 25 patch files and a version 2 manifest added; destination path contained spaces.
- [x] GUI Uninstall after clean install: file hashes and directory entries matched the original baseline exactly.
- [x] Overwrite preview: 25 files, only `settings.json` marked for overwrite; baseline unchanged.
- [x] Install with backup: version 2 manifest recorded exactly `settings.json` in both `BackedUpFiles` and `OverwrittenFiles`; backup SHA-256 matched the saved original while installed settings differed.
- [x] GUI Restore: settings SHA-256 matched the original; backup remained intact; all 25 listed files remained present and the manifest was unchanged.
- [x] GUI Uninstall after Restore: manifest removed; game contents matched the original baseline excluding only the exact retained backup directory; backup settings still matched the original. Baseline comparison covered the unrelated sentinel and original `zone`/`players` directories.

Local evidence is retained in sandbox records `Shiversoftdev-20261123-134614-fca035dd` and `Shiversoftdev-Backup-20261123-141410-83bc437e`. Records include before/after snapshots and provenance; the overwrite sandbox also includes the saved manifest and backup/Restore/Uninstall verification records, with evidence-file hashes in its provenance record. These local records have not been published or independently reviewed as repository artifacts. Private paths and original configuration/backup contents are intentionally not included here.

### Direct Uninstall restoration follow-up

A separate user-executed Windows synthetic test on 2026-11-23 covered GUI Uninstall without prior Restore. Before installation, provenance recorded a clean repository at commit `7bb86281a0b9ab3e079ce19629285b8485048fc9`, SDK `10.0.404` and OS `Microsoft Windows 10.0.26300`. This is separate from the two earlier sandboxes whose commit/SDK provenance was recorded after testing.

- [x] Install with backup reported 25 files and one overwrite, `settings.json`, using the same source/release/asset and reported archive SHA-256 recorded above.
- [x] Before Uninstall, the backup matched the saved original by SHA-256, the live settings differed, the version 2 manifest recorded exactly one overwrite/backup, and all 25 listed files were present.
- [x] The user explicitly confirmed selecting GUI Uninstall directly without first using Restore.
- [x] After Uninstall, settings matched the original, the manifest was absent, and file hashes/directory entries matched baseline excluding only the exact retained backup directory. The retained backup settings also matched the original.

Local evidence is retained in `Shiversoftdev-DirectUninstall-20261123-180233-d026ee0d`, including pre-install provenance, the saved manifest, before/after verification records and a completed summary with supporting evidence-file SHA-256 hashes. These records remain local and are not independently executed or published-artifact validation.

Remaining gaps include shiversoftdev Linux lifecycle coverage, cancellation/failure/interruption cases, published Windows applications, clean-machine runtime independence and actual game/AAE compatibility. These results do not close the broader lifecycle or release-acceptance requirements.

## Attribution and outstanding validation

Commit cce592c5f9fcbfa8109379487ddf0eba1cf12384 and run 44790794258 were previously associated with the local artifact. Exact local-artifact provenance and that run association remain unverified.

- [ ] Link artifact identity, commit, relevant workflow and redacted evidence.
- [ ] Complete both-source and supported-platform lifecycle/failure tests in ROADMAP.md.
- [ ] Test clean-machine runtime independence and published Windows applications.
- [ ] Populate COMPATIBILITY.md with exact BO3/patch/AAE-or-Lite/map/environment and launch/gameplay results.
- [ ] Review final-commit checks, links, safety findings and release requirements.

No actual AAE/AAE Lite compatibility, all-map support, power-loss recovery, signing or release readiness is certified.

For each future record include date, tester, OS/architecture, artifact/commit, source/release/asset, target/game/mod/map where relevant, expected/actual outcome, logs, before/after evidence, limitations and PR links. Redact private paths/secrets; never upload game files or private backups/config by default.
