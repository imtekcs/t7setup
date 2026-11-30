# T7 Setup

A Windows and Linux utility that installs T7Patch for Call of Duty: Black Ops III (BO3). It has a command-line interface (CLI) and an Avalonia graphical interface (GUI), both built on one shared Core library.

## Purpose and boundaries

T7 Setup helps players who are uncomfortable managing patch files complete a safe patch installation. The intended use case includes All Around Enhancement (AAE), AAE Lite and Steam Workshop Zombies content. Compatibility with a specific game build, patch, mod and map must be established by testing; this project does not guarantee it.

Installing T7Patch is not the same as rolling back the official game build or installing another client. No community T8 patch is part of this project. Do not describe this utility as a proven AAE fix or a game rollback tool.

## Download

Portable, self-contained builds for Windows x64, Windows x86 and Linux x64 are on the [Releases page](https://github.com/imtekcs/t7setup/releases). No installer and no separately installed .NET runtime are needed. The Windows executables are unsigned, so Windows SmartScreen may show a warning on first run.

Each release includes a `SHA256SUMS-<platform>.txt` file. Find the line that ends with your archive name and compare its hash with the hash of your download:

```powershell
Get-FileHash .\T7Setup-win-x64.zip -Algorithm SHA256
```

```bash
sha256sum T7Setup-linux-x64.tar.gz
```

A matching hash shows that the download is intact. It does not prove who published it, because the checksum file comes from the same release.

The Linux GUI needs a desktop session plus the `libx11-6`, `libice6`, `libsm6` and `libfontconfig1` libraries. Desktop distributions usually have them. The Linux command-line build does not need them.

## Documentation

- [Roadmap and completed foundations](docs/ROADMAP.md)
- [Compatibility and test matrix](docs/COMPATIBILITY.md)
- [Validation evidence](docs/VALIDATION.md)
- [Portable builds and releases](docs/PORTABLE-RELEASES.md)

## Features

The application provides game discovery (Steam paths, plus experimental Microsoft Store detection on Windows), manual destination selection, multiple patch sources, latest-release download selection, previews and dry runs, optional backups, an installation manifest, Restore and Uninstall, progress and logs, remembered preferences, retry and resume for downloads, temporary file cleanup and redacted diagnostic export. GUI helpers include Steam status and launch (Steam installs only), open-folder and Linux launch guidance. These describe existing capabilities, not proof of every platform or failure case.

Planned work, not yet implemented: a compatibility-focused guided default, controlled version selection, a streamlined GUI and improved operation summaries. A latest release is not automatically validated for AAE.

## Source layout

- `src/T7Setup.Core/`: shared operations and models.
- `src/T7Setup.Cli/`: console interface.
- `src/T7Setup.Gui/`: shared Avalonia interface.
- `tests/`: automated tests.
- `packaging/`: portable README, third-party notices and the Windows signing script.

## Building from source

Build with a stable .NET 10 SDK compatible with `global.json` (10.0.100 baseline, `latestFeature` roll-forward). Published self-contained binaries do not need a separately installed .NET; Linux native libraries and GUI desktop requirements still apply. Clean-machine validation is still outstanding.

Linux GUI troubleshooting: if the GUI window does not appear on a minimal Linux install, start it from a terminal to see any error output. Install your distribution's fontconfig and OpenGL (Mesa) packages if they are missing, run `fc-cache -f` to rebuild the font cache, and start the GUI again. The GUI has been user-reported to run on a native Pop!_OS 24.04 desktop and under WSLg (an earlier version, scope not recorded; see [validation evidence](docs/VALIDATION.md)); other desktops and minimal systems have not been tested.

```bash
dotnet restore T7Setup.sln
dotnet build T7Setup.sln -c Release
dotnet test tests/T7Setup.Core.Tests/T7Setup.Core.Tests.csproj -c Release
dotnet run --project src/T7Setup.Cli -- --help
dotnet run --project src/T7Setup.Gui
```

CLI options include `--path`, `--repo`, `--backup`, `--no-backup`, `--install`, `--uninstall`, `--restore`, `--force`, `--yes`, `--dry-run`, `--skip-update-check`, `--version` and `--help`. `--yes` requires `--install` unless `--dry-run` is specified. With `--yes`, a folder that fails BO3 validation is refused unless `--force` is also given. `--uninstall` and `--restore` act on the folder given with `--path` (or the one you select), ask for confirmation unless `--yes` is given, and cannot be combined with each other, with `--install` or with `--dry-run`. Example preview:

```bash
dotnet run --project src/T7Setup.Cli -- --path "/path/to/test/game" --repo Scroptss/T7Patch --dry-run
```

## Microsoft Store installs (experimental)

On Windows, T7 Setup also looks for Black Ops III installed through the Microsoft Store (Xbox app). It checks the `XboxGames` folder on each fixed drive and the folder named by a drive's `.GamingRoot` file. A folder is listed only if its name looks like Black Ops III and it contains `BlackOps3.exe`, directly or in a `Content` subfolder. If a Black Ops III-looking folder has no `BlackOps3.exe`, the log notes it, which helps when reporting a problem.

This detection is experimental. It has not been tested on a real Store install, and nobody has confirmed that T7Patch works on the Store edition. If nothing is found, use `--path` or browse to the folder manually. Launch the game from the Xbox app, not Steam.

## Safe workflow

Find or browse to BO3, confirm the full destination, understand the selected source and release, preview the changes, enable an appropriate backup, then explicitly approve the installation. See the compatibility document before making AAE assumptions. Never deliberately fault-test a live game or disable security software as a standard workaround.

Restore and Uninstall are distinct. In the reported Scroptss sandbox test, Restore returned the original configuration while keeping the DLLs and manifest; a later Uninstall removed the installed DLLs and manifest and kept the original configuration. Other combinations still need testing. Rollback is scoped to the files recorded in the installation manifest. Manifest trust, ownership, protected-file enforcement, concurrent operations and crash recovery remain open review items. Successful file installation is not proof that a mod works in the game.

## Updating or removing a patch

T7 Setup keeps one install record (`T7PatchInstaller.install.json`) in the game folder. While that record exists, a new install there is refused, because installing over it would save the already-patched files as the originals and break recovery. To switch patch source or update to a newer release, run Uninstall first, then install again. Uninstall restores backed-up original files, removes the files T7 Setup added and deletes the record. Backup folders are kept.

Uninstall and Restore are in the GUI and in the CLI (`--uninstall` and `--restore`); both use the same folder and record. A dry run in a folder that already has a record shows a warning instead of failing. If an install is refused but Uninstall reports nothing to uninstall, the record is unreadable: check it, then move it out of the game folder.

## Logs and configuration

Defaults: `%LocalAppData%/T7Setup/` on Windows and `~/.local/share/T7Setup/` on Linux. Portable does not mean zero writes. Review diagnostic exports before sharing, and do not include secrets, private configuration or backup contents.

## Attribution

T7 Setup is an independent installer. Project page: <https://github.com/imtekcs/t7setup>

T7Patch belongs to its respective authors, shiversoftdev and Scroptss. T7 Setup does not include or redistribute T7Patch; it downloads the patch release you choose when you run it. Notices for the third-party libraries bundled in the portable builds are in `THIRD-PARTY-NOTICES.txt` inside each archive and in [packaging/THIRD-PARTY-NOTICES.txt](packaging/THIRD-PARTY-NOTICES.txt).

## License

Released under the [MIT License](LICENSE).
