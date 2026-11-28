# T7 Setup

Windows/Linux T7Patch installation utility with CLI and Avalonia GUI sharing one Core library. Existing version label: 1.2.0; this documentation change does not publish a release.

## Purpose and boundaries

Help players who are uncomfortable managing patch files understand and complete a safe BO3 patch-installation workflow. The intended use case includes All Around Enhancement (AAE), AAE Lite and Steam Workshop Zombies content. Actual compatibility with a specific game build, patch, mod and map must be established by tests; it is not guaranteed here.

Installing T7Patch is not the same as rolling back the official game build or installing another client. No community T8 patch is part of this project. Do not describe this utility as a proven AAE fix or game rollback tool.

## Documentation

- [Roadmap and completed foundations](docs/ROADMAP.md)
- [Compatibility and test matrix](docs/COMPATIBILITY.md)
- [Validation evidence](docs/VALIDATION.md)
- [Portable builds and releases](docs/PORTABLE-RELEASES.md)
- [Cleanup audit](docs/CLEANUP-AUDIT.md)

## Existing functionality

The existing application provides game discovery (Steam and Epic paths), manual destination selection, multiple patch sources, latest-release download selection, previews/dry runs, optional backups, an installation manifest, Restore/Uninstall, progress/logs, remembered preferences, retry/resume downloads, temporary cleanup and redacted diagnostic export. GUI helpers include Steam status/launch, open-folder and Linux launch guidance. These are existing capability descriptions, not proof of every platform or failure case.

The compatibility-focused guided default, controlled version selection, streamlined GUI and improved operation summaries are planned work, not implemented by this PR. A latest release is not automatically validated for AAE.

## Source layout

- src/T7Setup.Core/: shared operations and models.
- src/T7Setup.Cli/: console interface.
- src/T7Setup.Gui/: shared Avalonia interface.
- tests/: automated tests; packaging/: optional packaging/signing tools.

## Building versus running

Build from source with a stable .NET 10 SDK compatible with global.json (10.0.100 baseline and latestFeature roll-forward). Published self-contained binaries do not require separately installed .NET; Linux native libraries and GUI desktop requirements still apply. Clean-machine validation remains necessary.

Linux GUI troubleshooting: if the GUI window does not appear on a minimal Linux install, start it from a terminal to see any error output. Install your distribution's fontconfig and OpenGL (Mesa) packages if they are missing, run `fc-cache -f` to rebuild the font cache, and start the GUI again. The GUI is verified on a native Pop!_OS 24.04 desktop and under WSLg; other desktops and minimal systems have not been tested.

```bash
dotnet restore T7Setup.sln
dotnet build T7Setup.sln -c Release
dotnet test tests/T7Setup.Core.Tests/T7Setup.Core.Tests.csproj -c Release
dotnet run --project src/T7Setup.Cli -- --help
dotnet run --project src/T7Setup.Gui
```

CLI options include --path, --repo, --backup, --no-backup, --install, --force, --yes, --dry-run, --skip-update-check, --version and --help. --yes requires --install unless --dry-run is specified. Example preview:

```bash
dotnet run --project src/T7Setup.Cli -- --path "/path/to/test/game" --repo Scroptss/T7Patch --dry-run
```

## Safe workflow

Find or browse to BO3, confirm the full destination, understand the selected source/release, preview changes, enable an appropriate backup, then explicitly approve installation. See the compatibility document before making AAE assumptions. Never deliberately fault-test a live game or disable security software as a standard workaround.

Restore and Uninstall are distinct: the reported Scroptss sandbox Restore returned original configuration while retaining DLLs/manifest; subsequent Uninstall removed installed DLLs/manifest and preserved the original configuration. Other combinations require testing. Scoped rollback work is merged, but manifest trust, ownership, protected-file enforcement, concurrent operations and crash recovery remain separate review findings. Successful file installation is not proof that a mod works in the game.

## Logs and configuration

Defaults: %LocalAppData%/T7Setup/ on Windows and ~/.local/share/T7Setup/ on Linux. Portable does not mean zero writes. Review diagnostic exports before sharing; do not include secrets, private configuration or backup contents.

## Attribution

T7 Setup is an independent installer. Project page: https://github.com/imtekcs/t7setup

T7Patch belongs to its respective authors, shiversoftdev and Scroptss. T7 Setup does not include or redistribute T7Patch; it downloads the patch release you choose when you run it. Notices for the third-party libraries bundled in the portable builds are in THIRD-PARTY-NOTICES.txt inside each archive and in [packaging/THIRD-PARTY-NOTICES.txt](packaging/THIRD-PARTY-NOTICES.txt).

## License

Released under the [MIT License](LICENSE).
