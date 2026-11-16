# Portable CLI and GUI releases

## Distribution contract

This application is a portable game-patch utility, not an application that users install. Keep C#, Avalonia, and the shared Core library. Both front ends must publish as self-contained single-file applications: Windows .exe files and Linux ELF executables. Users do not install the .NET runtime or run an MSI/setup program. Existing Inno Setup files are legacy optional tooling and are not used by CI; do not distribute their output as the default application. Portable does not mean zero writes: patch operations write to the selected game directory, and the current utility uses temporary files, logs, and per-user configuration. Native bundle extraction can also use temporary storage. Linux system-library and desktop requirements still apply.

## SDK and compatibility

All four projects target net10.0. global.json selects a stable .NET 10 SDK; CI installs 10.0.x. Package versions are initially retained to isolate the runtime migration. Their compatibility is pending build, test, dependency review, and published-application validation; no compatibility or antivirus guarantee is implied. The earlier successful .NET 8 Windows tests do not establish .NET 10 compatibility.

Run from a machine with the .NET 10 SDK:

```
dotnet --version
dotnet build T7PatchInstaller.sln -c Release
dotnet test tests/T7PatchInstaller.Core.Tests/T7PatchInstaller.Core.Tests.csproj -c Release
dotnet list T7PatchInstaller.sln package --vulnerable --include-transitive
```

Resolve actionable dependency findings and record results before release. A dependency upgrade should be explicit and retested, not hidden in the framework migration.

## CI coverage

The matrix retains win-x64, win-x86, and linux-x64, with independent jobs. It restores the test project explicitly, permits build-time restore, runs Core tests, publishes both front ends, rejects runtime DLL/JSON sidecars, and smoke-tests the actual published CLI with --version. Core tests use the runner's default test host, not a separately forced x86 host. The Windows x86 published CLI is smoke-tested on the Windows runner. CI does not yet validate interactive GUI use, a real game installation, Steam Deck, or all Linux distributions. Build artifacts are unsigned unless signed separately.

## Manual validation required

No manual validation is claimed by this document. Record OS, architecture, commit, result, and logs for each step:

- On Windows, launch CLI and GUI on a test machine without a separately installed .NET runtime.
- On a supported Linux desktop, launch both published binaries without a separately installed .NET runtime; check desktop/system-library prerequisites and executable permissions.
- Check GUI rendering, browse/detect, source selection, progress, error display, and launch/open-folder actions.
- Use an isolated test game-directory copy for overwrite/backup/install/cancel/restore/uninstall exercises. Never deliberately damage a live game installation.
- Validate each supported upstream patch layout and OS-specific asset selection; record the upstream version and hash. A computed hash alone is not authenticity verification.
- Confirm the game executable is unchanged. Protected-file enforcement, manifest-path trust, and uninstall ownership remain separate unresolved review findings.
- Confirm temporary data cleanup after success and complete rollback, and retained recovery data after incomplete rollback.

## Windows signing and final checksums

Signing support is implemented, not a claim that outputs are signed. Use a legitimate code-signing identity in the Windows current-user certificate store. Do not commit or paste private keys, PFX passwords, or certificates with private keys. CI deliberately does not import a signing secret or sign untrusted pull-request output.

After validating a trusted build, sign only the application's own CLI and GUI output directories, never downloaded game-patch binaries:

```powershell
./packaging/sign-windows.ps1 -Path ./artifacts/cli-win-x64 -CertificateThumbprint YOUR_THUMBPRINT
./packaging/sign-windows.ps1 -Path ./artifacts/gui-win-x64 -CertificateThumbprint YOUR_THUMBPRINT
```

Repeat for win-x86 if released. The script requires a valid timestamped SHA-256 Authenticode signature and stops on errors. Signing does not guarantee SmartScreen reputation or absence of antivirus false positives. Inspect and submit legitimate false positives to the detecting vendor; never make disabling protection the standard workflow.

Sign first, then recreate Windows ZIPs and regenerate checksums for the signed executables and final archives. Signing changes the bytes, so unsigned CI checksums are no longer valid. Verify signatures and hashes again before uploading the signed replacements. CI tag runs create a DRAFT release only; the maintainer must replace unsigned Windows artifacts and their checksum manifests, complete manual validation, verify release contents, and explicitly publish the release. Do not label unsigned artifacts signed. Linux archives do not receive Authenticode signatures; SHA-256 manifests detect changes but are not independent publisher authentication.

## Rollout status

This branch includes the rollback fix from PR #12 but does not merge it. Review the rollback PR and the runtime/CI migration separately. At the time of implementation, .NET 10 builds, automated tests, interactive validation, signing, and release publication are pending. Do not describe all six migration steps as validated until their evidence has been recorded.
