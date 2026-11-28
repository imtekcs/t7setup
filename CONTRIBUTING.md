# Contributing to T7 Setup

Thanks for your interest. Bug reports, testing results and pull requests are welcome.

## Before you start

- Search [existing issues](https://github.com/imtekcs/t7setup/issues) first.
- For questions and setup help, use [Discussions](https://github.com/imtekcs/t7setup/discussions).
- For larger changes, open an issue or discussion first so the approach can be agreed before you write code.
- Security problems go through the private process in [SECURITY.md](SECURITY.md), not public issues.

## Scope

T7 Setup installs T7Patch for Call of Duty: Black Ops III. It is not a game rollback tool and does not include or redistribute T7Patch. Please do not describe it as a proven fix for any specific mod or map. Compatibility claims need test evidence; see [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md) and [docs/VALIDATION.md](docs/VALIDATION.md).

## Building and testing

You need a stable .NET 10 SDK compatible with `global.json`.

```bash
dotnet restore T7Setup.sln
dotnet build T7Setup.sln -c Release
dotnet test tests/T7Setup.Core.Tests/T7Setup.Core.Tests.csproj -c Release
```

Run the CLI with `dotnet run --project src/T7Setup.Cli -- --help`. Use `--dry-run` and a throwaway folder when testing installs. Never test against a game install you cannot afford to break.

## Pull requests

- Branch from `main` and keep each pull request focused on one change.
- Add or update tests for behavior changes. Core logic lives in `src/T7Setup.Core` and its tests in `tests/`.
- Use short conventional-style titles such as `fix: ...`, `feat: ...`, `docs: ...` or `chore: ...`.
- Do not change version numbers. The maintainer bumps the version when cutting a release.
- Do not commit game files, patch binaries or personal paths and logs.
- Pull requests are squash-merged. The build checks for all platforms must pass first.

## Reporting bugs

Use the bug report form and include your version, operating system, interface (CLI or GUI) and relevant log output. Logs are in `%LocalAppData%/T7Setup/` on Windows and `~/.local/share/T7Setup/` on Linux. Review them and remove private information before sharing.

## License

By contributing, you agree that your contributions are released under the [MIT License](LICENSE).