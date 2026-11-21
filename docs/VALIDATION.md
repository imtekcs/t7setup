# Validation evidence

Updated 2026-11-21. This record distinguishes repository observations from user-reported history. It is not certification of release readiness. See [roadmap](ROADMAP.md).

## Repository observations in this documentation session

- PR #17 was observed open and draft with main base cce592c5f9fcbfa8109379487ddf0eba1cf12384.
- README describes Core/CLI/Avalonia GUI and existing redacted diagnostic export; those statements were read, not independently function-tested.
- README still lists .NET 8 SDK; verify actual SDK/targets before correcting.

## User-reported Linux sandbox results

Synthetic game folder only; no actual BO3 launch or live game modification was reported.

- [x] Scroptss v3.09 preview listed four root-level payload files and one configuration overwrite; destination unchanged after preview.
- [x] Real install with backup completed: t7patch.conf, t7patchloader.dll, dsound.dll and t7patch.dll.
- [x] Backup configuration matched the synthetic original; manifest listed installed files and backup path.
- [x] Redirected XDG data/temp kept application state isolated; temporary directory empty after successful install.
- [x] Restore returned t7patch.conf to the exact synthetic original, retaining DLLs and manifest.
- [x] Subsequent Uninstall left the original root-level t7patch.conf, removed DLLs and manifest, and retained backup plus zone/players directories.

The user pasted cmp/find output confirming the Restore/Uninstall observations. These are reported test results, not a fresh execution by the documentation author. Earlier conversation also reported CLI help/version, GUI detection, both-source previews and Core tests; preserve them as historical reports until exact artifacts/logs are linked.

## Artifact attribution and prior work to verify

Commit cce592c5f9fcbfa8109379487ddf0eba1cf12384 and CI run 44790794258 were associated with the tested build in earlier conversation. The main base SHA was observed here, but provenance of the locally executed artifact and that CI run has not been independently established.

- [ ] Link exact artifact identity, checksums where available, workflow URL, commit and test logs.
- [ ] Verify [PR #12](../../pull/12) rollback history and original Windows/Core test evidence.
- [ ] Verify [PR #13](../../pull/13) .NET migration, platform publishing and CI outcomes.
- [ ] Verify [PR #16](../../pull/16) payload-root change and acceptance evidence.
- [ ] Record Windows source/Core tests separately from published Windows application tests.

## Not established by the sandbox results

- Actual game launch or patch functionality.
- Full shiversoftdev install/recovery lifecycle.
- Published Windows x64/x86 GUI/CLI lifecycle.
- Linux runtime independence on a clean machine.
- Published-binary fault recovery or crash/power-loss guarantees.
- Other distributions, immutable desktops, containers, dedicated servers or Quadlets.
- Resolution of separate manifest/uninstall safety findings or public-release readiness.

## Evidence template

For each future test record: date; tester; OS/architecture; source and version; exact installer artifact/commit; synthetic target description; steps; expected/actual result; logs and before/after file evidence; limitations; issue/PR links. Redact personal paths and secrets before sharing. Do not upload game files, private configuration or backup contents by default.
