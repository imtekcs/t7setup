# Portable builds and releases

See [README](../README.md), [roadmap](ROADMAP.md), [validation](VALIDATION.md) and [compatibility](COMPATIBILITY.md).

## Distribution contract

The project keeps C#, Avalonia, the shared Core library and portable, self-contained single-file Windows x64/x86 and Linux x64 builds of the CLI and GUI. Users do not install .NET separately or run a setup program. The existing Inno Setup assets are optional legacy tooling, not the default CI distribution. A portable build still uses game files, user state and logs, temporary storage and possibly native bundle extraction. Linux native and desktop requirements apply.

## Build and publish

Use a stable .NET 10 SDK compatible with `global.json`. The migration to .NET 10 is merged, but dependency, clean-machine and interactive compatibility still need validation. Earlier .NET 8 tests alone do not validate .NET 10.

```bash
dotnet --version
dotnet build T7Setup.sln -c Release
dotnet test tests/T7Setup.Core.Tests/T7Setup.Core.Tests.csproj -c Release
dotnet list T7Setup.sln package --vulnerable --include-transitive
dotnet publish src/T7Setup.Cli -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o publish/cli-linux-x64
dotnet publish src/T7Setup.Gui -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o publish/gui-linux-x64
```

Repeat the publish step for win-x64 and win-x86 in separate output directories. Review actionable dependency findings. Dependency changes must be explicit and retested.

## CI and manual gates

CI builds, tests and publishes the three targets, checks the published outputs, creates archives and checksums, and smoke-tests the published CLI. The default test-host architecture is not forced to x86. CI does not establish GUI interaction, game or mod compatibility, or behavior on every Linux distribution. Check the actual results for the final commit.

Manual validation should cover the following:

- The published CLI and GUI run without a separate .NET installation.
- GUI discovery and browsing, source selection, progress, errors, launch and open-folder.
- Each supported payload, and isolated preview, backup, install, cancel, Restore, Uninstall and recovery.
- Protected game files remain unchanged.
- Temporary files are cleaned up, and recovery data is kept when rollback is incomplete.

Never fault-test live games. Record the artifact identity, versions, hashes and limitations. A computed hash is not trusted authenticity verification. Use COMPATIBILITY.md for actual game and mod tests, which are separate from installation evidence.

## Windows signing and final artifacts

Signing support does not mean the artifacts are signed. Use a legitimate current-user code-signing identity. Never commit private keys, PFX passwords or certificates that contain private keys, and never sign untrusted PR output or downloaded game-patch files.

```powershell
./packaging/sign-windows.ps1 -Path ./artifacts/cli-win-x64 -CertificateThumbprint YOUR_THUMBPRINT
./packaging/sign-windows.ps1 -Path ./artifacts/gui-win-x64 -CertificateThumbprint YOUR_THUMBPRINT
```

Repeat for x86 if it is released. Verify the timestamped SHA-256 Authenticode results and stop on errors. Signing does not guarantee antivirus acceptance or reputation; investigate false positives rather than advising users to disable protection. Sign the trusted application outputs first, recreate the archives, regenerate the final checksums and verify again, because signing changes the bytes. Do not label unsigned files as signed. Linux does not use Authenticode, and plain checksum manifests are not independent publisher authentication.

## Release workflow

Before tagging, bump the version in the Core, CLI and GUI project files and in the dev version string in `.github/workflows/build.yml`, merge that change, and tag the merged commit. Pushing a version tag starts the Build workflow. A first job fails the run if the tag does not match the project versions; otherwise it creates a draft release. Each platform job then attaches its archive and checksum file directly to that draft, so the workflow does not use Actions artifact storage. A final Verify draft release job fails unless the draft has all six assets (three archives and three checksum files). The workflow never publishes a release.

Before publishing, verify the workflow result, replace the unsigned Windows artifacts and checksums if they are signed, complete the manual validation, inspect the release contents and explicitly approve publication. Merging documentation is not release approval. Remaining safety, game compatibility, clean-machine, Windows interactive, signing and publication gates are tracked separately.
