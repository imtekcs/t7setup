# Portable builds and releases

See [README](../README.md), [roadmap](ROADMAP.md), [validation](VALIDATION.md) and [compatibility](COMPATIBILITY.md).

## Distribution contract

Retain C#, Avalonia, shared Core and portable self-contained single-file Windows x64/x86 and Linux x64 CLI/GUI. Users do not separately install .NET or run a setup program. Existing Inno Setup assets are optional legacy tooling, not the default CI distribution. Portable still uses game files, user state/logs, temporary storage and possibly native bundle extraction; Linux native/desktop requirements apply.

## Build and publish

Use a stable .NET 10 SDK compatible with global.json. The migration is merged, but dependency, clean-machine and interactive compatibility still require validation. Earlier .NET 8 tests alone do not validate .NET 10.

```bash
dotnet --version
dotnet build T7PatchInstaller.sln -c Release
dotnet test tests/T7PatchInstaller.Core.Tests/T7PatchInstaller.Core.Tests.csproj -c Release
dotnet list T7PatchInstaller.sln package --vulnerable --include-transitive
dotnet publish src/T7PatchInstaller.Cli -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o publish/cli-linux-x64
dotnet publish src/T7PatchInstaller.Gui -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o publish/gui-linux-x64
```

Repeat publishing for win-x64 and win-x86 in separate output directories. Review actionable dependency findings; dependency changes must be explicit and retested.

## CI and manual gates

The migration PR records three-target build/test/publish, output checks, archives/checksums and published CLI smoke tests. Default test-host architecture is not forced x86. CI does not establish GUI interaction, game/mod compatibility or every Linux distribution. Check the final commit's actual results.

Validate published CLI/GUI without separate .NET; GUI discovery/browsing, source selection, progress/errors, launch/open-folder; each supported payload; isolated preview/backup/install/cancel/Restore/Uninstall and recovery; unchanged protected game files; temporary cleanup and retained recovery data when rollback is incomplete. Never fault-test live games. Record artifact identity, versions, hashes and limitations. A computed hash is not trusted authenticity verification. Use COMPATIBILITY.md for actual game/mod tests, separate from installation evidence.

## Windows signing and final artifacts

Signing support does not mean artifacts are signed. Use a legitimate current-user code-signing identity. Never commit private keys, PFX passwords or certificates with private keys; never sign untrusted PR output or downloaded game-patch files.

```powershell
./packaging/sign-windows.ps1 -Path ./artifacts/cli-win-x64 -CertificateThumbprint YOUR_THUMBPRINT
./packaging/sign-windows.ps1 -Path ./artifacts/gui-win-x64 -CertificateThumbprint YOUR_THUMBPRINT
```

Repeat for x86 if released. Verify timestamped SHA-256 Authenticode results and stop on errors. Signing does not guarantee antivirus acceptance/reputation; investigate false positives rather than advising disabled protection. Sign trusted application outputs first, recreate archives, regenerate final checksums, and verify again: signing changes bytes. Do not label unsigned files signed. Linux does not use Authenticode; plain checksum manifests are not independent publisher authentication.

Tagged CI is intended to create draft releases only. Verify workflow behavior, replace unsigned Windows artifacts/checksums as appropriate, complete manual validation, inspect release contents and explicitly approve publication. PRs #12/#13 are merged and #16 integrated; previous all-pending rollout wording is obsolete. Remaining safety, game compatibility, clean-machine, Windows interactive, signing and publication gates remain separate. Documentation merge is not release approval.
