# Security policy

## Supported versions

Only the latest release receives security fixes. Please update to the newest version on the [Releases page](https://github.com/imtekcs/t7setup/releases) before reporting.

## Reporting a vulnerability

Please do not open a public issue for a security problem.

Use GitHub's private reporting instead: [Report a vulnerability](https://github.com/imtekcs/t7setup/security/advisories/new).

Helpful details:
- The T7 Setup version (`T7Setup --version`) and your operating system.
- What an attacker could do and what they would need to do it.
- Steps or a minimal example to reproduce the problem.

This is a small project maintained on a best-effort basis, so there is no guaranteed response time. Reports will be reviewed, and confirmed issues will be fixed in a new release and noted in its release notes.

## Scope

In scope: the T7 Setup CLI and GUI, its release builds and its release workflow, such as unsafe file handling during install, backup, restore or uninstall, or problems with the published checksums.

Out of scope:
- T7Patch itself. T7 Setup downloads the patch release you choose and does not include it. Report patch problems to the patch authors.
- The game, Steam, Epic or your operating system.

## Verifying downloads

Each release includes `SHA256SUMS-<platform>.txt` files. A matching hash shows that your download is intact. It does not prove who published it, because the checksum file comes from the same release. The Windows executables are unsigned.