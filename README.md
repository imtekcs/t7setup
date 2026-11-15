# T7 Patch Installer

Cross-platform (Windows + Linux) installer for the community **T7 Patch** for *Call of Duty: Black Ops III*.

**Version 1.2.0** — dual front-ends: **CLI** and **Avalonia GUI**, sharing one Core library.

## Solution layout

```
T7PatchInstaller/
├── T7PatchInstaller.sln
├── README.md
└── src/
    ├── T7PatchInstaller.Core/     # Shared models + services
    ├── T7PatchInstaller.Cli/      # Console front-end
    └── T7PatchInstaller.Gui/      # Avalonia GUI front-end
```

## Features

- Detects OS (Windows / Linux)
- Finds Black Ops 3 via Steam (registry + libraryfolders.vdf) and Epic
- Multiple patch sources (Scroptss maintained fork + original)
- Downloads the correct package from the latest GitHub release
- Validates the game folder; detects existing T7 files
- Overwrite preview / confirmation
- Optional timestamped backups
- Download progress
- Dry-run mode
- Remembers last used path + preferred repo
- Log file for troubleshooting
- Automatic temp cleanup
- Linux launch-options helper
- Steam running check, open folder, launch via Steam
- **Never replaces `BlackOps3.exe`**

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Build

```bash
cd T7PatchInstaller
dotnet restore
dotnet build -c Release
```

### Run CLI

```bash
dotnet run --project src/T7PatchInstaller.Cli
dotnet run --project src/T7PatchInstaller.Cli -- --dry-run
```

The CLI also supports unattended and targeted runs:

```bash
dotnet run --project src/T7PatchInstaller.Cli -- \
  --path "C:\Program Files (x86)\Steam\steamapps\common\Call of Duty Black Ops III" \
  --repo Scroptss/T7Patch --backup --yes
```

Available options include `--path`, `--repo`, `--backup`, `--no-backup`,
`--yes`, `--dry-run`, `--skip-update-check`, and `--help`.

### Run GUI

```bash
dotnet run --project src/T7PatchInstaller.Gui
```

### Publish single-file

```bash
# CLI – Windows
dotnet publish src/T7PatchInstaller.Cli -c Release -r win-x64 -o publish/cli-win-x64

# CLI – Linux
dotnet publish src/T7PatchInstaller.Cli -c Release -r linux-x64 -o publish/cli-linux-x64

# GUI – Windows
dotnet publish src/T7PatchInstaller.Gui -c Release -r win-x64 -o publish/gui-win-x64

# GUI – Linux
dotnet publish src/T7PatchInstaller.Gui -c Release -r linux-x64 -o publish/gui-linux-x64
```

## GUI overview

- **Detect** / **Browse** for the BO3 folder
- Choose patch source and backup / dry-run options
- **Install** with progress bar and live log
- After success: **Open Folder** or **Launch via Steam**

## Logs & config

- `%LocalAppData%/T7PatchInstaller/` (Windows)
- `~/.local/share/T7PatchInstaller/` (Linux)

## License

Installer provided as-is for community convenience.  
T7 Patch belongs to its respective authors (shiversoftdev / Scroptss).
