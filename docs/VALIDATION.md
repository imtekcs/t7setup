# Validation evidence

Updated 2026-11-30. User reports, repository metadata and fresh execution are distinct. See [roadmap](ROADMAP.md) and [compatibility matrix](COMPATIBILITY.md).

## Repository observations

PR #12, #13 and #16, and the run numbers recorded for them, refer to this project's earlier repository, which is no longer available. They do not match pull requests in this repository. PR numbers from #34 onward refer to this repository. Lower PR numbers and some commit hashes recorded in the older entries below may come from the earlier repository: the commits `efa6422`, `bcbdbb4`, `a461851` and `c4f5f25` were checked and are not present in this repository, and PR #24 here is an unrelated version bump.

PRs #12 and #13 are merged into main. #16 merged into the migration branch before integration. Their descriptions record historical tests as summarized in ROADMAP.md; those logs were not independently rerun here. global.json selects SDK 10.0.100 with latestFeature roll-forward and no prerelease.

For documentation commit c4f5f2514d26a8dac344878df3358fa1501d8e26, run 44910893355 returned successful Linux x64, Windows x64 and Windows x86 checks; release skipped. Later commits require their own check review. This does not prove interactive GUI use or an x86 test-process architecture.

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

## User-reported published Windows x64 sandbox results

On 2026-11-23, the user tested locally published, self-contained single-file Windows x64 CLI and GUI executables built from clean commit `bcbdbb4e84c5cefb9acb4df3dddd1d79de2624a4`, using SDK `10.0.404` on Windows `10.0.26300`. These were local publish outputs, not downloaded CI artifacts. The CLI reported version `1.2.0`; the machine has .NET installed.

Executable SHA-256 identities:

- CLI: `22CB17E36E30183330BCBC8959E0238C4CD26D7A2123E4BA5965FA718031AA63`
- GUI: `D7FBEEE47559AAE4D5A47CA2CA0FCD1C71001EAA652D8978C1D4D366E0226C00`

The synthetic destination contained a non-executable game marker, original `settings.json`, an unrelated sentinel and `zone`/`players` directories. Source was `shiversoftdev/t7patch`, release label `Current`, asset `t7patch_2.04.Windows.Only.zip`. Preview and installation reported archive SHA-256 `4F1AA1AD662DDEFC55944134BF2EF5F2F11152CF5004A058BDB68EEFDBBF6A32`; this identifies downloaded content, not independent publisher-checksum authentication. The installer update check was skipped.

- [x] Published CLI `--version` and `--help` returned exit code 0.
- [x] Published CLI preview planned 25 files and one overwrite, `settings.json`; before/after file hashes and directory entries matched.
- [x] Published CLI installation with backup returned exit code 0. Backup settings matched the saved original while installed settings differed; original fixture files and directories were preserved.
- [x] Version 2 manifest listed 25 files and exactly `settings.json` as overwritten/backed up. The GUI-launch preflight required all listed files to be present.
- [x] The user confirmed direct Uninstall through the published GUI without prior Restore. Subsequent verification found restored and retained-backup settings identical to the original, the manifest absent, and the destination equal to baseline excluding only the exact retained backup directory.

Local evidence is retained under `Published-WinX64-20261123-215335-8c7a9849`, with consolidated summary `completed-lifecycle-20261123-220626-deafa355`. Records include publish provenance/logs, executable hashes, smoke/preview/install checks, a saved manifest, GUI-launch records and final verification; the consolidated evidence inventory contains 24 file hashes. Evidence remains local, is not independently rerun, and is not an upload bundle. Private absolute paths and configuration/backup contents are not included here.

Historical findings from this earlier artifact were Octokit trimming warning `IL2104`, a hidden exit keypress prompt with redirected dry-run output, and computed-download-hash wording that implied independent verification. See the follow-up below for subsequent fixes and scoped retest results; this earlier artifact's results are unchanged.

This validates only the recorded CLI-install/GUI-direct-Uninstall synthetic sequence. Published GUI installation, separate Restore, Windows x86, Linux lifecycle, clean-machine runtime independence, cancellation/failure/interruption and actual game/AAE compatibility remain unvalidated by this test. No release-readiness claim is made.

## Published Windows x64 follow-up: controlled GUI Restore and untrimmed CLI

On 2026-11-23, the user supplied published-application console output, GUI status reports and PowerShell inventory/hash verification for the separate synthetic trials below. These are user-executed local tests, not independently executed tests or downloaded CI-artifact validation. No patch executable or actual game launch was reported.

### Controlled published GUI Install and Restore

Published GUI SHA-256: `20CBAB2636D0D4EAC1A201BF2269C7F340B018F41EE1CDAF52A6F94B2E8E2E0A`. Setup checked this identity before creating the fresh synthetic destination. The baseline recorded source commit `efa642260b374225e848ad5dfbdeaad4d952c82e`; this baseline field alone is not independent build-provenance verification.

- [x] The user reported exactly one successful GUI installation before selecting Restore latest backup.
- [x] Before Restore, version 2 manifest listed 25 files, all present; exactly one backup directory matched the manifest. Only `settings.json` was overwritten/backed up; its backup matched the original while installed settings differed.
- [x] The user reported the GUI status "Backup restored."
- [x] After Restore, settings and retained-backup SHA-256 both matched the original: `58D543DE9A239BCCD7DCBDE705AC83181278DEBBEFBF9366EC638B04724BC793`.
- [x] The manifest remained unchanged, all 25 manifest-listed files remained present, and a full path/type/length/SHA-256 inventory comparison matched the installed state with only the expected settings restoration. Unrelated fixture entries remained preserved.

An earlier, separate trial included an accidental second installation before Restore. It is retained separately and is not counted as validation of restoring the original pre-first-install settings.

Local evidence: parent record `Published-GUI-Restore-20261123-224237-a6f3ed6c`, trial `restore-retest-20261123-225316-7a38c573`, pre-Restore evidence `installed`, and final evidence `restored-20261123-225654-5ce85612`. This sequence did not include a subsequent Uninstall.

### Untrimmed published CLI dry-run and actual installation

Published CLI SHA-256: `6EFCC91CA732A688AE41FCA0568CB63FB78C9367570C2143118AAAACEB8E9E86`; recorded executable length: 38,156,945 bytes. The earlier publish completed with exit code 0 and no IL trimming warnings. Published `--version` reported `1.2.0`; `--version` and `--help` returned exit code 0.

Both subsequent trials checked this executable hash immediately before execution. Installer output reported Windows NT `10.0.26300.0` and a 64-bit OS. Both used an explicit synthetic destination, `--repo shiversoftdev/t7patch`, `--backup`, `--yes` and `--skip-update-check`.

Source/release/asset: `shiversoftdev/t7patch`, `Current`, `t7patch_2.04.Windows.Only.zip`. Both runs reported downloaded archive SHA-256 `4F1AA1AD662DDEFC55944134BF2EF5F2F11152CF5004A058BDB68EEFDBBF6A32`. This is downloaded-content identity, not verification against an independently trusted publisher checksum. The tested output described it as a downloaded archive SHA-256 rather than an independently verified download.

- [x] Dry-run with `--dry-run`: release lookup, download, extraction and preview completed; plan contained 25 files and one overwrite, `settings.json`; exit code 0. Before/after destination inventories matched.
- [x] Actual installation with `--install`: exit code 0; version 2 manifest listed 25 files, all present; exactly one backup directory matched the manifest; only `settings.json` was overwritten/backed up.
- [x] Actual-install backup settings matched the original SHA-256 `45940BB6824D7D3687F1E002DB7B99A2D3EBDC672CC28F400EBD965D3927284E`, while installed settings differed. Original executable marker, sentinel and `players`/`zone` directories were preserved.
- [x] The user explicitly confirmed that both commands returned to PowerShell automatically without any input. Actual installation printed a post-install menu but did not wait for a selection. The earlier hidden-keypress behavior was not reproduced for these successful argument combinations.

Local evidence is under `Untrimmed-CLI-20261123-223116-9986e06e`, with trials `dry-run-20261123-225852-bf5d24fb` and `actual-install-20261123-230126-595c7bae`. Records include invocation/baseline data, destination inventories and verification results; actual installation also retained the original synthetic settings and a manifest copy. The CLI reported logs and temporary extraction outside the destination; destination preservation does not mean no machine-wide writes. Temporary cleanup was not established by these inventories.

### Repository reconciliation and limits

Post-test repository inspection found a clean `main` at `efa642260b374225e848ad5dfbdeaad4d952c82e`, titled `fix: disable CLI trimming for Octokit compatibility (#24)` in the earlier repository (not a commit or PR of this repository). Its CLI project diff disables trimming and removes `TrimMode=partial`, retaining self-contained and single-file settings. A comparison of `src` between original fix commit `43231e2` and current main showed no differences. This reconciles source history; source equivalence alone does not cryptographically establish the tested executable's build provenance.

These follow-ups validate only the recorded synthetic published Windows x64 sequences. They do not establish clean-machine runtime independence, published Windows x86 or Linux lifecycle behavior, both-source coverage, cancellation/failure/interruption safety, actual BO3/AAE/AAE Lite compatibility, signing, or release readiness. Unattended error-path behavior and other argument combinations remain untested here. Local evidence has not been uploaded or independently reviewed; private absolute paths and configuration/backup contents are omitted.

## User-reported Linux GUI runs

A few days before 2026-11-29, around the v1.2.2 release, the maintainer reported running the GUI on a native Pop!_OS 24.04 desktop and under WSLg. The exact date and the scope of what was checked were not recorded, and no logs, screenshots or hashes were kept.

These are user-reported runs of an earlier version, not independently executed tests and not a test of v1.2.7 or later. They do not establish GUI install, Restore or Uninstall behavior on those systems, clean-machine runtime independence, or behavior on other desktops and minimal installs.

## User-reported source-run CLI check (2026-11-29)

The maintainer ran the CLI from source (reporting version 1.2.7) against a synthetic Windows folder containing a game marker and an original `settings.json`, using `shiversoftdev/t7patch` and the same archive SHA-256 recorded above. Installation with backup exited 0. A second install in the same folder was refused with a short message, exit code 1, no download and no stack trace. Uninstall exited 0 and reported the original `settings.json` restored. No hash inventory or retained evidence is recorded for this check. It does not cover the GUI, Linux or the Microsoft Store.

## User-reported v1.2.8 release download check (2026-11-30)

The release tag `v1.2.8` points to commit `e2be68a` (checked through the GitHub API). The tag-triggered Build run succeeded, including the tag/version check and the six-asset draft verification, before the release was published. The maintainer then downloaded the published assets; the Windows x64 and x86 archive SHA-256 values appeared in their `SHA256SUMS` files, and the extracted x64 CLI printed `1.2.8`. A hash match against a checksum file from the same release shows download integrity, not publisher authenticity. The Linux archive hash, the x86 binary, the GUI, installation from the published binaries and Microsoft Store installs were not tested in this check.

## Attribution and outstanding validation

Commit cce592c5f9fcbfa8109379487ddf0eba1cf12384 and run 44790794258 were previously associated with the local artifact. Exact local-artifact provenance and that run association remain unverified.

- [ ] Link artifact identity, commit, relevant workflow and redacted evidence.
- [ ] Complete both-source and supported-platform lifecycle/failure tests in ROADMAP.md.
- [ ] Test clean-machine runtime independence and published Windows applications.
- [ ] Populate COMPATIBILITY.md with exact BO3/patch/AAE-or-Lite/map/environment and launch/gameplay results.
- [ ] Review final-commit checks, links, safety findings and release requirements.

No actual AAE/AAE Lite compatibility, all-map support, power-loss recovery, signing or release readiness is certified.

For each future record include date, tester, OS/architecture, artifact/commit, source/release/asset, target/game/mod/map where relevant, expected/actual outcome, logs, before/after evidence, limitations and PR links. Redact private paths/secrets; never upload game files or private backups/config by default.
