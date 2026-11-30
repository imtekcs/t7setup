T7 Setup (portable build)
=========================

T7 Setup installs and manages the T7Patch files for Call of Duty: Black Ops III.
It downloads the latest release from a patch source on GitHub, shows what it
plans to change, and copies the files into your game folder.

What is in this archive
-----------------------
- cli-<platform>/T7Setup(.exe)       command-line installer
- gui-<platform>/T7Setup.Gui(.exe)   graphical installer
- README.txt                         this file

Everything is a single self-contained executable. There is nothing to install
and no .NET runtime is needed.

Linux GUI requirements
----------------------
The graphical installer needs a desktop session and these system libraries:
libx11-6, libice6, libsm6 and libfontconfig1. Desktop distributions usually
have them already. Minimal installs and WSL 2 may not. On Debian or Ubuntu:

  sudo apt install libx11-6 libice6 libsm6 libfontconfig1

The command-line installer does not need them.

Using the GUI
-------------
1. Run T7Setup.Gui.
2. Detect your game or browse to the Black Ops III folder.
3. Pick a patch source and choose whether to create a backup.
4. Use Dry run first if you want to see the plan without changing any files.
5. Press Install.
   If the game folder already has an install record, Install is refused.
   Use Uninstall first, then install again.

Microsoft Store installs (experimental): the GUI can list a Store copy of
Black Ops III, but this is untested on a real Store install. The Launch via
Steam button is turned off for it. Start the game from the Xbox app.

Using the CLI
-------------
  T7Setup --path "<game folder>" --dry-run --yes
  T7Setup --path "<game folder>" --uninstall
  T7Setup --path "<game folder>" --restore
  T7Setup --version

Run without --yes to be asked before anything is changed. The source prompt
defaults to the source you used last, which is marked (preferred).

Updating or removing a patch
----------------------------
T7 Setup keeps one install record per game folder. While that record
exists, a new install there is refused, because installing over it would
save the already-patched files as the originals.

- Uninstall restores any backed-up original files, removes the files T7
  Setup added and deletes the install record. Backup folders are kept.
- Restore puts backed-up files back but leaves the other patch files and
  the install record in place.

To switch patch source or update to a newer release, run Uninstall first,
then install again. Use the Uninstall and Restore buttons in the GUI, or
the --uninstall and --restore options on the command line.

Patch sources
-------------
Two sources are offered: Scroptss/T7Patch and shiversoftdev/t7patch. T7 Setup
downloads from them at install time. They are separate projects and are not
included in this archive.

Where things are kept
---------------------
- Settings (Windows): %LocalAppData%\T7Setup\config.json
- Settings (Linux): ~/.local/share/T7Setup/config.json
- Backups: folders inside the game folder whose names start with T7Patch_Backup_
- Install record: T7PatchInstaller.install.json, which lets an install be
  checked and removed later

Verifying your download
-----------------------
The release also contains SHA256SUMS-<platform>.txt. Find the line that ends
with the name of the archive you downloaded and compare its hash with yours:

  Windows (PowerShell):  Get-FileHash .\T7Setup-win-x64.zip -Algorithm SHA256
  Linux:                 sha256sum T7Setup-linux-x64.tar.gz

A matching hash shows the download is intact. It does not prove who published
it.

T7 Setup is an unofficial helper and is not affiliated with Activision or the
authors of the patches it installs.
